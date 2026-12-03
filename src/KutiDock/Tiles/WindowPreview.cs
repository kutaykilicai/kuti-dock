using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal sealed class WindowPreview : Window
{
	private struct PSIZE
	{
		public int x;

		public int y;
	}

	private struct THUMBPROPS
	{
		public int dwFlags;

		public Native.RECT rcDestination;

		public Native.RECT rcSource;

		public byte opacity;

		[MarshalAs(UnmanagedType.Bool)]
		public bool fVisible;

		[MarshalAs(UnmanagedType.Bool)]
		public bool fSourceClientAreaOnly;
	}

	private const int DWM_TNP_RECTDESTINATION = 1;

	private const int DWM_TNP_OPACITY = 4;

	private const int DWM_TNP_VISIBLE = 8;

	private const int DWM_TNP_SOURCECLIENTAREAONLY = 16;

	private static WindowPreview _current;

	private const double CardW = 236.0;

	private const double ThumbH = 132.0;

	private readonly object _key;

	private readonly FrameworkElement _anchor;

	private readonly DockEdge _edge;

	private readonly ImageSource _icon;

	private readonly StackPanel _row = new StackPanel
	{
		Orientation = Orientation.Horizontal,
		Margin = new Thickness(6.0)
	};

	private readonly List<(nint src, Border slot, nint thumb)> _thumbs = new List<(nint, Border, nint)>();

	private readonly DispatcherTimer _watch = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(150.0)
	};

	private List<nint> _windows;

	private nint _hwnd;

	private int _outside;

	private byte _alpha;

	[DllImport("dwmapi.dll")]
	private static extern int DwmRegisterThumbnail(nint dest, nint src, out nint thumb);

	[DllImport("dwmapi.dll")]
	private static extern int DwmUnregisterThumbnail(nint thumb);

	[DllImport("dwmapi.dll")]
	private static extern int DwmUpdateThumbnailProperties(nint thumb, ref THUMBPROPS p);

	[DllImport("dwmapi.dll")]
	private static extern int DwmQueryThumbnailSourceSize(nint thumb, out PSIZE size);

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(nint h, int attr, ref int val, int size);

	public static bool IsOpenFor(object key)
	{
		if (_current != null)
		{
			return object.Equals(_current._key, key);
		}
		return false;
	}

	public static void CloseCurrent()
	{
		_current?.Close();
		_current = null;
	}

	public static void Open(object key, IReadOnlyList<nint> windows, ImageSource icon, FrameworkElement anchor, DockEdge edge)
	{
		if (!IsOpenFor(key))
		{
			CloseCurrent();
			List<nint> list = windows.Where(Native.IsWindowVisible).ToList();
			if (list.Count != 0)
			{
				_current = new WindowPreview(key, list, icon, anchor, edge);
				_current.Show();
			}
		}
	}

	private WindowPreview(object key, List<nint> windows, ImageSource icon, FrameworkElement anchor, DockEdge edge)
	{
		_key = key;
		_windows = windows;
		_icon = icon;
		_anchor = anchor;
		_edge = edge;
		base.WindowStyle = WindowStyle.None;
		base.ResizeMode = ResizeMode.NoResize;
		base.ShowInTaskbar = false;
		base.Topmost = true;
		base.ShowActivated = false;
		base.SizeToContent = SizeToContent.WidthAndHeight;
		base.Background = Theme.B("#FF202020");
		base.FontFamily = Theme.Font;
		base.Content = _row;
		base.Left = -32000.0;
		base.Top = -32000.0;
		base.SourceInitialized += delegate
		{
			_hwnd = new WindowInteropHelper(this).Handle;
			long num = ((IntPtr)Native.GetWindowLongPtr(_hwnd, -20)).ToInt64();
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num | 0x80 | 0x8000000));
			int val = 2;
			DwmSetWindowAttribute(_hwnd, 33, ref val, 4);
			int val2 = 1;
			DwmSetWindowAttribute(_hwnd, 20, ref val2, 4);
		};
		Build();
		base.ContentRendered += delegate
		{
			Place();
			UpdateThumbs();
			FadeIn();
		};
		base.SizeChanged += delegate
		{
			Place();
			UpdateThumbs();
		};
		_watch.Tick += delegate
		{
			Watch();
		};
		_watch.Start();
	}

	private void FadeIn()
	{
		_row.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(140.0))
		{
			EasingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			}
		});
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(16.0)
		};
		t.Tick += delegate
		{
			_alpha = (byte)Math.Min(255, _alpha + 32);
			UpdateThumbs();
			if (_alpha == byte.MaxValue)
			{
				t.Stop();
			}
		};
		t.Start();
	}

	private void Build()
	{
		ClearThumbs();
		_row.Children.Clear();
		foreach (nint window in _windows)
		{
			_row.Children.Add(Card(window));
		}
		if (_hwnd != IntPtr.Zero)
		{
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				Place();
				UpdateThumbs();
			}, DispatcherPriority.Loaded);
		}
	}

	private FrameworkElement Card(nint h)
	{
		string text = WindowPicker.CardTitle(Native.WindowTitle(h));
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(8.0, 6.0, 4.0, 6.0),
			LastChildFill = true
		};
		Border close = new Border
		{
			Width = 26.0,
			Height = 22.0,
			CornerRadius = new CornerRadius(6.0),
			Background = Brushes.Transparent,
			Visibility = Visibility.Hidden,
			Child = new TextBlock
			{
				Text = "✕",
				FontSize = 11.0,
				Foreground = Brushes.White,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			},
			Cursor = Cursors.Hand,
			ToolTip = "Pencereyi kapat"
		};
		close.MouseEnter += delegate
		{
			close.Background = Theme.B("#FFC42B1C");
		};
		close.MouseLeave += delegate
		{
			close.Background = Brushes.Transparent;
		};
		close.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			CloseWindow(h);
			e.Handled = true;
		};
		DockPanel.SetDock(close, Dock.Right);
		dockPanel.Children.Add(close);
		if (_icon != null)
		{
			Image image = new Image
			{
				Source = _icon,
				Width = 16.0,
				Height = 16.0,
				Margin = new Thickness(0.0, 0.0, 8.0, 0.0),
				VerticalAlignment = VerticalAlignment.Center
			};
			RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
			DockPanel.SetDock(image, Dock.Left);
			dockPanel.Children.Add(image);
		}
		dockPanel.Children.Add(new TextBlock
		{
			Text = text,
			Foreground = Brushes.White,
			FontSize = 12.0,
			FontWeight = FontWeights.SemiBold,
			TextTrimming = TextTrimming.CharacterEllipsis,
			VerticalAlignment = VerticalAlignment.Center
		});
		Border border = new Border
		{
			Height = 132.0,
			Margin = new Thickness(8.0, 0.0, 8.0, 8.0)
		};
		if (Native.IsIconic(h) && _icon != null)
		{
			border.Child = new Image
			{
				Source = _icon,
				Width = 40.0,
				Height = 40.0,
				Opacity = 0.9
			};
		}
		Border card = new Border
		{
			Width = 236.0,
			CornerRadius = new CornerRadius(12.0),
			Margin = new Thickness(2.0),
			Background = Brushes.Transparent,
			BorderThickness = new Thickness(1.5),
			BorderBrush = Brushes.Transparent,
			Child = new DockPanel
			{
				Children = 
				{
					OnTop(dockPanel),
					(UIElement)border
				}
			},
			Cursor = Cursors.Hand,
			ToolTip = text
		};
		card.MouseEnter += delegate
		{
			card.Background = Theme.B("#FF2D2D2D");
			card.BorderBrush = Theme.Accent;
			close.Visibility = Visibility.Visible;
		};
		card.MouseLeave += delegate
		{
			card.Background = Brushes.Transparent;
			card.BorderBrush = Brushes.Transparent;
			close.Visibility = Visibility.Hidden;
		};
		card.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			Native.Activate(h);
			CloseCurrent();
			e.Handled = true;
		};
		card.MouseUp += delegate(object _, MouseButtonEventArgs e)
		{
			if (e.ChangedButton == MouseButton.Middle)
			{
				CloseWindow(h);
				e.Handled = true;
			}
		};
		if (!Native.IsIconic(h))
		{
			_thumbs.Add((h, border, IntPtr.Zero));
		}
		return card;
	}

	private static UIElement OnTop(UIElement e)
	{
		DockPanel.SetDock(e, Dock.Top);
		return e;
	}

	private void CloseWindow(nint h)
	{
		Native.PostMessage(h, 16u, IntPtr.Zero, IntPtr.Zero);
		_windows = _windows.Where((nint w) => w != h).ToList();
		if (_windows.Count == 0)
		{
			CloseCurrent();
		}
		else
		{
			Build();
		}
	}

	private void ClearThumbs()
	{
		foreach (var thumb in _thumbs)
		{
			if (thumb.thumb != IntPtr.Zero)
			{
				DwmUnregisterThumbnail(thumb.thumb);
			}
		}
		_thumbs.Clear();
	}

	private void UpdateThumbs()
	{
		if (_hwnd == IntPtr.Zero)
		{
			return;
		}
		DpiScale dpi = VisualTreeHelper.GetDpi(this);
		for (int i = 0; i < _thumbs.Count; i++)
		{
			var (num, border, thumb) = _thumbs[i];
			if (thumb == IntPtr.Zero)
			{
				if (DwmRegisterThumbnail(_hwnd, num, out thumb) != 0)
				{
					continue;
				}
				_thumbs[i] = (num, border, thumb);
			}
			if (border.IsVisible && !(border.ActualWidth <= 0.0))
			{
				Point point = border.TransformToAncestor(this).Transform(new Point(0.0, 0.0));
				double num2 = border.ActualWidth * dpi.DpiScaleX;
				double num3 = border.ActualHeight * dpi.DpiScaleY;
				double num4 = point.X * dpi.DpiScaleX;
				double num5 = point.Y * dpi.DpiScaleY;
				if (DwmQueryThumbnailSourceSize(thumb, out var size) == 0)
				{
					(num4, num5, num2, num3) = Thumb.Fit(num4, num5, num2, num3, size.x, size.y);
				}
				THUMBPROPS p = new THUMBPROPS
				{
					dwFlags = 29,
					rcDestination = new Native.RECT
					{
						Left = (int)num4,
						Top = (int)num5,
						Right = (int)(num4 + num2),
						Bottom = (int)(num5 + num3)
					},
					opacity = _alpha,
					fVisible = true,
					fSourceClientAreaOnly = false
				};
				DwmUpdateThumbnailProperties(thumb, ref p);
			}
		}
	}

	private void Place()
	{
		if (_anchor.IsVisible)
		{
			Point point = _anchor.PointToScreen(new Point(0.0, 0.0));
			Point point2 = _anchor.PointToScreen(new Point(_anchor.ActualWidth, _anchor.ActualHeight));
			DpiScale dpi = VisualTreeHelper.GetDpi(this);
			double ax = point.X / dpi.DpiScaleX;
			double ay = point.Y / dpi.DpiScaleY;
			double aw = (point2.X - point.X) / dpi.DpiScaleX;
			double ah = (point2.Y - point.Y) / dpi.DpiScaleY;
			Rect rect = Native.WorkAreaDipAt((point.X + point2.X) / 2.0, (point.Y + point2.Y) / 2.0, dpi.DpiScaleX, dpi.DpiScaleY);
			(base.Left, base.Top) = DockLayout.Popup(_edge, ax, ay, aw, ah, base.ActualWidth, base.ActualHeight, 10.0, rect.X, rect.Y, rect.Width, rect.Height);
		}
	}

	private void Watch()
	{
		if (Native.GetCursorPos(out var p))
		{
			bool flag = Inside(this, p) || (_anchor.IsVisible && Inside(_anchor, p));
			_outside = ((!flag) ? (_outside + 1) : 0);
			if (_outside >= 3)
			{
				CloseCurrent();
			}
		}
	}

	private static bool Inside(FrameworkElement e, Native.POINT c)
	{
		try
		{
			Point point = e.PointToScreen(new Point(0.0, 0.0));
			Point point2 = e.PointToScreen(new Point(e.ActualWidth, e.ActualHeight));
			return (double)c.X >= point.X - 12.0 && (double)c.X <= point2.X + 12.0 && (double)c.Y >= point.Y - 14.0 && (double)c.Y <= point2.Y + 14.0;
		}
		catch (InvalidOperationException)
		{
			return false;
		}
	}

	protected override void OnClosed(EventArgs e)
	{
		_watch.Stop();
		ClearThumbs();
		if (_current == this)
		{
			_current = null;
		}
		base.OnClosed(e);
	}
}
