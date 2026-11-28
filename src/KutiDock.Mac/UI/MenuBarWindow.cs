// Gravitone kaynak kodu (https://github.com/lupanostefano/Gravitone), Copyright (c) 2026 Stefano Lupano, MIT Lisansı.
// Kuti Dock için uyarlandı (ad, veri klasörü, Türkçe arayüz, Kuti widget entegrasyonu). Lisans: LICENSE-Gravitone.txt
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;
using static KutiDock.Mac.Interop.NativeMethods;

namespace KutiDock.Mac.UI;

/// <summary>
/// The macOS-style menu bar of one monitor: a full-width strip along its top edge, registered as an
/// app bar so maximized windows start below it. Left: a Start logo and the name of the app in front.
/// Right: third-party tray icons (primary monitor only, as on the Windows 11 taskbar), Wi-Fi /
/// volume / battery (Quick Settings) and the date and time (notifications and calendar). Like the
/// dock, it is a transparent window holding the content over a separate acrylic window
/// (<see cref="MenuBarGlass"/>). What it shows comes from <see cref="MenuBars"/>.
/// </summary>
internal sealed class MenuBarWindow : Window
{
    const double BarHeight = 26; // DIP, like the menu bar of a Mac without a notch

    readonly MenuBars _owner;
    readonly string _device;
    readonly MenuBarGlass _glass = new();
    readonly Grid _root = new() { Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) }; // alpha 1: clickable
    readonly Border _logo;
    readonly TextBlock _appName;
    readonly Border _appButton;
    readonly StackPanel _menuPanel = new() { Orientation = Orientation.Horizontal };
    readonly List<TextBlock> _menuTexts = [];
    AppMenus? _menus;
    readonly TrayIconsPanel? _tray;
    readonly Border _status;
    readonly TextBlock _wifi, _wifiBack, _volume, _battery;
    readonly Border _clock;
    readonly Border _taskView, _control, _lang;
    readonly TextBlock _langText;
    readonly TextBlock _clockText;
    readonly List<TextBlock> _texts = [];
    readonly List<Shape> _shapes = [];

    AppBar? _appBar;
    IntPtr _hwnd;
    uint _taskbarCreatedMessage;
    uint _explorerPid;
    bool _fullscreen;
    bool _explorerFullscreen; // 1.6.18: Explorer'ın son ABN_FULLSCREENAPP değeri
    bool _startOpenAtPress;
    bool _placePending;
    IntPtr _placedMonitor;

    /// <param name="tray">1.6.23: birincil ekranın çubuğu için MenuBars'ın tek tepsi paneli; diğerleri için null.</param>
    public MenuBarWindow(MenuBars owner, string device, TrayIconsPanel? tray)
    {
        _owner = owner;
        _device = device;
        _tray = tray;
        Title = "Kuti Dock Menu Bar";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = 0;
        Top = -100;
        Width = 100;
        Height = BarHeight;

        // The glass lives in its own window; keep it right below us in the z-order.
        _glass.Show();
        new WindowInteropHelper(this).Owner = _glass.Handle;

        _logo = Clickable(WindowsLogo(), 10);
        _logo.MouseLeftButtonDown += (_, _) => _startOpenAtPress = StartMenu.IsOpen(GetForegroundWindow());
        _logo.MouseLeftButtonUp += (_, _) =>
        {
            // Start may already have closed itself on the press; toggling then would reopen it.
            if (!_startOpenAtPress || StartMenu.IsOpen(GetForegroundWindow())) StartMenu.Toggle();
        };
        _logo.MouseRightButtonUp += (_, _) => StartMenu.ShowQuickLinkMenu();

        _appName = Text("", 13, FontWeights.Bold);
        _appName.VerticalAlignment = VerticalAlignment.Center;
        // 1.6.6: uygulama adı macOS'taki gibi uygulama menüsünü açar; yanında işlevli menü başlıkları
        _appButton = Clickable(_appName, 7);
        _appButton.Margin = new Thickness(2, 2, 0, 2);
        _appButton.MouseLeftButtonUp += (_, _) => _menus?.OpenAppMenu(_appButton);

        _wifiBack = Glyph("");
        _wifiBack.Opacity = 0.3;
        _wifi = Glyph("");
        var wifiCell = new Grid { Margin = new Thickness(0, 0, 10, 0) };
        wifiCell.Children.Add(_wifiBack);
        wifiCell.Children.Add(_wifi);
        _volume = Glyph("");
        _volume.Margin = new Thickness(0, 0, 10, 0);
        _battery = Glyph("");
        _battery.FontSize = 16;
        var statusRow = new StackPanel { Orientation = Orientation.Horizontal };
        statusRow.Children.Add(wifiCell);
        statusRow.Children.Add(_volume);
        statusRow.Children.Add(_battery);
        _status = Clickable(statusRow, 8);
        _status.MouseLeftButtonUp += (_, _) => ShellFlyouts.QuickSettings();
        // 1.7.0: tekerlek = ses, orta tık = sessiz (görev çubuğundaki ses simgesi gibi)
        _status.MouseWheel += (_, e) =>
        {
            if (AudioControl.Nudge(e.Delta) is { } v) _status.ToolTip = Loc.T("Volume: {0}%", (int)Math.Round(v * 100));
            e.Handled = true;
        };
        _status.MouseDown += (_, e) => { if (e.ChangedButton == System.Windows.Input.MouseButton.Middle) { AudioControl.ToggleMute(); e.Handled = true; } };

        // 1.7.0: görev çubuğu özellikleri: Görev Görünümü (sağ tık: pencere listesi), dil, Denetim Merkezi
        _taskView = Clickable(Glyph("\uE7C4"), 8);
        _taskView.ToolTip = "Görev Görünümü (sağ tık: açık pencereler)";
        _taskView.MouseLeftButtonUp += (_, _) => TaskbarFeatures.TaskView();
        _taskView.MouseRightButtonUp += (_, _) => OpenWindowsMenu.Show(_taskView);
        _langText = Text("", 12, FontWeights.SemiBold);
        _langText.VerticalAlignment = VerticalAlignment.Center;
        _lang = Clickable(_langText, 6);
        _lang.Visibility = Visibility.Collapsed;
        _lang.ToolTip = "Giriş dili (tıkla: değiştir, Win+Boşluk)";
        _lang.MouseLeftButtonUp += (_, _) => TaskbarFeatures.NextInputLanguage();
        _control = Clickable(Glyph("\uE713"), 8);
        _control.ToolTip = "Denetim Merkezi";
        _control.MouseLeftButtonUp += (_, _) => OpenControlPanel();

        _clockText = Text("", 13, FontWeights.Normal);
        _clockText.VerticalAlignment = VerticalAlignment.Center;
        _clock = Clickable(_clockText, 8);
        _clock.MouseLeftButtonUp += (_, _) => ShellFlyouts.NotificationCenter();

        var left = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 0, 0, 0) };
        left.Children.Add(_logo);
        left.Children.Add(_appButton);
        left.Children.Add(_menuPanel);
        var right = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 0, 8, 0),
        };
        if (_tray is not null) right.Children.Add(_tray);
        right.Children.Add(_taskView);
        right.Children.Add(_lang);
        right.Children.Add(_status);
        right.Children.Add(_control);
        right.Children.Add(_clock);

        _root.Children.Add(left);
        _root.Children.Add(right);
        Content = _root;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwnd = new WindowInteropHelper(this).Handle;
        MakeToolWindow(_hwnd);
        HwndSource.FromHwnd(_hwnd)!.AddHook(WndProc);
        _taskbarCreatedMessage = RegisterWindowMessage("TaskbarCreated");
        _explorerPid = TaskbarState.ExplorerProcessId();
        _appBar = new AppBar(_hwnd);
        _appBar.Register();
        // Moved to a monitor with another scale, WPF resizes the window to its own idea of the size.
        DpiChanged += (_, _) => SchedulePlace();

        Place();
        ApplyTheme();
        ShowAppName(_owner.AppName);
        ShowClock(_owner.ClockText, _owner.ClockTip);
    }

    /// <summary>Gives the reserved strip back. 1.6.23: the tray panel is only detached; MenuBars owns it.</summary>
    protected override void OnClosed(EventArgs e)
    {
        if (_tray?.Parent is Panel parent) parent.Children.Remove(_tray);
        _appBar?.Dispose();
        _appBar = null;
        _glass.Close();
        base.OnClosed(e);
    }

    public void ApplyTheme()
    {
        _glass.ApplyTheme();
        bool dark = Theme.IsDark;
        var text = new SolidColorBrush(dark ? Color.FromRgb(0xF5, 0xF5, 0xF7) : Color.FromRgb(0x1D, 0x1D, 0x1F));
        text.Freeze();
        foreach (var t in _texts) t.Foreground = text;
        foreach (var s in _shapes) s.Fill = text;
        if (_tray is not null) _tray.HoverBrush = HoverBrush;
    }

    /// <summary>After sleep or unlock DWM may show the glass as inactive (flat colour): make it active again.</summary>
    public void Reactivate() => _glass.Reactivate();

    static Brush HoverBrush => Theme.IsDark ? HoverDark : HoverLight;
    static readonly Brush HoverDark = Frozen(Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF));
    static readonly Brush HoverLight = Frozen(Color.FromArgb(0x1F, 0x00, 0x00, 0x00));

    static Brush Frozen(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    // ───────────────────────── Placement ─────────────────────────

    public void SchedulePlace(bool forget = false)
    {
        if (forget) _appBar?.ForgetPosition();
        if (_placePending) return;
        _placePending = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            _placePending = false;
            Place();
        });
    }

    void Place()
    {
        if (_hwnd == IntPtr.Zero || _appBar is null) return;
        var display = Displays.All().FirstOrDefault(d => string.Equals(d.DeviceName, _device, StringComparison.OrdinalIgnoreCase));
        if (display.Handle == IntPtr.Zero) return; // unplugged: MenuBars closes this bar

        if (_placedMonitor != IntPtr.Zero && _placedMonitor != display.Handle) _appBar.Reset();
        _placedMonitor = display.Handle;

        int height = (int)Math.Ceiling(BarHeight * display.Scale);
        var bar = _appBar.SetPosition(ABE_TOP, display.Bounds, height);
        var rect = new RECT(display.Bounds.Left, bar.Top, display.Bounds.Right, bar.Top + height);
        // Moving an app bar notifies the others, which move and notify back: only move when needed.
        if (!GetWindowRect(_hwnd, out var current) || !current.Equals(rect))
            SetWindowPos(_hwnd, HWND_TOPMOST, rect.Left, rect.Top, rect.Width, rect.Height, SWP_NOACTIVATE);
        _glass.SetBounds(rect);
        _root.Width = rect.Width / display.Scale;
        _root.Height = rect.Height / display.Scale;
        _tray?.SetHostRect(rect);
    }

    IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        switch (msg)
        {
            case WM_MOUSEACTIVATE:
                // Clicks never take the focus from the app in front, as on the Mac.
                handled = true;
                return MA_NOACTIVATE;
            case WM_DISPLAYCHANGE:
                SchedulePlace(forget: true);
                _owner.ScheduleFullscreenCheck(burst: true); // özel tam ekran oyun çözünürlüğü değiştirir
                return IntPtr.Zero;
            case WM_WINDOWPOSCHANGED:
                _appBar?.NotifyWindowPosChanged();
                return IntPtr.Zero;
        }
        if (msg == _taskbarCreatedMessage && _taskbarCreatedMessage != 0)
        {
            // The tray service broadcasts this too; only a new Explorer has forgotten our app bar.
            uint pid = TaskbarState.ExplorerProcessId();
            if (pid != 0 && pid != _explorerPid)
            {
                _explorerPid = pid;
                _appBar?.Reregister();
                SchedulePlace(forget: true);
            }
        }
        else if (_appBar is not null && msg == _appBar.CallbackMessage)
        {
            switch ((int)wParam)
            {
                case ABN_POSCHANGED:
                    SchedulePlace();
                    break;
                case ABN_FULLSCREENAPP:
                    // 1.6.18: bildirim artık yok sayılmaz; saklanır ve oyun öne/tam ekrana geçene dek kısa süre yeniden bakılır.
                    _explorerFullscreen = lParam != IntPtr.Zero;
                    UpdateFullscreen();
                    _owner.ScheduleFullscreenCheck(burst: true);
                    break;
            }
        }
        return IntPtr.Zero;
    }

    /// <summary>
    /// 1.6.18: bu monitörde tam ekran uygulama (oyun, video, sunum) önde mi; öyleyse çubuk gizlenir ve topmost'tan
    /// çekilir. <see cref="MenuBars"/> ön plan değişince, ön plan penceresi boyut/konum değiştirince ve kısa
    /// yoklamada çağırır. Karar Core'da (<see cref="KutiDock.Core.MenuBarFullscreen"/>).
    /// </summary>
    public void UpdateFullscreen()
    {
        if (_hwnd == IntPtr.Zero) return;
        var monitor = _placedMonitor != IntPtr.Zero ? _placedMonitor : MonitorFromWindow(_hwnd, MONITOR_DEFAULTTONEAREST);
        var fg = GetForegroundWindow();
        string cls = fg != IntPtr.Zero ? GetClassName(fg) : "";
        bool desktop = cls is "Progman" or "WorkerW";
        bool single = GetSystemMetrics(SM_CMONITORS) <= 1;
        // 1.7.0: ön plan penceresine ek olarak bu monitörde Z sırasında tam ekran bir pencere (oyun) var mı: oyun ana ekranda
        // açıkken ikinci ekranda başka uygulamaya geçilse de çubuk oyunun üstünde belirmez.
        bool scan = false;
        var info = new MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFO>() };
        if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
        {
            var m = info.rcMonitor;
            try { scan = ZOrderScan.Covered(new KutiDock.Core.Box(m.Left, m.Top, m.Right, m.Bottom)); } catch (Exception ex) { Log.Error(ex, "Fullscreen scan"); }
        }
        SetFullscreen(KutiDock.Core.FullscreenDecision.Hides(Covers(fg, cls, monitor), scan, _explorerFullscreen, single, desktop));
    }

    /// <summary>Ön plan penceresi bu monitörü tamamen kaplıyor mu (çerçevesiz/özel tam ekran; başlıklı büyütülmüş pencere değil).</summary>
    static bool Covers(IntPtr fg, string cls, IntPtr monitor)
    {
        if (fg == IntPtr.Zero || monitor == IntPtr.Zero || !IsWindowVisible(fg) || IsCloaked(fg)) return false;
        if (MonitorFromWindow(fg, MONITOR_DEFAULTTONEAREST) != monitor) return false;
        GetWindowThreadProcessId(fg, out uint pid);
        if (pid == Environment.ProcessId) return false; // dock'un kendi pencereleri (Genie, menüler)
        var info = new MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFO>() };
        if (!GetWindowRect(fg, out var r) || !GetMonitorInfo(monitor, ref info)) return false;
        var m = info.rcMonitor;
        var mon = new KutiDock.Core.Box(m.Left, m.Top, m.Right, m.Bottom);
        bool caption = ((long)GetWindowLongPtr(fg, GWL_STYLE) & WS_CAPTION) == WS_CAPTION;
        return KutiDock.Core.FullscreenRule.HidesDock(new KutiDock.Core.Box(r.Left, r.Top, r.Right, r.Bottom), mon, mon, IsZoomed(fg), cls, caption);
    }

    /// <summary>Step aside while a full-screen app (video, game, presentation) is in front on this monitor.</summary>
    void SetFullscreen(bool fullscreen)
    {
        if (_fullscreen == fullscreen) return;
        _fullscreen = fullscreen;
        Log.Info($"Menu bar {_device}: {(fullscreen ? "hidden (full-screen app)" : "shown")}");
        if (fullscreen)
        {
            ShowWindow(_hwnd, SW_HIDE);
            _glass.SetVisible(false);
        }
        else
        {
            _glass.SetVisible(true);
            ShowWindow(_hwnd, SW_SHOWNOACTIVATE);
            SetWindowPos(_hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }
    }

    // ───────────────────────── Content ─────────────────────────

    /// <summary>Etkin pencerenin giriş dili ("TR", "EN"); tek dil varsa gizlenir.</summary>
    public void ShowLanguage(string? code, bool multiple)
    {
        _langText.Text = code ?? "";
        _lang.Visibility = code is not null && multiple ? Visibility.Visible : Visibility.Collapsed;
    }

    void OpenControlPanel()
    {
        var origin = _control.PointToScreen(new Point(0, 0));
        double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var rect = new RECT((int)origin.X, (int)origin.Y, (int)(origin.X + _control.ActualWidth * scale), (int)(origin.Y + _control.ActualHeight * scale));
        ControlPanelWindow.Toggle(rect, scale);
    }

    public void ShowAppName(string name) => _appName.Text = name;

    /// <summary>Öndeki uygulamanın menü başlıkları (Win32 menüsü, UI Automation ya da genel menüler).</summary>
    public void ShowMenus(AppMenus menus)
    {
        if (_menus != null) _menus.TitlesChanged -= Rebuild;
        _menus = menus;
        menus.TitlesChanged += Rebuild;
        Rebuild();
    }

    void Rebuild()
    {
        foreach (var t in _menuTexts) _texts.Remove(t);
        _menuTexts.Clear();
        _menuPanel.Children.Clear();
        if (_menus == null) return;
        var fg = _appName.Foreground;
        for (int i = 0; i < _menus.Titles.Count && i < 14; i++)
        {
            var t = Text(_menus.Titles[i], 13, FontWeights.Normal);
            t.Foreground = fg;
            t.VerticalAlignment = VerticalAlignment.Center;
            _menuTexts.Add(t);
            var b = Clickable(t, 7);
            int index = i; var menus = _menus;
            b.MouseLeftButtonUp += (_, _) => menus.Open(index, b);
            _menuPanel.Children.Add(b);
        }
    }

    public void ShowClock(string text, string tip)
    {
        _clockText.Text = text;
        _clock.ToolTip = tip;
    }

    public void ShowStatus(SystemStatus s)
    {
        _wifiBack.Visibility = s.Network == NetworkKind.Wifi ? Visibility.Visible : Visibility.Collapsed;
        (_wifi.Text, string wifiTip) = s.Network switch
        {
            NetworkKind.Wifi => (s.WifiSignal switch
            {
                < 25 => "",
                < 50 => "",
                < 75 => "",
                _ => "",
            }, Loc.T("Wi-Fi: signal {0}%", s.WifiSignal)),
            NetworkKind.Ethernet => ("", Loc.T("Ethernet: connected")),
            _ => ("", Loc.T("No Internet connection")),
        };

        int volume = (int)Math.Round((s.Volume ?? 0) * 100);
        _volume.Text = s.Volume is null || s.Muted ? "" : volume switch
        {
            0 => "",
            < 34 => "",
            < 67 => "",
            _ => "",
        };
        string volumeTip = s.Volume is null ? Loc.T("No audio device")
            : s.Muted ? Loc.T("Volume: muted") : Loc.T("Volume: {0}%", volume);

        _battery.Visibility = s.HasBattery ? Visibility.Visible : Visibility.Collapsed;
        int level = (int)Math.Round((s.BatteryPercent ?? 100) / 10.0);
        _battery.Text = ((char)((s.Charging ? 0xEBAB : 0xEBA0) + level)).ToString();
        string batteryTip = s.BatteryPercent is int pct ? (s.Charging ? Loc.T("Battery: {0}% (charging)", pct) : Loc.T("Battery: {0}%", pct)) : Loc.T("Battery");

        var tips = new List<string> { wifiTip, volumeTip };
        if (s.HasBattery) tips.Add(batteryTip);
        _status.ToolTip = string.Join("\n", tips);
    }

    // ───────────────────────── Building blocks ─────────────────────────

    TextBlock Text(string text, double size, FontWeight weight)
    {
        var t = new TextBlock
        {
            Text = text,
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
            FontSize = size,
            FontWeight = weight,
        };
        TextOptions.SetTextFormattingMode(t, TextFormattingMode.Display);
        _texts.Add(t);
        return t;
    }

    TextBlock Glyph(string glyph)
    {
        var t = Text(glyph, 14, FontWeights.Normal);
        t.FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        t.VerticalAlignment = VerticalAlignment.Center;
        return t;
    }

    /// <summary>The four panes of the Windows logo, drawn in the text colour like the Apple menu.</summary>
    UIElement WindowsLogo()
    {
        const double pane = 5.5, gap = 1.2;
        var grid = new Grid { Width = pane * 2 + gap, Height = pane * 2 + gap, VerticalAlignment = VerticalAlignment.Center };
        for (int row = 0; row < 2; row++)
        {
            for (int col = 0; col < 2; col++)
            {
                var r = new Rectangle
                {
                    Width = pane,
                    Height = pane,
                    HorizontalAlignment = col == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                    VerticalAlignment = row == 0 ? VerticalAlignment.Top : VerticalAlignment.Bottom,
                };
                _shapes.Add(r);
                grid.Children.Add(r);
            }
        }
        return grid;
    }

    /// <summary>A menu-bar item: rounded highlight under the pointer, like the Mac's menu extras.</summary>
    Border Clickable(UIElement child, double padding)
    {
        var b = new Border
        {
            Child = child,
            Padding = new Thickness(padding, 0, padding, 0),
            Margin = new Thickness(0, 2, 0, 2),
            CornerRadius = new CornerRadius(4),
            Background = Brushes.Transparent,
        };
        ToolTipService.SetInitialShowDelay(b, 600);
        b.MouseEnter += (_, _) => b.Background = HoverBrush;
        b.MouseLeave += (_, _) => b.Background = Brushes.Transparent;
        return b;
    }
}

/// <summary>The acrylic strip under the menu bar's content.</summary>
internal sealed class MenuBarGlass : AcrylicWindow
{
    readonly Border _tint = new();
    bool _visible = true;

    public MenuBarGlass() : base(rounded: false)
    {
        Title = "Kuti Dock Menu Bar Glass";
        Content = _tint;
    }

    public override void ApplyTheme()
    {
        ApplyGlassTheme(DWMWA_COLOR_NONE);
        _tint.Background = new SolidColorBrush(Theme.IsDark
            ? Color.FromArgb(0x33, 0x10, 0x10, 0x10)
            : Color.FromArgb(0x40, 0xFF, 0xFF, 0xFF));
    }

    public void SetVisible(bool visible)
    {
        if (Handle == IntPtr.Zero || visible == _visible) return;
        _visible = visible;
        ShowWindow(Handle, visible ? SW_SHOWNOACTIVATE : SW_HIDE);
    }
}
