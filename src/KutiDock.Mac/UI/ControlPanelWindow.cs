// Kuti Dock 1.7.9 (özgün kod, MIT © 2026 Kutay Kılıç): menü çubuğunun Liquid Glass "Denetim Merkezi" yan paneli.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using CoreMenuBarGlass = KutiDock.Core.MenuBarGlass;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;
using static KutiDock.Mac.Interop.NativeMethods;

namespace KutiDock.Mac.UI;

/// <summary>
/// Windows görev çubuğunda olup dock'ta bulunmayan özellikleri tek sade Liquid Glass yan panelde toplar:
/// 16 px sürekli köşe, gerçek DWM akrilik, hairline kenar ve üst parlama, #0A84FF vurgu, hap şeklinde ses
/// kaydırıcısı ve sessize alma anahtarı, açık pencereler listesi. Etkinleşmeyen bir pencere: odak uygulamada kalır.
/// </summary>
internal sealed class ControlPanelWindow : Window
{
    static ControlPanelWindow? _open;
    static long _lastClose;
    public static bool IsOpen => _open is not null;
    public static event Action<string, bool>? OpenStateChanged;
    public static void Close_() { _open?.Close(); }

    /// <summary>Tema veya saydamlık değişirse açık paneli yeniden temalar.</summary>
    public static void RefreshOpenTheme() => _open?.ApplyTheme();

    /// <summary>Çubuktaki düğmenin ekran dikdörtgeninin (piksel) altında açar; açıksa kapatır.</summary>
    public static void Toggle(RECT anchor, double scale, SystemStatus? status = null, string anchorTag = "")
    {
        if (_open is not null) { _open.Close(); return; }
        if (Environment.TickCount64 - _lastClose < 280) return; // düğmeye basış paneli az önce kapattı, yeniden açma
        GlassFlyoutWindow.Close_();
        _open = new ControlPanelWindow(anchor, scale, status, anchorTag);
        OpenStateChanged?.Invoke(anchorTag, true);
        _open.Show();
    }

    readonly DispatcherTimer _outsideClickWatch = new() { Interval = TimeSpan.FromMilliseconds(40) };
    readonly DispatcherTimer _refresh = new() { Interval = TimeSpan.FromMilliseconds(1500) };
    readonly SystemStatus? _status;
    readonly string _anchorTag;
    readonly double _scale;
    readonly MenuBarGlassTheme.GlassPlate _panel;
    readonly TextBlock _titleText;
    readonly Border _statsBadge;
    readonly TextBlock _statsBadgeText;
    readonly Border _volumeCard;
    readonly Border _windowsCard;
    readonly StackPanel _windows = new();
    readonly TextBlock _windowsHeader;
    readonly TextBlock _speaker;
    readonly TextBlock _volumeLabel;
    readonly TextBlock _volumePercent;
    readonly Border _track = new() { Height = 20, CornerRadius = new CornerRadius(10), VerticalAlignment = VerticalAlignment.Center };
    readonly Border _fill = new() { Height = 20, CornerRadius = new CornerRadius(10), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
    readonly Border _thumb = new() { Width = 14, Height = 14, CornerRadius = new CornerRadius(7), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
    readonly Grid _bar = new() { Height = 24, Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)), Cursor = Cursors.Hand, ClipToBounds = true };
    readonly Border _muteSwitchTrack;
    readonly Ellipse _muteSwitchKnob;
    readonly TranslateTransform _muteKnobShift = new();
    readonly List<Border> _tileCards = [];
    readonly List<Border> _tileHoverLayers = [];
    readonly List<Border> _tileBadges = [];
    readonly List<TextBlock> _tileLabels = [];
    readonly List<(Border Row, Border Hover, TextBlock App, TextBlock Title, bool Foreground)> _windowRows = [];

    MenuBarGlassSpec _spec;
    IntPtr _hwnd;
    double _level;
    bool _muted;
    bool _dragging;
    bool _closed;
    bool _settled;
    string _windowsKey = "";

    ControlPanelWindow(RECT anchor, double scale, SystemStatus? status, string anchorTag)
    {
        _scale = scale;
        _status = status;
        _anchorTag = anchorTag;
        _spec = MenuBarGlassTheme.CurrentSpec();

        Title = "Kuti Dock Denetim Merkezi";
        AutomationProperties.SetName(this, "Denetim Merkezi");
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = -32000;
        Top = -32000;

        Closed += (_, _) =>
        {
            _closed = true;
            _outsideClickWatch.Stop();
            _refresh.Stop();
            GlassInterop.SetBlur(_hwnd, false);
            if (_open == this) _open = null;
            _lastClose = Environment.TickCount64;
            OpenStateChanged?.Invoke(_anchorTag, false);
        };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) { Close(); e.Handled = true; } };

        var root = new StackPanel { Width = 316, Margin = new Thickness(14) };

        // Başlık + küçük canlı CPU/RAM hapı
        var headerRow = new DockPanel { Margin = new Thickness(2, 0, 2, 10), LastChildFill = true };
        _statsBadgeText = new TextBlock
        {
            FontFamily = MenuBarGlassTheme.Font,
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _statsBadge = new Border
        {
            CornerRadius = new CornerRadius(999),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8, 2, 8, 2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _statsBadgeText,
        };
        DockPanel.SetDock(_statsBadge, Dock.Right);
        headerRow.Children.Add(_statsBadge);

        _titleText = new TextBlock
        {
            Text = "Denetim Merkezi",
            FontFamily = MenuBarGlassTheme.Font,
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        };
        headerRow.Children.Add(_titleText);
        root.Children.Add(headerRow);

        // 2 sütunlu hızlı eylem kartları
        var grid = new UniformGrid { Columns = 2 };
        grid.Children.Add(Tile("\uE7C4", "Görev Görünümü", TaskbarFeatures.TaskView, leftCol: true));
        grid.Children.Add(Tile("\uE7F4", "Masaüstünü göster", TaskbarFeatures.ShowDesktop, leftCol: false));
        grid.Children.Add(Tile("\uEA8F", "Bildirimler", ShellFlyouts.NotificationCenter, leftCol: true));
        grid.Children.Add(Tile("\uE701", "Hızlı ayarlar", ShellFlyouts.QuickSettings, leftCol: false));
        grid.Children.Add(Tile("\uE71D", "Widget'lar", TaskbarFeatures.Widgets, leftCol: true));
        grid.Children.Add(Tile("\uE721", "Ara", TaskbarFeatures.Search, leftCol: false));
        grid.Children.Add(Tile("\uE722", "Ekran alıntısı", TaskbarFeatures.Snip, leftCol: true));
        grid.Children.Add(Tile("\uE713", "Windows Ayarları", TaskbarFeatures.Settings, leftCol: false));
        root.Children.Add(grid);

        // Ses kartı: hap şeklinde kaydırıcı + #0A84FF hap sessize alma anahtarı
        var volumeTop = new DockPanel { Margin = new Thickness(0, 0, 0, 8), LastChildFill = true };
        _speaker = new TextBlock
        {
            Text = "\uE767",
            FontFamily = MenuBarGlassTheme.Icons,
            FontSize = 15,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 7, 0),
        };
        _volumeLabel = new TextBlock
        {
            Text = "Ses",
            FontFamily = MenuBarGlassTheme.Font,
            FontSize = CoreMenuBarGlass.MenuFontSize,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _volumePercent = new TextBlock
        {
            FontFamily = MenuBarGlassTheme.Font,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 10, 0),
        };

        _muteSwitchKnob = new Ellipse
        {
            Width = 14,
            Height = 14,
            Fill = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(2, 0, 0, 0),
            RenderTransform = _muteKnobShift,
        };
        _muteSwitchTrack = new Border
        {
            Width = 34,
            Height = 18,
            CornerRadius = new CornerRadius(9),
            Child = _muteSwitchKnob,
            VerticalAlignment = VerticalAlignment.Center,
        };
        MenuBarGlassTheme.MakeAccessibleButton(_muteSwitchTrack, "Sesi kapat veya aç", ToggleMute, focusRadius: 9);
        _muteSwitchTrack.ToolTip = "Sessiz anahtarı";
        _muteSwitchTrack.MouseLeftButtonUp += (_, e) => { ToggleMute(); e.Handled = true; };

        var muteGroup = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        muteGroup.Children.Add(_volumePercent);
        muteGroup.Children.Add(_muteSwitchTrack);
        DockPanel.SetDock(muteGroup, Dock.Right);
        volumeTop.Children.Add(muteGroup);

        var speakerBtn = new Border { Background = Brushes.Transparent, Padding = new Thickness(0, 2, 4, 2) };
        speakerBtn.Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { _speaker, _volumeLabel } };
        MenuBarGlassTheme.MakeAccessibleButton(speakerBtn, "Sessize al / aç", ToggleMute, focusRadius: 8);
        speakerBtn.MouseLeftButtonUp += (_, e) => { ToggleMute(); e.Handled = true; };
        volumeTop.Children.Add(speakerBtn);

        _bar.Children.Add(_track);
        _bar.Children.Add(_fill);
        _bar.Children.Add(_thumb);
        AutomationProperties.SetName(_bar, "Ses düzeyi kaydırıcısı");
        _bar.SizeChanged += (_, _) => ApplyLevel();
        _bar.MouseLeftButtonDown += (_, e) => { _dragging = true; _bar.CaptureMouse(); SetFromMouse(e); };
        _bar.MouseMove += (_, e) => { if (_dragging) SetFromMouse(e); };
        _bar.MouseLeftButtonUp += (_, _) => { _dragging = false; _bar.ReleaseMouseCapture(); };
        _bar.MouseWheel += (_, e) => { if (AudioControl.Nudge(e.Delta) is { } v) { _level = v; ApplyLevel(); } };

        var volumeStack = new StackPanel();
        volumeStack.Children.Add(volumeTop);
        volumeStack.Children.Add(_bar);
        _volumeCard = new Border
        {
            CornerRadius = new CornerRadius(14),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 10, 12, 10),
            Margin = new Thickness(0, 4, 0, 8),
            Child = volumeStack,
        };
        root.Children.Add(_volumeCard);

        // Açık pencereler kartı
        _windowsHeader = new TextBlock
        {
            FontFamily = MenuBarGlassTheme.Font,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(4, 0, 0, 6),
        };
        var windowsStack = new StackPanel();
        windowsStack.Children.Add(_windowsHeader);
        windowsStack.Children.Add(new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            MaxHeight = 230,
            Content = _windows,
        });
        _windowsCard = new Border
        {
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8, 9, 8, 8),
            Child = windowsStack,
        };
        root.Children.Add(_windowsCard);

        _panel = new MenuBarGlassTheme.GlassPlate
        {
            Child = root,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(CoreMenuBarGlass.ControlPanelCornerRadius),
            ClipToBounds = true,
            RenderTransformOrigin = new Point(1, 0),
            RenderTransform = new ScaleTransform(
                MenuBarMotionSpec.FlyoutInitialScale(MenuBarGlassTheme.AnimationsEnabled),
                MenuBarMotionSpec.FlyoutInitialScale(MenuBarGlassTheme.AnimationsEnabled)),
        };
        Content = _panel;

        ApplyTheme();
        ReadAudio();
        UpdateStatsBadge();
        FillWindows();

        // Fiziksel pikselde hizala: çubuk düğmesinin altı, sağa hizalı
        var measured = (FrameworkElement)Content;
        measured.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double w = measured.DesiredSize.Width * scale;
        double h = measured.DesiredSize.Height * scale;
        var info = new MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFO>() };
        var mon = MonitorFromPoint(new POINT { X = (anchor.Left + anchor.Right) / 2, Y = (anchor.Top + anchor.Bottom) / 2 }, MONITOR_DEFAULTTOPRIMARY);
        var work = GetMonitorInfo(mon, ref info) ? info.rcWork : anchor;
        double x = Math.Clamp(anchor.Right - w, work.Left + 4 * scale, Math.Max(work.Left, work.Right - w - 4 * scale));
        double y = Math.Clamp(anchor.Bottom + 4 * scale, work.Top, Math.Max(work.Top, work.Bottom - h - 4 * scale));

        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            MakeToolWindow(_hwnd);
            SetWindowPos(_hwnd, IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(y), 0, 0,
                SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
            MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, CoreMenuBarGlass.ControlPanelCornerRadius, _scale, _spec, settled: false);
        };

        SizeChanged += (_, _) =>
        {
            if (_hwnd != IntPtr.Zero && !_closed)
                MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, CoreMenuBarGlass.ControlPanelCornerRadius, _scale, _spec, _settled);
        };

        Loaded += (_, _) =>
        {
            _outsideClickWatch.Start();
            _refresh.Start();
            MenuBarGlassTheme.AnimateFlyoutOpen(this, _panel, () =>
            {
                _settled = true;
                if (!_closed && _hwnd != IntPtr.Zero)
                    MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, CoreMenuBarGlass.ControlPanelCornerRadius, _scale, _spec, settled: true);
            });
        };

        _outsideClickWatch.Tick += (_, _) => CloseOnOutsideClick();
        _refresh.Tick += (_, _) =>
        {
            if (_dragging) return;
            ReadAudio();
            UpdateStatsBadge();
            FillWindows();
        };
    }

    public void ApplyTheme()
    {
        _spec = MenuBarGlassTheme.CurrentSpec();
        var fg = MenuBarGlassTheme.FrozenBrush(_spec.FgArgb);
        var fgSec = MenuBarGlassTheme.FrozenBrush(_spec.FgSecondaryArgb);
        var fgMuted = MenuBarGlassTheme.FrozenBrush(_spec.FgMutedArgb);
        var border = MenuBarGlassTheme.FrozenBrush(_spec.PopupBorderArgb);
        var tile = MenuBarGlassTheme.FrozenBrush(_spec.PopupTileFillArgb);
        var tileHover = MenuBarGlassTheme.FrozenBrush(_spec.PopupTileHoverArgb);
        var accent = MenuBarGlassTheme.FrozenBrush(_spec.AccentArgb);

        _panel.BorderBrush = border;
        _panel.RimBrush = MenuBarGlassTheme.PopupRimBrush(_spec);
        _titleText.Foreground = fg;
        _statsBadge.Background = tile;
        _statsBadge.BorderBrush = border;
        _statsBadgeText.Foreground = fgSec;

        for (int i = 0; i < _tileCards.Count; i++)
        {
            _tileCards[i].Background = tile;
            _tileCards[i].BorderBrush = border;
            _tileHoverLayers[i].Background = tileHover;
            _tileBadges[i].Background = accent;
            _tileLabels[i].Foreground = fg;
        }

        _volumeCard.Background = tile;
        _volumeCard.BorderBrush = border;
        _speaker.Foreground = _muted ? MenuBarGlassTheme.FrozenBrush(0xFFFF453Au) : fg;
        _volumeLabel.Foreground = fg;
        _volumePercent.Foreground = fgMuted;
        _track.Background = MenuBarGlassTheme.FrozenBrush(_spec.SliderTrackArgb);
        _fill.Background = accent;

        _windowsCard.Background = tile;
        _windowsCard.BorderBrush = border;
        _windowsHeader.Foreground = fgMuted;

        var rowHover = MenuBarGlassTheme.FrozenBrush(_spec.PopupRowHoverArgb);
        var rowActive = MenuBarGlassTheme.FrozenBrush(_spec.PopupRowActiveArgb);
        foreach (var (row, hover, app, title, isFg) in _windowRows)
        {
            row.Background = isFg ? rowActive : Brushes.Transparent;
            hover.Background = rowHover;
            app.Foreground = fgMuted;
            title.Foreground = fg;
        }

        SyncMuteSwitch(animate: false);
        if (_hwnd != IntPtr.Zero && !_closed)
            MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, CoreMenuBarGlass.ControlPanelCornerRadius, _scale, _spec, _settled);
    }

    Border Tile(string glyph, string label, Action action, bool leftCol)
    {
        var hover = new Border
        {
            CornerRadius = new CornerRadius(11),
            Opacity = 0,
            IsHitTestVisible = false,
        };
        var badge = new Border
        {
            Width = 28,
            Height = 28,
            CornerRadius = new CornerRadius(14),
            Margin = new Thickness(0, 0, 9, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = glyph,
                FontFamily = MenuBarGlassTheme.Icons,
                FontSize = 14,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
        var text = new TextBlock
        {
            Text = label,
            FontFamily = MenuBarGlassTheme.Font,
            FontSize = 12.5,
            FontWeight = FontWeights.Medium,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 94,
        };
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(9, 0, 8, 0),
        };
        row.Children.Add(badge);
        row.Children.Add(text);

        var grid = new Grid();
        grid.Children.Add(hover);
        grid.Children.Add(row);

        var card = new Border
        {
            Child = grid,
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            Height = 46,
            Margin = new Thickness(leftCol ? 0 : 4, 0, leftCol ? 4 : 0, 8),
            ClipToBounds = true,
        };

        void InvokeTile()
        {
            Close();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
            t.Tick += (_, _) =>
            {
                t.Stop();
                try { action(); } catch (Exception ex) { Log.Error(ex, "Control panel action"); }
            };
            t.Start();
        }

        MenuBarGlassTheme.MakeAccessibleButton(card, label, InvokeTile, focusRadius: 12);
        card.MouseEnter += (_, _) => MenuBarGlassTheme.AnimateHoverOpacity(hover, true);
        card.MouseLeave += (_, _) => MenuBarGlassTheme.AnimateHoverOpacity(hover, false);
        card.MouseLeftButtonUp += (_, e) => { e.Handled = true; InvokeTile(); };

        _tileCards.Add(card);
        _tileHoverLayers.Add(hover);
        _tileBadges.Add(badge);
        _tileLabels.Add(text);
        return card;
    }

    void ToggleMute()
    {
        AudioControl.ToggleMute();
        ReadAudio();
    }

    void ReadAudio()
    {
        if (AudioControl.Read() is not { } a)
        {
            _speaker.Text = "\uE74F";
            _volumePercent.Text = "—";
            return;
        }
        _level = a.Level;
        _muted = a.Muted;
        _speaker.Text = _muted || _level <= 0 ? "\uE74F" : "\uE767";
        _speaker.Foreground = _muted
            ? MenuBarGlassTheme.FrozenBrush(0xFFFF453Au)
            : MenuBarGlassTheme.FrozenBrush(_spec.FgArgb);
        _volumePercent.Text = _muted ? "Sessiz" : $"%{Math.Round(_level * 100):0}";
        SyncMuteSwitch(animate: IsLoaded);
        ApplyLevel();
    }

    void SyncMuteSwitch(bool animate)
    {
        // Anahtar açık (#0A84FF) = ses açık, soluk gri = sessiz
        bool soundOn = !_muted;
        _muteSwitchTrack.Background = MenuBarGlassTheme.FrozenBrush(soundOn ? _spec.SwitchOnTrackArgb : _spec.SwitchOffTrackArgb);
        double targetX = soundOn ? 16 : 0;
        int ms = animate ? MenuBarMotionSpec.EffectiveDurationMs(MenuBarMotionSpec.HoverFadeMs, MenuBarGlassTheme.AnimationsEnabled) : 0;
        if (ms <= 0)
        {
            _muteKnobShift.BeginAnimation(TranslateTransform.XProperty, null);
            _muteKnobShift.X = targetX;
        }
        else
        {
            _muteKnobShift.BeginAnimation(TranslateTransform.XProperty,
                new DoubleAnimation(targetX, TimeSpan.FromMilliseconds(ms))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                });
        }
    }

    void ApplyLevel()
    {
        double w = _bar.ActualWidth;
        if (w <= 0) return;
        double usable = Math.Max(0, w - _thumb.Width - 6);
        double ratio = Math.Clamp(_level, 0, 1);
        double x = 3 + usable * ratio;
        _thumb.Margin = new Thickness(x, 0, 0, 0);
        _fill.Width = Math.Clamp(x + _thumb.Width / 2 + 3, _track.Height, w);
        _fill.Opacity = _muted ? 0.38 : 1.0;
    }

    void SetFromMouse(MouseEventArgs e)
    {
        double usable = Math.Max(1, _bar.ActualWidth - _thumb.Width - 6);
        double v = Math.Clamp((e.GetPosition(_bar).X - 3 - _thumb.Width / 2) / usable, 0, 1);
        _level = Math.Round(v, 2);
        AudioControl.SetLevel(_level);
        if (_muted && _level > 0)
        {
            AudioControl.ToggleMute();
            _muted = false;
        }
        _volumePercent.Text = $"%{Math.Round(_level * 100):0}";
        SyncMuteSwitch(animate: false);
        ApplyLevel();
    }

    void UpdateStatsBadge()
    {
        if (_status is null)
        {
            _statsBadge.Visibility = Visibility.Collapsed;
            return;
        }
        _statsBadge.Visibility = Visibility.Visible;
        _statsBadgeText.Text = MenuBarStatsText.FormatPill(_status.CpuPercent, _status.RamPercent);
    }

    void FillWindows()
    {
        List<OpenWindow> wins;
        try { wins = OpenWindows.Enumerate(); } catch (Exception ex) { Log.Error(ex, "Open windows"); return; }
        var groups = MenuBarWindows.PrepareGroups(wins);
        var key = string.Join("|", groups.SelectMany(g => g.Windows.Select(w => $"{w.Handle}:{w.Title}:{w.Minimized}:{w.Foreground}")));
        _windowsHeader.Text = $"Açık pencereler ({wins.Count})";
        if (key == _windowsKey) return;
        _windowsKey = key;
        _windows.Children.Clear();
        _windowRows.Clear();

        var fg = MenuBarGlassTheme.FrozenBrush(_spec.FgArgb);
        var fgMuted = MenuBarGlassTheme.FrozenBrush(_spec.FgMutedArgb);
        var hoverBrush = MenuBarGlassTheme.FrozenBrush(_spec.PopupRowHoverArgb);
        var activeBrush = MenuBarGlassTheme.FrozenBrush(_spec.PopupRowActiveArgb);

        foreach (var g in groups)
        {
            foreach (var w in g.Windows)
            {
                var hoverBg = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Background = hoverBrush,
                    Opacity = 0,
                    IsHitTestVisible = false,
                };
                var appText = new TextBlock
                {
                    Text = g.AppName,
                    FontFamily = MenuBarGlassTheme.Font,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = fgMuted,
                    Width = 86,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                string label = OpenWindowList.Label(w, 34);
                var titleText = new TextBlock
                {
                    Text = label,
                    FontFamily = MenuBarGlassTheme.Font,
                    FontSize = 12.5,
                    Foreground = fg,
                    FontWeight = w.Foreground ? FontWeights.SemiBold : FontWeights.Normal,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = 172,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                var line = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(8, 5, 8, 5),
                };
                line.Children.Add(appText);
                line.Children.Add(titleText);

                var grid = new Grid();
                grid.Children.Add(hoverBg);
                grid.Children.Add(line);

                var row = new Border
                {
                    Child = grid,
                    CornerRadius = new CornerRadius(8),
                    Background = w.Foreground ? activeBrush : Brushes.Transparent,
                    ToolTip = w.Title,
                    ClipToBounds = true,
                };
                var handle = new IntPtr(w.Handle);
                void ActivateWin() { Close(); WindowActions.Activate(handle); }
                MenuBarGlassTheme.MakeAccessibleButton(row, $"{g.AppName}: {label}", ActivateWin, focusRadius: 8);
                row.MouseEnter += (_, _) => MenuBarGlassTheme.AnimateHoverOpacity(hoverBg, true);
                row.MouseLeave += (_, _) => MenuBarGlassTheme.AnimateHoverOpacity(hoverBg, false);
                row.MouseLeftButtonUp += (_, e) => { e.Handled = true; ActivateWin(); };
                _windows.Children.Add(row);
                _windowRows.Add((row, hoverBg, appText, titleText, w.Foreground));
            }
        }
        if (wins.Count == 0)
        {
            _windows.Children.Add(new TextBlock
            {
                Text = "Açık pencere yok",
                FontFamily = MenuBarGlassTheme.Font,
                FontSize = 12,
                Foreground = fgMuted,
                Margin = new Thickness(8, 4, 0, 4),
            });
        }
    }

    void CloseOnOutsideClick()
    {
        if (!_closed && MenuBarGlassTheme.ShouldCloseOnOutsideInput(_hwnd))
            Close();
    }
}
