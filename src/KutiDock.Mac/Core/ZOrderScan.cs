// Kuti Dock 1.7.0 (özgün kod, MIT © 2026 Kutay Kılıç): tam ekran uygulama taraması (ön planda olmasa da).
using KutiDock.Core;
using static KutiDock.Mac.Interop.NativeMethods;

namespace KutiDock.Mac.Core;

/// <summary>
/// Üst düzey pencereleri Z sırasında (üstten alta) okur ve verilen monitörde tam ekran bir uygulamanın (oyun, video)
/// görünür durumda olup olmadığını söyler. Karar saf mantıkta (<see cref="FullscreenScan"/>); burası yalnızca pencere
/// bilgisini toplar. Oyuna dokunmaz: yalnızca pencere dikdörtgeni, stil ve Z sırası okunur.
/// </summary>
internal static class ZOrderScan
{
    const long WS_EX_TRANSPARENT_ = 0x20;

    /// <summary>Monitörün (piksel) üstünde, ön planda olmasa da tam ekran bir pencere var mı.</summary>
    public static bool Covered(Box monitor) => FullscreenScan.Covered(Windows(), monitor);

    /// <summary>Tanı için: monitörü kaplayan pencerenin "exe sınıf [dikdörtgen]" özeti, yoksa null.</summary>
    public static string? Describe(Box monitor)
    {
        foreach (var (hwnd, w) in WindowsWithHandles())
        {
            if (!FullscreenScan.Covered(new[] { w }, monitor)) continue;
            GetWindowThreadProcessId(hwnd, out uint pid);
            string exe = "?";
            try { using var p = System.Diagnostics.Process.GetProcessById((int)pid); exe = p.ProcessName; } catch (Exception) { }
            return $"{exe} {w.ClassName} [{w.Rect.Left},{w.Rect.Top},{w.Rect.Right},{w.Rect.Bottom}]";
        }
        return null;
    }

    static IEnumerable<ScanWindow> Windows() => WindowsWithHandles().Select(x => x.Item2);

    static List<(IntPtr, ScanWindow)> WindowsWithHandles()
    {
        var list = new List<(IntPtr, ScanWindow)>(64);
        uint own = (uint)Environment.ProcessId;
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h) || IsIconic(h) || IsCloaked(h)) return true;
            GetWindowThreadProcessId(h, out uint pid);
            long ex = (long)GetWindowLongPtr(h, GWL_EXSTYLE);
            // Kendi pencerelerimiz, tıklamayı geçiren kaplamalar (Steam/NVIDIA/Discord katmanı), etkinleşmeyen araç pencereleri
            bool ignore = pid == own
                          || (ex & WS_EX_TRANSPARENT_) != 0
                          || ((ex & WS_EX_TOOLWINDOW) != 0 && (ex & WS_EX_APPWINDOW) == 0)
                          || ((ex & WS_EX_NOACTIVATE) != 0 && (ex & WS_EX_TOPMOST) != 0);
            if (!GetWindowRect(h, out var r)) return true;
            long style = (long)GetWindowLongPtr(h, GWL_STYLE);
            bool caption = (style & WS_CAPTION) == WS_CAPTION;
            list.Add((h, new ScanWindow(GetClassName(h), new Box(r.Left, r.Top, r.Right, r.Bottom), IsZoomed(h), caption, ignore)));
            return true;
        }, IntPtr.Zero);
        return list;
    }
}
