// Kuti Dock 1.7.9 (özgün kod, MIT © 2026 Kutay Kılıç): menü çubuğu ve açılır paneller için DWM/akrilik ve sürekli köşe bölgesi yardımcıları.
using System.Runtime.InteropServices;
using KutiDock.Core;

namespace KutiDock.Mac.Interop;

internal static class GlassInterop
{
    public const int DWMSBT_NONE = 1;
    public const int DWMSBT_TRANSIENTWINDOW = 3;

    const int WCA_ACCENT_POLICY = 19;
    const int ACCENT_DISABLED = 0;
    const int ACCENT_ENABLE_BLURBEHIND = 3;
    const int ACCENT_ENABLE_ACRYLICBLURBEHIND = 4;
    const int ACCENT_FLAG_GRADIENT = 2;
    const int WINDING = 2;

    [StructLayout(LayoutKind.Sequential)]
    struct ACCENT_POLICY
    {
        public int AccentState;
        public int AccentFlags;
        public uint GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct WINCOMPATTRDATA
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct GdiPoint
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WINCOMPATTRDATA data);

    [DllImport("user32.dll")]
    static extern int SetWindowRgn(IntPtr hwnd, IntPtr hRgn, bool redraw);

    [DllImport("gdi32.dll")]
    static extern IntPtr CreatePolygonRgn(GdiPoint[] pts, int count, int mode);

    /// <summary>Windows 11 sistem arka plan türünü (DWMSBT_*) ayarlar; desteklenmiyorsa sıfırdan farklı HRESULT döner.</summary>
    public static int SetSystemBackdrop(IntPtr hwnd, int backdropType)
    {
        if (hwnd == IntPtr.Zero) return -1;
        return NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_SYSTEMBACKDROP_TYPE, ref backdropType, sizeof(int));
    }

    /// <summary>
    /// SetWindowCompositionAttribute ile gerçek akrilik bulanıklık uygular (Win10/açılır pencereler için);
    /// desteklenmiyorsa klasik bulanıklığa düşer. Kapatıldığında AccentState = 0 uygular.
    /// </summary>
    public static bool SetBlur(IntPtr hwnd, bool on, uint abgrTint = 0)
    {
        if (hwnd == IntPtr.Zero) return false;
        if (!on)
        {
            ApplyAccent(hwnd, new ACCENT_POLICY { AccentState = ACCENT_DISABLED });
            return false;
        }
        if (ApplyAccent(hwnd, new ACCENT_POLICY
        {
            AccentState = ACCENT_ENABLE_ACRYLICBLURBEHIND,
            AccentFlags = ACCENT_FLAG_GRADIENT,
            GradientColor = abgrTint,
        }) != 0)
        {
            return true;
        }
        ApplyAccent(hwnd, new ACCENT_POLICY { AccentState = ACCENT_ENABLE_BLURBEHIND });
        return false;
    }

    /// <summary>Sürekli köşeli (squircle) GDI pencere bölgesi uygular; SetWindowRgn sahipliği devralır.</summary>
    public static void ApplySmoothRegion(IntPtr hwnd, int widthPx, int heightPx, double radiusPx)
    {
        if (hwnd == IntPtr.Zero || widthPx <= 0 || heightPx <= 0) return;
        var poly = ContinuousCorner.RoundedRect(widthPx, heightPx, radiusPx);
        if (poly.Count < 3) return;
        var pts = new GdiPoint[poly.Count];
        for (int i = 0; i < poly.Count; i++)
            pts[i] = new GdiPoint { X = (int)Math.Round(poly[i].X), Y = (int)Math.Round(poly[i].Y) };
        IntPtr rgn = CreatePolygonRgn(pts, pts.Length, WINDING);
        if (rgn == IntPtr.Zero) return;
        if (SetWindowRgn(hwnd, rgn, true) == 0)
            NativeMethods.DeleteObject(rgn);
    }

    /// <summary>Pencere kesme bölgesini temizler.</summary>
    public static void ClearRegion(IntPtr hwnd)
    {
        if (hwnd != IntPtr.Zero) SetWindowRgn(hwnd, IntPtr.Zero, true);
    }

    static int ApplyAccent(IntPtr hwnd, ACCENT_POLICY accent)
    {
        int size = Marshal.SizeOf<ACCENT_POLICY>();
        IntPtr p = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(accent, p, false);
            var data = new WINCOMPATTRDATA { Attribute = WCA_ACCENT_POLICY, Data = p, SizeOfData = size };
            return SetWindowCompositionAttribute(hwnd, ref data);
        }
        finally
        {
            Marshal.FreeHGlobal(p);
        }
    }
}
