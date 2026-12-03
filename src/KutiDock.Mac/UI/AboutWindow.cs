using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using KutiDock.Core;
using KutiDock.Mac.Core;

namespace KutiDock.Mac.UI;

internal sealed class AboutWindow : Window
{
	private static AboutWindow? _open;

	public static void Show(AboutInfo info, string? note = null)
	{
		_open?.Close();
		_open = new AboutWindow(info, note);
		_open.Show();
		_open.Activate();
	}

	private AboutWindow(AboutInfo info, string? note)
	{
		AboutWindow aboutWindow = this;
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.ShowInTaskbar = false;
		base.Topmost = true;
		base.ResizeMode = ResizeMode.NoResize;
		base.SizeToContent = SizeToContent.WidthAndHeight;
		base.WindowStartupLocation = WindowStartupLocation.CenterScreen;
		base.Title = info.Name + " hakkında";
		base.Closed += delegate
		{
			if (_open == aboutWindow)
			{
				_open = null;
			}
		};
		base.KeyDown += delegate(object _, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				aboutWindow.Close();
			}
		};
		bool isDark = Theme.IsDark;
		SolidColorBrush foreground = Brush(isDark ? "#F5F5F7" : "#1D1D1F");
		SolidColorBrush foreground2 = Brush(isDark ? "#B4B4B8" : "#5C5C60");
		SolidColorBrush background = Brush(isDark ? "#F2262628" : "#F7F6F6F8");
		SolidColorBrush borderBrush = Brush(isDark ? "#33FFFFFF" : "#1F000000");
		SolidColorBrush background2 = Brush("#0A84FF");
		FontFamily fontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(22.0, 20.0, 22.0, 18.0),
			MinWidth = 360.0,
			MaxWidth = 520.0
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = info.Name,
			FontFamily = fontFamily,
			FontSize = 20.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = foreground,
			TextWrapping = TextWrapping.Wrap
		});
		if (!string.IsNullOrWhiteSpace(info.Version))
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = "Sürüm " + info.Version,
				FontFamily = fontFamily,
				FontSize = 13.0,
				Foreground = foreground2,
				Margin = new Thickness(0.0, 2.0, 0.0, 12.0)
			});
		}
		else
		{
			stackPanel.Children.Add(new Border
			{
				Height = 12.0
			});
		}
		Grid grid = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = GridLength.Auto
				},
				new ColumnDefinition
				{
					Width = new GridLength(1.0, GridUnitType.Star)
				}
			}
		};
		int num = 0;
		foreach (var (text, text2) in from l in info.Lines()
			where l.Label != "Sürüm"
			select l)
		{
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			TextBlock element = new TextBlock
			{
				Text = text,
				FontFamily = fontFamily,
				FontSize = 12.0,
				Foreground = foreground2,
				Margin = new Thickness(0.0, 3.0, 14.0, 3.0),
				VerticalAlignment = VerticalAlignment.Top
			};
			TextBlock element2 = new TextBlock
			{
				Text = text2,
				FontFamily = fontFamily,
				FontSize = 12.0,
				Foreground = foreground,
				Margin = new Thickness(0.0, 3.0, 0.0, 3.0),
				TextWrapping = TextWrapping.Wrap
			};
			Grid.SetRow(element, num);
			Grid.SetRow(element2, num);
			Grid.SetColumn(element2, 1);
			grid.Children.Add(element);
			grid.Children.Add(element2);
			num++;
		}
		stackPanel.Children.Add(grid);
		bool flag = info.CanReveal((string p) => File.Exists(p) || Directory.Exists(p));
		string text3 = note ?? info.WhyNoLocation((string p) => File.Exists(p) || Directory.Exists(p));
		if (text3 != null)
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = text3,
				FontFamily = fontFamily,
				FontSize = 12.0,
				Foreground = foreground2,
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 10.0, 0.0, 0.0)
			});
		}
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 16.0, 0.0, 0.0)
		};
		if (flag)
		{
			Border border = PillButton("Dosya konumunu göster", background2, Brushes.White, fontFamily, primary: true);
			border.MouseLeftButtonUp += delegate
			{
				MenuCommands.Reveal(info.ExePath);
				aboutWindow.Close();
			};
			stackPanel2.Children.Add(border);
		}
		Border border2 = PillButton("Kapat", Brush(isDark ? "#33FFFFFF" : "#14000000"), foreground, fontFamily, primary: false);
		border2.Margin = new Thickness(flag ? 8 : 0, 0.0, 0.0, 0.0);
		border2.MouseLeftButtonUp += delegate
		{
			aboutWindow.Close();
		};
		stackPanel2.Children.Add(border2);
		stackPanel.Children.Add(stackPanel2);
		Border border3 = new Border
		{
			Child = stackPanel,
			Background = background,
			BorderBrush = borderBrush,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(12.0),
			Margin = new Thickness(18.0),
			Effect = new DropShadowEffect
			{
				BlurRadius = 24.0,
				ShadowDepth = 4.0,
				Opacity = (isDark ? 0.55 : 0.25),
				Direction = 270.0
			}
		};
		base.MouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
		{
			if (!OnButton(e.OriginalSource as DependencyObject))
			{
				try
				{
					aboutWindow.DragMove();
				}
				catch (InvalidOperationException)
				{
				}
			}
		};
		base.Content = border3;
		base.Opacity = 0.0;
		border3.RenderTransformOrigin = new Point(0.5, 0.5);
		border3.RenderTransform = new ScaleTransform(0.96, 0.96);
		base.Loaded += delegate
		{
			CubicEase easingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			};
			aboutWindow.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(140.0))
			{
				EasingFunction = easingFunction
			});
			ScaleTransform obj = (ScaleTransform)border3.RenderTransform;
			obj.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(160.0))
			{
				EasingFunction = easingFunction
			});
			obj.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(160.0))
			{
				EasingFunction = easingFunction
			});
		};
	}

	private static Border PillButton(string label, Brush background, Brush foreground, FontFamily font, bool primary)
	{
		return new Border
		{
			Child = new TextBlock
			{
				Text = label,
				FontFamily = font,
				FontSize = 13.0,
				Foreground = foreground,
				FontWeight = (primary ? FontWeights.SemiBold : FontWeights.Normal),
				VerticalAlignment = VerticalAlignment.Center
			},
			Background = background,
			CornerRadius = new CornerRadius(8.0),
			Padding = new Thickness(14.0, 6.0, 14.0, 6.0),
			Cursor = Cursors.Hand,
			Tag = "btn"
		};
	}

	private static bool OnButton(DependencyObject? o)
	{
		while (o != null)
		{
			if (o is Border { Tag: string tag } && tag == "btn")
			{
				return true;
			}
			bool flag = ((o is Visual || o is Visual3D) ? true : false);
			o = (flag ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o));
		}
		return false;
	}

	private static SolidColorBrush Brush(string hex)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
		solidColorBrush.Freeze();
		return solidColorBrush;
	}
}
