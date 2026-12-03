// Gravitone kaynak kodu (https://github.com/lupanostefano/Gravitone), Copyright (c) 2026 Stefano Lupano, MIT Lisansı.
// Kuti Dock için uyarlandı (ad, veri klasörü, Türkçe arayüz, Kuti widget entegrasyonu). Lisans: LICENSE-Gravitone.txt
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Threading;
using KutiDock.Mac.Core;
using static KutiDock.Mac.Interop.NativeMethods;

namespace KutiDock.Mac.UI;

/// <summary>
/// The menu bars: one on the primary monitor (with the tray icons) and, as on macOS, one on every
/// other monitor. What they show is shared: the app in front (with its window menu), Uygulamalar,
/// Pencereler, CPU/RAM status, Wi-Fi / volume / battery, and the clock.
/// </summary>
internal sealed class MenuBars : IDisposable
{
    static string DesktopName => Loc.T("File Explorer");

    static readonly HashSet<string> TransientProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "StartMenuExperienceHost", "SearchHost", "SearchApp", "ShellExperienceHost", "ShellHost", "LockApp",
    };

    readonly Func<IntPtr, string?> _dockNameFor;
    readonly SystemStatus _status = new();
    readonly DispatcherTimer _clockTimer = new();
    readonly WinEventProc _winEventProc; // kept alive: native code calls it
    readonly Dictionary<string, string> _nameCache = [];
    readonly List<MenuBarWindow> _bars = [];
    // 1.6.23: tek tepsi hizmeti, çubuklar yeniden kurulurken yaşar (V1623Tests tarafından doğrulanır).
    TrayIconsPanel? _tray;
    IntPtr _foregroundHook;
    readonly WinEventProc _locationProc;
    readonly DispatcherTimer _fullscreenTimer = new() { Interval = KutiDock.Core.MenuBarFullscreen.BurstInterval };
    readonly DispatcherTimer _scanTimer = new() { Interval = TimeSpan.FromMilliseconds(KutiDock.Core.FullscreenDecision.PollIntervalMs(false)) };
    IntPtr _locationHook;
    uint _locationPid;
    DateTime _burstUntil;
    bool _fullscreenCheckPending;
    bool _allDisplays;
    bool _paused;
    bool _disposed;
    string _barsKey = "";

    public MenuBars(Func<IntPtr, string?> dockNameFor, bool allDisplays)
    {
        _dockNameFor = dockNameFor;
        _allDisplays = allDisplays;
        _status.Changed += () => _bars.ForEach(b => b.ShowStatus(_status));
        _clockTimer.Tick += (_, _) => UpdateClock();
        _winEventProc = (_, _, hwnd, idObject, _, _, _) =>
        {
            if (idObject != OBJID_WINDOW) return;
            UpdateActiveApp(hwnd);
            WatchForeground(hwnd);
        };
        _foregroundHook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero,
            _winEventProc, 0, 0, WINEVENT_OUTOFCONTEXT);
        _locationProc = (_, _, hwnd, idObject, idChild, _, _) =>
        {
            if (idObject == OBJID_WINDOW && idChild == 0 && hwnd == GetForegroundWindow()) ScheduleFullscreenCheck(burst: false);
        };
        _fullscreenTimer.Tick += (_, _) =>
        {
            CheckFullscreen();
            if (DateTime.UtcNow >= _burstUntil) _fullscreenTimer.Stop();
        };
        _scanTimer.Tick += (_, _) => CheckFullscreen();
        _scanTimer.Start();
        AppName = "";
        UpdateActiveApp(GetForegroundWindow());
        Sync();
        UpdateClock();
        WatchForeground(GetForegroundWindow());
    }

    public string AppName { get; private set; }
    public IntPtr ActiveWindow { get; private set; }
    public bool ActiveIsDesktop { get; private set; } = true;
    public SystemStatus Status => _status;
    public string ClockText { get; private set; } = "";
    public string ClockTip { get; private set; } = "";

    public void SetAllDisplays(bool all)
    {
        if (_allDisplays == all) return;
        _allDisplays = all;
        Sync();
    }

    /// <summary>
    /// One bar per wanted monitor. Bars are only recreated when the monitors or the primary change
    /// (the tray icons must follow the primary); otherwise they are just placed again.
    /// </summary>
    public void Sync()
    {
        if (_disposed) return;
        var wanted = _allDisplays ? Displays.All() : [Displays.Primary()];
        var key = string.Join(";", wanted.Select(d => d.DeviceName + (d.IsPrimary ? "*" : "")));
        if (key == _barsKey && _bars.Count > 0)
        {
            foreach (var bar in _bars) bar.SchedulePlace(forget: true);
            return;
        }
        _barsKey = key;

        foreach (var bar in _bars) bar.Close();
        _bars.Clear();
        foreach (var display in wanted.OrderByDescending(d => d.IsPrimary))
        {
            var tray = display.IsPrimary ? _tray ??= new TrayIconsPanel { Margin = new Thickness(0, 2, 4, 2) } : null;
            var bar = new MenuBarWindow(this, display.DeviceName, tray);
            _bars.Add(bar);
            bar.Show();
            bar.ShowStatus(_status);
        }
        Log.Info($"Menu bar on {_bars.Count} displays");
        ScheduleFullscreenCheck(burst: false);
    }

    public void ApplyTheme() => _bars.ForEach(b => b.ApplyTheme());

    void WatchForeground(IntPtr foreground)
    {
        if (_disposed) return;
        uint pid = 0;
        if (foreground != IntPtr.Zero) GetWindowThreadProcessId(foreground, out pid);
        if (pid == Environment.ProcessId) pid = 0;
        if (pid != _locationPid)
        {
            if (_locationHook != IntPtr.Zero) UnhookWinEvent(_locationHook);
            _locationHook = IntPtr.Zero;
            _locationPid = pid;
            if (pid != 0)
                _locationHook = SetWinEventHook(EVENT_OBJECT_LOCATIONCHANGE, EVENT_OBJECT_LOCATIONCHANGE, IntPtr.Zero,
                    _locationProc, pid, 0, WINEVENT_OUTOFCONTEXT);
        }
        ScheduleFullscreenCheck(burst: true);
    }

    public void ScheduleFullscreenCheck(bool burst)
    {
        if (_disposed) return;
        if (burst)
        {
            _burstUntil = DateTime.UtcNow + KutiDock.Core.MenuBarFullscreen.BurstLength;
            if (!_fullscreenTimer.IsEnabled) _fullscreenTimer.Start();
        }
        if (_fullscreenCheckPending) return;
        _fullscreenCheckPending = true;
        _clockTimer.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            _fullscreenCheckPending = false;
            CheckFullscreen();
        });
    }

    void CheckFullscreen()
    {
        if (_disposed) return;
        foreach (var bar in _bars) bar.UpdateFullscreen();
        _status.SetBarsVisible(_bars.Any(b => !b.IsFullscreenHidden) && !_paused);
        UpdateLanguage();
    }

    string? _lastLanguage;
    int _languageShownCount = -1;

    void UpdateLanguage()
    {
        try
        {
            var fg = GetForegroundWindow();
            uint thread = fg == IntPtr.Zero ? 0 : GetWindowThreadProcessId(fg, out _);
            int langId = thread == 0 ? 0 : (int)((long)GetKeyboardLayout(thread) & 0xFFFF);
            string? code = langId == 0 ? _lastLanguage : KutiDock.Core.InputLanguage.Short(langId);
            if (code == _lastLanguage && _languageShownCount == _bars.Count) return;
            _lastLanguage = code;
            _languageShownCount = _bars.Count;
            bool multiple = GetKeyboardLayoutList(0, null) > 1;
            foreach (var bar in _bars) bar.ShowLanguage(code, multiple);
        }
        catch (Exception ex) { Log.Error(ex, "Input language"); }
    }

    public void Refresh()
    {
        UpdateClock();
        UpdateActiveApp(GetForegroundWindow());
        _status.Poll(force: true);
        Sync();
        foreach (var bar in _bars) bar.Reactivate();
    }

    public void SetPaused(bool paused)
    {
        _paused = paused;
        _status.SetPaused(paused);
        _status.SetBarsVisible(_bars.Any(b => !b.IsFullscreenHidden) && !paused);
        if (paused) _scanTimer.Stop(); else if (!_disposed) _scanTimer.Start();
    }

    public void UpdateClock()
    {
        var now = DateTime.Now;
        var culture = CultureInfo.CurrentCulture;
        var day = now.ToString("ddd", culture);
        if (day.Length > 0) day = char.ToUpper(day[0], culture) + day[1..];
        ClockText = $"{day} {now.ToString("d MMM", culture)}   {now.ToString("t", culture)}";
        ClockTip = now.ToString("D", culture);
        foreach (var bar in _bars) bar.ShowClock(ClockText, ClockTip);
        _clockTimer.Stop();
        _clockTimer.Interval = TimeSpan.FromSeconds(60 - now.Second) - TimeSpan.FromMilliseconds(now.Millisecond - 20);
        _clockTimer.Start();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        GlassFlyoutWindow.Close_();
        ControlPanelWindow.Close_();
        _clockTimer.Stop();
        if (_foregroundHook != IntPtr.Zero) UnhookWinEvent(_foregroundHook);
        _foregroundHook = IntPtr.Zero;
        _fullscreenTimer.Stop();
        _scanTimer.Stop();
        if (_locationHook != IntPtr.Zero) UnhookWinEvent(_locationHook);
        _locationHook = IntPtr.Zero;
        foreach (var bar in _bars) bar.Close();
        _bars.Clear();
        _tray?.Dispose();
        _tray = null;
        _status.Dispose();
    }

    void UpdateActiveApp(IntPtr foreground)
    {
        if (foreground == IntPtr.Zero) return;
        var root = GetAncestor(foreground, GA_ROOTOWNER);
        if (root == IntPtr.Zero) root = foreground;
        var className = GetClassName(root);
        string? name;
        bool desktop = className is "Progman" or "WorkerW";
        if (desktop)
        {
            name = DesktopName;
        }
        else
        {
            GetWindowThreadProcessId(root, out uint pid);
            if (pid == Environment.ProcessId) return;
            string process;
            try
            {
                using var p = Process.GetProcessById((int)pid);
                process = p.ProcessName;
            }
            catch (Exception)
            {
                return;
            }
            if (TransientProcesses.Contains(process)) return;
            if (process.Equals("explorer", StringComparison.OrdinalIgnoreCase) && className != "CabinetWClass") return;

            name = _dockNameFor(root);
            if (name is null)
            {
                var identity = AppIdentity.FromWindow(root, className);
                var key = identity.Key ?? process;
                if (!_nameCache.TryGetValue(key, out name))
                {
                    if (_nameCache.Count > 200) _nameCache.Clear();
                    _nameCache[key] = name = DockItem.ResolveName(identity, process);
                }
            }
        }
        ActiveWindow = desktop ? IntPtr.Zero : root;
        ActiveIsDesktop = desktop;
        if (name == AppName) return;
        AppName = name;
        foreach (var bar in _bars) bar.ShowAppName(name);
    }
}
