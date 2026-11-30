using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Tiles;

namespace KutiDock
{
    /// <summary>
    /// 1.7.4: "Cam" stili için gerçek zamanlı Apple Liquid Glass arka planı.
    /// Arka plan thread'inde yakalama (WDA_EXCLUDEFROMCAPTURE + DwmFlush + BitBlt), bulanıklaştırma,
    /// mercek kırılması/parlaması ve WriteableBitmap sunumu yapar; yakalama veya saydamlık yoksa yedeğe düşer.
    /// </summary>
    internal sealed class GlassBackdrop : IDisposable
    {
        sealed class Snapshot
        {
            public bool Visible, Moving;
            public int Left, Top, Width, Height;
            public double DpiScale, RadiusPx;
            public GlassRect[] Pills = Array.Empty<GlassRect>();
        }

        readonly Window _win;
        readonly IntPtr _hwnd;
        readonly SmoothPlate _plate;
        readonly IReadOnlyList<Tile> _tiles;
        readonly Theme _theme;
        readonly Action<string> _log;
        readonly Dispatcher _disp;
        readonly int _pid = Environment.ProcessId;

        readonly AutoResetEvent _wake = new(false);
        readonly CancellationTokenSource _cts = new();
        readonly object _presentLock = new();
        readonly List<(IntPtr Hwnd, uint PrevAffinity)> _excluded = new();

        Thread _thread;
        volatile Snapshot _snap = new();
        volatile bool _disposed, _moving, _fallback;

        // UI sunum tamponları (yalnızca UI thread'inde erişilen _bitmap/_brush)
        WriteableBitmap _bitmap;
        ImageBrush _brush;
        double _bitmapDpi;
        byte[] _workBuf, _presentBuf, _uploadBuf;
        int _presentW, _presentH;
        double _presentDpi;
        bool _presentDirty, _presentPending;

        // Arka plan yakalama ve mercek durumu (yalnızca worker thread'i erişir)
        IntPtr _memDc, _dibBmp, _dibBits;
        int _dibW, _dibH;
        byte[] _capBuf, _blurScratch;
        LensMap _map;
        GlassRect[] _mapPills;
        ulong _lastChecksum;
        bool _hasRendered;
        long _lastChangeTs;

        // İlk 20 kare ortalama süre ölçümü ve tekil hata.log kaydı
        int _perfFrames;
        double _perfSumMs;
        bool _perfLogged;
        static string _lastModeLog;

        public GlassBackdrop(Window win, IntPtr hwnd, SmoothPlate plate, IReadOnlyList<Tile> tiles, Theme theme, Action<string> log)
        {
            _win = win;
            _hwnd = hwnd;
            _plate = plate;
            _tiles = tiles;
            _theme = theme;
            _log = log;
            _disp = win.Dispatcher;

            if (!Native.SystemTransparencyEnabled())
            {
                ApplyFallback(useAcrylic: false, reason: "saydamlık kapalı");
                return;
            }

            Native.SetBlur(_hwnd, false);
            LogModeOnce("Cam: Liquid Glass açık (yakalama hariç tutma)");
            _lastChangeTs = Stopwatch.GetTimestamp();
            UpdateSnapshot();

            _thread = new Thread(WorkerLoop)
            {
                IsBackground = true,
                Priority = ThreadPriority.BelowNormal,
                Name = "KutiDock.GlassBackdrop",
            };
            _thread.Start();
        }

        static void LogModeOnce(string msg, Action<string> log = null)
        {
            if (_lastModeLog == msg) return;
            _lastModeLog = msg;
            log?.Invoke(msg);
        }

        void LogModeOnce(string msg) => LogModeOnce(msg, _log);

        void ApplyFallback(bool useAcrylic, string reason)
        {
            if (_disposed) return;
            _fallback = true;
            _plate.Background = Theme.B(_theme.Dark ? "#D91C1C1E" : "#D9F2F2F7");
            Native.SetBlur(_hwnd, useAcrylic, useAcrylic ? _theme.AccentColor : 0);
            LogModeOnce($"Cam: Liquid Glass yok ({reason}), akrilik yedek");
        }

        public void SetMoving(bool moving)
        {
            if (_disposed || _fallback) return;
            _moving = moving;
            UpdateSnapshot();
        }

        public void UpdateSnapshot()
        {
            if (_disposed || _fallback) return;

            if (!_win.IsVisible || !_plate.IsVisible || _plate.ActualWidth <= 0 || _plate.ActualHeight <= 0
                || PresentationSource.FromVisual(_plate) == null)
            {
                if (_snap.Visible)
                {
                    _snap = new Snapshot { Visible = false };
                    _wake.Set();
                }
                return;
            }

            Point p0, p1;
            try
            {
                p0 = _plate.PointToScreen(new Point(0, 0));
                p1 = _plate.PointToScreen(new Point(_plate.ActualWidth, _plate.ActualHeight));
            }
            catch (Exception)
            {
                return;
            }

            int left = (int)Math.Round(Math.Min(p0.X, p1.X));
            int top = (int)Math.Round(Math.Min(p0.Y, p1.Y));
            int right = (int)Math.Round(Math.Max(p0.X, p1.X));
            int bottom = (int)Math.Round(Math.Max(p0.Y, p1.Y));
            int pw = right - left;
            int ph = bottom - top;
            if (pw <= 1 || ph <= 1)
            {
                if (_snap.Visible)
                {
                    _snap = new Snapshot { Visible = false };
                    _wake.Set();
                }
                return;
            }

            double dpiScale = VisualTreeHelper.GetDpi(_plate).DpiScaleX;
            double scaleX = pw / _plate.ActualWidth;
            double scaleY = ph / _plate.ActualHeight;
            double radiusPx = _plate.CornerRadius.TopLeft * scaleX;

            var pillsList = new List<GlassRect>();
            for (int i = 0; i < _tiles.Count; i++)
            {
                var tile = _tiles[i];
                if (!tile.IsCard || tile.Visibility != Visibility.Visible || tile.ActualWidth <= 0 || tile.ActualHeight <= 0)
                    continue;
                if (!_plate.IsAncestorOf(tile)) continue;
                try
                {
                    var tx = tile.TransformToAncestor(_plate);
                    Point tp0 = tx.Transform(new Point(0, 0));
                    Point tp1 = tx.Transform(new Point(tile.ActualWidth, tile.ActualHeight));
                    int rx = (int)Math.Round(Math.Min(tp0.X, tp1.X) * scaleX);
                    int ry = (int)Math.Round(Math.Min(tp0.Y, tp1.Y) * scaleY);
                    int rw = (int)Math.Round(Math.Abs(tp1.X - tp0.X) * scaleX);
                    int rh = (int)Math.Round(Math.Abs(tp1.Y - tp0.Y) * scaleY);
                    if (rw <= 2 || rh <= 2) continue;
                    double pr = tile.CornerRadius.TopLeft * (rw / tile.ActualWidth);
                    pillsList.Add(new GlassRect(rx, ry, rw, rh, pr));
                }
                catch (Exception) { }
            }

            var cur = _snap;
            if (cur.Visible == true && cur.Moving == _moving
                && cur.Left == left && cur.Top == top && cur.Width == pw && cur.Height == ph
                && Math.Abs(cur.DpiScale - dpiScale) < 0.005
                && Math.Abs(cur.RadiusPx - radiusPx) < 0.25
                && PillsEqual(cur.Pills, pillsList))
            {
                return;
            }

            _snap = new Snapshot
            {
                Visible = true,
                Moving = _moving,
                Left = left,
                Top = top,
                Width = pw,
                Height = ph,
                DpiScale = dpiScale,
                RadiusPx = radiusPx,
                Pills = pillsList.ToArray(),
            };
            _wake.Set();
        }

        static bool PillsEqual(GlassRect[] a, IReadOnlyList<GlassRect> b)
        {
            if (a == null) return b == null || b.Count == 0;
            if (b == null || a.Length != b.Count) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        void WorkerLoop()
        {
            try
            {
                while (!_disposed && !_fallback)
                {
                    Snapshot s = _snap;
                    double sinceChange = (Stopwatch.GetTimestamp() - _lastChangeTs) / (double)Stopwatch.Frequency;
                    int delay = CaptureSchedule.NextDelayMs(s.Visible, s.Moving, sinceChange);
                    if (delay < 0)
                    {
                        _wake.WaitOne();
                        continue;
                    }

                    ProcessFrame(s);
                    if (_disposed || _fallback) break;

                    s = _snap;
                    sinceChange = (Stopwatch.GetTimestamp() - _lastChangeTs) / (double)Stopwatch.Frequency;
                    delay = CaptureSchedule.NextDelayMs(s.Visible, s.Moving, sinceChange);
                    if (delay < 0) continue;
                    _wake.WaitOne(delay);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception) { }
            finally
            {
                FreeDib();
            }
        }

        void ProcessFrame(Snapshot s)
        {
            if (!s.Visible || s.Width <= 1 || s.Height <= 1 || _disp.HasShutdownStarted) return;

            var p = LiquidGlassParams.Default;
            int blur = Math.Max(1, (int)Math.Round(p.BlurRadius * s.DpiScale));
            int margin = 2 * blur + 2;
            int capX = s.Left - margin;
            int capY = s.Top - margin;
            int capW = s.Width + margin * 2;
            int capH = s.Height + margin * 2;
            int capLen = capW * capH * 4;

            // 1. UI thread'inde kesişen kendi pencerelerimizi yakalamadan hariç tut
            bool excludeOk;
            try
            {
                var op = _disp.InvokeAsync(() => ExcludeSelfWindows(capX, capY, capX + capW, capY + capH), DispatcherPriority.Send);
                op.Task.Wait(_cts.Token);
                excludeOk = op.Task.Result;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception)
            {
                return;
            }

            if (!excludeOk)
            {
                _fallback = true;
                _disp.BeginInvoke(new Action(() => ApplyFallback(useAcrylic: true, reason: "yakalama hariç tutma başarısız")));
                return;
            }

            bool bltOk = false;
            try
            {
                // 2. Birleşim geçişini bekle ve masaüstünü kopyala
                Native.DwmFlush();
                if (!_disposed && EnsureDib(capW, capH))
                {
                    IntPtr screenDc = Native.GetDC(IntPtr.Zero);
                    if (screenDc != IntPtr.Zero)
                    {
                        try
                        {
                            bltOk = Native.BitBlt(_memDc, 0, 0, capW, capH, screenDc, capX, capY, Native.SRCCOPY);
                        }
                        finally
                        {
                            Native.ReleaseDC(IntPtr.Zero, screenDc);
                        }
                    }
                }
            }
            finally
            {
                // 3. Yakalama hariç tutmasını hemen geri al (en kısa aralık)
                RestoreExcludedWindows();
            }

            if (!bltOk || _disposed) return;

            if (_capBuf == null || _capBuf.Length < capLen) _capBuf = new byte[capLen];
            Marshal.Copy(_dibBits, _capBuf, 0, capLen);

            bool mapChanged = _map == null
                || _map.Width != s.Width
                || _map.Height != s.Height
                || Math.Abs(_map.RadiusPx - s.RadiusPx) > 0.25
                || !PillsEqual(_mapPills, s.Pills);

            ulong checksum = LiquidGlass.Checksum(_capBuf.AsSpan(0, capLen));
            if (_hasRendered && !mapChanged && checksum == _lastChecksum)
                return;

            _lastChecksum = checksum;
            _lastChangeTs = Stopwatch.GetTimestamp();

            if (mapChanged)
            {
                _map = LensMap.Build(s.Width, s.Height, s.RadiusPx, p, s.Pills);
                _mapPills = s.Pills;
            }

            long t0 = Stopwatch.GetTimestamp();
            if (_blurScratch == null || _blurScratch.Length < capLen) _blurScratch = new byte[capLen];
            int outLen = s.Width * s.Height * 4;
            if (_workBuf == null || _workBuf.Length < outLen) _workBuf = new byte[outLen];

            var capSpan = _capBuf.AsSpan(0, capLen);
            LiquidGlass.BoxBlurBgra(capSpan, capW, capH, blur, _blurScratch);
            double meanLum = LiquidGlass.MeanLuminance(capSpan, capW, capH);
            LiquidGlass.Render(capSpan, capW, capH, margin, margin, _map, p, meanLum, _workBuf.AsSpan(0, outLen));
            double elapsedMs = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency;

            _hasRendered = true;
            if (!_perfLogged)
            {
                _perfSumMs += elapsedMs;
                _perfFrames++;
                if (_perfFrames >= 20)
                {
                    _perfLogged = true;
                    double avg = _perfSumMs / _perfFrames;
                    _log?.Invoke($"Cam: ort. kare {avg.ToString("0.0", CultureInfo.InvariantCulture)} ms");
                }
            }

            bool needInvoke = false;
            lock (_presentLock)
            {
                (_presentBuf, _workBuf) = (_workBuf, _presentBuf);
                _presentW = s.Width;
                _presentH = s.Height;
                _presentDpi = s.DpiScale;
                _presentDirty = true;
                if (!_presentPending)
                {
                    _presentPending = true;
                    needInvoke = true;
                }
            }

            if (needInvoke && !_disposed && !_disp.HasShutdownStarted)
                _disp.BeginInvoke(new Action(PresentOnUi), DispatcherPriority.Render);
        }

        bool ExcludeSelfWindows(int left, int top, int right, int bottom)
        {
            _excluded.Clear();
            bool ok = true;
            Native.EnumWindows((h, _) =>
            {
                if (!Native.IsWindowVisible(h)) return true;
                Native.GetWindowThreadProcessId(h, out uint pid);
                if (pid != (uint)_pid) return true;
                if (!Native.GetWindowRect(h, out var r)) return true;
                if (r.Right <= left || r.Left >= right || r.Bottom <= top || r.Top >= bottom) return true;

                uint prev = 0;
                Native.GetWindowDisplayAffinity(h, out prev);
                if (!Native.SetWindowDisplayAffinity(h, Native.WDA_EXCLUDEFROMCAPTURE))
                {
                    // Yalnızca dock'un kendi penceresi hariç tutulamazsa yedeğe düş; başka thread'in penceresi (ör. Genie) atlanır
                    if (h == _hwnd) { ok = false; return false; }
                    return true;
                }
                _excluded.Add((h, prev));
                return true;
            }, IntPtr.Zero);

            if (!ok)
            {
                RestoreAffinitiesOnUi();
                return false;
            }
            return true;
        }

        void RestoreExcludedWindows()
        {
            if (_disp.HasShutdownStarted) return;
            if (_disposed || _cts.IsCancellationRequested)
            {
                _disp.BeginInvoke(new Action(RestoreAffinitiesOnUi), DispatcherPriority.Send);
                return;
            }
            try
            {
                _disp.InvokeAsync(RestoreAffinitiesOnUi, DispatcherPriority.Send).Task.Wait(_cts.Token);
            }
            catch (OperationCanceledException)
            {
                _disp.BeginInvoke(new Action(RestoreAffinitiesOnUi), DispatcherPriority.Send);
            }
            catch (Exception) { }
        }

        void RestoreAffinitiesOnUi()
        {
            for (int i = _excluded.Count - 1; i >= 0; i--)
            {
                var (h, prev) = _excluded[i];
                Native.SetWindowDisplayAffinity(h, prev);
            }
            _excluded.Clear();
        }

        void PresentOnUi()
        {
            if (_disposed || _fallback) return;
            int w, h;
            double dpiScale;
            lock (_presentLock)
            {
                _presentPending = false;
                if (!_presentDirty || _presentBuf == null) return;
                _presentDirty = false;
                w = _presentW;
                h = _presentH;
                dpiScale = _presentDpi;
                int need = w * h * 4;
                if (_uploadBuf == null || _uploadBuf.Length < need)
                    _uploadBuf = new byte[need];
                Buffer.BlockCopy(_presentBuf, 0, _uploadBuf, 0, need);
            }

            if (w <= 0 || h <= 0) return;

            if (_bitmap == null || _bitmap.PixelWidth != w || _bitmap.PixelHeight != h || Math.Abs(_bitmapDpi - dpiScale) > 0.01)
            {
                double dpi = 96.0 * dpiScale;
                _bitmap = new WriteableBitmap(w, h, dpi, dpi, PixelFormats.Pbgra32, null);
                _bitmapDpi = dpiScale;
                _brush = new ImageBrush(_bitmap) { Stretch = Stretch.Fill };
                _plate.Background = _brush;
            }

            _bitmap.WritePixels(new Int32Rect(0, 0, w, h), _uploadBuf, w * 4, 0);
        }

        bool EnsureDib(int w, int h)
        {
            if (_memDc != IntPtr.Zero && _dibBmp != IntPtr.Zero && _dibW == w && _dibH == h && _dibBits != IntPtr.Zero)
                return true;

            FreeDib();
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            if (screenDc == IntPtr.Zero) return false;
            try
            {
                _memDc = Native.CreateCompatibleDC(screenDc);
                if (_memDc == IntPtr.Zero) return false;

                var bmi = new Native.BITMAPINFO
                {
                    bmiHeader = new Native.BITMAPINFOHEADER
                    {
                        biSize = Marshal.SizeOf<Native.BITMAPINFOHEADER>(),
                        biWidth = w,
                        biHeight = -h, // yukarıdan aşağıya 32bpp
                        biPlanes = 1,
                        biBitCount = 32,
                    },
                };
                _dibBmp = Native.CreateDIBSection(_memDc, ref bmi, Native.DIB_RGB_COLORS, out _dibBits, IntPtr.Zero, 0);
                if (_dibBmp == IntPtr.Zero || _dibBits == IntPtr.Zero)
                {
                    FreeDib();
                    return false;
                }
                Native.SelectObject(_memDc, _dibBmp);
                _dibW = w;
                _dibH = h;
                return true;
            }
            finally
            {
                Native.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        void FreeDib()
        {
            if (_dibBmp != IntPtr.Zero) { Native.DeleteObject(_dibBmp); _dibBmp = IntPtr.Zero; }
            if (_memDc != IntPtr.Zero) { Native.DeleteDC(_memDc); _memDc = IntPtr.Zero; }
            _dibBits = IntPtr.Zero;
            _dibW = _dibH = 0;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _cts.Cancel();
            _wake.Set();
            if (_thread != null && _thread.IsAlive)
                _thread.Join(500);
            _wake.Dispose();
            _cts.Dispose();
            FreeDib();
        }
    }
}
