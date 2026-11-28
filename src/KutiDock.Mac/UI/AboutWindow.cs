// Kuti Dock 1.7.0 (özgün kod, MIT © 2026 Kutay Kılıç): "Uygulama hakkında" penceresi (Apple HIG: sade kart, 12 px köşe).
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using KutiDock.Core;
using KutiDock.Mac.Core;

namespace KutiDock.Mac.UI;

/// <summary>
/// Üstteki menü çubuğunda uygulama adı menüsünden "… hakkında…": adı, sürümü, yayıncısı, konumu; "Dosya konumunu göster"
/// düğmesiyle Gezgin'de seçili açar. Konum okunamıyorsa (korumalı süreç, Mağaza uygulaması) nedenini yazar.
/// </summary>
internal sealed class AboutWindow : Window
{
    static AboutWindow? _open;

    public static void Show(AboutInfo info, string? note = null)
    {
        _open?.Close();
        _open = new AboutWindow(info, note);
        _open.Show();
        _open.Activate();
    }

    AboutWindow(AboutInfo info, string? note)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Title = $"{info.Name} hakkında";
        Closed += (_, _) => { if (_open == this) _open = null; };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };

        bool dark = Theme.IsDark;
        var text = Brush(dark ? "#F5F5F7" : "#1D1D1F");
        var subtle = Brush(dark ? "#B4B4B8" : "#5C5C60");
        var card = Brush(dark ? "#F2262628" : "#F7F6F6F8");
        var line = Brush(dark ? "#33FFFFFF" : "#1F000000");
        var accent = Brush("#0A84FF");
        var font = new FontFamily("Segoe UI Variable Text, Segoe UI");

        var stack = new StackPanel { Margin = new Thickness(22, 20, 22, 18), MinWidth = 360, MaxWidth = 520 };
        stack.Children.Add(new TextBlock { Text = info.Name, FontFamily = font, FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = text, TextWrapping = TextWrapping.Wrap });
        if (!string.IsNullOrWhiteSpace(info.Version))
            stack.Children.Add(new TextBlock { Text = "Sürüm " + info.Version, FontFamily = font, FontSize = 13, Foreground = subtle, Margin = new Thickness(0, 2, 0, 12) });
        else stack.Children.Add(new Border { Height = 12 });

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        int row = 0;
        foreach (var (label, value) in info.Lines().Where(l => l.Label != "Sürüm"))
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var k = new TextBlock { Text = label, FontFamily = font, FontSize = 12, Foreground = subtle, Margin = new Thickness(0, 3, 14, 3), VerticalAlignment = VerticalAlignment.Top };
            var v = new TextBlock { Text = value, FontFamily = font, FontSize = 12, Foreground = text, Margin = new Thickness(0, 3, 0, 3), TextWrapping = TextWrapping.Wrap };
            Grid.SetRow(k, row); Grid.SetRow(v, row); Grid.SetColumn(v, 1);
            grid.Children.Add(k); grid.Children.Add(v);
            row++;
        }
        stack.Children.Add(grid);

        bool canReveal = info.CanReveal(p => File.Exists(p) || Directory.Exists(p));
        var why = note ?? info.WhyNoLocation(p => File.Exists(p) || Directory.Exists(p));
        if (why is not null)
            stack.Children.Add(new TextBlock { Text = why, FontFamily = font, FontSize = 12, Foreground = subtle, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) });

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        if (canReveal)
        {
            var reveal = PillButton("Dosya konumunu göster", accent, Brushes.White, font, primary: true);
            reveal.MouseLeftButtonUp += (_, _) => { MenuCommands.Reveal(info.ExePath); Close(); };
            buttons.Children.Add(reveal);
        }
        var close = PillButton("Kapat", Brush(dark ? "#33FFFFFF" : "#14000000"), text, font, primary: false);
        close.Margin = new Thickness(canReveal ? 8 : 0, 0, 0, 0);
        close.MouseLeftButtonUp += (_, _) => Close();
        buttons.Children.Add(close);
        stack.Children.Add(buttons);

        var border = new Border
        {
            Child = stack,
            Background = card,
            BorderBrush = line,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Margin = new Thickness(18),
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 24, ShadowDepth = 4, Opacity = dark ? 0.55 : 0.25, Direction = 270 },
        };
        MouseLeftButtonDown += (_, e) => { if (!OnButton(e.OriginalSource as DependencyObject)) { try { DragMove(); } catch (InvalidOperationException) { } } };
        Content = border;

        // ~140 ms yumuşak açılış (hafif yakınlaşma + solma)
        Opacity = 0;
        border.RenderTransformOrigin = new Point(0.5, 0.5);
        border.RenderTransform = new ScaleTransform(0.96, 0.96);
        Loaded += (_, _) =>
        {
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
            var scale = (ScaleTransform)border.RenderTransform;
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
        };
    }

    static Border PillButton(string label, Brush background, Brush foreground, FontFamily font, bool primary) => new()
    {
        Child = new TextBlock { Text = label, FontFamily = font, FontSize = 13, Foreground = foreground, FontWeight = primary ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center },
        Background = background,
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(14, 6, 14, 6),
        Cursor = Cursors.Hand,
        Tag = "btn",
    };

    static bool OnButton(DependencyObject? o)
    {
        while (o is not null)
        {
            if (o is Border { Tag: "btn" }) return true;
            o = o is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o);
        }
        return false;
    }

    static SolidColorBrush Brush(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }
}
