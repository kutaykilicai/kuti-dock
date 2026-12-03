using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.UI;

internal sealed class ControlPanelWindow : Window
{
	private static ControlPanelWindow? _open;

	private static long _lastClose;

	private readonly DispatcherTimer _outsideClickWatch = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(40.0)
	};

	private readonly DispatcherTimer _refresh = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(1500.0)
	};

	private readonly SystemStatus? _status;

	private readonly string _anchorTag;

	private readonly double _scale;

	private readonly MenuBarGlassTheme.GlassPlate _panel;

	private readonly TextBlock _titleText;

	private readonly Border _statsBadge;

	private readonly TextBlock _statsBadgeText;

	private readonly Border _volumeCard;

	private readonly Border _brightnessCard;

	private readonly TextBlock _brightnessHeader;

	private readonly StackPanel _brightnessRows = new StackPanel();

	private readonly MonitorBrightnessController _brightness = new MonitorBrightnessController();

	private readonly List<(MonitorBrightnessInfo Info, Grid Bar, Border Track, Border Fill, Border Thumb, TextBlock Name, TextBlock Value)> _brightnessSliders = new List<(MonitorBrightnessInfo, Grid, Border, Border, Border, TextBlock, TextBlock)>();

	private readonly Border _agyCard;

	private readonly TextBlock _agyTitle;

	private readonly Border _agyStaleBadge;

	private readonly TextBlock _agyStaleText;

	private readonly StackPanel _agyBody = new StackPanel();

	private readonly Border _windowsCard;

	private readonly StackPanel _windows = new StackPanel();

	private readonly TextBlock _windowsHeader;

	private readonly TextBlock _speaker;

	private readonly TextBlock _volumeLabel;

	private readonly TextBlock _volumePercent;

	private readonly Border _track = new Border
	{
		Height = 20.0,
		CornerRadius = new CornerRadius(10.0),
		VerticalAlignment = VerticalAlignment.Center
	};

	private readonly Border _fill = new Border
	{
		Height = 20.0,
		CornerRadius = new CornerRadius(10.0),
		HorizontalAlignment = HorizontalAlignment.Left,
		VerticalAlignment = VerticalAlignment.Center
	};

	private readonly Border _thumb = new Border
	{
		Width = 14.0,
		Height = 14.0,
		CornerRadius = new CornerRadius(7.0),
		Background = Brushes.White,
		HorizontalAlignment = HorizontalAlignment.Left,
		VerticalAlignment = VerticalAlignment.Center
	};

	private readonly Grid _bar = new Grid
	{
		Height = 24.0,
		Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)),
		Cursor = Cursors.Hand,
		ClipToBounds = true
	};

	private readonly Border _muteSwitchTrack;

	private readonly Ellipse _muteSwitchKnob;

	private readonly TranslateTransform _muteKnobShift = new TranslateTransform();

	private readonly List<Border> _tileCards = new List<Border>();

	private readonly List<Border> _tileHoverLayers = new List<Border>();

	private readonly List<Border> _tileBadges = new List<Border>();

	private readonly List<TextBlock> _tileLabels = new List<TextBlock>();

	private readonly List<(Border Row, Border Hover, TextBlock App, TextBlock Title, bool Foreground)> _windowRows = new List<(Border, Border, TextBlock, TextBlock, bool)>();

	private MenuBarGlassSpec _spec;

	private nint _hwnd;

	private double _level;

	private bool _muted;

	private bool _dragging;

	private bool _draggingBrightness;

	private bool _closed;

	private bool _settled;

	private string _windowsKey = "";

	private AgyUsageReport? _agyOverride;

	public static bool IsOpen => _open != null;

	public static event Action<string, bool>? OpenStateChanged;

	public static void Close_()
	{
		_open?.Close();
	}

	public static void RefreshOpenTheme()
	{
		_open?.ApplyTheme();
	}

	public static void Toggle(RECT anchor, double scale, SystemStatus? status = null, string anchorTag = "")
	{
		if (_open != null)
		{
			_open.Close();
		}
		else if (Environment.TickCount64 - _lastClose >= 280)
		{
			GlassFlyoutWindow.Close_();
			_open = new ControlPanelWindow(anchor, scale, status, anchorTag);
			ControlPanelWindow.OpenStateChanged?.Invoke(anchorTag, arg2: true);
			_open.Show();
		}
	}

	private ControlPanelWindow(RECT anchor, double scale, SystemStatus? status, string anchorTag)
	{
		ControlPanelWindow controlPanelWindow = this;
		_scale = scale;
		_status = status;
		_anchorTag = anchorTag;
		_spec = MenuBarGlassTheme.CurrentSpec();
		base.Title = "Kuti Dock Denetim Merkezi";
		AutomationProperties.SetName(this, "Denetim Merkezi");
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
		base.Closed += delegate
		{
			controlPanelWindow._closed = true;
			controlPanelWindow._outsideClickWatch.Stop();
			controlPanelWindow._refresh.Stop();
			if (controlPanelWindow._status != null)
			{
				controlPanelWindow._status.Changed -= controlPanelWindow.OnStatusChanged;
			}
			controlPanelWindow._brightness.Dispose();
			GlassInterop.SetBlur(controlPanelWindow._hwnd, on: false);
			if (_open == controlPanelWindow)
			{
				_open = null;
			}
			_lastClose = Environment.TickCount64;
			ControlPanelWindow.OpenStateChanged?.Invoke(controlPanelWindow._anchorTag, arg2: false);
		};
		base.KeyDown += delegate(object _, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				controlPanelWindow.Close();
				e.Handled = true;
			}
		};
		StackPanel stackPanel = new StackPanel
		{
			Width = 316.0,
			Margin = new Thickness(14.0)
		};
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(2.0, 0.0, 2.0, 10.0),
			LastChildFill = true
		};
		_statsBadgeText = new TextBlock
		{
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 11.0,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center
		};
		_statsBadge = new Border
		{
			CornerRadius = new CornerRadius(999.0),
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(8.0, 2.0, 8.0, 2.0),
			VerticalAlignment = VerticalAlignment.Center,
			Child = _statsBadgeText
		};
		DockPanel.SetDock(_statsBadge, Dock.Right);
		dockPanel.Children.Add(_statsBadge);
		_titleText = new TextBlock
		{
			Text = "Denetim Merkezi",
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 15.0,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center
		};
		dockPanel.Children.Add(_titleText);
		stackPanel.Children.Add(dockPanel);
		UniformGrid uniformGrid = new UniformGrid
		{
			Columns = 2
		};
		uniformGrid.Children.Add(Tile("\ue7c4", "Görev Görünümü", TaskbarFeatures.TaskView, leftCol: true));
		uniformGrid.Children.Add(Tile("\ue7f4", "Masaüstünü göster", TaskbarFeatures.ShowDesktop, leftCol: false));
		uniformGrid.Children.Add(Tile("\uea8f", "Bildirimler", ShellFlyouts.NotificationCenter, leftCol: true));
		uniformGrid.Children.Add(Tile("\ue701", "Hızlı ayarlar", ShellFlyouts.QuickSettings, leftCol: false));
		uniformGrid.Children.Add(Tile("\ue71d", "Widget'lar", TaskbarFeatures.Widgets, leftCol: true));
		uniformGrid.Children.Add(Tile("\ue721", "Ara", TaskbarFeatures.Search, leftCol: false));
		uniformGrid.Children.Add(Tile("\ue722", "Ekran alıntısı", TaskbarFeatures.Snip, leftCol: true));
		uniformGrid.Children.Add(Tile("\ue713", "Windows Ayarları", TaskbarFeatures.Settings, leftCol: false));
		stackPanel.Children.Add(uniformGrid);
		DockPanel dockPanel2 = new DockPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0),
			LastChildFill = true
		};
		_speaker = new TextBlock
		{
			Text = "\ue767",
			FontFamily = MenuBarGlassTheme.Icons,
			FontSize = 15.0,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 7.0, 0.0)
		};
		_volumeLabel = new TextBlock
		{
			Text = "Ses",
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 13.0,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center
		};
		_volumePercent = new TextBlock
		{
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 12.0,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(8.0, 0.0, 10.0, 0.0)
		};
		_muteSwitchKnob = new Ellipse
		{
			Width = 14.0,
			Height = 14.0,
			Fill = Brushes.White,
			HorizontalAlignment = HorizontalAlignment.Left,
			Margin = new Thickness(2.0, 0.0, 0.0, 0.0),
			RenderTransform = _muteKnobShift
		};
		_muteSwitchTrack = new Border
		{
			Width = 34.0,
			Height = 18.0,
			CornerRadius = new CornerRadius(9.0),
			Child = _muteSwitchKnob,
			VerticalAlignment = VerticalAlignment.Center
		};
		MenuBarGlassTheme.MakeAccessibleButton(_muteSwitchTrack, "Sesi kapat veya aç", ToggleMute, 9.0);
		_muteSwitchTrack.ToolTip = "Sessiz anahtarı";
		_muteSwitchTrack.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			controlPanelWindow.ToggleMute();
			e.Handled = true;
		};
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel2.Children.Add(_volumePercent);
		stackPanel2.Children.Add(_muteSwitchTrack);
		DockPanel.SetDock(stackPanel2, Dock.Right);
		dockPanel2.Children.Add(stackPanel2);
		Border border = new Border
		{
			Background = Brushes.Transparent,
			Padding = new Thickness(0.0, 2.0, 4.0, 2.0)
		};
		border.Child = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Children = 
			{
				(UIElement)_speaker,
				(UIElement)_volumeLabel
			}
		};
		MenuBarGlassTheme.MakeAccessibleButton(border, "Sessize al / aç", ToggleMute, 8.0);
		border.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			controlPanelWindow.ToggleMute();
			e.Handled = true;
		};
		dockPanel2.Children.Add(border);
		_bar.Children.Add(_track);
		_bar.Children.Add(_fill);
		_bar.Children.Add(_thumb);
		AutomationProperties.SetName(_bar, "Ses düzeyi kaydırıcısı");
		_bar.SizeChanged += delegate
		{
			controlPanelWindow.ApplyLevel();
		};
		_bar.MouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
		{
			controlPanelWindow._dragging = true;
			controlPanelWindow._bar.CaptureMouse();
			controlPanelWindow.SetFromMouse(e);
		};
		_bar.MouseMove += delegate(object _, MouseEventArgs e)
		{
			if (controlPanelWindow._dragging)
			{
				controlPanelWindow.SetFromMouse(e);
			}
		};
		_bar.MouseLeftButtonUp += delegate
		{
			controlPanelWindow._dragging = false;
			controlPanelWindow._bar.ReleaseMouseCapture();
		};
		_bar.MouseWheel += delegate(object _, MouseWheelEventArgs e)
		{
			double? num3 = AudioControl.Nudge(e.Delta);
			if (num3.HasValue)
			{
				double valueOrDefault = num3.GetValueOrDefault();
				controlPanelWindow._level = valueOrDefault;
				controlPanelWindow.ApplyLevel();
			}
		};
		StackPanel child = new StackPanel
		{
			Children = 
			{
				(UIElement)dockPanel2,
				(UIElement)_bar
			}
		};
		_volumeCard = new Border
		{
			CornerRadius = new CornerRadius(14.0),
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(12.0, 10.0, 12.0, 10.0),
			Margin = new Thickness(0.0, 4.0, 0.0, 8.0),
			Child = child
		};
		stackPanel.Children.Add(_volumeCard);
		_brightnessHeader = new TextBlock
		{
			Text = "Monitör parlaklığı",
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 12.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		StackPanel child2 = new StackPanel
		{
			Children = 
			{
				(UIElement)_brightnessHeader,
				(UIElement)_brightnessRows
			}
		};
		_brightnessCard = new Border
		{
			CornerRadius = new CornerRadius(12.0),
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(12.0, 9.0, 12.0, 9.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0),
			Child = child2
		};
		stackPanel.Children.Add(_brightnessCard);
		DockPanel dockPanel3 = new DockPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 4.0),
			LastChildFill = true
		};
		_agyStaleText = new TextBlock
		{
			Text = "eski",
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 10.5,
			FontWeight = FontWeights.SemiBold
		};
		_agyStaleBadge = new Border
		{
			CornerRadius = new CornerRadius(999.0),
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(6.0, 1.0, 6.0, 1.0),
			VerticalAlignment = VerticalAlignment.Center,
			Visibility = Visibility.Collapsed,
			Child = _agyStaleText
		};
		DockPanel.SetDock(_agyStaleBadge, Dock.Right);
		dockPanel3.Children.Add(_agyStaleBadge);
		_agyTitle = new TextBlock
		{
			Text = "Antigravity",
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 12.0,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center
		};
		dockPanel3.Children.Add(_agyTitle);
		StackPanel child3 = new StackPanel
		{
			Children = 
			{
				(UIElement)dockPanel3,
				(UIElement)_agyBody
			}
		};
		_agyCard = new Border
		{
			CornerRadius = new CornerRadius(12.0),
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(12.0, 9.0, 12.0, 9.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0),
			Child = child3
		};
		// 1.8.1: Antigravity kartı Denetim Merkezi'nde gösterilmez; Cursor paneline taşındı.
		_windowsHeader = new TextBlock
		{
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 12.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(4.0, 0.0, 0.0, 6.0)
		};
		StackPanel child4 = new StackPanel
		{
			Children = 
			{
				(UIElement)_windowsHeader,
				(UIElement)new ScrollViewer
				{
					VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
					HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
					MaxHeight = 148.0,
					Content = _windows
				}
			}
		};
		_windowsCard = new Border
		{
			CornerRadius = new CornerRadius(12.0),
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(8.0, 9.0, 8.0, 8.0),
			Child = child4
		};
		stackPanel.Children.Add(_windowsCard);
		_panel = new MenuBarGlassTheme.GlassPlate
		{
			Child = stackPanel,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(16.0),
			ClipToBounds = true,
			RenderTransformOrigin = new Point(1.0, 0.0),
			RenderTransform = new ScaleTransform(MenuBarMotionSpec.FlyoutInitialScale(MenuBarGlassTheme.AnimationsEnabled), MenuBarMotionSpec.FlyoutInitialScale(MenuBarGlassTheme.AnimationsEnabled))
		};
		base.Content = _panel;
		ApplyTheme();
		ReadAudio();
		UpdateStatsBadge();
		RenderBrightnessLoading();
		FillAgy();
		FillWindows();
		if (_status != null)
		{
			_status.Changed += OnStatusChanged;
		}
		FrameworkElement obj = (FrameworkElement)base.Content;
		obj.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
		double num = obj.DesiredSize.Width * scale;
		double num2 = obj.DesiredSize.Height * scale;
		MONITORINFO info = new MONITORINFO
		{
			cbSize = Marshal.SizeOf<MONITORINFO>()
		};
		nint mon = NativeMethods.MonitorFromPoint(new POINT
		{
			X = (anchor.Left + anchor.Right) / 2,
			Y = (anchor.Top + anchor.Bottom) / 2
		}, 1u);
		RECT rECT = (NativeMethods.GetMonitorInfo(mon, ref info) ? info.rcWork : anchor);
		double x = Math.Clamp((double)anchor.Right - num, (double)rECT.Left + 4.0 * scale, Math.Max(rECT.Left, (double)rECT.Right - num - 4.0 * scale));
		double y = Math.Clamp((double)anchor.Bottom + 4.0 * scale, rECT.Top, Math.Max(rECT.Top, (double)rECT.Bottom - num2 - 4.0 * scale));
		base.SourceInitialized += delegate
		{
			controlPanelWindow._hwnd = new WindowInteropHelper(controlPanelWindow).Handle;
			NativeMethods.MakeToolWindow(controlPanelWindow._hwnd);
			NativeMethods.SetWindowPos(controlPanelWindow._hwnd, IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(y), 0, 0, 21u);
			MenuBarGlassTheme.ApplyPopupBackdrop(controlPanelWindow._hwnd, controlPanelWindow._panel, 16.0, controlPanelWindow._scale, controlPanelWindow._spec, settled: false);
		};
		base.SizeChanged += delegate
		{
			if (controlPanelWindow._hwnd != IntPtr.Zero && !controlPanelWindow._closed)
			{
				RECT rECT2 = (NativeMethods.GetMonitorInfo(mon, ref info) ? info.rcWork : anchor);
				double num3 = controlPanelWindow.ActualHeight * controlPanelWindow._scale;
				double a = Math.Clamp((double)anchor.Bottom + 4.0 * controlPanelWindow._scale, rECT2.Top, Math.Max(rECT2.Top, (double)rECT2.Bottom - num3 - 4.0 * controlPanelWindow._scale));
				NativeMethods.SetWindowPos(controlPanelWindow._hwnd, IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(a), 0, 0, 21u);
				MenuBarGlassTheme.ApplyPopupBackdrop(controlPanelWindow._hwnd, controlPanelWindow._panel, 16.0, controlPanelWindow._scale, controlPanelWindow._spec, controlPanelWindow._settled);
			}
		};
		base.Loaded += delegate
		{
			controlPanelWindow._outsideClickWatch.Start();
			controlPanelWindow._refresh.Start();
			controlPanelWindow.StartBrightnessLoad();
			if (controlPanelWindow._status != null)
			{
				controlPanelWindow._status.RefreshAgyForPanelAsync().ContinueWith((Task<AgyUsageReport?> task) => controlPanelWindow.Dispatcher.BeginInvoke(new Action(controlPanelWindow.FillAgy)));
			}
			MenuBarGlassTheme.AnimateFlyoutOpen(controlPanelWindow, controlPanelWindow._panel, delegate
			{
				controlPanelWindow._settled = true;
				if (!controlPanelWindow._closed && controlPanelWindow._hwnd != IntPtr.Zero)
				{
					MenuBarGlassTheme.ApplyPopupBackdrop(controlPanelWindow._hwnd, controlPanelWindow._panel, 16.0, controlPanelWindow._scale, controlPanelWindow._spec, settled: true);
				}
			});
		};
		_outsideClickWatch.Tick += delegate
		{
			controlPanelWindow.CloseOnOutsideClick();
		};
		_refresh.Tick += delegate
		{
			if (!controlPanelWindow._dragging && !controlPanelWindow._draggingBrightness)
			{
				controlPanelWindow.ReadAudio();
				controlPanelWindow.UpdateStatsBadge();
				controlPanelWindow.FillAgy();
				controlPanelWindow.FillWindows();
			}
		};
	}

	public void ApplyTheme()
	{
		_spec = MenuBarGlassTheme.CurrentSpec();
		SolidColorBrush solidColorBrush = MenuBarGlassTheme.FrozenBrush(_spec.FgArgb);
		SolidColorBrush foreground = MenuBarGlassTheme.FrozenBrush(_spec.FgSecondaryArgb);
		SolidColorBrush foreground2 = MenuBarGlassTheme.FrozenBrush(_spec.FgMutedArgb);
		SolidColorBrush borderBrush = MenuBarGlassTheme.FrozenBrush(_spec.PopupBorderArgb);
		SolidColorBrush background = MenuBarGlassTheme.FrozenBrush(_spec.PopupTileFillArgb);
		SolidColorBrush background2 = MenuBarGlassTheme.FrozenBrush(_spec.PopupTileHoverArgb);
		SolidColorBrush background3 = MenuBarGlassTheme.FrozenBrush(_spec.AccentArgb);
		_panel.BorderBrush = borderBrush;
		_panel.RimBrush = MenuBarGlassTheme.PopupRimBrush(_spec);
		_titleText.Foreground = solidColorBrush;
		_statsBadge.Background = background;
		_statsBadge.BorderBrush = borderBrush;
		_statsBadgeText.Foreground = foreground;
		for (int i = 0; i < _tileCards.Count; i++)
		{
			_tileCards[i].Background = background;
			_tileCards[i].BorderBrush = borderBrush;
			_tileHoverLayers[i].Background = background2;
			_tileBadges[i].Background = background3;
			_tileLabels[i].Foreground = solidColorBrush;
		}
		_volumeCard.Background = background;
		_volumeCard.BorderBrush = borderBrush;
		_speaker.Foreground = (_muted ? MenuBarGlassTheme.FrozenBrush(4294919482u) : solidColorBrush);
		_volumeLabel.Foreground = solidColorBrush;
		_volumePercent.Foreground = foreground2;
		_track.Background = MenuBarGlassTheme.FrozenBrush(_spec.SliderTrackArgb);
		_fill.Background = background3;
		_brightnessCard.Background = background;
		_brightnessCard.BorderBrush = borderBrush;
		_brightnessHeader.Foreground = foreground2;
		foreach (var brightnessSlider in _brightnessSliders)
		{
			brightnessSlider.Track.Background = MenuBarGlassTheme.FrozenBrush(_spec.SliderTrackArgb);
			brightnessSlider.Fill.Background = background3;
			brightnessSlider.Name.Foreground = solidColorBrush;
			brightnessSlider.Value.Foreground = foreground2;
		}
		_agyCard.Background = background;
		_agyCard.BorderBrush = borderBrush;
		_agyTitle.Foreground = solidColorBrush;
		_agyStaleBadge.Background = MenuBarGlassTheme.FrozenBrush(687841034u);
		_agyStaleBadge.BorderBrush = MenuBarGlassTheme.FrozenBrush(1728028426u);
		_agyStaleText.Foreground = MenuBarGlassTheme.FrozenBrush(4294942474u);
		FillAgy();
		_windowsCard.Background = background;
		_windowsCard.BorderBrush = borderBrush;
		_windowsHeader.Foreground = foreground2;
		SolidColorBrush background4 = MenuBarGlassTheme.FrozenBrush(_spec.PopupRowHoverArgb);
		SolidColorBrush solidColorBrush2 = MenuBarGlassTheme.FrozenBrush(_spec.PopupRowActiveArgb);
		foreach (var windowRow in _windowRows)
		{
			Border item = windowRow.Row;
			Border item2 = windowRow.Hover;
			TextBlock item3 = windowRow.App;
			TextBlock item4 = windowRow.Title;
			bool item5 = windowRow.Foreground;
			item.Background = (item5 ? solidColorBrush2 : Brushes.Transparent);
			item2.Background = background4;
			item3.Foreground = foreground2;
			item4.Foreground = solidColorBrush;
		}
		SyncMuteSwitch(animate: false);
		if (_hwnd != IntPtr.Zero && !_closed)
		{
			MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, 16.0, _scale, _spec, _settled);
		}
	}

	private Border Tile(string glyph, string label, Action action, bool leftCol)
	{
		Border hover = new Border
		{
			CornerRadius = new CornerRadius(11.0),
			Opacity = 0.0,
			IsHitTestVisible = false
		};
		Border border = new Border
		{
			Width = 28.0,
			Height = 28.0,
			CornerRadius = new CornerRadius(14.0),
			Margin = new Thickness(0.0, 0.0, 9.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			Child = new TextBlock
			{
				Text = glyph,
				FontFamily = MenuBarGlassTheme.Icons,
				FontSize = 14.0,
				Foreground = Brushes.White,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			}
		};
		TextBlock textBlock = new TextBlock
		{
			Text = label,
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 12.5,
			FontWeight = FontWeights.Medium,
			VerticalAlignment = VerticalAlignment.Center,
			TextTrimming = TextTrimming.CharacterEllipsis,
			MaxWidth = 94.0
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(9.0, 0.0, 8.0, 0.0)
		};
		stackPanel.Children.Add(border);
		stackPanel.Children.Add(textBlock);
		Grid grid = new Grid();
		grid.Children.Add(hover);
		grid.Children.Add(stackPanel);
		Border border2 = new Border
		{
			Child = grid,
			CornerRadius = new CornerRadius(12.0),
			BorderThickness = new Thickness(1.0),
			Height = 46.0,
			Margin = new Thickness((!leftCol) ? 4 : 0, 0.0, leftCol ? 4 : 0, 8.0),
			ClipToBounds = true
		};
		MenuBarGlassTheme.MakeAccessibleButton(border2, label, InvokeTile, 12.0);
		border2.MouseEnter += delegate
		{
			MenuBarGlassTheme.AnimateHoverOpacity(hover, show: true);
		};
		border2.MouseLeave += delegate
		{
			MenuBarGlassTheme.AnimateHoverOpacity(hover, show: false);
		};
		border2.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			e.Handled = true;
			InvokeTile();
		};
		_tileCards.Add(border2);
		_tileHoverLayers.Add(hover);
		_tileBadges.Add(border);
		_tileLabels.Add(textBlock);
		return border2;
		void InvokeTile()
		{
			Close();
			DispatcherTimer t = new DispatcherTimer
			{
				Interval = TimeSpan.FromMilliseconds(90.0)
			};
			t.Tick += delegate
			{
				t.Stop();
				try
				{
					action();
				}
				catch (Exception ex)
				{
					Log.Error(ex, "Control panel action");
				}
			};
			t.Start();
		}
	}

	private void ToggleMute()
	{
		AudioControl.ToggleMute();
		ReadAudio();
	}

	private void ReadAudio()
	{
		(double, bool)? tuple = AudioControl.Read();
		if (!tuple.HasValue)
		{
			_speaker.Text = "\ue74f";
			_volumePercent.Text = "—";
			return;
		}
		(_level, _muted) = tuple.GetValueOrDefault();
		_speaker.Text = ((_muted || _level <= 0.0) ? "\ue74f" : "\ue767");
		_speaker.Foreground = (_muted ? MenuBarGlassTheme.FrozenBrush(4294919482u) : MenuBarGlassTheme.FrozenBrush(_spec.FgArgb));
		_volumePercent.Text = (_muted ? "Sessiz" : $"%{Math.Round(_level * 100.0):0}");
		SyncMuteSwitch(base.IsLoaded);
		ApplyLevel();
	}

	private void SyncMuteSwitch(bool animate)
	{
		bool flag = !_muted;
		_muteSwitchTrack.Background = MenuBarGlassTheme.FrozenBrush(flag ? _spec.SwitchOnTrackArgb : _spec.SwitchOffTrackArgb);
		double num = (flag ? 16 : 0);
		int num2 = (animate ? MenuBarMotionSpec.EffectiveDurationMs(120, MenuBarGlassTheme.AnimationsEnabled) : 0);
		if (num2 <= 0)
		{
			_muteKnobShift.BeginAnimation(TranslateTransform.XProperty, null);
			_muteKnobShift.X = num;
		}
		else
		{
			_muteKnobShift.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(num, TimeSpan.FromMilliseconds(num2))
			{
				EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				}
			});
		}
	}

	private void ApplyLevel()
	{
		double actualWidth = _bar.ActualWidth;
		if (!(actualWidth <= 0.0))
		{
			double num = Math.Max(0.0, actualWidth - _thumb.Width - 6.0);
			double num2 = Math.Clamp(_level, 0.0, 1.0);
			double num3 = 3.0 + num * num2;
			_thumb.Margin = new Thickness(num3, 0.0, 0.0, 0.0);
			_fill.Width = Math.Clamp(num3 + _thumb.Width / 2.0 + 3.0, _track.Height, actualWidth);
			_fill.Opacity = (_muted ? 0.38 : 1.0);
		}
	}

	private void SetFromMouse(MouseEventArgs e)
	{
		double num = Math.Max(1.0, _bar.ActualWidth - _thumb.Width - 6.0);
		double value = Math.Clamp((e.GetPosition(_bar).X - 3.0 - _thumb.Width / 2.0) / num, 0.0, 1.0);
		_level = Math.Round(value, 2);
		AudioControl.SetLevel(_level);
		if (_muted && _level > 0.0)
		{
			AudioControl.ToggleMute();
			_muted = false;
		}
		_volumePercent.Text = $"%{Math.Round(_level * 100.0):0}";
		SyncMuteSwitch(animate: false);
		ApplyLevel();
	}

	private void UpdateStatsBadge()
	{
		if (_status == null)
		{
			_statsBadge.Visibility = Visibility.Collapsed;
			return;
		}
		_statsBadge.Visibility = Visibility.Visible;
		_statsBadgeText.Text = MenuBarStatsText.FormatPill(_status.CpuPercent, _status.RamPercent);
	}

	private void FillWindows()
	{
		List<OpenWindow> list;
		try
		{
			list = OpenWindows.Enumerate();
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Open windows");
			return;
		}
		List<WindowGroup> list2 = MenuBarWindows.PrepareGroups(list);
		string text = string.Join("|", list2.SelectMany((WindowGroup g) => g.Windows.Select((OpenWindow w) => $"{w.Handle}:{w.Title}:{w.Minimized}:{w.Foreground}")));
		_windowsHeader.Text = $"Açık pencereler ({list.Count})";
		if (text == _windowsKey)
		{
			return;
		}
		_windowsKey = text;
		_windows.Children.Clear();
		_windowRows.Clear();
		SolidColorBrush foreground = MenuBarGlassTheme.FrozenBrush(_spec.FgArgb);
		SolidColorBrush foreground2 = MenuBarGlassTheme.FrozenBrush(_spec.FgMutedArgb);
		SolidColorBrush background = MenuBarGlassTheme.FrozenBrush(_spec.PopupRowHoverArgb);
		SolidColorBrush solidColorBrush = MenuBarGlassTheme.FrozenBrush(_spec.PopupRowActiveArgb);
		foreach (WindowGroup item in list2)
		{
			foreach (OpenWindow window in item.Windows)
			{
				Border hoverBg = new Border
				{
					CornerRadius = new CornerRadius(8.0),
					Background = background,
					Opacity = 0.0,
					IsHitTestVisible = false
				};
				TextBlock textBlock = new TextBlock
				{
					Text = item.AppName,
					FontFamily = MenuBarGlassTheme.Font,
					FontSize = 11.5,
					FontWeight = FontWeights.SemiBold,
					Foreground = foreground2,
					Width = 86.0,
					TextTrimming = TextTrimming.CharacterEllipsis,
					VerticalAlignment = VerticalAlignment.Center
				};
				string text2 = OpenWindowList.Label(window, 34);
				TextBlock textBlock2 = new TextBlock
				{
					Text = text2,
					FontFamily = MenuBarGlassTheme.Font,
					FontSize = 12.5,
					Foreground = foreground,
					FontWeight = (window.Foreground ? FontWeights.SemiBold : FontWeights.Normal),
					TextTrimming = TextTrimming.CharacterEllipsis,
					MaxWidth = 172.0,
					VerticalAlignment = VerticalAlignment.Center
				};
				StackPanel stackPanel = new StackPanel
				{
					Orientation = Orientation.Horizontal,
					Margin = new Thickness(8.0, 5.0, 8.0, 5.0)
				};
				stackPanel.Children.Add(textBlock);
				stackPanel.Children.Add(textBlock2);
				Grid grid = new Grid();
				grid.Children.Add(hoverBg);
				grid.Children.Add(stackPanel);
				Border border = new Border
				{
					Child = grid,
					CornerRadius = new CornerRadius(8.0),
					Background = (window.Foreground ? solidColorBrush : Brushes.Transparent),
					ToolTip = window.Title,
					ClipToBounds = true
				};
				nint handle = new IntPtr(window.Handle);
				MenuBarGlassTheme.MakeAccessibleButton(border, item.AppName + ": " + text2, ActivateWin, 8.0);
				border.MouseEnter += delegate
				{
					MenuBarGlassTheme.AnimateHoverOpacity(hoverBg, show: true);
				};
				border.MouseLeave += delegate
				{
					MenuBarGlassTheme.AnimateHoverOpacity(hoverBg, show: false);
				};
				border.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
				{
					e.Handled = true;
					ActivateWin();
				};
				_windows.Children.Add(border);
				_windowRows.Add((border, hoverBg, textBlock, textBlock2, window.Foreground));
				void ActivateWin()
				{
					Close();
					WindowActions.Activate(handle);
				}
			}
		}
		if (list.Count == 0)
		{
			_windows.Children.Add(new TextBlock
			{
				Text = "Açık pencere yok",
				FontFamily = MenuBarGlassTheme.Font,
				FontSize = 12.0,
				Foreground = foreground2,
				Margin = new Thickness(8.0, 4.0, 0.0, 4.0)
			});
		}
	}

	private void CloseOnOutsideClick()
	{
		if (!_closed && !_dragging && !_draggingBrightness && MenuBarGlassTheme.ShouldCloseOnOutsideInput(_hwnd))
		{
			Close();
		}
	}

	private void OnStatusChanged()
	{
		if (!_closed)
		{
			UpdateStatsBadge();
			FillAgy();
		}
	}

	private void RenderBrightnessLoading()
	{
		_brightnessRows.Children.Clear();
		_brightnessSliders.Clear();
		_brightnessRows.Children.Add(new TextBlock
		{
			Text = "Monitörler okunuyor…",
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 11.5,
			Foreground = MenuBarGlassTheme.FrozenBrush(_spec.FgMutedArgb),
			Margin = new Thickness(0.0, 2.0, 0.0, 2.0)
		});
	}

	private void StartBrightnessLoad()
	{
		_brightness.LoadAsync().ContinueWith(delegate(Task<IReadOnlyList<MonitorBrightnessInfo>> t)
		{
			if (!_closed)
			{
				IReadOnlyList<MonitorBrightnessInfo> readOnlyList2;
				if (!t.IsCompletedSuccessfully)
				{
					IReadOnlyList<MonitorBrightnessInfo> readOnlyList = Array.Empty<MonitorBrightnessInfo>();
					readOnlyList2 = readOnlyList;
				}
				else
				{
					readOnlyList2 = t.Result;
				}
				IReadOnlyList<MonitorBrightnessInfo> list = readOnlyList2;
				base.Dispatcher.BeginInvoke((Action)delegate
				{
					if (!_closed)
					{
						PopulateMonitors(list);
					}
				});
			}
		});
	}

	private void PopulateMonitors(IReadOnlyList<MonitorBrightnessInfo> list)
	{
		_brightnessRows.Children.Clear();
		_brightnessSliders.Clear();
		SolidColorBrush foreground = MenuBarGlassTheme.FrozenBrush(_spec.FgArgb);
		SolidColorBrush foreground2 = MenuBarGlassTheme.FrozenBrush(_spec.FgMutedArgb);
		SolidColorBrush background = MenuBarGlassTheme.FrozenBrush(_spec.SliderTrackArgb);
		SolidColorBrush background2 = MenuBarGlassTheme.FrozenBrush(_spec.AccentArgb);
		if (list.Count == 0)
		{
			_brightnessRows.Children.Add(new TextBlock
			{
				Text = "Monitör bulunamadı",
				FontFamily = MenuBarGlassTheme.Font,
				FontSize = 11.5,
				Foreground = foreground2
			});
			return;
		}
		for (int i = 0; i < list.Count; i++)
		{
			MonitorBrightnessInfo m = list[i];
			StackPanel stackPanel = new StackPanel
			{
				Margin = new Thickness(0.0, (i != 0) ? 8 : 0, 0.0, 0.0)
			};
			DockPanel dockPanel = new DockPanel
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 3.0),
				LastChildFill = true
			};
			TextBlock valText = new TextBlock
			{
				Text = (m.Supported ? $"%{m.Percent}" : "Desteklenmiyor"),
				FontFamily = MenuBarGlassTheme.Font,
				FontSize = 11.0,
				FontWeight = FontWeights.SemiBold,
				Foreground = foreground2,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(8.0, 0.0, 0.0, 0.0)
			};
			DockPanel.SetDock(valText, Dock.Right);
			dockPanel.Children.Add(valText);
			TextBlock textBlock = new TextBlock
			{
				Text = m.DisplayName,
				FontFamily = MenuBarGlassTheme.Font,
				FontSize = 12.0,
				FontWeight = FontWeights.Medium,
				Foreground = foreground,
				TextTrimming = TextTrimming.CharacterEllipsis,
				VerticalAlignment = VerticalAlignment.Center
			};
			dockPanel.Children.Add(textBlock);
			Border track = new Border
			{
				Height = 14.0,
				CornerRadius = new CornerRadius(7.0),
				Background = background,
				VerticalAlignment = VerticalAlignment.Center
			};
			Border fill = new Border
			{
				Height = 14.0,
				CornerRadius = new CornerRadius(7.0),
				Background = background2,
				HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Center,
				Opacity = (m.Supported ? 1.0 : 0.25)
			};
			Border thumb = new Border
			{
				Width = 10.0,
				Height = 10.0,
				CornerRadius = new CornerRadius(5.0),
				Background = Brushes.White,
				HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Center,
				Visibility = ((!m.Supported) ? Visibility.Collapsed : Visibility.Visible)
			};
			Grid bar = new Grid
			{
				Height = 18.0,
				Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)),
				ClipToBounds = true,
				Cursor = (m.Supported ? Cursors.Hand : Cursors.Arrow),
				IsEnabled = m.Supported,
				Opacity = (m.Supported ? 1.0 : 0.5)
			};
			bar.Children.Add(track);
			bar.Children.Add(fill);
			bar.Children.Add(thumb);
			int currentPercent = m.Percent;
			bar.SizeChanged += delegate
			{
				SyncSliderVisual();
			};
			if (m.Supported)
			{
				AutomationProperties.SetName(bar, m.DisplayName + " parlaklığı");
				bar.Focusable = true;
				bar.FocusVisualStyle = MenuBarGlassTheme.CreateFocusVisualStyle(4278879487u);
				bar.MouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
				{
					_draggingBrightness = true;
					bar.CaptureMouse();
					SetFromPos(e, isFinal: false);
					e.Handled = true;
				};
				bar.MouseMove += delegate(object _, MouseEventArgs e)
				{
					if (_draggingBrightness && bar.IsMouseCaptured)
					{
						SetFromPos(e, isFinal: false);
					}
				};
				bar.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
				{
					if (_draggingBrightness)
					{
						SetFromPos(e, isFinal: true);
						_draggingBrightness = false;
						bar.ReleaseMouseCapture();
					}
					e.Handled = true;
				};
				bar.LostMouseCapture += delegate
				{
					_draggingBrightness = false;
				};
				bar.MouseWheel += delegate(object _, MouseWheelEventArgs e)
				{
					currentPercent = MonitorBrightnessPolicy.ClampPercent(currentPercent + ((e.Delta > 0) ? 5 : (-5)));
					valText.Text = $"%{currentPercent}";
					SyncSliderVisual();
					_brightness.SetBrightness(m.Id, currentPercent, isFinal: true);
					e.Handled = true;
				};
				bar.KeyDown += delegate(object _, KeyEventArgs e)
				{
					Key key = e.Key;
					if ((uint)(key - 23) <= 3u)
					{
						key = e.Key;
						bool flag = (uint)(key - 24) <= 1u;
						int num = (flag ? 5 : (-5));
						currentPercent = MonitorBrightnessPolicy.ClampPercent(currentPercent + num);
						valText.Text = $"%{currentPercent}";
						SyncSliderVisual();
						_brightness.SetBrightness(m.Id, currentPercent, isFinal: true);
						e.Handled = true;
					}
				};
			}
			else
			{
				AutomationProperties.SetName(bar, m.DisplayName + ": Desteklenmiyor");
				bar.ToolTip = "Bu monitör DDC/CI veya WMI parlaklık denetimini desteklemiyor";
			}
			stackPanel.Children.Add(dockPanel);
			stackPanel.Children.Add(bar);
			_brightnessRows.Children.Add(stackPanel);
			_brightnessSliders.Add((m, bar, track, fill, thumb, textBlock, valText));
			void SetFromPos(MouseEventArgs e, bool isFinal)
			{
				double num = Math.Max(1.0, bar.ActualWidth - thumb.Width - 4.0);
				double num2 = Math.Clamp((e.GetPosition(bar).X - 2.0 - thumb.Width / 2.0) / num, 0.0, 1.0);
				currentPercent = MonitorBrightnessPolicy.ClampPercent((int)Math.Round(num2 * 100.0));
				valText.Text = $"%{currentPercent}";
				SyncSliderVisual();
				_brightness.SetBrightness(m.Id, currentPercent, isFinal);
			}
			void SyncSliderVisual()
			{
				double actualWidth = bar.ActualWidth;
				if (!(actualWidth <= 0.0))
				{
					double num = (m.Supported ? Math.Clamp((double)currentPercent / 100.0, 0.0, 1.0) : 0.0);
					double num2 = Math.Max(0.0, actualWidth - thumb.Width - 4.0);
					double num3 = 2.0 + num2 * num;
					thumb.Margin = new Thickness(num3, 0.0, 0.0, 0.0);
					fill.Width = (m.Supported ? Math.Clamp(num3 + thumb.Width / 2.0 + 2.0, track.Height, actualWidth) : track.Height);
				}
			}
		}
	}

	private void FillAgy()
	{
		_agyBody.Children.Clear();
		DateTimeOffset now = DateTimeOffset.Now;
		AgyUsageReport agyUsageReport = _agyOverride ?? _status?.Agy;
		SolidColorBrush fg = MenuBarGlassTheme.FrozenBrush(_spec.FgArgb);
		SolidColorBrush fgMuted = MenuBarGlassTheme.FrozenBrush(_spec.FgMutedArgb);
		SolidColorBrush trackBrush = MenuBarGlassTheme.FrozenBrush(_spec.SliderTrackArgb);
		if ((object)agyUsageReport == null || !agyUsageReport.HasData)
		{
			_agyStaleBadge.Visibility = Visibility.Collapsed;
			_agyBody.Children.Add(new TextBlock
			{
				Text = "veri yok",
				FontFamily = MenuBarGlassTheme.Font,
				FontSize = 11.5,
				Foreground = fgMuted
			});
		}
		else
		{
			_agyStaleBadge.Visibility = ((!agyUsageReport.IsStale(now)) ? Visibility.Collapsed : Visibility.Visible);
			AddBucketRow("5 saatlik", agyUsageReport.FiveHour, isFiveHour: true);
			AddBucketRow("Haftalık", agyUsageReport.Weekly, isFiveHour: false);
		}
		void AddBucketRow(string label, AgyQuotaBucket? bucket, bool isFiveHour)
		{
			if ((object)bucket != null)
			{
				bool flag = isFiveHour && bucket.IsResetPassed(now);
				string text = AgyUsage.FormatBucketValue(bucket, isFiveHour, now);
				string text2 = AgyUsage.FormatResetTime(bucket.ResetTime, now);
				double num = (flag ? 0.0 : Math.Clamp(bucket.RemainingFraction, 0.0, 1.0));
				uint argb = (flag ? 4294942474u : ((bucket.RemainingPercent <= 10) ? 4294919482u : ((bucket.RemainingPercent <= 25) ? 4294942474u : _spec.AccentArgb)));
				DockPanel dockPanel = new DockPanel
				{
					Margin = new Thickness(0.0, 4.0, 0.0, 0.0),
					LastChildFill = true
				};
				TextBlock element = new TextBlock
				{
					Text = label,
					FontFamily = MenuBarGlassTheme.Font,
					FontSize = 11.0,
					Foreground = fgMuted,
					Width = 52.0,
					VerticalAlignment = VerticalAlignment.Center
				};
				DockPanel.SetDock(element, Dock.Left);
				dockPanel.Children.Add(element);
				StackPanel stackPanel = new StackPanel
				{
					Orientation = Orientation.Horizontal,
					VerticalAlignment = VerticalAlignment.Center,
					Margin = new Thickness(8.0, 0.0, 0.0, 0.0)
				};
				stackPanel.Children.Add(new TextBlock
				{
					Text = text,
					FontFamily = MenuBarGlassTheme.Font,
					FontSize = 11.5,
					FontWeight = FontWeights.SemiBold,
					Foreground = (flag ? MenuBarGlassTheme.FrozenBrush(4294942474u) : fg),
					MinWidth = 34.0,
					TextAlignment = TextAlignment.Right,
					VerticalAlignment = VerticalAlignment.Center
				});
				if (!string.IsNullOrEmpty(text2))
				{
					stackPanel.Children.Add(new TextBlock
					{
						Text = text2,
						FontFamily = MenuBarGlassTheme.Font,
						FontSize = 10.5,
						Foreground = fgMuted,
						Margin = new Thickness(6.0, 0.0, 0.0, 0.0),
						MinWidth = 48.0,
						TextAlignment = TextAlignment.Right,
						VerticalAlignment = VerticalAlignment.Center
					});
				}
				DockPanel.SetDock(stackPanel, Dock.Right);
				dockPanel.Children.Add(stackPanel);
				Grid grid = new Grid
				{
					ColumnDefinitions = 
					{
						new ColumnDefinition
						{
							Width = new GridLength(Math.Max(0.0, num), GridUnitType.Star)
						},
						new ColumnDefinition
						{
							Width = new GridLength(Math.Max(0.0, 1.0 - num), GridUnitType.Star)
						}
					}
				};
				Border element2 = new Border
				{
					CornerRadius = new CornerRadius(3.0),
					Background = MenuBarGlassTheme.FrozenBrush(argb),
					Visibility = ((!(num > 0.001)) ? Visibility.Collapsed : Visibility.Visible)
				};
				Grid.SetColumn(element2, 0);
				grid.Children.Add(element2);
				Border element3 = new Border
				{
					Height = 6.0,
					CornerRadius = new CornerRadius(3.0),
					Background = trackBrush,
					VerticalAlignment = VerticalAlignment.Center,
					ClipToBounds = true,
					Child = grid
				};
				dockPanel.Children.Add(element3);
				_agyBody.Children.Add(dockPanel);
			}
		}
	}

	public static async Task<RenderTargetBitmap> RenderOffscreenAsync(double scale = 1.0)
	{
		Theme.Refresh();
		using SystemStatus tempStatus = new SystemStatus();
		tempStatus.Poll(force: true);
		ControlPanelWindow win = new ControlPanelWindow(new RECT(0, 0, 1280, 26), scale, tempStatus, "offscreen");
		try
		{
			Task<AgyUsageReport?> agyTask = tempStatus.RefreshAgyForPanelAsync();
			Task<IReadOnlyList<MonitorBrightnessInfo>> monTask = win._brightness.LoadAsync();
			await Task.WhenAll(agyTask, monTask);
			win._agyOverride = agyTask.Result;
			win.UpdateStatsBadge();
			win.FillAgy();
			win.PopulateMonitors(monTask.Result);
			win._panel.Background = (win._spec.Acrylic ? ((Brush)MenuBarGlassTheme.VerticalGradient(win._spec.PopupSlideFillStops, ensureHitTest: true)) : ((Brush)MenuBarGlassTheme.FrozenBrush(win._spec.PopupOpaqueFillArgb)));
			win._panel.RenderTransform = Transform.Identity;
			win._panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Size desiredSize = win._panel.DesiredSize;
			win._panel.Arrange(new Rect(0.0, 0.0, desiredSize.Width, desiredSize.Height));
			win._panel.UpdateLayout();
			win.ApplyLevel();
			foreach (var brightnessSlider in win._brightnessSliders)
			{
				double actualWidth = brightnessSlider.Bar.ActualWidth;
				if (actualWidth > 0.0)
				{
					double num = (brightnessSlider.Info.Supported ? Math.Clamp((double)brightnessSlider.Info.Percent / 100.0, 0.0, 1.0) : 0.0);
					double num2 = Math.Max(0.0, actualWidth - brightnessSlider.Thumb.Width - 4.0);
					double num3 = 2.0 + num2 * num;
					brightnessSlider.Thumb.Margin = new Thickness(num3, 0.0, 0.0, 0.0);
					brightnessSlider.Fill.Width = (brightnessSlider.Info.Supported ? Math.Clamp(num3 + brightnessSlider.Thumb.Width / 2.0 + 2.0, brightnessSlider.Track.Height, actualWidth) : brightnessSlider.Track.Height);
				}
			}
			win._panel.UpdateLayout();
			int pixelWidth = Math.Max(1, (int)Math.Ceiling(desiredSize.Width * scale));
			int pixelHeight = Math.Max(1, (int)Math.Ceiling(desiredSize.Height * scale));
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(pixelWidth, pixelHeight, 96.0 * scale, 96.0 * scale, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(win._panel);
			return renderTargetBitmap;
		}
		finally
		{
			win._closed = true;
			win._brightness.Dispose();
		}
	}
}
