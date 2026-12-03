using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;
using ManagedShell.Interop;
using ManagedShell.WindowsTray;

namespace KutiDock.Mac.UI;

internal sealed class TrayIconsPanel : StackPanel, IDisposable
{
	private static readonly HashSet<Guid> SystemIcons = new HashSet<Guid>
	{
		new Guid("7820ae74-23e3-4229-82c1-e41cb67d5b9c"),
		new Guid("7820ae75-23e3-4229-82c1-e41cb67d5b9c"),
		new Guid("7820ae73-23e3-4229-82c1-e41cb67d5b9c")
	};

	private readonly TrayService _trayService = new TrayService();

	private readonly NotificationArea _area;

	private readonly Dictionary<NotifyIcon, Border> _views = new Dictionary<NotifyIcon, Border>(ReferenceEqualityComparer.Instance);

	private readonly HashSet<NotifyIcon> _subscribed = new HashSet<NotifyIcon>(ReferenceEqualityComparer.Instance);

	private bool _disposed;

	public Brush HoverBrush { get; set; } = Brushes.Transparent;

	public TrayIconsPanel()
	{
		base.Orientation = Orientation.Horizontal;
		_area = new NotificationArea(NotificationArea.DEFAULT_PINNED, _trayService, new ExplorerTrayService())
		{
			TrayIcons = new ObservableCollection<NotifyIcon>()
		};
		_area.TrayIcons.CollectionChanged += OnCollectionChanged;
		_area.SetAppBarMessageCallback(AppBarRelay.Handle);
		_area.Initialize();
		if (_area.IsFailed)
		{
			Log.Info("Notification area: failed to start");
		}
		Sync();
	}

	public void SetHostRect(RECT bar)
	{
		_area.SetTrayHostSizeData(new TrayHostSizeData
		{
			edge = ManagedShell.Interop.NativeMethods.ABEdge.ABE_TOP,
			rc = new ManagedShell.Interop.NativeMethods.Rect
			{
				Left = bar.Left,
				Top = bar.Top,
				Right = bar.Right,
				Bottom = bar.Bottom
			}
		});
	}

	public void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		_area.TrayIcons.CollectionChanged -= OnCollectionChanged;
		foreach (NotifyIcon item in _subscribed)
		{
			item.PropertyChanged -= OnIconChanged;
		}
		_subscribed.Clear();
		_views.Clear();
		_area.Dispose();
	}

	private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		Sync();
	}

	private void OnIconChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (!(sender is NotifyIcon notifyIcon))
		{
			return;
		}
		switch (e.PropertyName)
		{
		case "Icon":
		{
			if (_views.TryGetValue(notifyIcon, out Border value2))
			{
				((Image)value2.Child).Source = notifyIcon.Icon;
			}
			break;
		}
		case "Title":
		{
			if (_views.TryGetValue(notifyIcon, out Border value))
			{
				value.ToolTip = Tip(notifyIcon);
			}
			break;
		}
		case "IsHidden":
			Sync();
			break;
		}
	}

	private void Sync()
	{
		List<NotifyIcon> wanted = _area.TrayIcons.Where((NotifyIcon i) => !i.IsHidden && !SystemIcons.Contains(i.GUID)).ToList();
		foreach (NotifyIcon trayIcon in _area.TrayIcons)
		{
			if (_subscribed.Add(trayIcon))
			{
				trayIcon.PropertyChanged += OnIconChanged;
			}
		}
		foreach (NotifyIcon item in _subscribed.Where((NotifyIcon i) => !_area.TrayIcons.Contains(i)).ToList())
		{
			item.PropertyChanged -= OnIconChanged;
			_subscribed.Remove(item);
		}
		foreach (NotifyIcon item2 in _views.Keys.Where((NotifyIcon i) => !wanted.Contains(i)).ToList())
		{
			_views.Remove(item2);
		}
		base.Children.Clear();
		foreach (NotifyIcon item3 in wanted)
		{
			if (!_views.TryGetValue(item3, out Border value))
			{
				value = (_views[item3] = CreateView(item3));
			}
			base.Children.Add(value);
		}
	}

	private Border CreateView(NotifyIcon icon)
	{
		Image image = new Image
		{
			Source = icon.Icon,
			Width = 16.0,
			Height = 16.0,
			Stretch = Stretch.Uniform
		};
		RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
		Border view = new Border
		{
			Child = image,
			Padding = new Thickness(5.0, 0.0, 5.0, 0.0),
			CornerRadius = new CornerRadius(4.0),
			Background = Brushes.Transparent,
			VerticalAlignment = VerticalAlignment.Stretch,
			ToolTip = Tip(icon)
		};
		ToolTipService.SetInitialShowDelay(view, 600);
		view.MouseEnter += delegate
		{
			view.Background = HoverBrush;
			SetPlacement(icon, view);
			icon.IconMouseEnter(MouseParam());
		};
		view.MouseLeave += delegate
		{
			view.Background = Brushes.Transparent;
			icon.IconMouseLeave(MouseParam());
		};
		view.MouseMove += delegate
		{
			icon.IconMouseMove(MouseParam());
		};
		view.MouseDown += delegate(object _, MouseButtonEventArgs e)
		{
			SetPlacement(icon, view);
			icon.IconMouseDown(e.ChangedButton, MouseParam(), (int)KutiDock.Mac.Interop.NativeMethods.GetDoubleClickTime());
			e.Handled = true;
		};
		view.MouseUp += delegate(object _, MouseButtonEventArgs e)
		{
			icon.IconMouseUp(e.ChangedButton, MouseParam(), (int)KutiDock.Mac.Interop.NativeMethods.GetDoubleClickTime());
			e.Handled = true;
		};
		return view;
	}

	private static string? Tip(NotifyIcon icon)
	{
		if (!string.IsNullOrWhiteSpace(icon.Title))
		{
			return icon.Title;
		}
		return null;
	}

	private void SetPlacement(NotifyIcon icon, FrameworkElement view)
	{
		if (PresentationSource.FromVisual(view) != null)
		{
			Point point = view.PointToScreen(new Point(0.0, 0.0));
			Point point2 = view.PointToScreen(new Point(view.ActualWidth, view.ActualHeight));
			icon.Placement = new ManagedShell.Interop.NativeMethods.Rect
			{
				Left = (int)point.X,
				Top = (int)point.Y,
				Right = (int)point2.X,
				Bottom = (int)point2.Y
			};
		}
	}

	private static uint MouseParam()
	{
		KutiDock.Mac.Interop.NativeMethods.GetCursorPos(out var point);
		return (uint)(((point.Y & 0xFFFF) << 16) | (point.X & 0xFFFF));
	}
}
