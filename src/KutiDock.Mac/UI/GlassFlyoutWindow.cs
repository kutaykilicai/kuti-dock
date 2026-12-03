// Kuti Dock 1.7.9 (özgün kod, MIT © 2026 Kutay Kılıç): menü çubuğunun Uygulamalar, Pencereler ve uygulama menüsü için Liquid Glass açılır penceresi.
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
/// Etkinleşmeyen (focus çalmayan), 12 px sürekli köşeli, gerçek DWM akrilik + hairline kenarlı Liquid Glass açılır liste penceresi.
/// Açılışta 160 ms 0.97→1 fade+scale (ClientAreaAnimation açıksa) uygular; oturunca akrilik etkinleşir.
/// </summary>
internal sealed class GlassFlyoutWindow : Window
{
    static GlassFlyoutWindow? _open;
    static string _lastTag = "";
    static long _lastCloseTick;

    public static bool IsOpen => _open is not null;
    public static void Close_() => _open?.Close();

    public static bool WasJustClosedFor(string tag) =>
        _lastTag == tag && Environment.TickCount64 - _lastCloseTick < 280;

    readonly DispatcherTimer _outsideClickWatch = new() { Interval = TimeSpan.FromMilliseconds(40) };
    readonly MenuBarGlassSpec _spec;
    readonly MenuBarGlassTheme.GlassPlate _panel;
    readonly List<FrameworkElement> _rowElements = [];
    readonly List<Action> _rowActions = [];
    readonly string _tag;
    readonly Action? _onClosed;
    readonly double _scale;
    IntPtr _hwnd;
    bool _closed;
    bool _settled;
    int _focusedRow = -1;

    GlassFlyoutWindow(string tag, RECT anchor, double scale, bool alignRight, string title, FrameworkElement body, Action? onClosed)
    {
        _tag = tag;
        _scale = scale;
        _onClosed = onClosed;
        _spec = MenuBarGlassTheme.CurrentSpec();

        Title = title;
        AutomationProperties.SetName(this, title);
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

        _panel = new MenuBarGlassTheme.GlassPlate
        {
            Child = body,
            Background = _spec.Acrylic
                ? MenuBarGlassTheme.VerticalGradient(_spec.PopupSlideFillStops, ensureHitTest: true)
                : MenuBarGlassTheme.FrozenBrush(_spec.PopupOpaqueFillArgb),
            BorderBrush = MenuBarGlassTheme.FrozenBrush(_spec.PopupBorderArgb),
            BorderThickness = new Thickness(1),
            RimBrush = MenuBarGlassTheme.PopupRimBrush(_spec),
            CornerRadius = new CornerRadius(CoreMenuBarGlass.FlyoutCornerRadius),
            ClipToBounds = true,
            RenderTransformOrigin = new Point(alignRight ? 1 : 0, 0),
            RenderTransform = new ScaleTransform(
                MenuBarMotionSpec.FlyoutInitialScale(MenuBarGlassTheme.AnimationsEnabled),
                MenuBarMotionSpec.FlyoutInitialScale(MenuBarGlassTheme.AnimationsEnabled)),
        };
        Content = _panel;

        var measured = (FrameworkElement)Content;
        measured.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double w = measured.DesiredSize.Width * scale;
        double h = measured.DesiredSize.Height * scale;

        var info = new MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFO>() };
        var mon = MonitorFromPoint(new POINT { X = (anchor.Left + anchor.Right) / 2, Y = (anchor.Top + anchor.Bottom) / 2 }, MONITOR_DEFAULTTOPRIMARY);
        var work = GetMonitorInfo(mon, ref info) ? info.rcWork : anchor;
        double x = alignRight ? anchor.Right - w : anchor.Left;
        x = Math.Clamp(x, work.Left + 4 * scale, Math.Max(work.Left, work.Right - w - 4 * scale));
        double y = anchor.Bottom + 4 * scale;
        y = Math.Clamp(y, work.Top, Math.Max(work.Top, work.Bottom - h - 4 * scale));

        Closed += (_, _) =>
        {
            _closed = true;
            _outsideClickWatch.Stop();
            GlassInterop.SetBlur(_hwnd, false);
            if (_open == this) _open = null;
            _lastTag = _tag;
            _lastCloseTick = Environment.TickCount64;
            _onClosed?.Invoke();
        };

        KeyDown += OnFlyoutKeyDown;

        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            MakeToolWindow(_hwnd);
            SetWindowPos(_hwnd, IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(y), 0, 0,
                SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
            MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, CoreMenuBarGlass.FlyoutCornerRadius, _scale, _spec, settled: false);
        };

        SizeChanged += (_, _) =>
        {
            if (_hwnd != IntPtr.Zero && !_closed)
                MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, CoreMenuBarGlass.FlyoutCornerRadius, _scale, _spec, _settled);
        };

        Loaded += (_, _) =>
        {
            _outsideClickWatch.Start();
            MenuBarGlassTheme.AnimateFlyoutOpen(this, _panel, () =>
            {
                _settled = true;
                if (!_closed && _hwnd != IntPtr.Zero)
                    MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, CoreMenuBarGlass.FlyoutCornerRadius, _scale, _spec, settled: true);
            });
        };

        _outsideClickWatch.Tick += (_, _) => CloseOnOutsideClick();
    }

    // ───────────────────────── Public entry points ─────────────────────────

    public static bool ShowApps(
        string tag,
        RECT anchor,
        double scale,
        IReadOnlyList<MenuAppEntry> apps,
        Func<string?, ImageSource?> iconLookup,
        Action<MenuAppEntry> onLaunch,
        Action onOpenStart,
        Action? onClosed = null)
    {
        if (ToggleExisting(tag)) return false;
        ControlPanelWindow.Close_();

        var spec = MenuBarGlassTheme.CurrentSpec();
        var outer = new StackPanel { Width = 280, Margin = new Thickness(8, 8, 8, 8) };
        outer.Children.Add(HeaderRow("Uygulamalar", apps.Count > 0 ? $"{apps.Count} öğe" : "", spec));

        var list = new StackPanel();
        GlassFlyoutWindow? win = null;

        if (apps.Count == 0)
        {
            list.Children.Add(EmptyRow("Sabitlenmiş uygulama bulunamadı", spec));
        }
        else
        {
            foreach (var app in apps)
            {
                var entry = app;
                var icon = iconLookup(entry.Target);
                var rowContent = new DockPanel { LastChildFill = true };
                if (entry.Running)
                {
                    var dot = new Ellipse
                    {
                        Width = 6, Height = 6,
                        Fill = MenuBarGlassTheme.FrozenBrush(spec.AccentArgb),
                        Margin = new Thickness(6, 0, 2, 0),
                        VerticalAlignment = VerticalAlignment.Center,
                    };
                    DockPanel.SetDock(dot, Dock.Right);
                    rowContent.Children.Add(dot);
                }
                UIElement visual = icon is not null
                    ? new Image { Source = icon, Width = 18, Height = 18, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center }
                    : new TextBlock { Text = "\uE71D", FontFamily = MenuBarGlassTheme.Icons, FontSize = 15, Foreground = MenuBarGlassTheme.FrozenBrush(spec.AccentArgb), Width = 18, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
                if (visual is Image img) RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                DockPanel.SetDock(visual, Dock.Left);
                rowContent.Children.Add(visual);
                rowContent.Children.Add(new TextBlock
                {
                    Text = entry.Name,
                    FontFamily = MenuBarGlassTheme.Font,
                    FontSize = CoreMenuBarGlass.MenuFontSize,
                    FontWeight = entry.Running ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = MenuBarGlassTheme.FrozenBrush(spec.FgArgb),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center,
                });

                var row = MakeRow(rowContent, entry.Name, spec, isActive: false, () =>
                {
                    win?.Close();
                    onLaunch(entry);
                });
                list.Children.Add(row);
            }
        }

        outer.Children.Add(new ScrollViewer
        {
            Content = list,
            MaxHeight = 400,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        });
        outer.Children.Add(Divider(spec));

        var startRow = MakeSimpleActionRow("\uE71D", "Başlat menüsünü aç", "Win", spec, isDestructive: false, () =>
        {
            win?.Close();
            onOpenStart();
        });
        outer.Children.Add(startRow);

        win = new GlassFlyoutWindow(tag, anchor, scale, alignRight: false, "Uygulamalar", outer, onClosed);
        win.CollectRows(outer);
        _open = win;
        win.Show();
        return true;
    }

    public static bool ShowWindows(
        string tag,
        RECT anchor,
        double scale,
        IReadOnlyList<WindowGroup> groups,
        Func<OpenWindow, ImageSource?> iconLookup,
        Action<IntPtr> onActivate,
        Action onTaskView,
        Action onShowDesktop,
        bool alignRight = false,
        Action? onClosed = null)
    {
        if (ToggleExisting(tag)) return false;
        ControlPanelWindow.Close_();

        var spec = MenuBarGlassTheme.CurrentSpec();
        int total = groups.Sum(g => g.Windows.Count);
        var outer = new StackPanel { Width = 324, Margin = new Thickness(8, 8, 8, 8) };
        outer.Children.Add(HeaderRow("Açık pencereler", total > 0 ? total.ToString() : "", spec));

        var list = new StackPanel();
        GlassFlyoutWindow? win = null;

        if (total == 0)
        {
            list.Children.Add(EmptyRow("Açık pencere yok", spec));
        }
        else
        {
            foreach (var group in groups)
            {
                if (groups.Count > 1)
                {
                    list.Children.Add(new TextBlock
                    {
                        Text = group.AppName,
                        FontFamily = MenuBarGlassTheme.Font,
                        FontSize = 11.5,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = MenuBarGlassTheme.FrozenBrush(spec.FgMutedArgb),
                        Margin = new Thickness(8, 6, 8, 2),
                        TextTrimming = TextTrimming.CharacterEllipsis,
                    });
                }
                foreach (var w in group.Windows)
                {
                    var winItem = w;
                    var handle = new IntPtr(winItem.Handle);
                    var icon = iconLookup(winItem);

                    var rowContent = new DockPanel { LastChildFill = true };
                    if (winItem.Foreground)
                    {
                        var dot = new Ellipse
                        {
                            Width = 6, Height = 6,
                            Fill = MenuBarGlassTheme.FrozenBrush(spec.AccentArgb),
                            Margin = new Thickness(6, 0, 2, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                        };
                        DockPanel.SetDock(dot, Dock.Right);
                        rowContent.Children.Add(dot);
                    }

                    UIElement visual = icon is not null
                        ? new Image { Source = icon, Width = 16, Height = 16, Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center }
                        : new TextBlock { Text = "\uE737", FontFamily = MenuBarGlassTheme.Icons, FontSize = 14, Foreground = MenuBarGlassTheme.FrozenBrush(spec.FgSecondaryArgb), Width = 16, Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center };
                    if (visual is Image img) RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                    DockPanel.SetDock(visual, Dock.Left);
                    rowContent.Children.Add(visual);

                    string label = OpenWindowList.Label(winItem, 44);
                    rowContent.Children.Add(new TextBlock
                    {
                        Text = label,
                        FontFamily = MenuBarGlassTheme.Font,
                        FontSize = CoreMenuBarGlass.MenuFontSize,
                        FontWeight = winItem.Foreground ? FontWeights.SemiBold : FontWeights.Normal,
                        Foreground = MenuBarGlassTheme.FrozenBrush(winItem.Minimized ? spec.FgMutedArgb : spec.FgArgb),
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        VerticalAlignment = VerticalAlignment.Center,
                    });

                    var row = MakeRow(rowContent, $"{group.AppName}: {label}", spec, winItem.Foreground, () =>
                    {
                        win?.Close();
                        onActivate(handle);
                    });
                    row.ToolTip = winItem.Title;
                    list.Children.Add(row);
                }
            }
        }

        outer.Children.Add(new ScrollViewer
        {
            Content = list,
            MaxHeight = 410,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        });
        outer.Children.Add(Divider(spec));
        outer.Children.Add(MakeSimpleActionRow("\uE7C4", "Görev Görünümü", "Win+Tab", spec, false, () =>
        {
            win?.Close();
            onTaskView();
        }));
        outer.Children.Add(MakeSimpleActionRow("\uE7F4", "Masaüstünü göster", "Win+D", spec, false, () =>
        {
            win?.Close();
            onShowDesktop();
        }));

        win = new GlassFlyoutWindow(tag, anchor, scale, alignRight, "Pencereler", outer, onClosed);
        win.CollectRows(outer);
        _open = win;
        win.Show();
        return true;
    }

    public static bool ShowAppWindowMenu(
        string tag,
        RECT anchor,
        double scale,
        string appName,
        IReadOnlyList<MenuBarWindowActionItem> items,
        Action<MenuBarWindowActionItem> onSelect,
        Action? onClosed = null)
    {
        if (ToggleExisting(tag)) return false;
        ControlPanelWindow.Close_();

        var spec = MenuBarGlassTheme.CurrentSpec();
        var outer = new StackPanel { Width = 264, Margin = new Thickness(8, 8, 8, 8) };
        outer.Children.Add(HeaderRow(appName, "", spec));

        GlassFlyoutWindow? win = null;
        foreach (var item in items)
        {
            if (item.IsSeparator)
            {
                outer.Children.Add(Divider(spec));
                continue;
            }
            var captured = item;
            string glyph = item.Kind switch
            {
                MenuBarWindowActionKind.Minimize => "\uE921",
                MenuBarWindowActionKind.ToggleMaximize => "\uE922",
                MenuBarWindowActionKind.SnapLeft => "\uE973",
                MenuBarWindowActionKind.SnapRight => "\uE974",
                MenuBarWindowActionKind.CloseWindow => "\uE8BB",
                MenuBarWindowActionKind.About => "\uE946",
                MenuBarWindowActionKind.RevealLocation => "\uE8DA",
                MenuBarWindowActionKind.HideAllAppWindows => "\uE73B",
                MenuBarWindowActionKind.HideOthers => "\uE8A1",
                MenuBarWindowActionKind.QuitApp => "\uE7E8",
                MenuBarWindowActionKind.OpenExplorer => "\uE8B7",
                MenuBarWindowActionKind.OpenFolder => "\uE838",
                MenuBarWindowActionKind.OpenTaskManager => "\uE9D9",
                _ => "\uE713",
            };
            outer.Children.Add(MakeSimpleActionRow(glyph, captured.Text, captured.Shortcut, spec, captured.IsDestructive, () =>
            {
                win?.Close();
                onSelect(captured);
            }));
        }

        win = new GlassFlyoutWindow(tag, anchor, scale, alignRight: false, $"{appName} pencere menüsü", outer, onClosed);
        win.CollectRows(outer);
        _open = win;
        win.Show();
        return true;
    }

    // ───────────────────────── Helpers ─────────────────────────

    static bool ToggleExisting(string tag)
    {
        if (_open is not null)
        {
            bool same = _open._tag == tag;
            _open.Close();
            if (same) return true;
        }
        return WasJustClosedFor(tag);
    }

    static DockPanel HeaderRow(string title, string countText, MenuBarGlassSpec spec)
    {
        var row = new DockPanel { Margin = new Thickness(8, 2, 8, 6), LastChildFill = true };
        if (!string.IsNullOrEmpty(countText))
        {
            var badge = new TextBlock
            {
                Text = countText,
                FontFamily = MenuBarGlassTheme.Font,
                FontSize = 11.5,
                Foreground = MenuBarGlassTheme.FrozenBrush(spec.FgMutedArgb),
                VerticalAlignment = VerticalAlignment.Center,
            };
            DockPanel.SetDock(badge, Dock.Right);
            row.Children.Add(badge);
        }
        row.Children.Add(new TextBlock
        {
            Text = title,
            FontFamily = MenuBarGlassTheme.Font,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = MenuBarGlassTheme.FrozenBrush(spec.FgArgb),
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        });
        return row;
    }

    static Border Divider(MenuBarGlassSpec spec) => new()
    {
        Height = 1,
        Margin = new Thickness(6, 5, 6, 5),
        Background = MenuBarGlassTheme.FrozenBrush(spec.PopupBorderArgb),
    };

    static TextBlock EmptyRow(string text, MenuBarGlassSpec spec) => new()
    {
        Text = text,
        FontFamily = MenuBarGlassTheme.Font,
        FontSize = 12.5,
        Foreground = MenuBarGlassTheme.FrozenBrush(spec.FgMutedArgb),
        Margin = new Thickness(10, 8, 10, 8),
    };

    static Border MakeSimpleActionRow(string glyph, string text, string? shortcut, MenuBarGlassSpec spec, bool isDestructive, Action onClick)
    {
        var rowContent = new DockPanel { LastChildFill = true };
        var icon = new TextBlock
        {
            Text = glyph,
            FontFamily = MenuBarGlassTheme.Icons,
            FontSize = 13.5,
            Foreground = MenuBarGlassTheme.FrozenBrush(isDestructive ? 0xFFFF453Au : spec.FgSecondaryArgb),
            Width = 22,
            VerticalAlignment = VerticalAlignment.Center,
        };
        DockPanel.SetDock(icon, Dock.Left);
        rowContent.Children.Add(icon);
        if (!string.IsNullOrEmpty(shortcut))
        {
            var sc = new TextBlock
            {
                Text = shortcut,
                FontFamily = MenuBarGlassTheme.Font,
                FontSize = 11.5,
                Foreground = MenuBarGlassTheme.FrozenBrush(spec.FgMutedArgb),
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            DockPanel.SetDock(sc, Dock.Right);
            rowContent.Children.Add(sc);
        }
        rowContent.Children.Add(new TextBlock
        {
            Text = text,
            FontFamily = MenuBarGlassTheme.Font,
            FontSize = CoreMenuBarGlass.MenuFontSize,
            Foreground = MenuBarGlassTheme.FrozenBrush(isDestructive ? 0xFFFF6961u : spec.FgArgb),
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        });
        return MakeRow(rowContent, text, spec, isActive: false, onClick);
    }

    static Border MakeRow(UIElement content, string automationName, MenuBarGlassSpec spec, bool isActive, Action onClick)
    {
        var hoverBg = new Border
        {
            CornerRadius = new CornerRadius(8),
            Background = MenuBarGlassTheme.FrozenBrush(spec.PopupRowHoverArgb),
            Opacity = 0,
            IsHitTestVisible = false,
        };
        var body = new Border
        {
            Padding = new Thickness(9, 6, 9, 6),
            Child = content,
        };
        var grid = new Grid();
        grid.Children.Add(hoverBg);
        grid.Children.Add(body);

        var row = new Border
        {
            CornerRadius = new CornerRadius(8),
            Background = isActive ? MenuBarGlassTheme.FrozenBrush(spec.PopupRowActiveArgb) : Brushes.Transparent,
            Child = grid,
            Tag = onClick,
        };
        MenuBarGlassTheme.MakeAccessibleButton(row, automationName, onClick, focusRadius: 8);
        row.MouseEnter += (_, _) => MenuBarGlassTheme.AnimateHoverOpacity(hoverBg, true);
        row.MouseLeave += (_, _) => MenuBarGlassTheme.AnimateHoverOpacity(hoverBg, false);
        row.MouseLeftButtonUp += (_, e) => { e.Handled = true; onClick(); };
        return row;
    }

    void CollectRows(DependencyObject root)
    {
        int n = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < n; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is Border b && b.Tag is Action act)
            {
                _rowElements.Add(b);
                _rowActions.Add(act);
            }
            else
            {
                CollectRows(child);
            }
        }
    }

    void OnFlyoutKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
            return;
        }
        if (_rowElements.Count == 0) return;
        if (e.Key == Key.Down)
        {
            _focusedRow = (_focusedRow + 1) % _rowElements.Count;
            _rowElements[_focusedRow].Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Up)
        {
            _focusedRow = _focusedRow <= 0 ? _rowElements.Count - 1 : _focusedRow - 1;
            _rowElements[_focusedRow].Focus();
            e.Handled = true;
        }
    }

    void CloseOnOutsideClick()
    {
        if (!_closed && MenuBarGlassTheme.ShouldCloseOnOutsideInput(_hwnd))
            Close();
    }
}
