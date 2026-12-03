// Gravitone kaynak kodu (https://github.com/lupanostefano/Gravitone), Copyright (c) 2026 Stefano Lupano, MIT Lisansı.
// Kuti Dock için uyarlandı (ad, veri klasörü, Türkçe arayüz, Kuti widget entegrasyonu). Lisans: LICENSE-Gravitone.txt
using static KutiDock.Mac.Interop.NativeMethods;

namespace KutiDock.Mac.Core;

internal static class WindowActions
{
    const int SC_MAXIMIZE = 0xF030;
    const int SC_RESTORE = 0xF120;

    /// <summary>Restores (if minimized) and brings a window to the front.</summary>
    public static void Activate(IntPtr hwnd)
    {
        if (IsIconic(hwnd)) ShowWindowAsync(hwnd, SW_RESTORE);
        // Allowed because the click on the dock was the last input; the fallback covers the rest.
        if (!SetForegroundWindow(hwnd)) SwitchToThisWindow(hwnd, true);
    }

    /// <summary>Minimizes through the window's own system command, so the app sees it and animates.</summary>
    public static void Minimize(IntPtr hwnd) => PostMessage(hwnd, WM_SYSCOMMAND, SC_MINIMIZE, IntPtr.Zero);

    /// <summary>Büyütülmüş pencereyi eski boyutuna döndürür, değilse büyütür.</summary>
    public static void ToggleMaximize(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
        PostMessage(hwnd, WM_SYSCOMMAND, IsZoomed(hwnd) ? SC_RESTORE : SC_MAXIMIZE, IntPtr.Zero);
    }

    /// <summary>Asks the window to close, exactly like its close button.</summary>
    public static void Close(IntPtr hwnd) => PostMessage(hwnd, WM_SYSCOMMAND, SC_CLOSE, IntPtr.Zero);

    /// <summary>Hedef pencerenin ait olduğu (veya diğer) uygulamanın görünür ana pencerelerini Z sırasıyla döndürür.</summary>
    public static List<IntPtr> AppWindows(IntPtr target, bool same)
    {
        var list = new List<IntPtr>();
        if (target == IntPtr.Zero || !IsWindow(target)) return list;
        var me = AppIdentity.FromWindow(target, GetClassName(target));
        uint own = (uint)Environment.ProcessId;
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h) || GetWindow(h, GW_OWNER) != IntPtr.Zero || GetWindowTextLength(h) == 0) return true;
            if (((long)GetWindowLongPtr(h, GWL_EXSTYLE) & WS_EX_TOOLWINDOW) != 0) return true;
            GetWindowThreadProcessId(h, out uint pid);
            if (pid == own) return true;
            var cls = GetClassName(h);
            if (cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd") return true;
            if (AppIdentity.FromWindow(h, cls).Matches(me) == same) list.Add(h);
            return true;
        }, IntPtr.Zero);
        return list;
    }
}
