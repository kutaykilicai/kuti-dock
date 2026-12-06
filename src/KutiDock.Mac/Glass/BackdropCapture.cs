using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;
using Microsoft.Win32;

namespace KutiDock.Mac.Glass;

/// <summary>
/// Captures the screen rectangle behind a plate using GDI BitBlt/StretchBlt.
/// Produces a sharp bitmap (s0) and a 1/8 downscaled frosted bitmap (s1).
/// Throttled/debounced, event-driven; respects WDA_EXCLUDEFROMCAPTURE.
/// </summary>
internal sealed class BackdropCapture : IDisposable
{
    private readonly Window _owner;
    private readonly int _scaleDivisor;
    private readonly TimeSpan _debounce = TimeSpan.FromMilliseconds(120.0);
    private readonly TimeSpan _minInterval = TimeSpan.FromMilliseconds(250.0);
    private readonly DispatcherTimer _debounceTimer;
    private DateTime _lastCapture = DateTime.MinValue;
    private bool _pending;
    private WriteableBitmap? _sharp;
    private WriteableBitmap? _frost;
    private bool _disposed;

    public event Action? Changed;

    public BackdropCapture(Window owner, int scaleDivisor = 8)
    {
        _owner = owner;
        _scaleDivisor = Math.Max(2, scaleDivisor);
        _debounceTimer = new DispatcherTimer
        {
            Interval = _debounce
        };
        _debounceTimer.Tick += delegate
        {
            _debounceTimer.Stop();
            CaptureIfReady();
        };
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    public Brush? SharpBrush => _sharp == null ? null : new ImageBrush(_sharp) { Stretch = Stretch.Fill };

    public Brush? FrostBrush => _frost == null ? null : new ImageBrush(_frost) { Stretch = Stretch.Fill };

    public bool CanCapture => _owner.IsVisible;

    public void RequestCapture()
    {
        if (_disposed || !CanCapture)
        {
            return;
        }
        if ((DateTime.UtcNow - _lastCapture) < _minInterval)
        {
            _pending = true;
            if (!_debounceTimer.IsEnabled)
            {
                _debounceTimer.Start();
            }
            return;
        }
        if (!_debounceTimer.IsEnabled)
        {
            _debounceTimer.Start();
        }
        else
        {
            _pending = true;
        }
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.Desktop || e.Category == UserPreferenceCategory.General)
        {
            RequestCapture();
        }
    }

    private void CaptureIfReady()
    {
        if (_disposed || !CanCapture)
        {
            return;
        }
        _pending = false;
        if ((DateTime.UtcNow - _lastCapture) < _minInterval)
        {
            if (!_debounceTimer.IsEnabled)
            {
                _debounceTimer.Start();
            }
            return;
        }
        _lastCapture = DateTime.UtcNow;
        Capture();
    }

    private void Capture()
    {
        try
        {
            if (_owner == null || PresentationSource.FromVisual(_owner) is not HwndSource source)
            {
                return;
            }
            nint hwnd = source.Handle;
            if (!NativeMethods.GetWindowRect(hwnd, out RECT rect))
            {
                return;
            }
            int pad = 8;
            int x = Math.Max(rect.Left - pad, 0);
            int y = Math.Max(rect.Top - pad, 0);
            int w = rect.Width + pad * 2;
            int h = rect.Height + pad * 2;
            nint screenDc = NativeMethods.GetDC(IntPtr.Zero);
            if (screenDc == IntPtr.Zero)
            {
                return;
            }
            try
            {
                nint hdc = NativeMethods.CreateCompatibleDC(screenDc);
                if (hdc == IntPtr.Zero)
                {
                    return;
                }
                try
                {
                    BITMAPINFO bmi = new BITMAPINFO
                    {
                        bmiHeader = new BITMAPINFOHEADER
                        {
                            biSize = Marshal.SizeOf<BITMAPINFOHEADER>(),
                            biWidth = w,
                            biHeight = -h,
                            biPlanes = 1,
                            biBitCount = 32
                        }
                    };
                    nint hbm = NativeMethods.CreateDIBSection(screenDc, ref bmi, 0u, out nint bits, IntPtr.Zero, 0u);
                    if (hbm == IntPtr.Zero)
                    {
                        return;
                    }
                    nint old = NativeMethods.SelectObject(hdc, hbm);
                    try
                    {
                        NativeMethods.BitBlt(hdc, 0, 0, w, h, screenDc, x, y, NativeMethods.SRCCOPY);
                        UpdateSharp(w, h, bits);
                        int fw = Math.Max(w / _scaleDivisor, 1);
                        int fh = Math.Max(h / _scaleDivisor, 1);
                        nint frostDc = NativeMethods.CreateCompatibleDC(screenDc);
                        if (frostDc == IntPtr.Zero)
                        {
                            return;
                        }
                        try
                        {
                            nint fhbm = NativeMethods.CreateDIBSection(screenDc, ref bmi, 0u, out nint fbits, IntPtr.Zero, 0u);
                            if (fhbm == IntPtr.Zero)
                            {
                                return;
                            }
                            nint fold = NativeMethods.SelectObject(frostDc, fhbm);
                            try
                            {
                                NativeMethods.SetStretchBltMode(frostDc, NativeMethods.HALFTONE);
                                NativeMethods.StretchBlt(frostDc, 0, 0, fw, fh, hdc, 0, 0, w, h, NativeMethods.SRCCOPY);
                                UpdateFrost(fw, fh, fbits);
                            }
                            finally
                            {
                                NativeMethods.SelectObject(frostDc, fold);
                                NativeMethods.DeleteObject(fhbm);
                            }
                        }
                        finally
                        {
                            NativeMethods.DeleteDC(frostDc);
                        }
                    }
                    finally
                    {
                        NativeMethods.SelectObject(hdc, old);
                        NativeMethods.DeleteObject(hbm);
                    }
                }
                finally
                {
                    NativeMethods.DeleteDC(hdc);
                }
            }
            finally
            {
                NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
            }
            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            Log.Info($"BackdropCapture failed: {ex.Message}");
        }
    }

    private unsafe void UpdateSharp(int w, int h, nint bits)
    {
        if (_sharp == null || _sharp.PixelWidth != w || _sharp.PixelHeight != h)
        {
            _sharp = new WriteableBitmap(w, h, 96.0, 96.0, PixelFormats.Bgra32, null);
        }
        _sharp.Lock();
        try
        {
            Buffer.MemoryCopy((void*)bits, (void*)_sharp.BackBuffer, w * h * 4, w * h * 4);
            _sharp.AddDirtyRect(new Int32Rect(0, 0, w, h));
        }
        finally
        {
            _sharp.Unlock();
        }
    }

    private unsafe void UpdateFrost(int w, int h, nint bits)
    {
        if (_frost == null || _frost.PixelWidth != w || _frost.PixelHeight != h)
        {
            _frost = new WriteableBitmap(w, h, 96.0, 96.0, PixelFormats.Bgra32, null);
        }
        _frost.Lock();
        try
        {
            Buffer.MemoryCopy((void*)bits, (void*)_frost.BackBuffer, w * h * 4, w * h * 4);
            _frost.AddDirtyRect(new Int32Rect(0, 0, w, h));
        }
        finally
        {
            _frost.Unlock();
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            _debounceTimer.Stop();
        }
    }
}
