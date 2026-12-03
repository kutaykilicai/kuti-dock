using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.UI;

internal sealed class GlassFlyoutWindow : Window
{
	private static GlassFlyoutWindow? _open;

	private static string _lastTag = "";

	private static long _lastCloseTick;

	private readonly DispatcherTimer _outsideClickWatch = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(40.0)
	};

	private readonly MenuBarGlassSpec _spec;

	private readonly MenuBarGlassTheme.GlassPlate _panel;

	private readonly List<FrameworkElement> _rowElements = new List<FrameworkElement>();

	private readonly List<Action> _rowActions = new List<Action>();

	private readonly string _tag;

	private readonly Action? _onClosed;

	private readonly double _scale;

	private nint _hwnd;

	private bool _closed;

	private bool _settled;

	private int _focusedRow = -1;

	public static bool IsOpen => _open != null;

	public static void Close_()
	{
		_open?.Close();
	}

	public static bool WasJustClosedFor(string tag)
	{
		if (_lastTag == tag)
		{
			return Environment.TickCount64 - _lastCloseTick < 280;
		}
		return false;
	}

	private GlassFlyoutWindow(string tag, RECT anchor, double scale, bool alignRight, string title, FrameworkElement body, Action? onClosed)
	{
		_tag = tag;
		_scale = scale;
		_onClosed = onClosed;
		_spec = MenuBarGlassTheme.CurrentSpec();
		base.Title = title;
		AutomationProperties.SetName(this, title);
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.Topmost = true;
		base.ResizeMode = ResizeMode.NoResize;
		base.SizeToContent = SizeToContent.WidthAndHeight;
		base.WindowStartupLocation = WindowStartupLocation.Manual;
		base.Left = -32000.0;
		base.Top = -32000.0;
		_panel = new MenuBarGlassTheme.GlassPlate
		{
			Child = body,
			Background = (_spec.Acrylic ? ((Brush)MenuBarGlassTheme.VerticalGradient(_spec.PopupSlideFillStops, ensureHitTest: true)) : ((Brush)MenuBarGlassTheme.FrozenBrush(_spec.PopupOpaqueFillArgb))),
			BorderBrush = MenuBarGlassTheme.FrozenBrush(_spec.PopupBorderArgb),
			BorderThickness = new Thickness(1.0),
			RimBrush = MenuBarGlassTheme.PopupRimBrush(_spec),
			CornerRadius = new CornerRadius(12.0),
			ClipToBounds = true,
			RenderTransformOrigin = new Point(alignRight ? 1 : 0, 0.0),
			RenderTransform = new ScaleTransform(MenuBarMotionSpec.FlyoutInitialScale(MenuBarGlassTheme.AnimationsEnabled), MenuBarMotionSpec.FlyoutInitialScale(MenuBarGlassTheme.AnimationsEnabled))
		};
		base.Content = _panel;
		FrameworkElement obj = (FrameworkElement)base.Content;
		obj.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
		double num = obj.DesiredSize.Width * scale;
		double num2 = obj.DesiredSize.Height * scale;
		MONITORINFO info = new MONITORINFO
		{
			cbSize = Marshal.SizeOf<MONITORINFO>()
		};
		RECT rECT = (NativeMethods.GetMonitorInfo(NativeMethods.MonitorFromPoint(new POINT
		{
			X = (anchor.Left + anchor.Right) / 2,
			Y = (anchor.Top + anchor.Bottom) / 2
		}, 1u), ref info) ? info.rcWork : anchor);
		double x = (alignRight ? ((double)anchor.Right - num) : ((double)anchor.Left));
		x = Math.Clamp(x, (double)rECT.Left + 4.0 * scale, Math.Max(rECT.Left, (double)rECT.Right - num - 4.0 * scale));
		double y = (double)anchor.Bottom + 4.0 * scale;
		y = Math.Clamp(y, rECT.Top, Math.Max(rECT.Top, (double)rECT.Bottom - num2 - 4.0 * scale));
		base.Closed += delegate
		{
			_closed = true;
			_outsideClickWatch.Stop();
			GlassInterop.SetBlur(_hwnd, on: false);
			if (_open == this)
			{
				_open = null;
			}
			_lastTag = _tag;
			_lastCloseTick = Environment.TickCount64;
			_onClosed?.Invoke();
		};
		base.KeyDown += OnFlyoutKeyDown;
		base.SourceInitialized += delegate
		{
			_hwnd = new WindowInteropHelper(this).Handle;
			NativeMethods.MakeToolWindow(_hwnd);
			NativeMethods.SetWindowPos(_hwnd, IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(y), 0, 0, 21u);
			MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, 12.0, _scale, _spec, settled: false);
		};
		base.SizeChanged += delegate
		{
			if (_hwnd != IntPtr.Zero && !_closed)
			{
				MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, 12.0, _scale, _spec, _settled);
			}
		};
		base.Loaded += delegate
		{
			_outsideClickWatch.Start();
			MenuBarGlassTheme.AnimateFlyoutOpen(this, _panel, delegate
			{
				_settled = true;
				if (!_closed && _hwnd != IntPtr.Zero)
				{
					MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, 12.0, _scale, _spec, settled: true);
				}
			});
		};
		_outsideClickWatch.Tick += delegate
		{
			CloseOnOutsideClick();
		};
	}

	public static bool ShowApps(string tag, RECT anchor, double scale, IReadOnlyList<MenuAppEntry> apps, Func<string?, ImageSource?> iconLookup, Action<MenuAppEntry> onLaunch, Action onOpenStart, Action? onClosed = null)
	{
		if (ToggleExisting(tag))
		{
			return false;
		}
		ControlPanelWindow.Close_();
		MenuBarGlassSpec menuBarGlassSpec = MenuBarGlassTheme.CurrentSpec();
		StackPanel stackPanel = new StackPanel
		{
			Width = 280.0,
			Margin = new Thickness(8.0, 8.0, 8.0, 8.0)
		};
		stackPanel.Children.Add(HeaderRow("Uygulamalar", (apps.Count > 0) ? $"{apps.Count} öğe" : "", menuBarGlassSpec));
		StackPanel stackPanel2 = new StackPanel();
		GlassFlyoutWindow win = null;
		if (apps.Count == 0)
		{
			stackPanel2.Children.Add(EmptyRow("Sabitlenmiş uygulama bulunamadı", menuBarGlassSpec));
		}
		else
		{
			foreach (MenuAppEntry app in apps)
			{
				MenuAppEntry entry = app;
				ImageSource imageSource = iconLookup(entry.Target);
				DockPanel dockPanel = new DockPanel
				{
					LastChildFill = true
				};
				if (entry.Running)
				{
					Ellipse element = new Ellipse
					{
						Width = 6.0,
						Height = 6.0,
						Fill = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.AccentArgb),
						Margin = new Thickness(6.0, 0.0, 2.0, 0.0),
						VerticalAlignment = VerticalAlignment.Center
					};
					DockPanel.SetDock(element, Dock.Right);
					dockPanel.Children.Add(element);
				}
				UIElement uIElement = ((imageSource != null) ? ((FrameworkElement)new Image
				{
					Source = imageSource,
					Width = 18.0,
					Height = 18.0,
					Margin = new Thickness(0.0, 0.0, 10.0, 0.0),
					VerticalAlignment = VerticalAlignment.Center
				}) : ((FrameworkElement)new TextBlock
				{
					Text = "\ue71d",
					FontFamily = MenuBarGlassTheme.Icons,
					FontSize = 15.0,
					Foreground = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.AccentArgb),
					Width = 18.0,
					Margin = new Thickness(0.0, 0.0, 10.0, 0.0),
					VerticalAlignment = VerticalAlignment.Center
				}));
				if (uIElement is Image target)
				{
					RenderOptions.SetBitmapScalingMode(target, BitmapScalingMode.HighQuality);
				}
				DockPanel.SetDock(uIElement, Dock.Left);
				dockPanel.Children.Add(uIElement);
				dockPanel.Children.Add(new TextBlock
				{
					Text = entry.Name,
					FontFamily = MenuBarGlassTheme.Font,
					FontSize = 13.0,
					FontWeight = (entry.Running ? FontWeights.SemiBold : FontWeights.Normal),
					Foreground = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.FgArgb),
					TextTrimming = TextTrimming.CharacterEllipsis,
					VerticalAlignment = VerticalAlignment.Center
				});
				Border element2 = MakeRow(dockPanel, entry.Name, menuBarGlassSpec, isActive: false, delegate
				{
					win?.Close();
					onLaunch(entry);
				});
				stackPanel2.Children.Add(element2);
			}
		}
		stackPanel.Children.Add(new ScrollViewer
		{
			Content = stackPanel2,
			MaxHeight = 400.0,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
		});
		stackPanel.Children.Add(Divider(menuBarGlassSpec));
		Border element3 = MakeSimpleActionRow("\ue71d", "Başlat menüsünü aç", "Win", menuBarGlassSpec, isDestructive: false, delegate
		{
			win?.Close();
			onOpenStart();
		});
		stackPanel.Children.Add(element3);
		win = new GlassFlyoutWindow(tag, anchor, scale, alignRight: false, "Uygulamalar", stackPanel, onClosed);
		win.CollectRows(stackPanel);
		_open = win;
		win.Show();
		return true;
	}

	public static bool ShowWindows(string tag, RECT anchor, double scale, IReadOnlyList<WindowGroup> groups, Func<OpenWindow, ImageSource?> iconLookup, Action<nint> onActivate, Action onTaskView, Action onShowDesktop, bool alignRight = false, Action? onClosed = null)
	{
		if (ToggleExisting(tag))
		{
			return false;
		}
		ControlPanelWindow.Close_();
		MenuBarGlassSpec menuBarGlassSpec = MenuBarGlassTheme.CurrentSpec();
		int num = groups.Sum((WindowGroup g) => g.Windows.Count);
		StackPanel stackPanel = new StackPanel
		{
			Width = 324.0,
			Margin = new Thickness(8.0, 8.0, 8.0, 8.0)
		};
		stackPanel.Children.Add(HeaderRow("Açık pencereler", (num > 0) ? num.ToString() : "", menuBarGlassSpec));
		StackPanel stackPanel2 = new StackPanel();
		GlassFlyoutWindow win = null;
		if (num == 0)
		{
			stackPanel2.Children.Add(EmptyRow("Açık pencere yok", menuBarGlassSpec));
		}
		else
		{
			foreach (WindowGroup group in groups)
			{
				if (groups.Count > 1)
				{
					stackPanel2.Children.Add(new TextBlock
					{
						Text = group.AppName,
						FontFamily = MenuBarGlassTheme.Font,
						FontSize = 11.5,
						FontWeight = FontWeights.SemiBold,
						Foreground = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.FgMutedArgb),
						Margin = new Thickness(8.0, 6.0, 8.0, 2.0),
						TextTrimming = TextTrimming.CharacterEllipsis
					});
				}
				foreach (OpenWindow window in group.Windows)
				{
					OpenWindow openWindow = window;
					nint handle = new IntPtr(openWindow.Handle);
					ImageSource imageSource = iconLookup(openWindow);
					DockPanel dockPanel = new DockPanel
					{
						LastChildFill = true
					};
					if (openWindow.Foreground)
					{
						Ellipse element = new Ellipse
						{
							Width = 6.0,
							Height = 6.0,
							Fill = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.AccentArgb),
							Margin = new Thickness(6.0, 0.0, 2.0, 0.0),
							VerticalAlignment = VerticalAlignment.Center
						};
						DockPanel.SetDock(element, Dock.Right);
						dockPanel.Children.Add(element);
					}
					UIElement uIElement = ((imageSource != null) ? ((FrameworkElement)new Image
					{
						Source = imageSource,
						Width = 16.0,
						Height = 16.0,
						Margin = new Thickness(0.0, 0.0, 9.0, 0.0),
						VerticalAlignment = VerticalAlignment.Center
					}) : ((FrameworkElement)new TextBlock
					{
						Text = "\ue737",
						FontFamily = MenuBarGlassTheme.Icons,
						FontSize = 14.0,
						Foreground = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.FgSecondaryArgb),
						Width = 16.0,
						Margin = new Thickness(0.0, 0.0, 9.0, 0.0),
						VerticalAlignment = VerticalAlignment.Center
					}));
					if (uIElement is Image target)
					{
						RenderOptions.SetBitmapScalingMode(target, BitmapScalingMode.HighQuality);
					}
					DockPanel.SetDock(uIElement, Dock.Left);
					dockPanel.Children.Add(uIElement);
					string text = OpenWindowList.Label(openWindow, 44);
					dockPanel.Children.Add(new TextBlock
					{
						Text = text,
						FontFamily = MenuBarGlassTheme.Font,
						FontSize = 13.0,
						FontWeight = (openWindow.Foreground ? FontWeights.SemiBold : FontWeights.Normal),
						Foreground = MenuBarGlassTheme.FrozenBrush(openWindow.Minimized ? menuBarGlassSpec.FgMutedArgb : menuBarGlassSpec.FgArgb),
						TextTrimming = TextTrimming.CharacterEllipsis,
						VerticalAlignment = VerticalAlignment.Center
					});
					Border border = MakeRow(dockPanel, group.AppName + ": " + text, menuBarGlassSpec, openWindow.Foreground, delegate
					{
						win?.Close();
						onActivate(handle);
					});
					border.ToolTip = openWindow.Title;
					stackPanel2.Children.Add(border);
				}
			}
		}
		stackPanel.Children.Add(new ScrollViewer
		{
			Content = stackPanel2,
			MaxHeight = 410.0,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
		});
		stackPanel.Children.Add(Divider(menuBarGlassSpec));
		stackPanel.Children.Add(MakeSimpleActionRow("\ue7c4", "Görev Görünümü", "Win+Tab", menuBarGlassSpec, isDestructive: false, delegate
		{
			win?.Close();
			onTaskView();
		}));
		stackPanel.Children.Add(MakeSimpleActionRow("\ue7f4", "Masaüstünü göster", "Win+D", menuBarGlassSpec, isDestructive: false, delegate
		{
			win?.Close();
			onShowDesktop();
		}));
		win = new GlassFlyoutWindow(tag, anchor, scale, alignRight, "Pencereler", stackPanel, onClosed);
		win.CollectRows(stackPanel);
		_open = win;
		win.Show();
		return true;
	}

	public static bool ShowAppWindowMenu(string tag, RECT anchor, double scale, string appName, IReadOnlyList<MenuBarWindowActionItem> items, Action<MenuBarWindowActionItem> onSelect, Action? onClosed = null)
	{
		if (ToggleExisting(tag))
		{
			return false;
		}
		ControlPanelWindow.Close_();
		MenuBarGlassSpec spec = MenuBarGlassTheme.CurrentSpec();
		StackPanel stackPanel = new StackPanel
		{
			Width = 264.0,
			Margin = new Thickness(8.0, 8.0, 8.0, 8.0)
		};
		stackPanel.Children.Add(HeaderRow(appName, "", spec));
		GlassFlyoutWindow win = null;
		foreach (MenuBarWindowActionItem item in items)
		{
			if (item.IsSeparator)
			{
				stackPanel.Children.Add(Divider(spec));
				continue;
			}
			MenuBarWindowActionItem captured = item;
			string glyph = item.Kind switch
			{
				MenuBarWindowActionKind.Minimize => "\ue921", 
				MenuBarWindowActionKind.ToggleMaximize => "\ue922", 
				MenuBarWindowActionKind.SnapLeft => "\ue973", 
				MenuBarWindowActionKind.SnapRight => "\ue974", 
				MenuBarWindowActionKind.CloseWindow => "\ue8bb", 
				MenuBarWindowActionKind.About => "\ue946", 
				MenuBarWindowActionKind.RevealLocation => "\ue8da", 
				MenuBarWindowActionKind.HideAllAppWindows => "\ue73b", 
				MenuBarWindowActionKind.HideOthers => "\ue8a1", 
				MenuBarWindowActionKind.QuitApp => "\ue7e8", 
				MenuBarWindowActionKind.OpenExplorer => "\ue8b7", 
				MenuBarWindowActionKind.OpenFolder => "\ue838", 
				MenuBarWindowActionKind.OpenTaskManager => "\ue9d9", 
				_ => "\ue713", 
			};
			stackPanel.Children.Add(MakeSimpleActionRow(glyph, captured.Text, captured.Shortcut, spec, captured.IsDestructive, delegate
			{
				win?.Close();
				onSelect(captured);
			}));
		}
		win = new GlassFlyoutWindow(tag, anchor, scale, alignRight: false, appName + " pencere menüsü", stackPanel, onClosed);
		win.CollectRows(stackPanel);
		_open = win;
		win.Show();
		return true;
	}

	private static bool ToggleExisting(string tag)
	{
		if (_open != null)
		{
			bool num = _open._tag == tag;
			_open.Close();
			if (num)
			{
				return true;
			}
		}
		return WasJustClosedFor(tag);
	}

	private static DockPanel HeaderRow(string title, string countText, MenuBarGlassSpec spec)
	{
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(8.0, 2.0, 8.0, 6.0),
			LastChildFill = true
		};
		if (!string.IsNullOrEmpty(countText))
		{
			TextBlock element = new TextBlock
			{
				Text = countText,
				FontFamily = MenuBarGlassTheme.Font,
				FontSize = 11.5,
				Foreground = MenuBarGlassTheme.FrozenBrush(spec.FgMutedArgb),
				VerticalAlignment = VerticalAlignment.Center
			};
			DockPanel.SetDock(element, Dock.Right);
			dockPanel.Children.Add(element);
		}
		dockPanel.Children.Add(new TextBlock
		{
			Text = title,
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 13.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = MenuBarGlassTheme.FrozenBrush(spec.FgArgb),
			TextTrimming = TextTrimming.CharacterEllipsis,
			VerticalAlignment = VerticalAlignment.Center
		});
		return dockPanel;
	}

	private static Border Divider(MenuBarGlassSpec spec)
	{
		return new Border
		{
			Height = 1.0,
			Margin = new Thickness(6.0, 5.0, 6.0, 5.0),
			Background = MenuBarGlassTheme.FrozenBrush(spec.PopupBorderArgb)
		};
	}

	private static TextBlock EmptyRow(string text, MenuBarGlassSpec spec)
	{
		return new TextBlock
		{
			Text = text,
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 12.5,
			Foreground = MenuBarGlassTheme.FrozenBrush(spec.FgMutedArgb),
			Margin = new Thickness(10.0, 8.0, 10.0, 8.0)
		};
	}

	private static Border MakeSimpleActionRow(string glyph, string text, string? shortcut, MenuBarGlassSpec spec, bool isDestructive, Action onClick)
	{
		DockPanel dockPanel = new DockPanel
		{
			LastChildFill = true
		};
		TextBlock element = new TextBlock
		{
			Text = glyph,
			FontFamily = MenuBarGlassTheme.Icons,
			FontSize = 13.5,
			Foreground = MenuBarGlassTheme.FrozenBrush(isDestructive ? 4294919482u : spec.FgSecondaryArgb),
			Width = 22.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		DockPanel.SetDock(element, Dock.Left);
		dockPanel.Children.Add(element);
		if (!string.IsNullOrEmpty(shortcut))
		{
			TextBlock element2 = new TextBlock
			{
				Text = shortcut,
				FontFamily = MenuBarGlassTheme.Font,
				FontSize = 11.5,
				Foreground = MenuBarGlassTheme.FrozenBrush(spec.FgMutedArgb),
				Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
				VerticalAlignment = VerticalAlignment.Center
			};
			DockPanel.SetDock(element2, Dock.Right);
			dockPanel.Children.Add(element2);
		}
		dockPanel.Children.Add(new TextBlock
		{
			Text = text,
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 13.0,
			Foreground = MenuBarGlassTheme.FrozenBrush(isDestructive ? 4294928737u : spec.FgArgb),
			TextTrimming = TextTrimming.CharacterEllipsis,
			VerticalAlignment = VerticalAlignment.Center
		});
		return MakeRow(dockPanel, text, spec, isActive: false, onClick);
	}

	private static Border MakeRow(UIElement content, string automationName, MenuBarGlassSpec spec, bool isActive, Action onClick)
	{
		Border hoverBg = new Border
		{
			CornerRadius = new CornerRadius(8.0),
			Background = MenuBarGlassTheme.FrozenBrush(spec.PopupRowHoverArgb),
			Opacity = 0.0,
			IsHitTestVisible = false
		};
		Border element = new Border
		{
			Padding = new Thickness(9.0, 6.0, 9.0, 6.0),
			Child = content
		};
		Grid grid = new Grid();
		grid.Children.Add(hoverBg);
		grid.Children.Add(element);
		Border obj = new Border
		{
			CornerRadius = new CornerRadius(8.0),
			Background = (isActive ? MenuBarGlassTheme.FrozenBrush(spec.PopupRowActiveArgb) : Brushes.Transparent),
			Child = grid,
			Tag = onClick
		};
		MenuBarGlassTheme.MakeAccessibleButton(obj, automationName, onClick, 8.0);
		obj.MouseEnter += delegate
		{
			MenuBarGlassTheme.AnimateHoverOpacity(hoverBg, show: true);
		};
		obj.MouseLeave += delegate
		{
			MenuBarGlassTheme.AnimateHoverOpacity(hoverBg, show: false);
		};
		obj.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			e.Handled = true;
			onClick();
		};
		return obj;
	}

	private void CollectRows(DependencyObject root)
	{
		int childrenCount = VisualTreeHelper.GetChildrenCount(root);
		for (int i = 0; i < childrenCount; i++)
		{
			DependencyObject child = VisualTreeHelper.GetChild(root, i);
			if (child is Border { Tag: Action tag } border)
			{
				_rowElements.Add(border);
				_rowActions.Add(tag);
			}
			else
			{
				CollectRows(child);
			}
		}
	}

	private void OnFlyoutKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Escape)
		{
			Close();
			e.Handled = true;
		}
		else if (_rowElements.Count != 0)
		{
			if (e.Key == Key.Down)
			{
				_focusedRow = (_focusedRow + 1) % _rowElements.Count;
				_rowElements[_focusedRow].Focus();
				e.Handled = true;
			}
			else if (e.Key == Key.Up)
			{
				_focusedRow = ((_focusedRow <= 0) ? (_rowElements.Count - 1) : (_focusedRow - 1));
				_rowElements[_focusedRow].Focus();
				e.Handled = true;
			}
		}
	}

	private void CloseOnOutsideClick()
	{
		if (!_closed && MenuBarGlassTheme.ShouldCloseOnOutsideInput(_hwnd))
		{
			Close();
		}
	}
}
