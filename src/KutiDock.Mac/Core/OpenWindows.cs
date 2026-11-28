// Kuti Dock 1.7.0 (özgün kod, MIT © 2026 Kutay Kılıç): açık pencerelerin görev çubuğu tarzı listesi.
using System.Diagnostics;
using KutiDock.Core;
using static KutiDock.Mac.Interop.NativeMethods;

namespace KutiDock.Mac.Core;

/// <summary>Görev çubuğunda görünen pencereler: görünür, sahipsiz, başlıklı, araç penceresi değil, Windows'un kendi yüzeyi değil.</summary>
internal static class OpenWindows
{
    static readonly HashSet<string> Surfaces = new(StringComparer.OrdinalIgnoreCase)
    { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "NotifyIconOverflowWindow" };

    public static List<OpenWindow> Enumerate()
    {
        var list = new List<OpenWindow>();
        uint own = (uint)Environment.ProcessId;
        var foreground = GetForegroundWindow();
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h) || GetWindow(h, GW_OWNER) != IntPtr.Zero || IsCloaked(h)) return true;
            long ex = (long)GetWindowLongPtr(h, GWL_EXSTYLE);
            if ((ex & WS_EX_TOOLWINDOW) != 0 && (ex & WS_EX_APPWINDOW) == 0) return true;
            GetWindowThreadProcessId(h, out uint pid);
            if (pid == own) return true;
            var cls = GetClassName(h);
            if (Surfaces.Contains(cls)) return true;
            var sb = new System.Text.StringBuilder(256);
            if (GetWindowText(h, sb, sb.Capacity) == 0) return true;
            var identity = AppIdentity.FromWindow(h, cls);
            var key = identity.Key ?? ("pid:" + pid);
            if (!names.TryGetValue(key, out var name))
            {
                string process = "";
                try { using var p = Process.GetProcessById((int)pid); process = p.ProcessName; } catch (Exception) { }
                names[key] = name = DockItem.ResolveName(identity, process.Length > 0 ? process : sb.ToString());
            }
            list.Add(new OpenWindow(h.ToInt64(), key, name, sb.ToString(), IsIconic(h), h == foreground));
            return true;
        }, IntPtr.Zero);
        return list;
    }
}
