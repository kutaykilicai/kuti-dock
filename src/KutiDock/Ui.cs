using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace KutiDock;

internal static class Ui
{
	public const string GStart = "M0,0H9V9H0Z M11,0H20V9H11Z M0,11H9V20H0Z M11,11H20V20H11Z";

	public const string GSpeaker = "M1,7H5L11,2V18L5,13H1Z M13.5,5.5A6,6 0 0 1 13.5,14.5L12.6,13.3A4.5,4.5 0 0 0 12.6,6.7Z M16,2.8A10,10 0 0 1 16,17.2L15.1,16A8.5,8.5 0 0 0 15.1,4Z";

	public const string GBolt = "M11,0L2,12H9L7,20L17,7H10Z";

	public const string GSpark = "M10,0C11,6 14,9 20,10C14,11 11,14 10,20C9,14 6,11 0,10C6,9 9,6 10,0Z";

	public const string GDown = "M8,0H12V12H17L10,20L3,12H8Z";

	public const string GUp = "M8,20H12V8H17L10,0L3,8H8Z";

	public static TextBlock Text(string s, double size, Brush fg, FontWeight? w = null, double maxWidth = double.PositiveInfinity)
	{
		return new TextBlock
		{
			Text = s,
			FontSize = size,
			Foreground = fg,
			FontFamily = Theme.Font,
			FontWeight = (w ?? FontWeights.Normal),
			MaxWidth = maxWidth,
			TextTrimming = TextTrimming.CharacterEllipsis,
			VerticalAlignment = VerticalAlignment.Center
		};
	}

	public static Path Glyph(string data, Brush fill, double size)
	{
		return new Path
		{
			Data = Geometry.Parse(data),
			Fill = fill,
			Width = size,
			Height = size,
			Stretch = Stretch.Uniform,
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Center
		};
	}

	public static void PressEffect(FrameworkElement e)
	{
		ScaleTransform st = new ScaleTransform(1.0, 1.0);
		e.RenderTransform = st;
		e.RenderTransformOrigin = new Point(0.5, 0.5);
		e.PreviewMouseLeftButtonDown += delegate
		{
			To(0.92);
		};
		e.PreviewMouseLeftButtonUp += delegate
		{
			To(1.0);
		};
		e.MouseLeave += delegate
		{
			To(1.0);
		};
		void To(double v)
		{
			DoubleAnimation animation = new DoubleAnimation(v, TimeSpan.FromMilliseconds(110.0))
			{
				EasingFunction = new QuadraticEase()
			};
			st.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
			st.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
		}
	}

	public static Border MiniSwitch(bool on, Action<bool> changed)
	{
		TranslateTransform knobMove = new TranslateTransform(on ? 12 : 0, 0.0);
		Ellipse child = new Ellipse
		{
			Width = 14.0,
			Height = 14.0,
			Fill = Brushes.White,
			HorizontalAlignment = HorizontalAlignment.Left,
			Margin = new Thickness(2.0, 0.0, 0.0, 0.0),
			RenderTransform = knobMove,
			Effect = new DropShadowEffect
			{
				BlurRadius = 3.0,
				ShadowDepth = 1.0,
				Opacity = 0.3
			}
		};
		Color trackOn = (Color)ColorConverter.ConvertFromString("#34C759");
		Color trackOff = (Color)ColorConverter.ConvertFromString("#48787880");
		SolidColorBrush fill = new SolidColorBrush(on ? trackOn : trackOff);
		Border border = new Border();
		border.Width = 30.0;
		border.Height = 18.0;
		border.CornerRadius = new CornerRadius(9.0);
		border.Background = fill;
		border.Child = child;
		border.Cursor = Cursors.Hand;
		border.VerticalAlignment = VerticalAlignment.Center;
		border.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			on = !on;
			TimeSpan timeSpan = TimeSpan.FromMilliseconds(Anim.Enabled ? 180 : 0);
			knobMove.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(on ? 12 : 0, timeSpan)
			{
				EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				}
			});
			fill.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(on ? trackOn : trackOff, timeSpan));
			e.Handled = true;
			changed(on);
		};
		return border;
	}
}
