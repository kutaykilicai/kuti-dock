// Gravitone kaynak kodu (https://github.com/lupanostefano/Gravitone), Copyright (c) 2026 Stefano Lupano, MIT Lisansı.
// Kuti Dock için uyarlandı (ad, veri klasörü, Türkçe arayüz, Kuti widget entegrasyonu). Lisans: LICENSE-Gravitone.txt
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using CoreMenuBarGlass = KutiDock.Core.MenuBarGlass;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;
using static KutiDock.Mac.Interop.NativeMethods;

namespace KutiDock.Mac.UI;

/// <summary>
/// 1.7.9: Apple Liquid Glass üst menü çubuğu. Alt katmandaki yerel DWM akrilik cam penceresinin
/// (<see cref="MenuBarGlass"/>) üzerinde durur; üst/alt 1 px parlak kenar çizgisi, iç parlama ve
/// okunurluk tonu içerir. Sol tarafta Başlat, ön plan uygulama pencere menüsü, Uygulamalar/Pencereler
/// hapları ve küçük CPU/RAM durumu bulunur; sağ taraf düzeni korunur.
/// </summary>
internal sealed class MenuBarWindow : Window
{
    const double BarHeight = KutiDock.Core.MenuBarGlass.BarHeightDip;

    readonly MenuBars _owner;
    readonly string _device;
    readonly MenuBarGlass _glass = new();
    readonly Grid _root = new() { Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) }; // alpha 1: tıklanabilir
    readonly Border _glassSurface = new() { IsHitTestVisible = false };
    readonly Border _topHairline = new() { VerticalAlignment = VerticalAlignment.Top, Height = 1, IsHitTestVisible = false, SnapsToDevicePixels = true };
    readonly Border _bottomHairline = new() { VerticalAlignment = VerticalAlignment.Bottom, Height = 1, IsHitTestVisible = false, SnapsToDevicePixels = true };

    // Sol hap kontroller
    readonly MenuBarGlassTheme.GlassPill _logoPill;
    readonly MenuBarGlassTheme.GlassPill _appPill;
    readonly TextBlock _appName;
    readonly Border _segmentedTrack;
    readonly Border _segmentDivider;
    readonly MenuBarGlassTheme.GlassPill _appsPill;
    readonly MenuBarGlassTheme.GlassPill _windowsPill;
    readonly MenuBarGlassTheme.GlassPill _statsPill;
    readonly TextBlock _statsText;

    // Sağ taraf (düzen korunur)
    readonly TrayIconsPanel? _tray;
    readonly MenuBarGlassTheme.GlassPill _taskView;
    readonly MenuBarGlassTheme.GlassPill _lang;
    readonly MenuBarGlassTheme.GlassPill _status;
    readonly MenuBarGlassTheme.GlassPill _control;
    readonly MenuBarGlassTheme.GlassPill _clock;
    readonly TextBlock _wifi, _wifiBack, _volume, _battery;
    readonly TextBlock _langText;
    readonly TextBlock _clockText;

    readonly List<MenuBarGlassTheme.GlassPill> _pills = [];
    readonly List<TextBlock> _primaryTexts = [];
    readonly List<TextBlock> _secondaryTexts = [];
    readonly List<Shape> _shapes = [];

    AppBar? _appBar;
    IntPtr _hwnd;
    uint _taskbarCreatedMessage;
    uint _explorerPid;
    bool _fullscreen;
    bool _explorerFullscreen;
    bool _startOpenAtPress;
    bool _placePending;
    double _scale = 1.0;
    IntPtr _placedMonitor;

    /// <param name="tray">1.6.23: birincil ekranın çubuğu için MenuBars'ın tek tepsi paneli; diğerleri için null.</param>
    public MenuBarWindow(MenuBars owner, string device, TrayIconsPanel? tray)
    {
        _owner = owner;
        _device = device;
        _tray = tray;
        Title = "Kuti Dock Menu Bar";
        AutomationProperties.SetName(this, "Kuti Dock üst menü çubuğu");
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        UseLayoutRounding = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = 0;
        Top = -100;
        Width = 100;
        Height = BarHeight;

        _glass.Show();
        new WindowInteropHelper(this).Owner = _glass.Handle;

        // ───────── Sol taraf: Başlat + Uygulama Pencere Menüsü + Uygulamalar | Pencereler + CPU/RAM ─────────
        _logoPill = AddPill(WindowsLogo(), 9, showIdleSurface: true, cornerRadius: 10, margin: new Thickness(0, 2, 4, 2));
        _logoPill.ToolTip = "Başlat (sağ tık: hızlı menü)";
        _logoPill.MouseLeftButtonDown += (_, _) => _startOpenAtPress = StartMenu.IsOpen(GetForegroundWindow());
        _logoPill.MouseLeftButtonUp += (_, _) => ToggleStartMenu();
        _logoPill.MouseRightButtonUp += (_, _) => StartMenu.ShowQuickLinkMenu();
        MenuBarGlassTheme.MakeAccessibleButton(_logoPill, "Başlat menüsü", ToggleStartMenu, focusRadius: 10);

        _appName = PrimaryText("", CoreMenuBarGlass.MenuFontSize, FontWeights.SemiBold);
        _appName.MaxWidth = 220;
        _appName.TextTrimming = TextTrimming.CharacterEllipsis;
        _appName.VerticalAlignment = VerticalAlignment.Center;
        _appPill = AddPill(_appName, 10, showIdleSurface: true, cornerRadius: 10, margin: new Thickness(0, 2, 4, 2));
        _appPill.ToolTip = "Öndeki uygulamanın pencere menüsü (küçült / büyüt / kapat)";
        _appPill.MouseLeftButtonUp += (_, _) => OpenAppWindowMenu();
        MenuBarGlassTheme.MakeAccessibleButton(_appPill, "Öndeki uygulama menüsü", OpenAppWindowMenu, focusRadius: 10);

        var appsContent = SegmentLabel("\uE71D", "Uygulamalar");
        _appsPill = AddPill(appsContent, 9, showIdleSurface: false, cornerRadius: 9.5, margin: new Thickness(0));
        _appsPill.Height = 19;
        _appsPill.ToolTip = "Sabitlenmiş ve sık uygulamalar";
        _appsPill.MouseLeftButtonUp += (_, _) => OpenAppsFlyout();
        MenuBarGlassTheme.MakeAccessibleButton(_appsPill, "Uygulamalar", OpenAppsFlyout, focusRadius: 9);

        _segmentDivider = new Border
        {
            Width = 1,
            Height = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(1, 0, 1, 0),
        };

        var windowsContent = SegmentLabel("\uE737", "Pencereler");
        _windowsPill = AddPill(windowsContent, 9, showIdleSurface: false, cornerRadius: 9.5, margin: new Thickness(0));
        _windowsPill.Height = 19;
        _windowsPill.ToolTip = "Açık pencereler (tıkla: öne getir)";
        _windowsPill.MouseLeftButtonUp += (_, _) => OpenWindowsFlyout(_windowsPill, alignRight: false);
        MenuBarGlassTheme.MakeAccessibleButton(_windowsPill, "Pencereler", () => OpenWindowsFlyout(_windowsPill, alignRight: false), focusRadius: 9);

        var segStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        segStack.Children.Add(_appsPill);
        segStack.Children.Add(_segmentDivider);
        segStack.Children.Add(_windowsPill);
        _segmentedTrack = new Border
        {
            CornerRadius = new CornerRadius(10.5),
            BorderThickness = new Thickness(1),
            Height = 21,
            Margin = new Thickness(0, 2, 4, 2),
            VerticalAlignment = VerticalAlignment.Center,
            ClipToBounds = true,
            Child = segStack,
        };

        _statsText = SecondaryText(MenuBarStatsText.FormatPill(null, null), CoreMenuBarGlass.LabelFontSize, FontWeights.Medium);
        _statsText.VerticalAlignment = VerticalAlignment.Center;
        _statsPill = AddPill(_statsText, 9, showIdleSurface: true, cornerRadius: 10, margin: new Thickness(0, 2, 0, 2));
        _statsPill.ToolTip = MenuBarStatsText.FormatTooltip(null, null, 0, 0);
        _statsPill.MouseLeftButtonUp += (_, _) => OpenTaskManager();
        MenuBarGlassTheme.MakeAccessibleButton(_statsPill, "Sistem durumu", OpenTaskManager, focusRadius: 10);

        // ───────── Sağ taraf: düzen aynen korunur ─────────
        _taskView = AddPill(Glyph("\uE7C4"), 8, showIdleSurface: false, cornerRadius: 9, margin: new Thickness(1, 2, 1, 2));
        _taskView.ToolTip = "Görev Görünümü (sağ tık: açık pencereler)";
        _taskView.MouseLeftButtonUp += (_, _) => TaskbarFeatures.TaskView();
        _taskView.MouseRightButtonUp += (_, _) => OpenWindowsFlyout(_taskView, alignRight: true);
        MenuBarGlassTheme.MakeAccessibleButton(_taskView, "Görev Görünümü", TaskbarFeatures.TaskView, focusRadius: 9);

        _langText = PrimaryText("", CoreMenuBarGlass.LabelFontSize, FontWeights.SemiBold);
        _langText.VerticalAlignment = VerticalAlignment.Center;
        _lang = AddPill(_langText, 7, showIdleSurface: false, cornerRadius: 9, margin: new Thickness(1, 2, 1, 2));
        _lang.Visibility = Visibility.Collapsed;
        _lang.ToolTip = "Giriş dili (tıkla: değiştir, Win+Boşluk)";
        _lang.MouseLeftButtonUp += (_, _) => TaskbarFeatures.NextInputLanguage();
        MenuBarGlassTheme.MakeAccessibleButton(_lang, "Giriş dili", TaskbarFeatures.NextInputLanguage, focusRadius: 9);

        _wifiBack = Glyph("\uE701");
        _wifiBack.Opacity = 0.3;
        _wifi = Glyph("\uE701");
        var wifiCell = new Grid { Margin = new Thickness(0, 0, 10, 0) };
        wifiCell.Children.Add(_wifiBack);
        wifiCell.Children.Add(_wifi);
        _volume = Glyph("\uE995");
        _volume.Margin = new Thickness(0, 0, 10, 0);
        _battery = Glyph("\uEBAA");
        _battery.FontSize = 16;
        var statusRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        statusRow.Children.Add(wifiCell);
        statusRow.Children.Add(_volume);
        statusRow.Children.Add(_battery);
        _status = AddPill(statusRow, 8, showIdleSurface: false, cornerRadius: 9, margin: new Thickness(1, 2, 1, 2));
        _status.MouseLeftButtonUp += (_, _) => ShellFlyouts.QuickSettings();
        _status.MouseWheel += (_, e) =>
        {
            if (AudioControl.Nudge(e.Delta) is { } v) _status.ToolTip = Loc.T("Volume: {0}%", (int)Math.Round(v * 100));
            e.Handled = true;
        };
        _status.MouseDown += (_, e) =>
        {
            if (e.ChangedButton == MouseButton.Middle) { AudioControl.ToggleMute(); e.Handled = true; }
        };
        MenuBarGlassTheme.MakeAccessibleButton(_status, "Ağ, ses ve pil durumu", ShellFlyouts.QuickSettings, focusRadius: 9);

        _control = AddPill(Glyph("\uE713"), 8, showIdleSurface: false, cornerRadius: 9, margin: new Thickness(1, 2, 1, 2));
        _control.ToolTip = "Denetim Merkezi";
        _control.MouseLeftButtonUp += (_, _) => OpenControlPanel();
        MenuBarGlassTheme.MakeAccessibleButton(_control, "Denetim Merkezi", OpenControlPanel, focusRadius: 9);
        ControlPanelWindow.OpenStateChanged += OnControlPanelOpenChanged;

        _clockText = PrimaryText("", CoreMenuBarGlass.MenuFontSize, FontWeights.Normal);
        _clockText.VerticalAlignment = VerticalAlignment.Center;
        _clock = AddPill(_clockText, 8, showIdleSurface: false, cornerRadius: 9, margin: new Thickness(1, 2, 0, 2));
        _clock.MouseLeftButtonUp += (_, _) => ShellFlyouts.NotificationCenter();
        MenuBarGlassTheme.MakeAccessibleButton(_clock, "Tarih ve saat", ShellFlyouts.NotificationCenter, focusRadius: 9);

        // Yerleşim: sol + sağ sütunlar (sağ hiçbir zaman ezilmez)
        _root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        Grid.SetColumnSpan(_glassSurface, 2);
        Grid.SetColumnSpan(_topHairline, 2);
        Grid.SetColumnSpan(_bottomHairline, 2);
        _root.Children.Add(_glassSurface);
        _root.Children.Add(_topHairline);
        _root.Children.Add(_bottomHairline);

        var left = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(8, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            ClipToBounds = true,
        };
        left.Children.Add(_logoPill);
        left.Children.Add(_appPill);
        left.Children.Add(_segmentedTrack);
        left.Children.Add(_statsPill);
        Grid.SetColumn(left, 0);

        var right = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(4, 0, 8, 0),
        };
        if (_tray is not null) right.Children.Add(_tray);
        right.Children.Add(_taskView);
        right.Children.Add(_lang);
        right.Children.Add(_status);
        right.Children.Add(_control);
        right.Children.Add(_clock);
        Grid.SetColumn(right, 1);

        _root.Children.Add(left);
        _root.Children.Add(right);
        Content = _root;
    }

    public bool IsFullscreenHidden => _fullscreen;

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
        DpiChanged += (_, _) => SchedulePlace();

        Place();
        ApplyTheme();
        ShowAppName(_owner.AppName);
        ShowClock(_owner.ClockText, _owner.ClockTip);
    }

    /// <summary>Gives the reserved strip back. 1.6.23: the tray panel is only detached; MenuBars owns it.</summary>
    protected override void OnClosed(EventArgs e)
    {
        ControlPanelWindow.OpenStateChanged -= OnControlPanelOpenChanged;
        if (_tray?.Parent is Panel parent) parent.Children.Remove(_tray);
        _appBar?.Dispose();
        _appBar = null;
        _glass.Close();
        base.OnClosed(e);
    }

    public void ApplyTheme()
    {
        _glass.ApplyTheme();
        var spec = MenuBarGlassTheme.CurrentSpec();

        _glassSurface.Background = spec.Acrylic
            ? MenuBarGlassTheme.VerticalGradient(spec.BarFillStops, ensureHitTest: true)
            : MenuBarGlassTheme.FrozenBrush(spec.OpaqueFillArgb);
        _topHairline.Background = MenuBarGlassTheme.FrozenBrush(spec.TopHairlineArgb);
        _bottomHairline.Background = MenuBarGlassTheme.FrozenBrush(spec.BottomHairlineArgb);

        _segmentedTrack.Background = MenuBarGlassTheme.FrozenBrush(spec.PillFillArgb);
        _segmentedTrack.BorderBrush = MenuBarGlassTheme.FrozenBrush(spec.PillBorderArgb);
        _segmentDivider.Background = MenuBarGlassTheme.FrozenBrush(spec.PillBorderArgb);

        var primary = MenuBarGlassTheme.FrozenBrush(spec.FgArgb);
        var secondary = MenuBarGlassTheme.FrozenBrush(spec.FgSecondaryArgb);
        foreach (var t in _primaryTexts) t.Foreground = primary;
        foreach (var t in _secondaryTexts) t.Foreground = secondary;
        foreach (var s in _shapes) s.Fill = primary;
        foreach (var p in _pills) p.ApplySpec(spec);

        if (_tray is not null) _tray.HoverBrush = MenuBarGlassTheme.FrozenBrush(spec.PillHoverArgb);
        ControlPanelWindow.RefreshOpenTheme();
    }

    /// <summary>After sleep or unlock DWM may show the glass as inactive (flat colour): make it active again.</summary>
    public void Reactivate() => _glass.Reactivate();

    // ───────────────────────── Actions ─────────────────────────

    void ToggleStartMenu()
    {
        if (!_startOpenAtPress || StartMenu.IsOpen(GetForegroundWindow()))
            StartMenu.Toggle();
    }

    void OpenAppWindowMenu()
    {
        var rect = ScreenRect(_appPill);
        var target = _owner.ActiveWindow;
        bool isDesktop = _owner.ActiveIsDesktop || target == IntPtr.Zero || !IsWindow(target);
        bool isZoomed = !isDesktop && IsZoomed(target);
        var items = MenuBarWindowMenu.For(_owner.AppName, isDesktop, isZoomed, !isDesktop);
        if (GlassFlyoutWindow.ShowAppWindowMenu(
            "app:" + _device,
            rect,
            _scale,
            MenuBarLayoutModel.TruncateAppName(_owner.AppName, 24),
            items,
            item => MenuBarProviders.ExecuteWindowAction(target, _owner.AppName, isDesktop, item, info => AboutWindow.Show(info)),
            onClosed: () => _appPill.SetActive(false)))
        {
            _appPill.SetActive(true);
        }
    }

    void OpenAppsFlyout()
    {
        var rect = ScreenRect(_appsPill);
        List<OpenWindow> wins;
        try { wins = OpenWindows.Enumerate(); } catch { wins = []; }
        var apps = MenuBarProviders.GetApps(wins);
        if (GlassFlyoutWindow.ShowApps(
            "apps:" + _device,
            rect,
            _scale,
            apps,
            MenuBarProviders.IconFor,
            entry => Launcher.LaunchTarget(entry.Target, entry.Arguments, entry.Name),
            StartMenu.Toggle,
            onClosed: () => _appsPill.SetActive(false)))
        {
            _appsPill.SetActive(true);
        }
    }

    void OpenWindowsFlyout(MenuBarGlassTheme.GlassPill anchorPill, bool alignRight)
    {
        var rect = ScreenRect(anchorPill);
        List<OpenWindow> wins;
        try { wins = OpenWindows.Enumerate(); } catch (Exception ex) { Log.Error(ex, "Open windows"); wins = []; }
        var groups = MenuBarWindows.PrepareGroups(wins);
        if (GlassFlyoutWindow.ShowWindows(
            (alignRight ? "taskwin:" : "win:") + _device,
            rect,
            _scale,
            groups,
            MenuBarProviders.IconForWindow,
            WindowActions.Activate,
            TaskbarFeatures.TaskView,
            TaskbarFeatures.ShowDesktop,
            alignRight,
            onClosed: () => anchorPill.SetActive(false)))
        {
            anchorPill.SetActive(true);
        }
    }

    static void OpenTaskManager()
    {
        try { Process.Start(new ProcessStartInfo("taskmgr.exe") { UseShellExecute = true })?.Dispose(); }
        catch (Exception ex) { Log.Error(ex, "Opening Task Manager"); }
    }

    void OpenControlPanel()
    {
        var rect = ScreenRect(_control);
        ControlPanelWindow.Toggle(rect, _scale, _owner.Status, _device);
    }

    void OnControlPanelOpenChanged(string device, bool open)
    {
        if (string.Equals(device, _device, StringComparison.OrdinalIgnoreCase))
            _control.SetActive(open);
    }

    RECT ScreenRect(FrameworkElement el)
    {
        var origin = el.PointToScreen(new Point(0, 0));
        double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        return new RECT(
            (int)origin.X,
            (int)origin.Y,
            (int)(origin.X + el.ActualWidth * scale),
            (int)(origin.Y + el.ActualHeight * scale));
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
        if (display.Handle == IntPtr.Zero) return;

        if (_placedMonitor != IntPtr.Zero && _placedMonitor != display.Handle) _appBar.Reset();
        _placedMonitor = display.Handle;
        _scale = display.Scale > 0 ? display.Scale : 1.0;

        int height = (int)Math.Ceiling(BarHeight * _scale);
        var bar = _appBar.SetPosition(ABE_TOP, display.Bounds, height);
        var rect = new RECT(display.Bounds.Left, bar.Top, display.Bounds.Right, bar.Top + height);
        if (!GetWindowRect(_hwnd, out var current) || !current.Equals(rect))
            SetWindowPos(_hwnd, HWND_TOPMOST, rect.Left, rect.Top, rect.Width, rect.Height, SWP_NOACTIVATE);
        _glass.SetBounds(rect);
        _root.Width = rect.Width / _scale;
        _root.Height = rect.Height / _scale;
        double hairline = 1.0 / _scale;
        _topHairline.Height = hairline;
        _bottomHairline.Height = hairline;
        _tray?.SetHostRect(rect);
    }

    IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        switch (msg)
        {
            case WM_MOUSEACTIVATE:
                handled = true;
                return MA_NOACTIVATE;
            case WM_DISPLAYCHANGE:
                SchedulePlace(forget: true);
                _owner.ScheduleFullscreenCheck(burst: true);
                return IntPtr.Zero;
            case WM_WINDOWPOSCHANGED:
                _appBar?.NotifyWindowPosChanged();
                return IntPtr.Zero;
        }
        if (msg == _taskbarCreatedMessage && _taskbarCreatedMessage != 0)
        {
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
                    _explorerFullscreen = lParam != IntPtr.Zero;
                    UpdateFullscreen();
                    _owner.ScheduleFullscreenCheck(burst: true);
                    break;
            }
        }
        return IntPtr.Zero;
    }

    public void UpdateFullscreen()
    {
        if (_hwnd == IntPtr.Zero) return;
        var monitor = _placedMonitor != IntPtr.Zero ? _placedMonitor : MonitorFromWindow(_hwnd, MONITOR_DEFAULTTONEAREST);
        var fg = GetForegroundWindow();
        string cls = fg != IntPtr.Zero ? GetClassName(fg) : "";
        bool desktop = cls is "Progman" or "WorkerW";
        bool single = GetSystemMetrics(SM_CMONITORS) <= 1;
        bool scan = false;
        var info = new MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFO>() };
        if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
        {
            var m = info.rcMonitor;
            try { scan = ZOrderScan.Covered(new Box(m.Left, m.Top, m.Right, m.Bottom)); } catch (Exception ex) { Log.Error(ex, "Fullscreen scan"); }
        }
        SetFullscreen(FullscreenDecision.Hides(Covers(fg, cls, monitor), scan, _explorerFullscreen, single, desktop));
    }

    static bool Covers(IntPtr fg, string cls, IntPtr monitor)
    {
        if (fg == IntPtr.Zero || monitor == IntPtr.Zero || !IsWindowVisible(fg) || IsCloaked(fg)) return false;
        if (MonitorFromWindow(fg, MONITOR_DEFAULTTONEAREST) != monitor) return false;
        GetWindowThreadProcessId(fg, out uint pid);
        if (pid == Environment.ProcessId) return false;
        var info = new MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFO>() };
        if (!GetWindowRect(fg, out var r) || !GetMonitorInfo(monitor, ref info)) return false;
        var m = info.rcMonitor;
        var mon = new Box(m.Left, m.Top, m.Right, m.Bottom);
        bool caption = ((long)GetWindowLongPtr(fg, GWL_STYLE) & WS_CAPTION) == WS_CAPTION;
        return FullscreenRule.HidesDock(new Box(r.Left, r.Top, r.Right, r.Bottom), mon, mon, IsZoomed(fg), cls, caption);
    }

    void SetFullscreen(bool fullscreen)
    {
        if (_fullscreen == fullscreen) return;
        _fullscreen = fullscreen;
        Log.Info($"Menu bar {_device}: {(fullscreen ? "hidden (full-screen app)" : "shown")}");
        if (fullscreen)
        {
            GlassFlyoutWindow.Close_();
            ControlPanelWindow.Close_();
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

    public void ShowLanguage(string? code, bool multiple)
    {
        _langText.Text = code ?? "";
        _lang.Visibility = code is not null && multiple ? Visibility.Visible : Visibility.Collapsed;
    }

    public void ShowAppName(string name)
    {
        string display = MenuBarLayoutModel.TruncateAppName(name);
        _appName.Text = display;
        AutomationProperties.SetName(_appPill, $"Öndeki uygulama: {display}");
    }

    public void ShowClock(string text, string tip)
    {
        _clockText.Text = text;
        _clock.ToolTip = tip;
        AutomationProperties.SetName(_clock, $"Tarih ve saat: {text}");
    }

    public void ShowStatus(SystemStatus s)
    {
        _wifiBack.Visibility = s.Network == NetworkKind.Wifi ? Visibility.Visible : Visibility.Collapsed;
        (_wifi.Text, string wifiTip) = s.Network switch
        {
            NetworkKind.Wifi => (s.WifiSignal switch
            {
                < 25 => "\uE872",
                < 50 => "\uE873",
                < 75 => "\uE874",
                _ => "\uE701",
            }, Loc.T("Wi-Fi: signal {0}%", s.WifiSignal)),
            NetworkKind.Ethernet => ("\uE839", Loc.T("Ethernet: connected")),
            _ => ("\uF384", Loc.T("No Internet connection")),
        };

        int volume = (int)Math.Round((s.Volume ?? 0) * 100);
        _volume.Text = s.Volume is null || s.Muted ? "\uE74F" : volume switch
        {
            0 => "\uE992",
            < 34 => "\uE993",
            < 67 => "\uE994",
            _ => "\uE995",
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

        string stats = MenuBarStatsText.FormatPill(s.CpuPercent, s.RamPercent);
        _statsText.Text = stats;
        _statsPill.ToolTip = MenuBarStatsText.FormatTooltip(s.CpuPercent, s.RamPercent, s.RamUsedBytes, s.RamTotalBytes);
        AutomationProperties.SetName(_statsPill, $"Sistem durumu: {stats}");
    }

    // ───────────────────────── Building blocks ─────────────────────────

    MenuBarGlassTheme.GlassPill AddPill(UIElement child, double padding, bool showIdleSurface, double cornerRadius, Thickness margin)
    {
        var pill = new MenuBarGlassTheme.GlassPill(child, padding, showIdleSurface, cornerRadius, margin);
        _pills.Add(pill);
        return pill;
    }

    StackPanel SegmentLabel(string iconGlyph, string title)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var icon = new TextBlock
        {
            Text = iconGlyph,
            FontFamily = MenuBarGlassTheme.Icons,
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 5, 0),
        };
        _secondaryTexts.Add(icon);
        var text = PrimaryText(title, CoreMenuBarGlass.MenuFontSize, FontWeights.Normal);
        text.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(icon);
        row.Children.Add(text);
        return row;
    }

    TextBlock PrimaryText(string text, double size, FontWeight weight)
    {
        var t = CreateTextBlock(text, size, weight);
        _primaryTexts.Add(t);
        return t;
    }

    TextBlock SecondaryText(string text, double size, FontWeight weight)
    {
        var t = CreateTextBlock(text, size, weight);
        _secondaryTexts.Add(t);
        return t;
    }

    static TextBlock CreateTextBlock(string text, double size, FontWeight weight)
    {
        var t = new TextBlock
        {
            Text = text,
            FontFamily = MenuBarGlassTheme.Font,
            FontSize = size,
            FontWeight = weight,
        };
        TextOptions.SetTextFormattingMode(t, TextFormattingMode.Display);
        return t;
    }

    TextBlock Glyph(string glyph)
    {
        var t = PrimaryText(glyph, 14, FontWeights.Normal);
        t.FontFamily = MenuBarGlassTheme.Icons;
        t.VerticalAlignment = VerticalAlignment.Center;
        return t;
    }

    /// <summary>The four panes of the Windows logo, drawn in the text colour like the Apple menu.</summary>
    UIElement WindowsLogo()
    {
        const double pane = 5.2, gap = 1.2;
        var grid = new Grid { Width = pane * 2 + gap, Height = pane * 2 + gap, VerticalAlignment = VerticalAlignment.Center };
        for (int row = 0; row < 2; row++)
        {
            for (int col = 0; col < 2; col++)
            {
                var r = new Rectangle
                {
                    Width = pane,
                    Height = pane,
                    RadiusX = 0.8,
                    RadiusY = 0.8,
                    HorizontalAlignment = col == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                    VerticalAlignment = row == 0 ? VerticalAlignment.Top : VerticalAlignment.Bottom,
                };
                _shapes.Add(r);
                grid.Children.Add(r);
            }
        }
        return grid;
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

    protected override uint AcrylicFallbackTintAbgr =>
        MenuBarGlassTheme.CurrentSpec().FallbackAcrylicTintAbgr;

    public override void ApplyTheme()
    {
        ApplyGlassTheme(DWMWA_COLOR_NONE);
        var spec = MenuBarGlassTheme.CurrentSpec();
        var tint = MenuBarGlassTheme.FrozenBrush(spec.Acrylic ? spec.GlassTintArgb : spec.OpaqueFillArgb);
        _tint.Background = tint;
        Background = tint;
    }

    public void SetVisible(bool visible)
    {
        if (Handle == IntPtr.Zero || visible == _visible) return;
        _visible = visible;
        ShowWindow(Handle, visible ? SW_SHOWNOACTIVATE : SW_HIDE);
    }
}
