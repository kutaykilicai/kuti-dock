using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace KutiDock.Tiles;

internal sealed class ZoomLayer : Window
{
	public readonly record struct Item(FrameworkElement Host, ImageSource Source, double Scale, double LiftX, double LiftY, double OriginX, double OriginY);

	private readonly Canvas _canvas = new Canvas
	{
		IsHitTestVisible = false
	};

	private readonly Dictionary<FrameworkElement, Image> _images = new Dictionary<FrameworkElement, Image>();

	private nint _hwnd;

	private (int X, int Y, int W, int H) _rect;

	public readonly HashSet<FrameworkElement> Drawn = new HashSet<FrameworkElement>();

	public bool EnsureAbove(nint dock)
	{
		if (_hwnd == IntPtr.Zero || !Native.IsWindowVisible(_hwnd))
		{
			return false;
		}
		if (dock == IntPtr.Zero)
		{
			return true;
		}
		if (!Below(dock))
		{
			return true;
		}
		Native.SetWindowPos(_hwnd, new IntPtr(-1), 0, 0, 0, 0, 19u);
		return !Below(dock);
	}

	private bool Below(nint dock)
	{
		nint window = Native.GetWindow(_hwnd, 3u);
		int num = 0;
		while (window != IntPtr.Zero && num < 2000)
		{
			if (window == dock)
			{
				return true;
			}
			num++;
			window = Native.GetWindow(window, 3u);
		}
		return false;
	}

	public ZoomLayer()
	{
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.ResizeMode = ResizeMode.NoResize;
		base.ShowInTaskbar = false;
		base.Topmost = true;
		base.ShowActivated = false;
		base.IsHitTestVisible = false;
		base.Left = -32000.0;
		base.Top = -32000.0;
		base.Width = 1.0;
		base.Height = 1.0;
		base.Content = _canvas;
		base.Title = "Kuti Dock büyütme";
		base.SourceInitialized += delegate
		{
			_hwnd = new WindowInteropHelper(this).Handle;
			long num = ((IntPtr)Native.GetWindowLongPtr(_hwnd, -20)).ToInt64();
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num | 0x80 | 0x8000000 | 0x20));
			HwndSource.FromHwnd(_hwnd)?.AddHook(delegate(nint h, int msg, nint w, nint l, ref bool handled)
			{
				if (msg != 132)
				{
					return IntPtr.Zero;
				}
				handled = true;
				return new IntPtr(-1);
			});
		};
	}

	public bool Draw(FrameworkElement strip, IReadOnlyList<Item> items, double pad, nint dock = 0)
	{
		Drawn.Clear();
		try
		{
			if (!strip.IsVisible || PresentationSource.FromVisual(strip) == null)
			{
				return false;
			}
			Point point = strip.PointToScreen(new Point(0.0 - pad, 0.0 - pad));
			Point point2 = strip.PointToScreen(new Point(strip.ActualWidth + pad, strip.ActualHeight + pad));
			int num = (int)Math.Floor(Math.Min(point.X, point2.X));
			int num2 = (int)Math.Floor(Math.Min(point.Y, point2.Y));
			int num3 = num + (int)Math.Ceiling(Math.Abs(point2.X - point.X));
			int num4 = num2 + (int)Math.Ceiling(Math.Abs(point2.Y - point.Y));
			if (Native.MonitorBox(Native.MonitorAt((num + num3) / 2, (num2 + num4) / 2, 2u), out var monitor, out var _))
			{
				num = Math.Max(num, monitor.Left);
				num2 = Math.Max(num2, monitor.Top);
				num3 = Math.Min(num3, monitor.Right);
				num4 = Math.Min(num4, monitor.Bottom);
			}
			if (num3 - num < 2 || num4 - num2 < 2)
			{
				return false;
			}
			(int, int, int, int) tuple = (num, num2, num3 - num, num4 - num2);
			if (!base.IsVisible)
			{
				Show();
			}
			if (_hwnd == IntPtr.Zero)
			{
				return false;
			}
			(int, int, int, int) tuple2 = tuple;
			(int, int, int, int) rect = _rect;
			if (tuple2.Item1 != rect.Item1 || tuple2.Item2 != rect.Item2 || tuple2.Item3 != rect.Item3 || tuple2.Item4 != rect.Item4)
			{
				_rect = tuple;
				Native.SetWindowPos(_hwnd, new IntPtr(-1), tuple.Item1, tuple.Item2, tuple.Item3, tuple.Item4, 16u);
			}
			HashSet<FrameworkElement> hashSet = new HashSet<FrameworkElement>();
			foreach (Item item in items)
			{
				FrameworkElement host = item.Host;
				if (host.IsVisible && !(host.ActualWidth <= 0.0))
				{
					Point point3 = _canvas.PointFromScreen(host.PointToScreen(new Point(0.0, 0.0)));
					Point point4 = _canvas.PointFromScreen(host.PointToScreen(new Point(host.ActualWidth, host.ActualHeight)));
					double num5 = point4.X - point3.X;
					double num6 = point4.Y - point3.Y;
					double num7 = num5 / host.ActualWidth;
					double num8 = num5 * item.Scale;
					double num9 = num6 * item.Scale;
					if (!_images.TryGetValue(host, out var value))
					{
						value = new Image
						{
							IsHitTestVisible = false
						};
						RenderOptions.SetBitmapScalingMode(value, BitmapScalingMode.HighQuality);
						_images[host] = value;
						_canvas.Children.Add(value);
					}
					value.Source = item.Source;
					value.Width = num8;
					value.Height = num9;
					double num10 = (double)_rect.W / Math.Max(0.1, VisualTreeHelper.GetDpi(this).DpiScaleX);
					double num11 = (double)_rect.H / Math.Max(0.1, VisualTreeHelper.GetDpi(this).DpiScaleY);
					Canvas.SetLeft(value, Math.Clamp(point3.X + item.OriginX * (num5 - num8) + item.LiftX * num7, 0.0, Math.Max(0.0, num10 - num8)));
					Canvas.SetTop(value, Math.Clamp(point3.Y + item.OriginY * (num6 - num9) + item.LiftY * num7, 0.0, Math.Max(0.0, num11 - num9)));
					hashSet.Add(host);
					Drawn.Add(host);
				}
			}
			foreach (FrameworkElement item2 in new List<FrameworkElement>(_images.Keys))
			{
				if (!hashSet.Contains(item2))
				{
					_canvas.Children.Remove(_images[item2]);
					_images.Remove(item2);
				}
			}
			if (!EnsureAbove(dock))
			{
				Drawn.Clear();
				return false;
			}
			return true;
		}
		catch (Exception)
		{
			Drawn.Clear();
			return false;
		}
	}

	public void Clear()
	{
		if (base.IsVisible)
		{
			Hide();
		}
		Drawn.Clear();
		_canvas.Children.Clear();
		_images.Clear();
		_rect = default((int, int, int, int));
	}
}
