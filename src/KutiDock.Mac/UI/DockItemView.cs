using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using KutiDock.Mac.Core;

namespace KutiDock.Mac.UI;

internal sealed class DockItemView
{
	private readonly Image? _image;

	private readonly Rectangle? _shade;

	private readonly Ellipse? _dot;

	private readonly Rectangle? _line;

	private static readonly Brush LineDark = Frozen(Color.FromArgb(77, byte.MaxValue, byte.MaxValue, byte.MaxValue));

	private static readonly Brush LineLight = Frozen(Color.FromArgb(56, 0, 0, 0));

	private static readonly Brush DotDark = Frozen(Color.FromArgb(224, 242, 242, 242));

	private static readonly Brush DotLight = Frozen(Color.FromArgb(184, 30, 30, 30));

	public DockItem Item { get; }

	public FrameworkElement? Anchor => _image;

	public DockItemView(DockItem item)
	{
		Item = item;
		if (item.Kind == DockItemKind.Separator)
		{
			_line = new Rectangle
			{
				IsHitTestVisible = false
			};
			Refresh();
			return;
		}
		_image = new Image
		{
			Source = item.Icon,
			Stretch = Stretch.Uniform,
			IsHitTestVisible = false
		};
		RenderOptions.SetBitmapScalingMode(_image, BitmapScalingMode.HighQuality);
		_shade = new Rectangle
		{
			Fill = Brushes.Black,
			Opacity = 0.38,
			Visibility = Visibility.Collapsed,
			IsHitTestVisible = false
		};
		if (item.Icon != null)
		{
			_shade.OpacityMask = new ImageBrush(item.Icon)
			{
				Stretch = Stretch.Uniform
			};
		}
		_dot = new Ellipse
		{
			IsHitTestVisible = false
		};
		Refresh();
	}

	public void AddTo(Panel panel)
	{
		foreach (UIElement item in Elements())
		{
			panel.Children.Add(item);
		}
	}

	public void RemoveFrom(Panel panel)
	{
		foreach (UIElement item in Elements())
		{
			panel.Children.Remove(item);
		}
	}

	public void Arrange(Rect main, Rect dot, double opacity)
	{
		if (_line != null)
		{
			Place(_line, main);
			_line.Opacity = opacity;
			return;
		}
		Place(_image, main);
		Place(_shade, main);
		Place(_dot, dot);
		_image.Opacity = opacity;
		_dot.Opacity = opacity;
	}

	public void SetTopmost(bool topmost)
	{
		foreach (UIElement item in Elements())
		{
			Panel.SetZIndex(item, topmost ? 500 : 0);
		}
	}

	public void SetPressed(bool pressed)
	{
		if (_shade != null)
		{
			_shade.Visibility = ((!pressed) ? Visibility.Collapsed : Visibility.Visible);
		}
	}

	private static Brush Frozen(Color c)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(c);
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	public void Refresh()
	{
		if (_line != null)
		{
			_line.Fill = (Theme.IsDark ? LineDark : LineLight);
			return;
		}
		if (_image.Source != Item.Icon)
		{
			_image.Source = Item.Icon;
			_shade.OpacityMask = ((Item.Icon == null) ? null : new ImageBrush(Item.Icon)
			{
				Stretch = Stretch.Uniform
			});
		}
		_dot.Visibility = ((!Item.IsRunning) ? Visibility.Collapsed : Visibility.Visible);
		_dot.Fill = (Theme.IsDark ? DotDark : DotLight);
	}

	private IEnumerable<UIElement> Elements()
	{
		if (_line != null)
		{
			yield return _line;
			yield break;
		}
		yield return _image;
		yield return _shade;
		yield return _dot;
	}

	private static void Place(FrameworkElement e, Rect r)
	{
		Canvas.SetLeft(e, r.X);
		Canvas.SetTop(e, r.Y);
		e.Width = Math.Max(0.0, r.Width);
		e.Height = Math.Max(0.0, r.Height);
	}
}
