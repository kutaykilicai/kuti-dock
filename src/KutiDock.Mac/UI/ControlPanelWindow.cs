// Kuti Dock 1.7.0 (özgün kod, MIT © 2026 Kutay Kılıç): menü çubuğunun "Denetim Merkezi" yan paneli.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;
using static KutiDock.Mac.Interop.NativeMethods;

namespace KutiDock.Mac.UI;

/// <summary>
/// Windows görev çubuğunda olup dock'ta bulunmayan özellikleri tek sade yan panelde toplar (Apple HIG: sade araç çubuğu +
/// yan panel, 12 px köşe, Segoe UI Variable, #0A84FF vurgu, hafif animasyon): Görev Görünümü, Masaüstünü göster,
/// Bildirimler, Hızlı ayarlar, Widget'lar, Ara, Ekran alıntısı, Ayarlar; ses kaydırıcısı ve açık pencereler listesi.
/// Etkinleşmeyen bir pencere: odak uygulamada kalır; dışarı tıklayınca kapanır.
/// </summary>
internal sealed class ControlPanelWindow : Window
{
    static ControlPanelWindow? _open;
    static long _lastClose;
    public static bool IsOpen => _open is not null;
    public static void Close_() { _open?.Close(); }

    /// <summary>Çubuktaki düğmenin ekran dikdörtgeninin (piksel) altında açar; açıksa kapatır.</summary>
    public static void Toggle(RECT anchor, double scale)
    {
        if (_open is not null) { _open.Close(); return; }
        if (Environment.TickCount64 - _lastClose < 300) return; // düğmeye basış paneli az önce kapattı (dışarı tık), yeniden açma
        _open = new ControlPanelWindow(anchor, scale);
        _open.Show();
    }

    readonly DispatcherTimer _outsideClickWatch = new() { Interval = TimeSpan.FromMilliseconds(40) };
    readonly StackPanel _windows = new();
    readonly TextBlock _windowsHeader;
    readonly Border _fill = new() { CornerRadius = new CornerRadius(3), Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Left };
    readonly Grid _bar = new() { Height = 22, Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)), Cursor = Cursors.Hand };
    readonly Ellipse _thumb = new() { Width = 18, Height = 18, Fill = Brushes.White, Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 4, ShadowDepth = 1, Opacity = 0.35 } };
    readonly TextBlock _speaker;
    readonly DispatcherTimer _refresh = new() { Interval = TimeSpan.FromMilliseconds(1500) };
    IntPtr _hwnd;
    double _level; bool _muted, _dragging, _closed;
    readonly bool _dark = Theme.IsDark;
    readonly Brush _text, _subtle, _tile, _tileHover, _line, _accent = new SolidColorBrush(Color.FromRgb(0x0A, 0x84, 0xFF));
    readonly FontFamily _font = new("Segoe UI Variable Text, Segoe UI");
    readonly FontFamily _icons = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    ControlPanelWindow(RECT anchor, double scale)
    {
        _text = Frozen(_dark ? "#F5F5F7" : "#1D1D1F");
        _subtle = Frozen(_dark ? "#B4B4B8" : "#5C5C60");
        _tile = Frozen(_dark ? "#26FFFFFF" : "#0F000000");
        _tileHover = Frozen(_dark ? "#3DFFFFFF" : "#1F000000");
        _line = Frozen(_dark ? "#33FFFFFF" : "#1F000000");
        Title = "Kuti Dock Denetim Merkezi";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = -32000; Top = -32000;
        Closed += (_, _) => { _closed = true; _outsideClickWatch.Stop(); _refresh.Stop(); if (_open == this) _open = null; _lastClose = Environment.TickCount64; };

        var root = new StackPanel { Width = 304, Margin = new Thickness(14) };
        root.Children.Add(new TextBlock { Text = "Denetim Merkezi", FontFamily = _font, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = _text, Margin = new Thickness(2, 0, 0, 10) });

        var grid = new UniformGrid { Columns = 2 };
        grid.Children.Add(Tile("\uE7C4", "Görev Görünümü", TaskbarFeatures.TaskView));
        grid.Children.Add(Tile("\uE7F4", "Masaüstünü göster", TaskbarFeatures.ShowDesktop));
        grid.Children.Add(Tile("\uEA8F", "Bildirimler", ShellFlyouts.NotificationCenter));
        grid.Children.Add(Tile("\uE701", "Hızlı ayarlar", ShellFlyouts.QuickSettings));
        grid.Children.Add(Tile("\uE71D", "Widget'lar", TaskbarFeatures.Widgets));
        grid.Children.Add(Tile("\uE721", "Ara", TaskbarFeatures.Search));
        grid.Children.Add(Tile("\uE722", "Ekran alıntısı", TaskbarFeatures.Snip));
        grid.Children.Add(Tile("\uE713", "Windows Ayarları", TaskbarFeatures.Settings));
        root.Children.Add(grid);

        // Ses
        _speaker = new TextBlock { Text = "\uE767", FontFamily = _icons, FontSize = 17, Foreground = _text, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand, Width = 28, Margin = new Thickness(0, 0, 8, 0), ToolTip = "Sessize al / aç" };
        _speaker.MouseLeftButtonUp += (_, _) => { AudioControl.ToggleMute(); ReadAudio(); };
        var track = new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = _tile, VerticalAlignment = VerticalAlignment.Center };
        _fill.Background = _accent; _fill.Height = 6; _fill.VerticalAlignment = VerticalAlignment.Center;
        _thumb.HorizontalAlignment = HorizontalAlignment.Left; _thumb.VerticalAlignment = VerticalAlignment.Center;
        _bar.Children.Add(track); _bar.Children.Add(_fill); _bar.Children.Add(_thumb);
        _bar.SizeChanged += (_, _) => ApplyLevel();
        _bar.MouseLeftButtonDown += (_, e) => { _dragging = true; _bar.CaptureMouse(); SetFromMouse(e); };
        _bar.MouseMove += (_, e) => { if (_dragging) SetFromMouse(e); };
        _bar.MouseLeftButtonUp += (_, _) => { _dragging = false; _bar.ReleaseMouseCapture(); };
        _bar.MouseWheel += (_, e) => { if (AudioControl.Nudge(e.Delta) is { } v) { _level = v; ApplyLevel(); } };
        var volumeRow = new DockPanel { Margin = new Thickness(2, 12, 2, 4), LastChildFill = true };
        DockPanel.SetDock(_speaker, Dock.Left);
        volumeRow.Children.Add(_speaker); volumeRow.Children.Add(_bar);
        root.Children.Add(volumeRow);

        // Açık pencereler
        _windowsHeader = new TextBlock { FontFamily = _font, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = _subtle, Margin = new Thickness(2, 12, 0, 4) };
        root.Children.Add(_windowsHeader);
        root.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 250, Content = _windows });

        var panel = new Border
        {
            Child = root,
            Background = Frozen(_dark ? "#F2262628" : "#F7F6F6F8"),
            BorderBrush = _line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12),
            Margin = new Thickness(14),
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 24, ShadowDepth = 4, Opacity = _dark ? 0.55 : 0.25, Direction = 270 },
            RenderTransformOrigin = new Point(1, 0),
            RenderTransform = new ScaleTransform(0.96, 0.96),
        };
        Content = panel;
        ReadAudio();
        FillWindows();

        // Yerleşim fiziksel pikselde (başka ölçekli monitörde WPF birimleri yanlış olur): çubuk düğmesinin altı, sağa hizalı
        var measured = (FrameworkElement)Content;
        measured.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double w = measured.DesiredSize.Width * scale, h = measured.DesiredSize.Height * scale;
        var info = new MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFO>() };
        var mon = MonitorFromPoint(new POINT { X = (anchor.Left + anchor.Right) / 2, Y = (anchor.Top + anchor.Bottom) / 2 }, MONITOR_DEFAULTTOPRIMARY);
        var work = GetMonitorInfo(mon, ref info) ? info.rcWork : anchor;
        double x = Math.Clamp(anchor.Right - w + 14 * scale, work.Left, Math.Max(work.Left, work.Right - w));
        double y = anchor.Bottom - 8 * scale;
        y = Math.Clamp(y, work.Top - 8 * scale, Math.Max(work.Top, work.Bottom - h));
        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            MakeToolWindow(_hwnd);
            SetWindowPos(_hwnd, IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(y), 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
        };
        Loaded += (_, _) =>
        {
            _outsideClickWatch.Start();
            _refresh.Start();
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            Opacity = 0;
            BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
            var scaleT = (ScaleTransform)panel.RenderTransform;
            scaleT.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(170)) { EasingFunction = ease });
            scaleT.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(170)) { EasingFunction = ease });
        };
        _outsideClickWatch.Tick += (_, _) => CloseOnOutsideClick();
        _refresh.Tick += (_, _) => { if (!_dragging) { ReadAudio(); FillWindows(); } };
    }

    // ───────────── Parçalar ─────────────

    Border Tile(string glyph, string label, Action action)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(new TextBlock { Text = glyph, FontFamily = _icons, FontSize = 17, Foreground = _accent, Width = 26, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(new TextBlock { Text = label, FontFamily = _font, FontSize = 12.5, Foreground = _text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 100 });
        var b = new Border { Child = row, Background = _tile, CornerRadius = new CornerRadius(12), Padding = new Thickness(11, 0, 8, 0), Height = 46, Margin = new Thickness(0, 0, 8, 8), Cursor = Cursors.Hand };
        b.MouseEnter += (_, _) => b.Background = _tileHover;
        b.MouseLeave += (_, _) => b.Background = _tile;
        b.MouseLeftButtonUp += (_, _) =>
        {
            Close();
            // panel kapanıp odak uygulamaya dönsün, sonra Windows'un kendi paneli açılsın
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
            t.Tick += (_, _) => { t.Stop(); try { action(); } catch (Exception ex) { Log.Error(ex, "Control panel action"); } };
            t.Start();
        };
        return b;
    }

    void ReadAudio()
    {
        if (AudioControl.Read() is not { } a) { _speaker.Text = "\uE74F"; return; }
        _level = a.Level; _muted = a.Muted;
        _speaker.Text = _muted || _level <= 0 ? "\uE74F" : "\uE767";
        ApplyLevel();
    }

    void ApplyLevel()
    {
        double usable = Math.Max(0, _bar.ActualWidth - _thumb.Width);
        double x = usable * Math.Clamp(_level, 0, 1);
        _thumb.Margin = new Thickness(x, 0, 0, 0);
        _fill.Width = x + _thumb.Width / 2;
        _fill.Opacity = _muted ? 0.35 : 1;
    }

    void SetFromMouse(MouseEventArgs e)
    {
        double usable = Math.Max(1, _bar.ActualWidth - _thumb.Width);
        double v = Math.Clamp((e.GetPosition(_bar).X - _thumb.Width / 2) / usable, 0, 1);
        _level = Math.Round(v, 2);
        AudioControl.SetLevel(_level);
        if (_muted && _level > 0) { AudioControl.ToggleMute(); _muted = false; }
        ApplyLevel();
    }

    string _windowsKey = "";

    void FillWindows()
    {
        List<OpenWindow> wins;
        try { wins = OpenWindows.Enumerate(); } catch (Exception ex) { Log.Error(ex, "Open windows"); return; }
        var groups = OpenWindowList.Group(wins);
        // Aynı liste: yeniden kurma (tıklama sırasında satır kaymasın)
        var key = string.Join("|", groups.SelectMany(g => g.Windows.Select(w => $"{w.Handle}:{w.Title}:{w.Minimized}:{w.Foreground}")));
        _windowsHeader.Text = $"Açık pencereler ({wins.Count})";
        if (key == _windowsKey) return;
        _windowsKey = key;
        _windows.Children.Clear();
        foreach (var g in groups)
        {
            foreach (var w in g.Windows)
            {
                var line = new StackPanel { Orientation = Orientation.Horizontal };
                line.Children.Add(new TextBlock { Text = g.AppName, FontFamily = _font, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = _subtle, Width = 92, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
                line.Children.Add(new TextBlock { Text = OpenWindowList.Label(w, 34), FontFamily = _font, FontSize = 12.5, Foreground = _text, FontWeight = w.Foreground ? FontWeights.SemiBold : FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 170, VerticalAlignment = VerticalAlignment.Center });
                var row = new Border { Child = line, Padding = new Thickness(8, 5, 8, 5), CornerRadius = new CornerRadius(8), Background = w.Foreground ? _tile : Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = w.Title };
                var handle = new IntPtr(w.Handle);
                row.MouseEnter += (_, _) => row.Background = _tileHover;
                row.MouseLeave += (_, _) => row.Background = w.Foreground ? _tile : Brushes.Transparent;
                row.MouseLeftButtonUp += (_, _) => { Close(); WindowActions.Activate(handle); };
                _windows.Children.Add(row);
            }
        }
        if (wins.Count == 0) _windows.Children.Add(new TextBlock { Text = "Açık pencere yok", FontFamily = _font, FontSize = 12, Foreground = _subtle, Margin = new Thickness(8, 4, 0, 4) });
    }

    void CloseOnOutsideClick()
    {
        if (_closed || _hwnd == IntPtr.Zero) return;
        bool down = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0 || (GetAsyncKeyState(VK_RBUTTON) & 0x8000) != 0 || (GetAsyncKeyState(VK_MBUTTON) & 0x8000) != 0;
        if (!down || !GetCursorPos(out var p) || !GetWindowRect(_hwnd, out var r)) return;
        if (p.X >= r.Left && p.X <= r.Right && p.Y >= r.Top && p.Y <= r.Bottom) return;
        Close();
    }

    static SolidColorBrush Frozen(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }
}

/// <summary>Görev Görünümü düğmesine sağ tık: açık pencerelerin uygulamaya göre listesi (görev çubuğu penceresi seçici gibi).</summary>
internal static class OpenWindowsMenu
{
    public static void Show(FrameworkElement anchor)
    {
        var menu = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.Bottom };
        List<OpenWindow> wins;
        try { wins = OpenWindows.Enumerate(); } catch (Exception ex) { Log.Error(ex, "Open windows menu"); return; }
        foreach (var g in OpenWindowList.Group(wins))
        {
            menu.Items.Add(new MenuItem { Header = g.AppName.Replace("_", "__"), IsEnabled = false, FontSize = 11 });
            foreach (var w in g.Windows)
            {
                var item = new MenuItem { Header = OpenWindowList.Label(w).Replace("_", "__"), IsChecked = w.Foreground };
                var handle = new IntPtr(w.Handle);
                item.Click += (_, _) => WindowActions.Activate(handle);
                menu.Items.Add(item);
            }
        }
        if (menu.Items.Count == 0) menu.Items.Add(new MenuItem { Header = "Açık pencere yok", IsEnabled = false });
        menu.Items.Add(new Separator());
        var view = new MenuItem { Header = "Görev Görünümü" };
        view.Click += (_, _) => TaskbarFeatures.TaskView();
        menu.Items.Add(view);
        var desk = new MenuItem { Header = "Masaüstünü göster" };
        desk.Click += (_, _) => TaskbarFeatures.ShowDesktop();
        menu.Items.Add(desk);
        AppMenus.Decorate?.Invoke(menu);
        menu.IsOpen = true;
    }
}
