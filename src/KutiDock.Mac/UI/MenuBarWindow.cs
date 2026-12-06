using System;
using System.Collections.Generic;
using System.Diagnostics;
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
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.UI;

internal sealed class MenuBarWindow : Window
{
	private const double BarHeight = 26.0;

	private readonly MenuBars _owner;

	private readonly string _device;

	private readonly MenuBarGlass _glass = new MenuBarGlass();

	private readonly Grid _root = new Grid
	{
		Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0))
	};

	private readonly Border _glassSurface = new Border
	{
		IsHitTestVisible = false
	};

	private readonly Glass.LiquidGlassLayer _glassLayer;

	private readonly string _settingsPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KutiDock", "ayarlar.json");

	private readonly Border _topHairline = new Border
	{
		VerticalAlignment = VerticalAlignment.Top,
		Height = 1.0,
		IsHitTestVisible = false,
		SnapsToDevicePixels = true
	};

	private readonly Border _bottomHairline = new Border
	{
		VerticalAlignment = VerticalAlignment.Bottom,
		Height = 1.0,
		IsHitTestVisible = false,
		SnapsToDevicePixels = true
	};

	private readonly MenuBarGlassTheme.GlassPill _logoPill;

	private readonly MenuBarGlassTheme.GlassPill _appPill;

	private readonly TextBlock _appName;

	private readonly Border _segmentedTrack;

	private readonly Border _segmentDivider;

	private readonly MenuBarGlassTheme.GlassPill _appsPill;

	private readonly MenuBarGlassTheme.GlassPill _windowsPill;

	private readonly MenuBarGlassTheme.GlassPill _statsPill;

	private readonly TextBlock _statsText;

	private readonly MenuBarGlassTheme.GlassPill _agyPill;

	private readonly TextBlock _agyText;

	private readonly TrayIconsPanel? _tray;

	private readonly MenuBarGlassTheme.GlassPill _taskView;

	private readonly MenuBarGlassTheme.GlassPill _lang;

	private readonly MenuBarGlassTheme.GlassPill _status;

	private readonly MenuBarGlassTheme.GlassPill _control;

	private readonly MenuBarGlassTheme.GlassPill _clock;

	private readonly TextBlock _wifi;

	private readonly TextBlock _wifiBack;

	private readonly TextBlock _volume;

	private readonly TextBlock _battery;

	private readonly TextBlock _langText;

	private readonly TextBlock _clockText;

	private readonly List<MenuBarGlassTheme.GlassPill> _pills = new List<MenuBarGlassTheme.GlassPill>();

	private readonly List<TextBlock> _primaryTexts = new List<TextBlock>();

	private readonly List<TextBlock> _secondaryTexts = new List<TextBlock>();

	private readonly List<Shape> _shapes = new List<Shape>();

	private AppBar? _appBar;

	private nint _hwnd;

	private uint _taskbarCreatedMessage;

	private uint _explorerPid;

	private bool _fullscreen;

	private bool _explorerFullscreen;

	private bool _startOpenAtPress;

	private bool _placePending;

	private double _scale = 1.0;

	private nint _placedMonitor;

	public bool IsFullscreenHidden => _fullscreen;

	public MenuBarWindow(MenuBars owner, string device, TrayIconsPanel? tray)
	{
		_owner = owner;
		_device = device;
		_tray = tray;
		base.Title = "Kuti Dock Menu Bar";
		AutomationProperties.SetName(this, "Kuti Dock üst menü çubuğu");
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.ResizeMode = ResizeMode.NoResize;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.Topmost = true;
		base.UseLayoutRounding = true;
		base.WindowStartupLocation = WindowStartupLocation.Manual;
		base.Left = 0.0;
		base.Top = -100.0;
		base.Width = 100.0;
		base.Height = 26.0;
		_glass.Show();
		new WindowInteropHelper(this).Owner = _glass.Handle;
		_glassLayer = new Glass.LiquidGlassLayer(this, isMenuBar: true);
		_logoPill = AddPill(WindowsLogo(), 9.0, showIdleSurface: true, 10.0, new Thickness(0.0, 2.0, 4.0, 2.0));
		_logoPill.ToolTip = "Başlat (sağ tık: hızlı menü)";
		_logoPill.MouseLeftButtonDown += delegate
		{
			_startOpenAtPress = StartMenu.IsOpen(NativeMethods.GetForegroundWindow());
		};
		_logoPill.MouseLeftButtonUp += delegate
		{
			ToggleStartMenu();
		};
		_logoPill.MouseRightButtonUp += delegate
		{
			StartMenu.ShowQuickLinkMenu();
		};
		MenuBarGlassTheme.MakeAccessibleButton(_logoPill, "Başlat menüsü", ToggleStartMenu);
		_appName = PrimaryText("", 13.0, FontWeights.SemiBold);
		_appName.MaxWidth = 220.0;
		_appName.TextTrimming = TextTrimming.CharacterEllipsis;
		_appName.VerticalAlignment = VerticalAlignment.Center;
		_appPill = AddPill(_appName, 10.0, showIdleSurface: true, 10.0, new Thickness(0.0, 2.0, 4.0, 2.0));
		_appPill.ToolTip = "Öndeki uygulamanın pencere menüsü (küçült / büyüt / kapat)";
		_appPill.MouseLeftButtonUp += delegate
		{
			OpenAppWindowMenu();
		};
		MenuBarGlassTheme.MakeAccessibleButton(_appPill, "Öndeki uygulama menüsü", OpenAppWindowMenu);
		StackPanel child = SegmentLabel("\ue71d", "Uygulamalar");
		_appsPill = AddPill(child, 9.0, showIdleSurface: false, 9.5, new Thickness(0.0));
		_appsPill.Height = 19.0;
		_appsPill.ToolTip = "Sabitlenmiş ve sık uygulamalar";
		_appsPill.MouseLeftButtonUp += delegate
		{
			OpenAppsFlyout();
		};
		MenuBarGlassTheme.MakeAccessibleButton(_appsPill, "Uygulamalar", OpenAppsFlyout, 9.0);
		_segmentDivider = new Border
		{
			Width = 1.0,
			Height = 12.0,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(1.0, 0.0, 1.0, 0.0)
		};
		StackPanel child2 = SegmentLabel("\ue737", "Pencereler");
		_windowsPill = AddPill(child2, 9.0, showIdleSurface: false, 9.5, new Thickness(0.0));
		_windowsPill.Height = 19.0;
		_windowsPill.ToolTip = "Açık pencereler (tıkla: öne getir)";
		_windowsPill.MouseLeftButtonUp += delegate
		{
			OpenWindowsFlyout(_windowsPill, alignRight: false);
		};
		MenuBarGlassTheme.MakeAccessibleButton(_windowsPill, "Pencereler", delegate
		{
			OpenWindowsFlyout(_windowsPill, alignRight: false);
		}, 9.0);
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel.Children.Add(_appsPill);
		stackPanel.Children.Add(_segmentDivider);
		stackPanel.Children.Add(_windowsPill);
		_segmentedTrack = new Border
		{
			CornerRadius = new CornerRadius(10.5),
			BorderThickness = new Thickness(1.0),
			Height = 21.0,
			Margin = new Thickness(0.0, 2.0, 4.0, 2.0),
			VerticalAlignment = VerticalAlignment.Center,
			ClipToBounds = true,
			Child = stackPanel
		};
		_statsText = SecondaryText(MenuBarStatsText.FormatPill(null, null), 12.0, FontWeights.Medium);
		_statsText.VerticalAlignment = VerticalAlignment.Center;
		_statsPill = AddPill(_statsText, 9.0, showIdleSurface: true, 10.0, new Thickness(0.0, 2.0, 0.0, 2.0));
		_statsPill.ToolTip = MenuBarStatsText.FormatTooltip(null, null, 0uL, 0uL);
		_statsPill.MouseLeftButtonUp += delegate
		{
			OpenTaskManager();
		};
		MenuBarGlassTheme.MakeAccessibleButton(_statsPill, "Sistem durumu", OpenTaskManager);
		_agyText = SecondaryText("", 12.0, FontWeights.Medium);
		_agyText.VerticalAlignment = VerticalAlignment.Center;
		_agyPill = AddPill(_agyText, 9.0, showIdleSurface: true, 10.0, new Thickness(4.0, 2.0, 0.0, 2.0));
		_agyPill.Visibility = Visibility.Collapsed;
		_agyPill.MouseLeftButtonUp += delegate
		{
			OpenControlPanel();
		};
		MenuBarGlassTheme.MakeAccessibleButton(_agyPill, "Antigravity kota durumu", OpenControlPanel);
		_taskView = AddPill(Glyph("\ue7c4"), 8.0, showIdleSurface: false, 9.0, new Thickness(1.0, 2.0, 1.0, 2.0));
		_taskView.ToolTip = "Görev Görünümü (sağ tık: açık pencereler)";
		_taskView.MouseLeftButtonUp += delegate
		{
			TaskbarFeatures.TaskView();
		};
		_taskView.MouseRightButtonUp += delegate
		{
			OpenWindowsFlyout(_taskView, alignRight: true);
		};
		MenuBarGlassTheme.MakeAccessibleButton(_taskView, "Görev Görünümü", TaskbarFeatures.TaskView, 9.0);
		_langText = PrimaryText("", 12.0, FontWeights.SemiBold);
		_langText.VerticalAlignment = VerticalAlignment.Center;
		_lang = AddPill(_langText, 7.0, showIdleSurface: false, 9.0, new Thickness(1.0, 2.0, 1.0, 2.0));
		_lang.Visibility = Visibility.Collapsed;
		_lang.ToolTip = "Giriş dili (tıkla: değiştir, Win+Boşluk)";
		_lang.MouseLeftButtonUp += delegate
		{
			TaskbarFeatures.NextInputLanguage();
		};
		MenuBarGlassTheme.MakeAccessibleButton(_lang, "Giriş dili", TaskbarFeatures.NextInputLanguage, 9.0);
		_wifiBack = Glyph("\ue701");
		_wifiBack.Opacity = 0.3;
		_wifi = Glyph("\ue701");
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 0.0, 10.0, 0.0)
		};
		grid.Children.Add(_wifiBack);
		grid.Children.Add(_wifi);
		_volume = Glyph("\ue995");
		_volume.Margin = new Thickness(0.0, 0.0, 10.0, 0.0);
		_battery = Glyph("\uebaa");
		_battery.FontSize = 16.0;
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel2.Children.Add(grid);
		stackPanel2.Children.Add(_volume);
		stackPanel2.Children.Add(_battery);
		_status = AddPill(stackPanel2, 8.0, showIdleSurface: false, 9.0, new Thickness(1.0, 2.0, 1.0, 2.0));
		_status.MouseLeftButtonUp += delegate
		{
			ShellFlyouts.QuickSettings();
		};
		_status.MouseWheel += delegate(object _, MouseWheelEventArgs e)
		{
			double? num = AudioControl.Nudge(e.Delta);
			if (num.HasValue)
			{
				double valueOrDefault = num.GetValueOrDefault();
				_status.ToolTip = Loc.T("Volume: {0}%", (int)Math.Round(valueOrDefault * 100.0));
			}
			e.Handled = true;
		};
		_status.MouseDown += delegate(object _, MouseButtonEventArgs e)
		{
			if (e.ChangedButton == MouseButton.Middle)
			{
				AudioControl.ToggleMute();
				e.Handled = true;
			}
		};
		MenuBarGlassTheme.MakeAccessibleButton(_status, "Ağ, ses ve pil durumu", ShellFlyouts.QuickSettings, 9.0);
		_control = AddPill(Glyph("\ue713"), 8.0, showIdleSurface: false, 9.0, new Thickness(1.0, 2.0, 1.0, 2.0));
		_control.ToolTip = "Denetim Merkezi";
		_control.MouseLeftButtonUp += delegate
		{
			OpenControlPanel();
		};
		MenuBarGlassTheme.MakeAccessibleButton(_control, "Denetim Merkezi", OpenControlPanel, 9.0);
		ControlPanelWindow.OpenStateChanged += OnControlPanelOpenChanged;
		_clockText = PrimaryText("", 13.0, FontWeights.Normal);
		_clockText.VerticalAlignment = VerticalAlignment.Center;
		_clock = AddPill(_clockText, 8.0, showIdleSurface: false, 9.0, new Thickness(1.0, 2.0, 0.0, 2.0));
		_clock.MouseLeftButtonUp += delegate
		{
			ShellFlyouts.NotificationCenter();
		};
		MenuBarGlassTheme.MakeAccessibleButton(_clock, "Tarih ve saat", ShellFlyouts.NotificationCenter, 9.0);
		_root.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		_root.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		Grid.SetColumnSpan(_glassSurface, 2);
		Grid.SetColumnSpan(_topHairline, 2);
		Grid.SetColumnSpan(_bottomHairline, 2);
		_root.Children.Add(_glassLayer);
		_root.Children.Add(_glassSurface);
		_root.Children.Add(_topHairline);
		_root.Children.Add(_bottomHairline);
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(8.0, 0.0, 6.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			ClipToBounds = true
		};
		stackPanel3.Children.Add(_logoPill);
		stackPanel3.Children.Add(_appPill);
		stackPanel3.Children.Add(_segmentedTrack);
		stackPanel3.Children.Add(_statsPill);
		// 1.8.1: AG hapı menü çubuğundan kaldırıldı.
		Grid.SetColumn(stackPanel3, 0);
		StackPanel stackPanel4 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(4.0, 0.0, 8.0, 0.0)
		};
		if (_tray != null)
		{
			stackPanel4.Children.Add(_tray);
		}
		stackPanel4.Children.Add(_taskView);
		stackPanel4.Children.Add(_lang);
		stackPanel4.Children.Add(_status);
		stackPanel4.Children.Add(_control);
		stackPanel4.Children.Add(_clock);
		Grid.SetColumn(stackPanel4, 1);
		_root.Children.Add(stackPanel3);
		_root.Children.Add(stackPanel4);
		base.Content = _root;
	}

	protected override void OnSourceInitialized(EventArgs e)
	{
		base.OnSourceInitialized(e);
		_hwnd = new WindowInteropHelper(this).Handle;
		NativeMethods.MakeToolWindow(_hwnd);
		HwndSource.FromHwnd(_hwnd).AddHook(WndProc);
		_taskbarCreatedMessage = NativeMethods.RegisterWindowMessage("TaskbarCreated");
		_explorerPid = TaskbarState.ExplorerProcessId();
		_appBar = new AppBar(_hwnd);
		_appBar.Register();
		base.DpiChanged += delegate
		{
			SchedulePlace();
		};
		Place();
		ApplyTheme();
		ShowAppName(_owner.AppName);
		ShowClock(_owner.ClockText, _owner.ClockTip);
	}

	protected override void OnClosed(EventArgs e)
	{
		ControlPanelWindow.OpenStateChanged -= OnControlPanelOpenChanged;
		if (_tray?.Parent is Panel panel)
		{
			panel.Children.Remove(_tray);
		}
		_appBar?.Dispose();
		_appBar = null;
		_glass.Close();
		base.OnClosed(e);
	}

	public void ApplyTheme()
	{
		_glass.ApplyTheme();
		MenuBarGlassSpec menuBarGlassSpec = MenuBarGlassTheme.CurrentSpec();
		_glassSurface.Background = (menuBarGlassSpec.Acrylic ? ((Brush)MenuBarGlassTheme.VerticalGradient(menuBarGlassSpec.BarFillStops, ensureHitTest: true)) : ((Brush)MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.OpaqueFillArgb)));
		MenuBars owner = _owner;
		LiquidGlassPreset? glassPreset = (owner.GlassPreset.Equals("off", StringComparison.OrdinalIgnoreCase) ? null : LiquidGlassPresets.ById(owner.GlassPreset));
		_glassLayer.Apply(glassPreset, owner.GlassIntensity, menuBarGlassSpec.Dark);
		_topHairline.Background = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.TopHairlineArgb);
		_bottomHairline.Background = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.BottomHairlineArgb);
		_segmentedTrack.Background = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.PillFillArgb);
		_segmentedTrack.BorderBrush = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.PillBorderArgb);
		_segmentDivider.Background = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.PillBorderArgb);
		SolidColorBrush solidColorBrush = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.FgArgb);
		SolidColorBrush foreground = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.FgSecondaryArgb);
		foreach (TextBlock primaryText in _primaryTexts)
		{
			primaryText.Foreground = solidColorBrush;
		}
		foreach (TextBlock secondaryText in _secondaryTexts)
		{
			secondaryText.Foreground = foreground;
		}
		foreach (Shape shape in _shapes)
		{
			shape.Fill = solidColorBrush;
		}
		foreach (MenuBarGlassTheme.GlassPill pill in _pills)
		{
			pill.ApplySpec(menuBarGlassSpec);
		}
		if (_tray != null)
		{
			_tray.HoverBrush = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.PillHoverArgb);
		}
		ControlPanelWindow.RefreshOpenTheme();
	}

	public void Reactivate()
	{
		_glass.Reactivate();
	}

	private void ToggleStartMenu()
	{
		if (!_startOpenAtPress || StartMenu.IsOpen(NativeMethods.GetForegroundWindow()))
		{
			StartMenu.Toggle();
		}
	}

	private void OpenAppWindowMenu()
	{
		RECT anchor = ScreenRect(_appPill);
		nint target = _owner.ActiveWindow;
		bool isDesktop = _owner.ActiveIsDesktop || target == IntPtr.Zero || !NativeMethods.IsWindow(target);
		bool isZoomed = !isDesktop && NativeMethods.IsZoomed(target);
		List<MenuBarWindowActionItem> items = MenuBarWindowMenu.For(_owner.AppName, isDesktop, isZoomed, !isDesktop);
		if (GlassFlyoutWindow.ShowAppWindowMenu("app:" + _device, anchor, _scale, MenuBarLayoutModel.TruncateAppName(_owner.AppName, 24), items, delegate(MenuBarWindowActionItem item)
		{
			MenuBarProviders.ExecuteWindowAction(target, _owner.AppName, isDesktop, item, delegate(AboutInfo info)
			{
				AboutWindow.Show(info);
			});
		}, delegate
		{
			_appPill.SetActive(active: false);
		}))
		{
			_appPill.SetActive(active: true);
		}
	}

	private void OpenAppsFlyout()
	{
		RECT anchor = ScreenRect(_appsPill);
		List<OpenWindow> openWindows;
		try
		{
			openWindows = OpenWindows.Enumerate();
		}
		catch
		{
			openWindows = new List<OpenWindow>();
		}
		List<MenuAppEntry> apps = MenuBarProviders.GetApps(openWindows);
		if (GlassFlyoutWindow.ShowApps("apps:" + _device, anchor, _scale, apps, MenuBarProviders.IconFor, delegate(MenuAppEntry entry)
		{
			Launcher.LaunchTarget(entry.Target, entry.Arguments, entry.Name);
		}, StartMenu.Toggle, delegate
		{
			_appsPill.SetActive(active: false);
		}))
		{
			_appsPill.SetActive(active: true);
		}
	}

	private void OpenWindowsFlyout(MenuBarGlassTheme.GlassPill anchorPill, bool alignRight)
	{
		RECT anchor = ScreenRect(anchorPill);
		List<OpenWindow> windows;
		try
		{
			windows = OpenWindows.Enumerate();
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Open windows");
			windows = new List<OpenWindow>();
		}
		List<WindowGroup> groups = MenuBarWindows.PrepareGroups(windows);
		if (GlassFlyoutWindow.ShowWindows((alignRight ? "taskwin:" : "win:") + _device, anchor, _scale, groups, MenuBarProviders.IconForWindow, WindowActions.Activate, TaskbarFeatures.TaskView, TaskbarFeatures.ShowDesktop, alignRight, delegate
		{
			anchorPill.SetActive(active: false);
		}))
		{
			anchorPill.SetActive(active: true);
		}
	}

	private static void OpenTaskManager()
	{
		try
		{
			Process.Start(new ProcessStartInfo("taskmgr.exe")
			{
				UseShellExecute = true
			})?.Dispose();
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Opening Task Manager");
		}
	}

	private void OpenControlPanel()
	{
		ControlPanelWindow.Toggle(ScreenRect(_control), _scale, _owner.Status, _device);
	}

	private void OnControlPanelOpenChanged(string device, bool open)
	{
		if (string.Equals(device, _device, StringComparison.OrdinalIgnoreCase))
		{
			_control.SetActive(open);
		}
	}

	private RECT ScreenRect(FrameworkElement el)
	{
		Point point = el.PointToScreen(new Point(0.0, 0.0));
		double dpiScaleX = VisualTreeHelper.GetDpi(this).DpiScaleX;
		return new RECT((int)point.X, (int)point.Y, (int)(point.X + el.ActualWidth * dpiScaleX), (int)(point.Y + el.ActualHeight * dpiScaleX));
	}

	public void SchedulePlace(bool forget = false)
	{
		if (forget)
		{
			_appBar?.ForgetPosition();
		}
		if (!_placePending)
		{
			_placePending = true;
			base.Dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)delegate
			{
				_placePending = false;
				Place();
			});
		}
	}

	private void Place()
	{
		if (_hwnd == IntPtr.Zero || _appBar == null)
		{
			return;
		}
		Display display = Displays.All().FirstOrDefault((Display d) => string.Equals(d.DeviceName, _device, StringComparison.OrdinalIgnoreCase));
		if (display.Handle != IntPtr.Zero)
		{
			if (_placedMonitor != IntPtr.Zero && _placedMonitor != display.Handle)
			{
				_appBar.Reset();
			}
			_placedMonitor = display.Handle;
			_scale = ((display.Scale > 0.0) ? display.Scale : 1.0);
			int num = (int)Math.Ceiling(26.0 * _scale);
			RECT rECT = _appBar.SetPosition(1u, display.Bounds, num);
			RECT rECT2 = new RECT(display.Bounds.Left, rECT.Top, display.Bounds.Right, rECT.Top + num);
			if (!NativeMethods.GetWindowRect(_hwnd, out var rect) || !rect.Equals(rECT2))
			{
				NativeMethods.SetWindowPos(_hwnd, NativeMethods.HWND_TOPMOST, rECT2.Left, rECT2.Top, rECT2.Width, rECT2.Height, 16u);
			}
			_glass.SetBounds(rECT2);
			_root.Width = (double)rECT2.Width / _scale;
			_root.Height = (double)rECT2.Height / _scale;
			double height = 1.0 / _scale;
			_topHairline.Height = height;
			_bottomHairline.Height = height;
			_tray?.SetHostRect(rECT2);
		}
	}

	private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
	{
		switch (msg)
		{
		case 33:
			handled = true;
			return 3;
		case 126:
			SchedulePlace(forget: true);
			_owner.ScheduleFullscreenCheck(burst: true);
			return IntPtr.Zero;
		case 71:
			_appBar?.NotifyWindowPosChanged();
			return IntPtr.Zero;
		default:
			if (msg == _taskbarCreatedMessage && _taskbarCreatedMessage != 0)
			{
				uint num = TaskbarState.ExplorerProcessId();
				if (num != 0 && num != _explorerPid)
				{
					_explorerPid = num;
					_appBar?.Reregister();
					SchedulePlace(forget: true);
				}
			}
			else if (_appBar != null && msg == _appBar.CallbackMessage)
			{
				switch ((int)wParam)
				{
				case 1:
					SchedulePlace();
					break;
				case 2:
					_explorerFullscreen = lParam != IntPtr.Zero;
					UpdateFullscreen();
					_owner.ScheduleFullscreenCheck(burst: true);
					break;
				}
			}
			return IntPtr.Zero;
		}
	}

	public void UpdateFullscreen()
	{
		if (_hwnd == IntPtr.Zero)
		{
			return;
		}
		nint num = ((_placedMonitor != IntPtr.Zero) ? _placedMonitor : NativeMethods.MonitorFromWindow(_hwnd, 2u));
		nint foregroundWindow = NativeMethods.GetForegroundWindow();
		string text = ((foregroundWindow != IntPtr.Zero) ? NativeMethods.GetClassName(foregroundWindow) : "");
		bool flag = ((text == "Progman" || text == "WorkerW") ? true : false);
		bool foregroundIsDesktop = flag;
		bool singleMonitor = NativeMethods.GetSystemMetrics(80) <= 1;
		bool scanCovered = false;
		MONITORINFO info = new MONITORINFO
		{
			cbSize = Marshal.SizeOf<MONITORINFO>()
		};
		if (num != IntPtr.Zero && NativeMethods.GetMonitorInfo(num, ref info))
		{
			RECT rcMonitor = info.rcMonitor;
			try
			{
				scanCovered = ZOrderScan.Covered(new Box(rcMonitor.Left, rcMonitor.Top, rcMonitor.Right, rcMonitor.Bottom));
			}
			catch (Exception ex)
			{
				Log.Error(ex, "Fullscreen scan");
			}
		}
		SetFullscreen(FullscreenDecision.Hides(Covers(foregroundWindow, text, num), scanCovered, _explorerFullscreen, singleMonitor, foregroundIsDesktop));
	}

	private static bool Covers(nint fg, string cls, nint monitor)
	{
		if (fg == IntPtr.Zero || monitor == IntPtr.Zero || !NativeMethods.IsWindowVisible(fg) || NativeMethods.IsCloaked(fg))
		{
			return false;
		}
		if (NativeMethods.MonitorFromWindow(fg, 2u) != monitor)
		{
			return false;
		}
		NativeMethods.GetWindowThreadProcessId(fg, out var processId);
		if (processId == Environment.ProcessId)
		{
			return false;
		}
		MONITORINFO info = new MONITORINFO
		{
			cbSize = Marshal.SizeOf<MONITORINFO>()
		};
		if (!NativeMethods.GetWindowRect(fg, out var rect) || !NativeMethods.GetMonitorInfo(monitor, ref info))
		{
			return false;
		}
		RECT rcMonitor = info.rcMonitor;
		Box box = new Box(rcMonitor.Left, rcMonitor.Top, rcMonitor.Right, rcMonitor.Bottom);
		bool hasCaption = ((ulong)NativeMethods.GetWindowLongPtr(fg, -16) & 0xC00000uL) == 12582912;
		return FullscreenRule.HidesDock(new Box(rect.Left, rect.Top, rect.Right, rect.Bottom), box, box, NativeMethods.IsZoomed(fg), cls, hasCaption);
	}

	private void SetFullscreen(bool fullscreen)
	{
		if (_fullscreen != fullscreen)
		{
			_fullscreen = fullscreen;
			Log.Info("Menu bar " + _device + ": " + (fullscreen ? "hidden (full-screen app)" : "shown"));
			if (fullscreen)
			{
				GlassFlyoutWindow.Close_();
				ControlPanelWindow.Close_();
				NativeMethods.ShowWindow(_hwnd, 0);
				_glass.SetVisible(visible: false);
			}
			else
			{
				_glass.SetVisible(visible: true);
				NativeMethods.ShowWindow(_hwnd, 4);
				NativeMethods.SetWindowPos(_hwnd, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0, 19u);
			}
		}
	}

	public void ShowLanguage(string? code, bool multiple)
	{
		_langText.Text = code ?? "";
		_lang.Visibility = ((!(code != null && multiple)) ? Visibility.Collapsed : Visibility.Visible);
	}

	public void ShowAppName(string name)
	{
		string text = MenuBarLayoutModel.TruncateAppName(name);
		_appName.Text = text;
		AutomationProperties.SetName(_appPill, "Öndeki uygulama: " + text);
	}

	public void ShowClock(string text, string tip)
	{
		_clockText.Text = text;
		_clock.ToolTip = tip;
		AutomationProperties.SetName(_clock, "Tarih ve saat: " + text);
	}

	public void ShowStatus(SystemStatus s)
	{
		_wifiBack.Visibility = ((s.Network != NetworkKind.Wifi) ? Visibility.Collapsed : Visibility.Visible);
		TextBlock wifi = _wifi;
		(string, string) tuple;
		string item;
		switch (s.Network)
		{
		case NetworkKind.Wifi:
		{
			int wifiSignal = s.WifiSignal;
			item = ((wifiSignal < 50) ? ((wifiSignal >= 25) ? "\ue873" : "\ue872") : ((wifiSignal >= 75) ? "\ue701" : "\ue874"));
			tuple = (item, Loc.T("Wi-Fi: signal {0}%", s.WifiSignal));
			break;
		}
		case NetworkKind.Ethernet:
			tuple = ("\ue839", Loc.T("Ethernet: connected"));
			break;
		default:
			tuple = ("\uf384", Loc.T("No Internet connection"));
			break;
		}
		(string, string) tuple2 = tuple;
		wifi.Text = tuple2.Item1;
		string item2 = tuple2.Item2;
		int num = (int)Math.Round(s.Volume.GetValueOrDefault() * 100.0);
		wifi = _volume;
		if (!s.Volume.HasValue || s.Muted)
		{
			item = "\ue74f";
		}
		else
		{
			string text = ((num < 34) ? ((num != 0) ? "\ue993" : "\ue992") : ((num >= 67) ? "\ue995" : "\ue994"));
			item = text;
		}
		wifi.Text = item;
		string item3 = ((!s.Volume.HasValue) ? Loc.T("No audio device") : (s.Muted ? Loc.T("Volume: muted") : Loc.T("Volume: {0}%", num)));
		_battery.Visibility = ((!s.HasBattery) ? Visibility.Collapsed : Visibility.Visible);
		int num2 = (int)Math.Round((double)(s.BatteryPercent ?? 100) / 10.0);
		_battery.Text = ((char)((s.Charging ? 60331 : 60320) + num2)).ToString();
		int? batteryPercent = s.BatteryPercent;
		object obj;
		if (batteryPercent.HasValue)
		{
			int valueOrDefault = batteryPercent.GetValueOrDefault();
			obj = (s.Charging ? Loc.T("Battery: {0}% (charging)", valueOrDefault) : Loc.T("Battery: {0}%", valueOrDefault));
		}
		else
		{
			obj = Loc.T("Battery");
		}
		string item4 = (string)obj;
		List<string> list = new List<string> { item2, item3 };
		if (s.HasBattery)
		{
			list.Add(item4);
		}
		_status.ToolTip = string.Join("\n", list);
		string text2 = MenuBarStatsText.FormatPill(s.CpuPercent, s.RamPercent);
		_statsText.Text = text2;
		_statsPill.ToolTip = MenuBarStatsText.FormatTooltip(s.CpuPercent, s.RamPercent, s.RamUsedBytes, s.RamTotalBytes);
		AutomationProperties.SetName(_statsPill, "Sistem durumu: " + text2);
		_agyPill.Visibility = Visibility.Collapsed;
	}

	private MenuBarGlassTheme.GlassPill AddPill(UIElement child, double padding, bool showIdleSurface, double cornerRadius, Thickness margin)
	{
		MenuBarGlassTheme.GlassPill glassPill = new MenuBarGlassTheme.GlassPill(child, padding, showIdleSurface, cornerRadius, margin);
		_pills.Add(glassPill);
		return glassPill;
	}

	private StackPanel SegmentLabel(string iconGlyph, string title)
	{
		StackPanel obj = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		TextBlock textBlock = new TextBlock
		{
			Text = iconGlyph,
			FontFamily = MenuBarGlassTheme.Icons,
			FontSize = 12.0,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 5.0, 0.0)
		};
		_secondaryTexts.Add(textBlock);
		TextBlock textBlock2 = PrimaryText(title, 13.0, FontWeights.Normal);
		textBlock2.VerticalAlignment = VerticalAlignment.Center;
		obj.Children.Add(textBlock);
		obj.Children.Add(textBlock2);
		return obj;
	}

	private TextBlock PrimaryText(string text, double size, FontWeight weight)
	{
		TextBlock textBlock = CreateTextBlock(text, size, weight);
		_primaryTexts.Add(textBlock);
		return textBlock;
	}

	private TextBlock SecondaryText(string text, double size, FontWeight weight)
	{
		TextBlock textBlock = CreateTextBlock(text, size, weight);
		_secondaryTexts.Add(textBlock);
		return textBlock;
	}

	private static TextBlock CreateTextBlock(string text, double size, FontWeight weight)
	{
		TextBlock obj = new TextBlock
		{
			Text = text,
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = size,
			FontWeight = weight
		};
		TextOptions.SetTextFormattingMode(obj, TextFormattingMode.Display);
		return obj;
	}

	private TextBlock Glyph(string glyph)
	{
		TextBlock textBlock = PrimaryText(glyph, 14.0, FontWeights.Normal);
		textBlock.FontFamily = MenuBarGlassTheme.Icons;
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		return textBlock;
	}

	private UIElement WindowsLogo()
	{
		Grid grid = new Grid
		{
			Width = 11.6,
			Height = 11.6,
			VerticalAlignment = VerticalAlignment.Center
		};
		for (int i = 0; i < 2; i++)
		{
			for (int j = 0; j < 2; j++)
			{
				Rectangle rectangle = new Rectangle
				{
					Width = 5.2,
					Height = 5.2,
					RadiusX = 0.8,
					RadiusY = 0.8,
					HorizontalAlignment = ((j != 0) ? HorizontalAlignment.Right : HorizontalAlignment.Left),
					VerticalAlignment = ((i != 0) ? VerticalAlignment.Bottom : VerticalAlignment.Top)
				};
				_shapes.Add(rectangle);
				grid.Children.Add(rectangle);
			}
		}
		return grid;
	}
}
