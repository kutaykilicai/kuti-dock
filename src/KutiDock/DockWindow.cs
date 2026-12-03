using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Tiles;
using Microsoft.Win32;

namespace KutiDock;

internal sealed class DockWindow : Window
{
	private readonly Services _s;

	private readonly Action _openSettings;

	private readonly Action _exit;

	private readonly DispatcherTimer _timer = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(1.0)
	};

	private readonly AlertEngine _alerts = new AlertEngine();

	private readonly Action<string, string> _notify;

	private Border _body;

	private StackPanel _row;

	private List<Tile> _tiles = new List<Tile>();

	private Theme _theme;

	private nint _hwnd;

	private AppBar _appBar;

	private bool _hiddenForFullscreen;

	private bool _userHidden;

	private bool _hiding;

	private bool _autoHidden;

	private bool _sliding;

	private bool _blurApplied;

	private int _blurAccent;

	private readonly DispatcherTimer _hoverTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(50.0)
	};

	private readonly AutoHide _auto = new AutoHide();

	private readonly DispatcherTimer _fsTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(250.0)
	};

	private Debounce _fullscreen = new Debounce(2, 8);

	private nint _mon;

	private List<(string Id, Tile T)> _ids = new List<(string, Tile)>();

	private FitPlan _plan = FitPlan.Natural;

	private Border _overflow;

	private bool _fitting;

	private readonly List<string> _only;

	private readonly StripAnchor _anchor;

	private static DockWindow _alertOwner;

	private Viewbox _fit;

	private double _edgeX;

	private double _midY;

	private double _bottomY;

	private double _placeScale;

	private bool _placed;

	private double _lastNatural;

	public Action NaturalChanged;

	private bool _blurSubscribed;

	private string _lastBlurLog;

	private bool _atEdgeLogged;

	public FrameworkElement SlideBody => _body;

	public bool SteadyShown => ZoomLayerPolicy.LayerAllowed(base.IsVisible, _hiding, base.Opacity);

	private bool ShouldShow
	{
		get
		{
			if (!_userHidden && !_hiddenForFullscreen)
			{
				return !_autoHidden;
			}
			return false;
		}
	}

	private bool AutoHideOn
	{
		get
		{
			if (_s.Settings.AutoHideDock)
			{
				return _anchor == StripAnchor.Kenar;
			}
			return false;
		}
	}

	private bool FollowOn => AutoHideOn;

	private nint DockMonitor
	{
		get
		{
			if (!FollowOn || _s.Settings.PrimaryOnly || _mon == IntPtr.Zero)
			{
				return Native.PrimaryMonitor();
			}
			return _mon;
		}
	}

	public DockWindow(Services s, Action openSettings, Action exit, Action<string, string> notify, List<string> only, StripAnchor anchor)
		: this(s, openSettings, exit, notify, only, anchor, _: true)
	{
	}

	public DockWindow(Services s, Action openSettings, Action exit, Action<string, string> notify)
		: this(s, openSettings, exit, notify, null, StripAnchor.Kenar, _: true)
	{
	}

	private DockWindow(Services s, Action openSettings, Action exit, Action<string, string> notify, List<string> only, StripAnchor anchor, bool _)
	{
		_only = only;
		_anchor = anchor;
		if (_alertOwner == null)
		{
			_alertOwner = this;
		}
		_s = s;
		_openSettings = openSettings;
		_exit = exit;
		_notify = notify;
		base.Title = "Kuti Dock";
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.ResizeMode = ResizeMode.NoResize;
		base.ShowInTaskbar = false;
		base.Topmost = true;
		base.ShowActivated = false;
		base.SizeToContent = SizeToContent.WidthAndHeight;
		base.UseLayoutRounding = true;
		base.SourceInitialized += delegate
		{
			_hwnd = new WindowInteropHelper(this).Handle;
			long num = ((IntPtr)Native.GetWindowLongPtr(_hwnd, -20)).ToInt64();
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num | 0x80 | 0x8000000));
			_appBar = new AppBar(_hwnd);
		};
		base.SizeChanged += delegate
		{
			Place();
		};
		base.DpiChanged += delegate
		{
			base.Dispatcher.BeginInvoke(new Action(Place), DispatcherPriority.Loaded);
		};
		SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
		Build();
		_timer.Tick += delegate
		{
			Tick();
		};
		_timer.Start();
		_fsTimer.Tick += delegate
		{
			CheckFullscreen();
		};
		_fsTimer.Start();
		_hoverTimer.Tick += delegate
		{
			CheckHover();
		};
		_hoverTimer.Start();
		base.ContextMenu = MakeMenu();
	}

	private ContextMenu MakeMenu()
	{
		ContextMenu m = new ContextMenu();
		OutsideCloser.Attach(m, _s.Settings.Edge);
		Add("Ayarlar…", _openSettings);
		Add("Widget'lar…", _openSettings);
		m.Items.Add(new Separator());
		Add("Görev Yöneticisi", delegate
		{
			Process.Start(new ProcessStartInfo("taskmgr.exe")
			{
				UseShellExecute = true
			});
		});
		Add("Masaüstünü göster", delegate
		{
			Native.PressKeys(91, 68);
		});
		m.Items.Add(new Separator());
		Add("Kuti Dock'tan çık", _exit);
		return m;
		void Add(string h, Action a)
		{
			MenuItem menuItem = new MenuItem
			{
				Header = h
			};
			menuItem.Click += delegate
			{
				a();
			};
			m.Items.Add(menuItem);
		}
	}

	public void Build()
	{
		Settings settings = _s.Settings;
		_theme = Theme.For(settings.Style);
		double scale = settings.Scale;
		Anim.Enabled = settings.Animations;
		bool flag = _anchor == StripAnchor.Kenar && DockLayout.Vertical(settings.Edge);
		_row = (flag ? new StackPanel
		{
			Orientation = Orientation.Vertical,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 4.0 * scale, 0.0, 4.0 * scale)
		} : new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(1.0 * scale, 0.0, 1.0 * scale, 0.0)
		});
		_tiles = new List<Tile>();
		_ids = new List<(string, Tile)>();
		_plan = FitPlan.Natural;
		_overflow = null;
		foreach (string item in _only ?? settings.Widgets)
		{
			Tile tile = item switch
			{
				"start" => new StartTile(_s, _theme), 
				"search" => new SearchTile(_s, _theme), 
				"apps" => new AppsTile(_s, _theme, () => _hwnd), 
				"ai" => new LimitsTile(_s, _theme, _openSettings), 
				"volume" => new VolumeTile(_s, _theme), 
				"system" => new SystemTile(_s, _theme), 
				"network" => new NetworkTile(_s, _theme), 
				"warp" => new WarpTile(_s, _theme), 
				"buds" => new BudsTile(_s, _theme, _openSettings), 
				"storage" => new StorageTile(_s, _theme), 
				"screenshot" => new ScreenshotTile(_s, _theme), 
				"battery" => new BatteryTile(_s, _theme), 
				"tray" => new TrayTile(_s, _theme), 
				"clock" => new ClockTile(_s, _theme), 
				_ => null, 
			};
			if (tile != null)
			{
				_tiles.Add(tile);
				_ids.Add((item, tile));
				_row.Children.Add(flag ? ((Decorator)new Viewbox
				{
					Child = tile,
					StretchDirection = StretchDirection.DownOnly,
					MaxWidth = 52.0 * scale,
					Margin = new Thickness(0.0, 1.0 * scale, 0.0, 1.0 * scale)
				}) : ((Decorator)tile));
			}
		}
		if (flag)
		{
			Viewbox child = new Viewbox
			{
				Child = _row,
				StretchDirection = StretchDirection.DownOnly,
				MaxHeight = Math.Max(200.0, SystemParameters.WorkArea.Height - 16.0)
			};
			_body = Body(child, scale, flag);
		}
		else if (settings.FullWidth && _anchor == StripAnchor.Kenar)
		{
			DockPanel dockPanel = new DockPanel
			{
				LastChildFill = false
			};
			_row.HorizontalAlignment = HorizontalAlignment.Left;
			dockPanel.Children.Add(_row);
			_body = Body(dockPanel, scale, vertical: false);
		}
		else
		{
			_body = Body(_row, scale, vertical: false);
		}
		if (_anchor != StripAnchor.Kenar)
		{
			Viewbox fit = _fit;
			_fit = new Viewbox
			{
				Child = _body,
				StretchDirection = StretchDirection.DownOnly
			};
			if (fit != null)
			{
				_fit.MaxWidth = fit.MaxWidth;
				_fit.Visibility = fit.Visibility;
			}
			base.Content = _fit;
		}
		else
		{
			base.Content = _body;
		}
		if (_hiding || _sliding)
		{
			_hiding = false;
			_sliding = false;
			Anim.ResetSlide(this);
			base.Opacity = 1.0;
			if (!ShouldShow && base.IsVisible)
			{
				Hide();
			}
		}
		SyncBackdrop(refreshBlur: true);
		Refresh();
		base.Dispatcher.BeginInvoke(new Action(Place), DispatcherPriority.Loaded);
	}

	private Border Body(UIElement child, double k, bool vertical)
	{
		SmoothPlate smoothPlate = new SmoothPlate
		{
			CornerRadius = new CornerRadius(16.0 * k),
			Background = _theme.DockBg,
			BorderBrush = _theme.DockBorder,
			BorderThickness = new Thickness(1.0),
			Child = child,
			ClipToBounds = true,
			Rim = (_theme.Glass ? _theme.PlateRim : null)
		};
		if (vertical)
		{
			smoothPlate.Width = 58.0 * k;
		}
		else
		{
			smoothPlate.Height = 54.0 * k;
		}
		if (_s.Settings.FullWidth && !vertical)
		{
			Rect workArea = SystemParameters.WorkArea;
			smoothPlate.Width = (_s.Settings.ReserveSpace ? SystemParameters.PrimaryScreenWidth : workArea.Width) - 16.0;
		}
		return smoothPlate;
	}

	private void SyncBackdrop(bool refreshBlur = false)
	{
		SlideMath.SlideAppearance slideAppearance = SlideMath.Backdrop(_theme.Blur, ShouldShow, _sliding, _hiding);
		if (_body != null)
		{
			Brush brush = (slideAppearance.UseSlideFill ? (_theme.SlideDockBg ?? _theme.DockBg) : _theme.DockBg);
			if (_body.Background != brush)
			{
				_body.Background = brush;
			}
		}
		if (_hwnd == IntPtr.Zero)
		{
			if (!_blurSubscribed)
			{
				_blurSubscribed = true;
				base.SourceInitialized += delegate
				{
					SyncBackdrop(refreshBlur: true);
				};
			}
			return;
		}
		if (slideAppearance.BlurActive)
		{
			if (refreshBlur || !_blurApplied || _blurAccent != _theme.AccentColor)
			{
				bool acrylic = Native.SetBlur(_hwnd, on: true, _theme.AccentColor);
				_blurApplied = true;
				_blurAccent = _theme.AccentColor;
				LogBlur(acrylic);
			}
			return;
		}
		if (_blurApplied || (refreshBlur && !_theme.Blur))
		{
			Native.SetBlur(_hwnd, on: false);
			_blurApplied = false;
			_blurAccent = 0;
		}
		if (!_theme.Blur)
		{
			LogBlur(acrylic: false);
		}
	}

	private void LogBlur(bool acrylic)
	{
		if (_theme.Glass)
		{
			string text = ((!_theme.Blur) ? "Cam: opak (saydamlık kapalı)" : (acrylic ? ("Cam: Apple malzeme 1.7.8 (akrilik, " + (_theme.Dark ? "koyu" : "açık") + ")") : "Cam: akrilik yok, klasik bulanıklık"));
			if (text != _lastBlurLog)
			{
				_lastBlurLog = text;
				Log(text);
			}
		}
		else
		{
			_lastBlurLog = null;
		}
	}

	private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
	{
		if (e.Category != UserPreferenceCategory.General)
		{
			return;
		}
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			if (_theme != null && _theme.Glass && (Native.SystemDark() != _theme.Dark || Native.SystemTransparencyEnabled() != _theme.Transparency))
			{
				Build();
			}
		});
	}

	public double NaturalPx(double scale)
	{
		if (_body == null)
		{
			return 0.0;
		}
		_body.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
		_lastNatural = _body.DesiredSize.Width;
		if (!(_lastNatural <= 0.0))
		{
			return (_lastNatural + 8.0) * scale;
		}
		return 0.0;
	}

	public void PlaceAt(int screenLeft, int screenRight, double allowedPx, double midY, double bottomY, double scale)
	{
		if (_fit != null)
		{
			_placeScale = scale;
			_edgeX = ((_anchor == StripAnchor.SolAlt) ? ((double)screenLeft + 8.0 * scale) : ((double)screenRight - 8.0 * scale));
			_midY = midY;
			_bottomY = bottomY;
			_placed = true;
			double num = (allowedPx - 8.0 * scale) / scale;
			_fit.Visibility = ((num < 24.0) ? Visibility.Collapsed : Visibility.Visible);
			_fit.MaxWidth = Math.Max(24.0, num);
			base.Dispatcher.BeginInvoke(new Action(Place), DispatcherPriority.Loaded);
		}
	}

	private void Place()
	{
		if (_hwnd == IntPtr.Zero || _body == null)
		{
			return;
		}
		if (_anchor != StripAnchor.Kenar && _placed)
		{
			DpiScale dpi = VisualTreeHelper.GetDpi(this);
			double num = base.ActualWidth * dpi.DpiScaleX;
			double num2 = base.ActualHeight * dpi.DpiScaleY;
			double a = ((_anchor == StripAnchor.SolAlt) ? _edgeX : (_edgeX - num));
			double a2 = Math.Min(_midY - num2 / 2.0, _bottomY - num2 - 2.0 * _placeScale);
			Native.SetWindowPos(_hwnd, IntPtr.Zero, (int)Math.Round(a), (int)Math.Round(a2), 0, 0, 21u);
			double num3 = ((_lastNatural > 0.0) ? Math.Min(1.0, base.ActualWidth / _lastNatural) : 1.0);
			int num4 = (int)Math.Round(32.0 * _s.Settings.Scale * num3 * dpi.DpiScaleX);
			ApplyRegion((int)Math.Round(num) + 1, (int)Math.Round(num2) + 1, (double)num4 / 2.0);
			return;
		}
		Settings settings = _s.Settings;
		double scale = settings.Scale;
		double num5 = 8.0;
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		DpiScale dpi2 = VisualTreeHelper.GetDpi(this);
		if (FollowOn && _anchor == StripAnchor.Kenar)
		{
			_appBar.Remove();
			nint dockMonitor = DockMonitor;
			if (Native.MonitorBox(dockMonitor, out var _, out var work))
			{
				uint num6 = Native.MonitorDpi(dockMonitor);
				Fit(((double)(work.Right - work.Left) - 2.0 * (double)DockMonitors.ToPixels(num5, num6)) * 96.0 / (double)num6);
				int num7 = DockMonitors.ToPixels(actualWidth, num6);
				int num8 = DockMonitors.ToPixels(actualHeight, num6);
				int num9 = DockMonitors.ToPixels(num5, num6);
				var (a3, a4) = DockLayout.Position(settings.Edge, work.Left, work.Top, work.Right - work.Left, work.Bottom - work.Top, num7, num8, num9);
				Native.SetWindowPos(_hwnd, IntPtr.Zero, (int)Math.Round(a3), (int)Math.Round(a4), 0, 0, 21u);
				int num10 = (int)Math.Round(32.0 * scale * dpi2.DpiScaleX);
				Native.RECT r;
				int num11 = (Native.GetWindowRect(_hwnd, out r) ? (r.Right - r.Left) : ((int)Math.Round(actualWidth * dpi2.DpiScaleX)));
				int num12 = ((r.Bottom - r.Top > 0) ? (r.Bottom - r.Top) : ((int)Math.Round(actualHeight * dpi2.DpiScaleY)));
				ApplyRegion(num11 + 1, num12 + 1, (double)num10 / 2.0);
				return;
			}
		}
		bool top = settings.Edge == DockEdge.Ust;
		int num13;
		if (settings.ReserveSpace && !DockLayout.Vertical(settings.Edge) && _anchor == StripAnchor.Kenar)
		{
			num13 = ((!AutoHideOn) ? 1 : 0);
			if (num13 != 0)
			{
				_appBar.Reserve(top, (int)Math.Ceiling((actualHeight + num5 * 2.0) * dpi2.DpiScaleY));
				goto IL_03a8;
			}
		}
		else
		{
			num13 = 0;
		}
		_appBar.Remove();
		goto IL_03a8;
		IL_03a8:
		Rect rect = ((num13 == 0) ? SystemParameters.WorkArea : (_appBar.ReservedRect(dpi2.DpiScaleX, dpi2.DpiScaleY) ?? SystemParameters.WorkArea));
		if (num13 != 0)
		{
			base.Left = rect.Left + (rect.Width - actualWidth) / 2.0;
			base.Top = rect.Top + (rect.Height - actualHeight) / 2.0;
		}
		else if (_anchor != StripAnchor.Kenar)
		{
			base.Left = ((_anchor == StripAnchor.SolAlt) ? num5 : (SystemParameters.PrimaryScreenWidth - actualWidth - num5));
			base.Top = SystemParameters.PrimaryScreenHeight - actualHeight - 6.0;
		}
		else
		{
			if (Fit(rect.Width - 2.0 * num5))
			{
				return;
			}
			(base.Left, base.Top) = DockLayout.Position(settings.Edge, rect.Left, rect.Top, rect.Width, rect.Height, actualWidth, actualHeight, num5);
		}
		int num14 = (int)Math.Round(actualWidth * dpi2.DpiScaleX);
		int num15 = (int)Math.Round(actualHeight * dpi2.DpiScaleY);
		int num16 = (int)Math.Round(32.0 * scale * dpi2.DpiScaleX);
		ApplyRegion(num14 + 1, num15 + 1, (double)num16 / 2.0);
	}

	private void ApplyRegion(int w, int h, double r)
	{
		if (_hwnd != IntPtr.Zero && w > 0 && h > 0)
		{
			nint num = Native.SmoothRectRgn(w, h, r);
			if (Native.SetWindowRgn(_hwnd, num, redraw: true) == 0 && num != IntPtr.Zero)
			{
				Native.DeleteObject(num);
			}
		}
	}

	private void CheckFullscreen()
	{
		if (_hwnd == IntPtr.Zero)
		{
			return;
		}
		nint monitor = (nint)DockMonitors.FullscreenProbe(FollowOn, DockMonitor, Native.MonitorFromWindow(_hwnd, 2u));
		bool value = _s.Settings.HideOnFullscreen && Native.ForegroundIsFullscreenOn(monitor);
		if (_fullscreen.Observe(value))
		{
			_hiddenForFullscreen = _fullscreen.State;
			Log($"tam ekran {(_hiddenForFullscreen ? "gizledi" : "bitti")}: {Native.Describe(monitor)}; ön plan {Native.ForegroundSummary()}");
			if (_hiddenForFullscreen && AutoHideOn)
			{
				_auto.Reset();
				_autoHidden = true;
			}
			UpdateVisibility();
		}
	}

	private void Tick()
	{
		if (!base.IsVisible)
		{
			if (_autoHidden && !_hiddenForFullscreen && !_userHidden)
			{
				_s.Tick();
				RunAlerts();
			}
			return;
		}
		_s.Tick();
		Refresh();
		if (_fit != null && NaturalChanged != null)
		{
			double lastNatural = _lastNatural;
			NaturalPx(1.0);
			if (Math.Abs(_lastNatural - lastNatural) > 12.0)
			{
				NaturalChanged();
			}
		}
		RunAlerts();
	}

	public bool PeekForLaunch()
	{
		try
		{
			if (_hwnd == IntPtr.Zero)
			{
				return false;
			}
			bool fullscreenOnMonitor = Native.ForegroundIsFullscreenOn(DockMonitor);
			bool gameForeground = false;
			nint foregroundWindow = Native.GetForegroundWindow();
			if (foregroundWindow != IntPtr.Zero)
			{
				Native.GetWindowThreadProcessId(foregroundWindow, out var pid);
				string text = Native.ProcessPath(pid) ?? "";
				gameForeground = text.Length > 0 && OptimizeRules.IsGame(Path.GetFileNameWithoutExtension(text), text);
			}
			if (!LaunchTarget.ShouldPeek(_s.Settings.Animations, AutoHideOn, _autoHidden, _userHidden, _hiddenForFullscreen, fullscreenOnMonitor, gameForeground))
			{
				if (AutoHideOn && !_autoHidden && _auto.Shown)
				{
					_auto.Peek(DateTime.UtcNow.AddMilliseconds(1500.0));
				}
				return false;
			}
			_auto.Peek(DateTime.UtcNow.AddMilliseconds(1500.0));
			_autoHidden = false;
			UpdateVisibility();
			UpdateLayout();
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	public void ToggleUserHidden()
	{
		_userHidden = !_userHidden;
		UpdateVisibility();
	}

	private void CheckHover()
	{
		if (!AutoHideOn)
		{
			if (_autoHidden)
			{
				_autoHidden = false;
				UpdateVisibility();
			}
		}
		else
		{
			if (_hwnd == IntPtr.Zero || _userHidden || !Native.GetCursorPos(out var p))
			{
				return;
			}
			DockEdge edge = _s.Settings.Edge;
			nint num = Native.MonitorAt(p.X, p.Y, 2u);
			nint dockMonitor = DockMonitor;
			if (num != dockMonitor && Native.MonitorBox(num, out var monitor, out var work))
			{
				bool flag = DockMonitors.AtOuterEdge(edge, p.X, p.Y, monitor, OnAny);
				bool fullscreenOnCursorMonitor = flag && _s.Settings.HideOnFullscreen && Native.ForegroundIsFullscreenOn(num);
				if (DockMonitors.Choose(dockMonitor, num, Native.PrimaryMonitor(), _s.Settings.FollowMouse, _s.Settings.PrimaryOnly, flag, fullscreenOnCursorMonitor) == num)
				{
					MoveTo(num);
				}
			}
			LogEdgeArrival(p, edge, num);
			if (!_hiddenForFullscreen && Native.MonitorBox(DockMonitor, out var monitor2, out work))
			{
				Native.RECT r;
				bool overDock = base.IsVisible && Native.GetWindowRect(_hwnd, out r) && new Box(r.Left, r.Top, r.Right, r.Bottom).Contains(p.X, p.Y, 12);
				if (_auto.Update(DockMonitors.AtOuterEdge(edge, p.X, p.Y, monitor2, OnAny), overDock, OwnPopupOpen(), DateTime.UtcNow, TimeSpan.FromMilliseconds(600.0)))
				{
					_autoHidden = !_auto.Shown;
					UpdateVisibility();
				}
			}
		}
		static bool OnAny(int x, int y)
		{
			return Native.MonitorAt(x, y, 0u) != IntPtr.Zero;
		}
	}

	private void LogEdgeArrival(Native.POINT p, DockEdge edge, nint cursorMon)
	{
		Box monitor;
		Box work;
		bool flag = Native.MonitorBox(cursorMon, out monitor, out work) && DockMonitors.AtOuterEdge(edge, p.X, p.Y, monitor, OnAny);
		if (flag != _atEdgeLogged)
		{
			_atEdgeLogged = flag;
			if (flag)
			{
				Native.RECT r;
				string value = (Native.GetWindowRect(_hwnd, out r) ? $"[{r.Left},{r.Top},{r.Right},{r.Bottom}] {Native.Describe(Native.MonitorFromWindow(_hwnd, 2u))}" : "?");
				Log($"kenar: fare {p.X},{p.Y} {Native.Describe(cursorMon)}; dock {Native.Describe(DockMonitor)}; pencere {value}; tamEkranGizli={_hiddenForFullscreen} kenardaSakli={_autoHidden} elleGizli={_userHidden} gorunur={base.IsVisible} panelAcik={OwnPopupOpen()}; ön plan {Native.ForegroundSummary()}");
			}
		}
		static bool OnAny(int x, int y)
		{
			return Native.MonitorAt(x, y, 0u) != IntPtr.Zero;
		}
	}

	private bool Fit(double available)
	{
		if (_fitting || _anchor != StripAnchor.Kenar || DockLayout.Vertical(_s.Settings.Edge) || _s.Settings.FullWidth || _row == null)
		{
			return false;
		}
		_fitting = true;
		try
		{
			double scale = _s.Settings.Scale;
			List<FitItem> list = new List<FitItem>();
			foreach (var (id, tile) in _ids)
			{
				if (tile.Wanted)
				{
					tile.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
					double num = ((tile.LayoutTransform is ScaleTransform { ScaleX: >0.0 } scaleTransform) ? scaleTransform.ScaleX : 1.0);
					list.Add(new FitItem(id, tile.DesiredSize.Width / num));
				}
			}
			FitPlan fitPlan = DockFit.Plan(available, list, 2.0 * scale + 2.0, 44.0 * scale);
			if (fitPlan.SameAs(_plan) && fitPlan.Scale >= _plan.Scale)
			{
				return false;
			}
			ApplyFit(fitPlan);
			base.Dispatcher.BeginInvoke(new Action(Place), DispatcherPriority.Loaded);
			return true;
		}
		catch (Exception)
		{
			return false;
		}
		finally
		{
			_fitting = false;
		}
	}

	private void ApplyFit(FitPlan plan)
	{
		_plan = plan;
		double scale = _s.Settings.Scale;
		foreach (var id in _ids)
		{
			Tile item = id.T;
			if (item.Parent is Panel panel)
			{
				panel.Children.Remove(item);
			}
			item.LayoutTransform = null;
		}
		_row.Children.Clear();
		List<Tile> list = new List<Tile>();
		UniformGrid uniformGrid = null;
		int num = -1;
		foreach (var id2 in _ids)
		{
			string item2 = id2.Id;
			Tile item3 = id2.T;
			bool flag = DockFit.CompactIds.Contains(item2);
			if (plan.Hidden.Contains(item2) || (flag && plan.Hidden.Contains("compact")))
			{
				list.Add(item3);
			}
			else if (plan.Compact && flag)
			{
				if (uniformGrid == null)
				{
					uniformGrid = new UniformGrid
					{
						Rows = 2,
						VerticalAlignment = VerticalAlignment.Center
					};
					_row.Children.Add(uniformGrid);
				}
				item3.LayoutTransform = new ScaleTransform(0.5, 0.5);
				uniformGrid.Children.Add(item3);
			}
			else
			{
				if (item2 == "clock")
				{
					num = _row.Children.Count;
				}
				_row.Children.Add(item3);
			}
		}
		if (list.Count > 0)
		{
			StackPanel stackPanel = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Margin = new Thickness(6.0 * scale)
			};
			foreach (Tile item4 in list)
			{
				stackPanel.Children.Add(item4);
			}
			Popup pop = new Popup
			{
				StaysOpen = false,
				AllowsTransparency = true,
				Placement = PlacementMode.Top,
				VerticalOffset = -8.0,
				Child = new Border
				{
					Child = stackPanel,
					Background = ((_theme.DockBg is SolidColorBrush { Color: { A: >=32 } }) ? _theme.DockBg : Theme.ArgbBrush(DockMaterial.PopupFillArgb(_theme.Dark))),
					BorderBrush = (_theme.DockBorder ?? Theme.B(_theme.Dark ? "#26FFFFFF" : "#1F000000")),
					BorderThickness = new Thickness(1.0),
					CornerRadius = new CornerRadius(14.0 * scale)
				}
			};
			_overflow = new Border
			{
				Width = 40.0 * scale,
				Height = 40.0 * scale,
				Margin = new Thickness(2.0 * scale, 0.0, 2.0 * scale, 0.0),
				CornerRadius = new CornerRadius(10.0 * scale),
				Background = Brushes.Transparent,
				VerticalAlignment = VerticalAlignment.Center,
				Cursor = Cursors.Hand,
				ToolTip = "Diğer widget'lar",
				Child = new TextBlock
				{
					Text = "»",
					FontSize = 20.0 * scale,
					Foreground = _theme.Fg,
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center
				}
			};
			pop.PlacementTarget = _overflow;
			_overflow.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
			{
				pop.IsOpen = !pop.IsOpen;
				e.Handled = true;
			};
			if (num >= 0)
			{
				_row.Children.Insert(num, _overflow);
			}
			else
			{
				_row.Children.Add(_overflow);
			}
		}
		else
		{
			_overflow = null;
		}
		_row.LayoutTransform = ((plan.Scale < 0.999) ? new ScaleTransform(plan.Scale, plan.Scale) : null);
		Log("yerleşim: " + (plan.SameAs(FitPlan.Natural) ? "doğal" : $"ölçek {plan.Scale:0.00}{(plan.Compact ? ", kompakt grup" : "")}{((plan.Hidden.Count > 0) ? (", taşma: " + string.Join(",", plan.Hidden)) : "")}"));
	}

	private static void Log(string line)
	{
		try
		{
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} Dock {line}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}

	private void MoveTo(nint monitor)
	{
		if (!OwnPopupOpen())
		{
			_mon = monitor;
			_fullscreen = new Debounce(2, 8);
			_hiddenForFullscreen = false;
			if (base.IsVisible)
			{
				_hiding = false;
				ResetZoom();
				Hide();
			}
			_sliding = false;
			Anim.ResetSlide(this);
			_auto.Reset();
			_autoHidden = true;
			SyncBackdrop();
			Place();
		}
	}

	private static bool OwnPopupOpen()
	{
		if (AppsTile.Dragging)
		{
			return true;
		}
		foreach (PresentationSource currentSource in PresentationSource.CurrentSources)
		{
			if (currentSource is HwndSource { IsDisposed: false } hwndSource && Native.IsWindowVisible(hwndSource.Handle))
			{
				Visual rootVisual = hwndSource.RootVisual;
				bool flag = ((rootVisual is WindowPreview || rootVisual is SearchPanel) ? true : false);
				if (flag || rootVisual?.GetType().Name == "PopupRoot")
				{
					return true;
				}
			}
		}
		return false;
	}

	private void UpdateVisibility()
	{
		bool shouldShow = ShouldShow;
		double distance = (AutoHideOn ? ((DockLayout.Vertical(_s.Settings.Edge) ? base.ActualWidth : base.ActualHeight) + 8.0) : 14.0);
		if (shouldShow && (!base.IsVisible || _hiding))
		{
			bool num = !base.IsVisible;
			_hiding = false;
			_sliding = Anim.Enabled;
			if (num)
			{
				Anim.ResetSlide(this);
				base.Opacity = ((!Anim.Enabled) ? 1 : 0);
				SyncBackdrop();
				Refresh();
				Show();
			}
			else
			{
				SyncBackdrop();
			}
			Place();
			base.Dispatcher.BeginInvoke(new Action(Place), DispatcherPriority.Loaded);
			Anim.Slide(this, _body, _s.Settings.Edge, show: true, delegate
			{
				if (!_hiding)
				{
					_sliding = false;
					SyncBackdrop();
				}
			}, distance);
		}
		else
		{
			if (shouldShow || !base.IsVisible || _hiding)
			{
				return;
			}
			_hiding = true;
			_sliding = Anim.Enabled;
			ResetZoom();
			SyncBackdrop();
			Anim.Slide(this, _body, _s.Settings.Edge, show: false, delegate
			{
				if (_hiding)
				{
					_hiding = false;
					_sliding = false;
					ResetZoom();
					Hide();
					SyncBackdrop();
				}
			}, distance);
		}
	}

	private void ResetZoom()
	{
		foreach (Tile tile in _tiles)
		{
			if (tile is AppsTile appsTile)
			{
				try
				{
					appsTile.ResetZoom();
				}
				catch (Exception)
				{
				}
			}
		}
	}

	private void Refresh()
	{
		foreach (Tile tile in _tiles)
		{
			Visibility visibility = ((!tile.Wanted) ? Visibility.Collapsed : Visibility.Visible);
			if (tile.Visibility != visibility)
			{
				tile.Visibility = visibility;
			}
			if (visibility == Visibility.Visible)
			{
				try
				{
					tile.Refresh();
				}
				catch (Exception)
				{
				}
			}
		}
	}

	private void RunAlerts()
	{
		if (_alertOwner != this)
		{
			return;
		}
		AlertInput i = new AlertInput(DateTimeOffset.Now, _s.GrokBotLimit().Limit, _s.Settings.Cursor, _s.Battery, _s.Charging);
		foreach (Alert item in _alerts.Evaluate(_s.Settings, i))
		{
			if (!string.IsNullOrEmpty(item.Title))
			{
				_notify(item.Title, item.Body);
			}
		}
	}

	protected override void OnClosed(EventArgs e)
	{
		SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
		_timer.Stop();
		_fsTimer.Stop();
		_hoverTimer.Stop();
		if (_alertOwner == this)
		{
			_alertOwner = null;
		}
		_appBar?.Remove();
		base.OnClosed(e);
	}
}
