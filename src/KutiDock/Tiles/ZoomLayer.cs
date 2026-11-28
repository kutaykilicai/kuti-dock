using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace KutiDock.Tiles
{
    /// <summary>
    /// Klasik dock'un büyüyen simgeleri için şeffaf, tıklamayı geçiren katman. Büyüyen/zıplayan simgeler dock'un üstünde
    /// buraya çizilir: dock'un yuvarlak köşeli bölgesi ve bulanıklığı onları kesmez, şeridin yerleşimi de değişmez.
    /// </summary>
    internal sealed class ZoomLayer : Window
    {
        public readonly record struct Item(FrameworkElement Host, ImageSource Source, double Scale, double LiftX, double LiftY, double OriginX, double OriginY);

        readonly Canvas _canvas = new() { IsHitTestVisible = false };
        readonly Dictionary<FrameworkElement, Image> _images = new();
        IntPtr _hwnd;
        (int X, int Y, int W, int H) _rect;

        /// <summary>1.6.28: son Draw'da katmana gerçekten çizilen simgeler. Dock'taki asıl simge YALNIZCA bunlar için gizlenir (çizilmeyen simge kaybolmaz).</summary>
        public readonly HashSet<FrameworkElement> Drawn = new();

        /// <summary>
        /// 1.6.28: katman gerçekten ekranda ve dock penceresinin ÜSTÜNDE mi. Dock (aynı en üst bantta) sonradan öne alınırsa
        /// (gizlenip yeniden gösterilme, Gezgin yeniden başlaması, başka bir en üst pencere) katman altında kalır; asıl simgeler
        /// gizli olduğu için simgeler "kaybolurdu". Altındaysa yeniden öne alınır; yine olmazsa false döner.
        /// </summary>
        public bool EnsureAbove(IntPtr dock)
        {
            if (_hwnd == IntPtr.Zero || !Native.IsWindowVisible(_hwnd)) return false;
            if (dock == IntPtr.Zero) return true;
            if (!Below(dock)) return true;
            Native.SetWindowPos(_hwnd, new IntPtr(-1) /*HWND_TOPMOST*/, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            return !Below(dock);
        }

        /// <summary>Katmanın üstündeki pencereler arasında <paramref name="dock"/> var mı (Z sırasında yukarı doğru yürür).</summary>
        bool Below(IntPtr dock)
        {
            var h = Native.GetWindow(_hwnd, Native.GW_HWNDPREV);
            for (int i = 0; h != IntPtr.Zero && i < 2000; i++, h = Native.GetWindow(h, Native.GW_HWNDPREV))
                if (h == dock) return true;
            return false;
        }

        public ZoomLayer()
        {
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; ShowActivated = false; IsHitTestVisible = false;
            Left = -32000; Top = -32000; Width = 1; Height = 1; Content = _canvas; Title = "Kuti Dock büyütme";
            SourceInitialized += (_, _) =>
            {
                _hwnd = new WindowInteropHelper(this).Handle;
                long ex = Native.GetWindowLongPtr(_hwnd, Native.GWL_EXSTYLE).ToInt64();
                Native.SetWindowLongPtr(_hwnd, Native.GWL_EXSTYLE, new IntPtr(ex | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | 0x20 /*WS_EX_TRANSPARENT*/));
                // Büyümüş simgenin opak pikselleri de tıklamayı/fareyi almasın: altındaki dock alsın
                HwndSource.FromHwnd(_hwnd)?.AddHook((IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled) =>
                {
                    if (msg != 0x84 /*WM_NCHITTEST*/) return IntPtr.Zero;
                    handled = true;
                    return new IntPtr(-1); // HTTRANSPARENT
                });
            };
        }

        /// <summary>Simgeleri büyümüş hâlleriyle çizer. <paramref name="pad"/>: şeridin çevresinde ayrılan boşluk (şerit DIP'i).</summary>
        public bool Draw(FrameworkElement strip, IReadOnlyList<Item> items, double pad, IntPtr dock = default)
        {
            Drawn.Clear();
            try
            {
                if (!strip.IsVisible || PresentationSource.FromVisual(strip) == null) return false;
                var a = strip.PointToScreen(new Point(-pad, -pad));
                var b = strip.PointToScreen(new Point(strip.ActualWidth + pad, strip.ActualHeight + pad));
                int rx = (int)Math.Floor(Math.Min(a.X, b.X)), ry = (int)Math.Floor(Math.Min(a.Y, b.Y));
                int rr = rx + (int)Math.Ceiling(Math.Abs(b.X - a.X)), rb = ry + (int)Math.Ceiling(Math.Abs(b.Y - a.Y));
                // 1.6.9: katman şeridin ekranından dışarı (yan ekrana) taşmaz; büyüyen simge ekran kenarında içeri itilir
                var mon = Native.MonitorAt((rx + rr) / 2, (ry + rb) / 2, Native.MONITOR_DEFAULTTONEAREST);
                if (Native.MonitorBox(mon, out var mb, out _))
                { rx = Math.Max(rx, mb.Left); ry = Math.Max(ry, mb.Top); rr = Math.Min(rr, mb.Right); rb = Math.Min(rb, mb.Bottom); }
                if (rr - rx < 2 || rb - ry < 2) return false;
                var r = (rx, ry, rr - rx, rb - ry);
                if (!IsVisible) Show();
                if (_hwnd == IntPtr.Zero) return false;
                if (r != _rect)
                {
                    // dock'un üstünde (her ikisi de en üstte; bu sonra konur)
                    _rect = r;
                    Native.SetWindowPos(_hwnd, new IntPtr(-1) /*HWND_TOPMOST*/, r.Item1, r.Item2, r.Item3, r.Item4, Native.SWP_NOACTIVATE);
                }

                var keep = new HashSet<FrameworkElement>();
                foreach (var it in items)
                {
                    var h = it.Host;
                    if (!h.IsVisible || h.ActualWidth <= 0) continue;
                    var p0 = _canvas.PointFromScreen(h.PointToScreen(new Point(0, 0)));
                    var p1 = _canvas.PointFromScreen(h.PointToScreen(new Point(h.ActualWidth, h.ActualHeight)));
                    double rw = p1.X - p0.X, rh = p1.Y - p0.Y, f = rw / h.ActualWidth;
                    double sw = rw * it.Scale, sh = rh * it.Scale;
                    if (!_images.TryGetValue(h, out var img))
                    {
                        img = new Image { IsHitTestVisible = false };
                        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                        _images[h] = img; _canvas.Children.Add(img);
                    }
                    img.Source = it.Source; img.Width = sw; img.Height = sh;
                    double cw = _rect.W / Math.Max(0.1, VisualTreeHelper.GetDpi(this).DpiScaleX), ch = _rect.H / Math.Max(0.1, VisualTreeHelper.GetDpi(this).DpiScaleY);
                    Canvas.SetLeft(img, Math.Clamp(p0.X + it.OriginX * (rw - sw) + it.LiftX * f, 0, Math.Max(0, cw - sw)));
                    Canvas.SetTop(img, Math.Clamp(p0.Y + it.OriginY * (rh - sh) + it.LiftY * f, 0, Math.Max(0, ch - sh)));
                    keep.Add(h); Drawn.Add(h);
                }
                foreach (var gone in new List<FrameworkElement>(_images.Keys))
                    if (!keep.Contains(gone)) { _canvas.Children.Remove(_images[gone]); _images.Remove(gone); }
                if (!EnsureAbove(dock)) { Drawn.Clear(); return false; }
                return true;
            }
            catch (Exception) { Drawn.Clear(); return false; }
        }

        public void Clear()
        {
            if (IsVisible) Hide();
            Drawn.Clear(); _canvas.Children.Clear(); _images.Clear(); _rect = default;
        }
    }
}
