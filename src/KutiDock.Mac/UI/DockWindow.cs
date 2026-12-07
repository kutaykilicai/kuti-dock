using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.UI;

internal sealed class DockWindow : Window
{
	private const double RevealDelayMs = 150.0;

	private const double HideDelayMs = 350.0;

	private readonly DockConfig _config;

	private readonly BackdropWindow _backdrop;

	private readonly List<DockItem> _pinned = new List<DockItem>();

	private readonly List<DockItem> _running = new List<DockItem>();

	private readonly List<DockItem> _folders = new List<DockItem>();

	private readonly DockItem _separator = DockItem.CreateSeparator();

	private readonly DockItem _folderSeparator = DockItem.CreateSeparator();

	private readonly DockItem _trash = DockItem.CreateTrash();

	private readonly List<DockItem> _entries = new List<DockItem>();

	private readonly List<DockSlot> _slots = new List<DockSlot>();

	private readonly Dictionary<DockItem, DockItemView> _views = new Dictionary<DockItem, DockItemView>();

	private readonly Canvas _canvas = new Canvas();

	private readonly Rectangle _hitArea = new Rectangle
	{
		Fill = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0))
	};

	private readonly Border _label;

	private readonly TextBlock _labelText;

	private readonly KutiDock.Mac.Core.DockLayout _layout = new KutiDock.Mac.Core.DockLayout();

	private readonly Stopwatch _clock = Stopwatch.StartNew();

	private readonly DispatcherTimer _revealTimer;

	private readonly DispatcherTimer _hideTimer;

	private const int TaskbarHotkeyId = 1;

	private DockMetrics _m;

	public static Action<IReadOnlyList<nint>, ImageSource?, FrameworkElement, KutiDock.Mac.Core.DockEdge>? WindowPreviewRequested;

	public static Action? WindowPreviewDismissed;

	public static Action? KutiSettingsRequested;

	public static Func<double, (double Left, double Right)>? SideRequest;

	public static Action<RECT, double, double, double, double, double>? SidesPlaced;

	private const double SideGapDip = 12.0;

	private double _lastNeed;

	private readonly DispatcherTimer _previewTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(450.0)
	};

	private DockItem? _previewItem;

	private AppBar? _appBar;

	private WindowTracker? _tracker;

	private TaskbarReplacer? _replacer;

	private Hotkey? _taskbarHotkey;

	private NumberShortcuts? _numberShortcuts;

	private StackWindow? _stack;

	private DockItem? _stackClosedItem;

	private long _stackClosedAt;

	private DispatcherTimer? _trashTimer;

	private readonly DispatcherTimer _trashDebounce = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(300.0)
	};

	private RecycleBin.Watch? _trashWatch;

	private bool _trashEmpty = true;

	private bool _trashChecking;

	private bool _trashRecheck;

	private long _trashCheckedAt;

	private bool _trashDropHover;

	private MenuBars? _menuBars;

	private nint _hwnd;

	private uint _taskbarCreatedMessage;

	private uint _genieTestMessage;

	private uint _quitMessage;

	private uint _explorerPid;

	private RECT _windowPx;

	private double _scale = 1.0;

	private string _displayName;

	private string _chosenDisplay;

	private nint _placedMonitor;

	private string _displayLayout = "";

	private readonly DispatcherTimer _displayCheck = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(400.0)
	};

	private readonly DispatcherTimer _followTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(120.0)
	};

	private readonly DispatcherTimer _fullscreenScanTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(FullscreenDecision.PollIntervalMs(hidden: false))
	};

	private bool _explorerFullscreen;

	private int _edgeDwell;

	private readonly HashSet<string> _pauseReasons = new HashSet<string>();

	private readonly DispatcherTimer _settleTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(3.0)
	};

	private nint _powerNotify;

	private DispatcherTimer? _diagTimer;

	private double _length;

	private double _thickness;

	private double? _pointer;

	private bool _hovered;

	private int _hoverIndex = -1;

	private DockItem? _pressed;

	private nint _foregroundAtPress;

	private bool _startOpenAtPress;

	private bool _menuOpen;

	private bool _fullscreen;

	private (double U0, double U1, double V0, double V1) _zone;

	private Point _pressPos;

	private bool _dragging;

	private bool _dragRemove;

	private DockItem? _dragItem;

	private double _dragU;

	private double _dragV;

	private double _dragFracU;

	private double _dragFracV;

	private double _iconBase;

	private Rect _dragRect;

	private DockItem? _dropGhost;

	private double _magnify;

	private double _hide;

	private bool _hideRequested;

	private bool _animating;

	private double _lastTick;

	private bool _placePending;

	private readonly Dictionary<nint, GenieCapture> _genieCache = new Dictionary<nint, GenieCapture>();

	private readonly List<nint> _genieOrder = new List<nint>();

	private GenieAnimation? _genie;

	private const int GenieCacheMax = 5;

	private static readonly string[] DroppableExtensions = new string[6] { ".exe", ".lnk", ".appref-ms", ".bat", ".cmd", ".url" };

	private const string ShellIdListFormat = "Shell IDList Array";

	private SettingsWindow? _settingsWindow;

	private KutiDock.Mac.Core.DockEdge Edge => _config.Settings.Edge;

	private double Now => _clock.Elapsed.TotalSeconds;

	private static bool TrashDiagnostics => WindowTracker.Diagnostics;

	public static event Action? DisplayOn;

	public void RequestPlace()
	{
		SchedulePlace();
	}

	private double NeedDip()
	{
		List<DockSlot> list = _entries.Select((DockItem i) => new DockSlot(i.Kind == DockItemKind.App, (i.TargetPresence > 0.0) ? 1 : 0)).ToList();
		KutiDock.Mac.Core.DockLayout dockLayout = new KutiDock.Mac.Core.DockLayout();
		dockLayout.Compute(_m, list, 100000.0, null, 0.0);
		double num = dockLayout.RestPlateEnd - dockLayout.RestPlateStart;
		if (!_config.Settings.Magnification || list.Count == 0)
		{
			return num + 8.0;
		}
		dockLayout.Compute(_m, list, 100000.0, 50000.0, 1.0);
		return Math.Max(num, dockLayout.PlateEnd - dockLayout.PlateStart) + 8.0;
	}

	public void OpenSettings()
	{
		ShowSettings();
	}

	public DockWindow(DockConfig config, BackdropWindow backdrop)
	{
		_config = config;
		_backdrop = backdrop;
		_m = BuildMetrics();
		base.Title = "Kuti Dock";
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.ResizeMode = ResizeMode.NoResize;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.Topmost = true;
		base.AllowDrop = true;
		base.WindowStartupLocation = WindowStartupLocation.Manual;
		base.Left = 0.0;
		base.Top = 0.0;
		base.Width = 200.0;
		base.Height = 100.0;
		new WindowInteropHelper(this).Owner = backdrop.Handle;
		_labelText = new TextBlock
		{
			FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
			FontSize = 13.0
		};
		_label = new Border
		{
			CornerRadius = new CornerRadius(6.0),
			Padding = new Thickness(10.0, 3.0, 10.0, 4.0),
			BorderThickness = new Thickness(1.0),
			Child = _labelText,
			IsHitTestVisible = false,
			Visibility = Visibility.Collapsed,
			Effect = new DropShadowEffect
			{
				BlurRadius = 10.0,
				ShadowDepth = 1.0,
				Opacity = 0.25,
				Direction = 270.0
			}
		};
		Panel.SetZIndex(_label, 1000);
		_canvas.Children.Add(_hitArea);
		_canvas.Children.Add(_label);
		foreach (DockItemConfig item in config.Items)
		{
			_pinned.Add(new DockItem(item));
		}
		foreach (DockItemConfig folder in config.Folders)
		{
			_folders.Add(new DockItem(folder));
		}
		_folderSeparator.Presence = (_folderSeparator.TargetPresence = 1.0);
		RebuildEntries();
		base.Content = _canvas;
		_revealTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(150.0)
		};
		_revealTimer.Tick += delegate
		{
			_revealTimer.Stop();
			if (_hovered)
			{
				SetHideRequested(hide: false);
			}
		};
		_hideTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(350.0)
		};
		_hideTimer.Tick += delegate
		{
			_hideTimer.Stop();
			if (!_hovered && !_menuOpen && _config.Settings.AutoHide)
			{
				SetHideRequested(hide: true);
			}
		};
		_hideRequested = config.Settings.AutoHide;
		_hide = (_hideRequested ? 1 : 0);
		_displayName = (_chosenDisplay = config.Settings.Display);
		_displayCheck.Tick += delegate
		{
			_displayCheck.Stop();
			CheckDisplays();
		};
		_followTimer.Tick += delegate
		{
			FollowPointer();
		};
		_fullscreenScanTimer.Tick += delegate
		{
			RecheckFullscreen();
		};
		_fullscreenScanTimer.Start();
		_settleTimer.Tick += delegate
		{
			_settleTimer.Stop();
			Revalidate();
		};
		_trashDebounce.Tick += delegate
		{
			_trashDebounce.Stop();
			CheckTrash();
		};
		_previewTimer.Tick += delegate
		{
			_previewTimer.Stop();
			DockItem previewItem = _previewItem;
			if (previewItem != null && previewItem.IsRunning && _hovered && !_dragging && _views.TryGetValue(previewItem, out DockItemView value))
			{
				FrameworkElement anchor = value.Anchor;
				if (anchor != null)
				{
					WindowPreviewRequested?.Invoke(previewItem.Windows.Select((TrackedWindow w) => w.Handle).ToList(), previewItem.Icon, anchor, Edge);
				}
			}
		};
		ApplyTheme();
		base.DpiChanged += delegate
		{
			SchedulePlace();
		};
	}

	private DockMetrics BuildMetrics()
	{
		DockSettings settings = _config.Settings;
		return new DockMetrics(settings.IconSize, settings.Magnification ? Math.Max(settings.MagnifiedSize, settings.IconSize) : settings.IconSize, settings.Edge);
	}

	protected override void OnSourceInitialized(EventArgs e)
	{
		base.OnSourceInitialized(e);
		_hwnd = new WindowInteropHelper(this).Handle;
		NativeMethods.MakeToolWindow(_hwnd);
		HwndSource.FromHwnd(_hwnd).AddHook(WndProc);
		_taskbarCreatedMessage = NativeMethods.RegisterWindowMessage("TaskbarCreated");
		_genieTestMessage = NativeMethods.RegisterWindowMessage("KutiDock.GenieTest");
		_quitMessage = NativeMethods.RegisterWindowMessage("KutiDock.Quit");
		_replacer = new TaskbarReplacer(_config.Settings.ReplaceTaskbar);
		_replacer.Start();
		_taskbarHotkey = Hotkey.Register(_hwnd, 1, _config.Settings.TaskbarHotkey);
		_appBar = new AppBar(_hwnd);
		_appBar.Register();
		_explorerPid = TaskbarState.ExplorerProcessId();
		if (_config.Settings.NumberShortcuts)
		{
			_numberShortcuts = new NumberShortcuts(OnNumberShortcut);
		}
		StartTrashWatch();
		_tracker = new WindowTracker(_hwnd);
		_tracker.MinimizeTarget = MinimizeTargetFor;
		_tracker.Changed += SyncWindows;
		_tracker.Activated += OnWindowActivated;
		_tracker.AttentionRequested += OnAttentionRequested;
		SyncWindows();
		if (Environment.GetCommandLineArgs().Contains("--diag"))
		{
			StartDiagnostics();
		}
		NativeMethods.WTSRegisterSessionNotification(_hwnd, 0);
		Guid setting = NativeMethods.GUID_CONSOLE_DISPLAY_STATE;
		_powerNotify = NativeMethods.RegisterPowerSettingNotification(_hwnd, ref setting, 0);
		_displayLayout = Displays.Layout();
		Place();
		if (_config.Settings.MenuBar)
		{
			ShowMenuBar();
		}
		UpdateFollowTimer();
		if (Environment.GetCommandLineArgs().Contains("--autostart"))
		{
			LaunchOpenAtStartItems();
		}
	}

	protected override void OnContentRendered(EventArgs e)
	{
		base.OnContentRendered(e);
		Place();
	}

	protected override void OnClosed(EventArgs e)
	{
		_tracker?.Dispose();
		ReleaseShell();
		base.OnClosed(e);
	}

	public void ReleaseShell()
	{
		Try(delegate
		{
			_replacer?.Dispose();
		}, "Restoring the taskbar");
		Try(HideMenuBar, "Closing the menu bar");
		_taskbarHotkey?.Dispose();
		_taskbarHotkey = null;
		_numberShortcuts?.Dispose();
		_numberShortcuts = null;
		_stack?.Close();
		Try(delegate
		{
			_appBar?.Dispose();
		}, "Releasing the Dock's screen space");
		_appBar = null;
		_followTimer.Stop();
		_fullscreenScanTimer.Stop();
		_trashTimer?.Stop();
		_trashWatch?.Dispose();
		_trashWatch = null;
		if (_hwnd != IntPtr.Zero)
		{
			NativeMethods.WTSUnRegisterSessionNotification(_hwnd);
		}
		if (_powerNotify != IntPtr.Zero)
		{
			NativeMethods.UnregisterPowerSettingNotification(_powerNotify);
		}
		_powerNotify = IntPtr.Zero;
		static void Try(Action action, string context)
		{
			try
			{
				action();
			}
			catch (Exception ex)
			{
				Log.Error(ex, context);
			}
		}
	}

	private void ShowMenuBar()
	{
		if (_menuBars == null)
		{
			_menuBars = new MenuBars(DockNameFor, _config.Settings.MenuBarOnAllDisplays);
			if (_pauseReasons.Count > 0)
			{
				_menuBars.SetPaused(paused: true);
			}
		}
	}

	private void HideMenuBar()
	{
		if (_menuBars != null)
		{
			_menuBars.Dispose();
			_menuBars = null;
		}
	}

	private string? DockNameFor(nint hwnd)
	{
		return _pinned.Concat(_running).FirstOrDefault((DockItem i) => i.Windows.Any((TrackedWindow w) => w.Handle == hwnd))?.Name;
	}

	private void SchedulePlace()
	{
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

	private Display CurrentDisplay()
	{
		return Displays.ByNameOrPrimary(_displayName);
	}

	private void Place()
	{
		if (_hwnd == IntPtr.Zero || _appBar == null)
		{
			return;
		}
		DockSettings settings = _config.Settings;
		Display display = CurrentDisplay();
		if (_placedMonitor != IntPtr.Zero && _placedMonitor != display.Handle)
		{
			_appBar.Reset();
			_stack?.Close();
			Log.Info($"Dock moved to {display.DeviceName} ({display.Bounds}, scale {display.Scale:0.##})");
		}
		_placedMonitor = display.Handle;
		_scale = display.Scale;
		_m = BuildMetrics();
		int num = (int)Math.Ceiling(_m.WindowThickness * _scale);
		int thickness = ((!settings.AutoHide) ? ((int)Math.Ceiling((_m.EdgeGap + _m.PlateThickness) * _scale)) : 0);
		RECT rECT = _appBar.SetPosition(Edge, display.Bounds, thickness);
		RECT work = display.Work;
		_windowPx = Edge switch
		{
			KutiDock.Mac.Core.DockEdge.Left => new RECT(rECT.Left, work.Top, rECT.Left + num, work.Bottom), 
			KutiDock.Mac.Core.DockEdge.Right => new RECT(rECT.Right - num, work.Top, rECT.Right, work.Bottom), 
			_ => new RECT(display.Bounds.Left, rECT.Bottom - num, display.Bounds.Right, rECT.Bottom), 
		};
		if (Edge == KutiDock.Mac.Core.DockEdge.Bottom)
		{
			Func<double, (double, double)> sideRequest = SideRequest;
			if (sideRequest != null)
			{
				_lastNeed = NeedDip();
				(double, double) tuple = sideRequest(_scale);
				double item = tuple.Item1;
				double item2 = tuple.Item2;
				double gap = 12.0 * _scale;
				(double Left, double Right) tuple2 = StripFit.Sides(display.Bounds.Width, _lastNeed * _scale, item, item2, gap);
				double item3 = tuple2.Left;
				double item4 = tuple2.Right;
				(double Start, double End) tuple3 = StripFit.DockRange(display.Bounds.Left, display.Bounds.Right, item3, item4, gap);
				double item5 = tuple3.Start;
				double item6 = tuple3.End;
				_windowPx = new RECT((int)Math.Ceiling(item5), _windowPx.Top, (int)Math.Floor(item6), _windowPx.Bottom);
				double arg = (double)rECT.Bottom - (_m.EdgeGap + _m.PlateThickness / 2.0) * _scale;
				SidesPlaced?.Invoke(display.Bounds, item3, item4, arg, rECT.Bottom, _scale);
			}
		}
		if (!NativeMethods.GetWindowRect(_hwnd, out var rect) || !rect.Equals(_windowPx))
		{
			NativeMethods.SetWindowPos(_hwnd, NativeMethods.HWND_TOPMOST, _windowPx.Left, _windowPx.Top, _windowPx.Width, _windowPx.Height, 16u);
		}
		double num2 = (double)_windowPx.Width / _scale;
		double num3 = (double)_windowPx.Height / _scale;
		_canvas.Width = num2;
		_canvas.Height = num3;
		if (Edge != KutiDock.Mac.Core.DockEdge.Bottom)
		{
			double length = num3;
			double thickness2 = num2;
			_length = length;
			_thickness = thickness2;
		}
		else
		{
			double thickness2 = num2;
			double length = num3;
			_length = thickness2;
			_thickness = length;
		}
		UpdateFrame();
	}

	private void SyncWindows()
	{
		if (_tracker == null)
		{
			return;
		}
		foreach (DockItem item in _pinned.Concat(_running))
		{
			item.Windows.Clear();
		}
		PruneGenieCache();
		foreach (TrackedWindow window in _tracker.Windows.OrderByDescending((TrackedWindow w) => w.LastActivated))
		{
			DockItem dockItem = _pinned.FirstOrDefault((DockItem p) => p.Identity.Matches(window.Identity)) ?? _running.FirstOrDefault((DockItem r) => r.Identity.Matches(window.Identity));
			if (dockItem == null)
			{
				if (window.Identity.Key == null)
				{
					continue;
				}
				dockItem = new DockItem(window);
				_running.Add(dockItem);
			}
			dockItem.Windows.Add(window);
		}
		double now = Now;
		foreach (DockItem item2 in _running)
		{
			item2.TargetPresence = (item2.IsRunning ? 1 : 0);
		}
		foreach (DockItem item3 in _pinned.Concat(_running))
		{
			if (item3.IsRunning && item3.Bounce.Kind == KutiDock.Mac.Core.BounceKind.Launch)
			{
				item3.Bounce.Stop(now);
			}
		}
		_separator.TargetPresence = (_running.Any((DockItem r) => r.TargetPresence > 0.0) ? 1 : 0);
		RebuildEntries();
		foreach (DockItemView value in _views.Values)
		{
			value.Refresh();
		}
		EnsureAnimating();
	}

	private RECT? MinimizeTargetFor(nint hwnd)
	{
		DockItem dockItem = _pinned.Concat(_running).FirstOrDefault((DockItem i) => i.Windows.Any((TrackedWindow w) => w.Handle == hwnd));
		int num = ((dockItem == null) ? (-1) : _entries.IndexOf(dockItem));
		if (num < 0 || _layout.Sizes.Length <= num)
		{
			return null;
		}
		Rect rect = ToWindow(_layout.Starts[num], _iconBase, _layout.Sizes[num], _layout.Sizes[num]);
		return new RECT(_windowPx.Left + (int)Math.Round(rect.Left * _scale), _windowPx.Top + (int)Math.Round(rect.Top * _scale), _windowPx.Left + (int)Math.Round(rect.Right * _scale), _windowPx.Top + (int)Math.Round(rect.Bottom * _scale));
	}

	private static void SetTransitions(nint hwnd, bool disabled)
	{
		int value = (disabled ? 1 : 0);
		NativeMethods.DwmSetWindowAttribute(hwnd, 3, ref value, 4);
	}

	private void MinimizeWindow(nint hwnd)
	{
		if (!TryGenieMinimize(hwnd))
		{
			WindowActions.Minimize(hwnd);
		}
	}

	private string? GenieBlocker(nint hwnd)
	{
		if (!_config.Settings.Genie)
		{
			return "turned off in settings";
		}
		if (_genie != null)
		{
			return "another animation is running";
		}
		if (_fullscreen)
		{
			return "full-screen app";
		}
		if (_pauseReasons.Count > 0)
		{
			return "Dock paused";
		}
		if (_hide >= 0.02)
		{
			return "Dock hidden";
		}
		if (!GenieRenderer.Instance.Available)
		{
			return "graphics card not usable";
		}
		if (!MinimizeTargetFor(hwnd).HasValue)
		{
			return "icon not found in the Dock";
		}
		return null;
	}

	private void LogGenieSkipped(nint hwnd, string action, string why)
	{
		NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
		string value;
		try
		{
			using Process process = Process.GetProcessById((int)processId);
			value = process.ProcessName;
		}
		catch (Exception)
		{
			value = processId.ToString();
		}
		Log.Info($"Genie skipped ({action} of {value}): {why}");
	}

	private bool TryGenieMinimize(nint hwnd)
	{
		string text = GenieBlocker(hwnd);
		if (text != null)
		{
			LogGenieSkipped(hwnd, "minimize", text);
			return false;
		}
		if (NativeMethods.IsIconic(hwnd) || !NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsCloaked(hwnd))
		{
			LogGenieSkipped(hwnd, "minimize", "window already minimized, hidden or on another desktop");
			return false;
		}
		RECT value = MinimizeTargetFor(hwnd).Value;
		GenieCapture genieCapture = GenieCapture.From(hwnd);
		if (genieCapture == null)
		{
			LogGenieSkipped(hwnd, "minimize", GenieCapture.LastFailure);
			return false;
		}
		RememberCapture(hwnd, genieCapture);
		SetTransitions(hwnd, disabled: true);
		GenieAnimation genieAnimation = new GenieAnimation(genieCapture, value, Edge, expand: false, delegate
		{
			WindowActions.Minimize(hwnd);
		}, delegate
		{
		}, 520, 0);
		genieAnimation.Ended += delegate
		{
			SetTransitions(hwnd, disabled: false);
			_genie = null;
			if (!NativeMethods.IsIconic(hwnd))
			{
				_genieCache.Remove(hwnd);
			}
		};
		_genie = genieAnimation;
		if (genieAnimation.Start(_hwnd))
		{
			return true;
		}
		_genie = null;
		SetTransitions(hwnd, disabled: false);
		return false;
	}

	private void ActivateWindow(nint hwnd)
	{
		if (!NativeMethods.IsIconic(hwnd) || !TryGenieRestore(hwnd))
		{
			WindowActions.Activate(hwnd);
		}
	}

	private bool TryGenieRestore(nint hwnd)
	{
		string text = GenieBlocker(hwnd);
		if (text != null)
		{
			LogGenieSkipped(hwnd, "restore", text);
			return false;
		}
		if (!_genieCache.TryGetValue(hwnd, out GenieCapture value))
		{
			LogGenieSkipped(hwnd, "restore", "no captured image: the window was not minimized from the Dock");
			return false;
		}
		RECT value2 = MinimizeTargetFor(hwnd).Value;
		SetTransitions(hwnd, disabled: true);
		GenieAnimation genieAnimation = new GenieAnimation(value, value2, Edge, expand: true, null, delegate
		{
			WindowActions.Activate(hwnd);
		}, 460, 140);
		genieAnimation.Ended += delegate
		{
			SetTransitions(hwnd, disabled: false);
			_genieCache.Remove(hwnd);
			_genieOrder.Remove(hwnd);
			_genie = null;
		};
		_genie = genieAnimation;
		if (genieAnimation.Start(_hwnd))
		{
			return true;
		}
		_genie = null;
		SetTransitions(hwnd, disabled: false);
		return false;
	}

	private void RememberCapture(nint hwnd, GenieCapture capture)
	{
		_genieCache[hwnd] = capture;
		_genieOrder.Remove(hwnd);
		_genieOrder.Add(hwnd);
		while (_genieOrder.Count > 5)
		{
			_genieCache.Remove(_genieOrder[0]);
			_genieOrder.RemoveAt(0);
		}
	}

	private void PruneGenieCache()
	{
		foreach (nint item in _genieOrder.Where((nint h) => !NativeMethods.IsWindow(h) || !NativeMethods.IsIconic(h)).ToList())
		{
			_genieCache.Remove(item);
			_genieOrder.Remove(item);
		}
	}

	private void OnWindowActivated(TrackedWindow window)
	{
		SyncWindows();
		DockItem dockItem = OwnerOf(window);
		if (dockItem != null && dockItem.Bounce.Kind == KutiDock.Mac.Core.BounceKind.Attention)
		{
			dockItem.Bounce.Stop(Now);
		}
	}

	private void OnAttentionRequested(TrackedWindow window)
	{
		if (window.Handle != NativeMethods.GetForegroundWindow())
		{
			OwnerOf(window)?.Bounce.Start(KutiDock.Mac.Core.BounceKind.Attention, Now);
			EnsureAnimating();
		}
	}

	private DockItem? OwnerOf(TrackedWindow window)
	{
		return _pinned.Concat(_running).FirstOrDefault((DockItem i) => i.Windows.Contains(window));
	}

	private void RebuildEntries()
	{
		_entries.Clear();
		_entries.AddRange(_pinned);
		if (_running.Count > 0 || _separator.Presence > 0.0)
		{
			_entries.Add(_separator);
		}
		_entries.AddRange(_running);
		_entries.Add(_folderSeparator);
		_entries.AddRange(_folders);
		_entries.Add(_trash);
		foreach (DockItem item in _views.Keys.Where((DockItem k) => !_entries.Contains(k)).ToList())
		{
			_views[item].RemoveFrom(_canvas);
			_views.Remove(item);
		}
		foreach (DockItem entry in _entries)
		{
			if (!_views.ContainsKey(entry))
			{
				DockItemView dockItemView = new DockItemView(entry);
				dockItemView.AddTo(_canvas);
				_views.Add(entry, dockItemView);
			}
		}
		if (_pressed != null && !_entries.Contains(_pressed))
		{
			_pressed = null;
		}
		if (SideRequest != null && _hwnd != IntPtr.Zero && Math.Abs(NeedDip() - _lastNeed) > 1.0)
		{
			SchedulePlace();
		}
	}

	private void EnsureAnimating()
	{
		if (!_animating)
		{
			_animating = true;
			_lastTick = Now;
			CompositionTarget.Rendering += OnRendering;
		}
	}

	private void OnRendering(object? sender, EventArgs e)
	{
		double now = Now;
		double dt = Math.Clamp(now - _lastTick, 0.0, 0.05);
		_lastTick = now;
		double num = ((_hovered && _hide < 0.02 && !_menuOpen && !_dragging) ? 1 : 0);
		_magnify = Approach(_magnify, num, dt, (num > _magnify) ? 0.045 : 0.075);
		double num2 = (_hideRequested ? 1 : 0);
		_hide = Approach(_hide, num2, dt, 0.065);
		bool flag = false;
		foreach (DockItem entry in _entries)
		{
			entry.Presence = Approach(entry.Presence, entry.TargetPresence, dt, 0.09);
			flag |= entry.Presence != entry.TargetPresence || entry.Bounce.IsActive;
		}
		if (_pinned.RemoveAll((DockItem p) => p.IsGhost && p.Presence == 0.0 && p.TargetPresence == 0.0) + _folders.RemoveAll((DockItem p) => p.IsGhost && p.Presence == 0.0 && p.TargetPresence == 0.0) > 0)
		{
			RebuildEntries();
			flag = true;
		}
		bool flag2 = _separator.Presence == 0.0 && _running.Count == 0 && _entries.Contains(_separator);
		if (_running.RemoveAll((DockItem r) => r.Presence == 0.0 && r.TargetPresence == 0.0) > 0 || flag2)
		{
			RebuildEntries();
		}
		UpdateFrame();
		if (!flag && _magnify == num && _hide == num2)
		{
			CompositionTarget.Rendering -= OnRendering;
			_animating = false;
		}
	}

	private static double Approach(double current, double target, double dt, double tau)
	{
		double num = current + (target - current) * (1.0 - Math.Exp((0.0 - dt) / tau));
		if (!(Math.Abs(target - num) < 0.002))
		{
			return num;
		}
		return target;
	}

	private void UpdateFrame()
	{
		if (_hwnd == IntPtr.Zero || _length <= 0.0)
		{
			return;
		}
		_slots.Clear();
		foreach (DockItem entry in _entries)
		{
			_slots.Add(new DockSlot(entry.Kind == DockItemKind.App, entry.Presence));
		}
		_layout.Compute(_m, _slots, _length, _pointer, _magnify);
		_hoverIndex = -1;
		if (_hovered)
		{
			double? pointer = _pointer;
			if (pointer.HasValue)
			{
				double valueOrDefault = pointer.GetValueOrDefault();
				if (_hide < 0.02 && !_menuOpen && !_dragging)
				{
					int num = _layout.ItemAt(valueOrDefault);
					if (num >= 0 && _entries[num].Kind == DockItemKind.App && _entries[num].TargetPresence > 0.0)
					{
						_hoverIndex = num;
					}
				}
			}
		}
		double now = Now;
		double num2 = _hide * (_m.EdgeGap + _m.PlateThickness + 6.0);
		double num3 = (_iconBase = _m.EdgeGap + _m.Pad - num2);
		double dotSize = _m.DotSize;
		double v = _m.EdgeGap + (_m.Pad - dotSize) / 2.0 - num2;
		for (int i = 0; i < _entries.Count; i++)
		{
			DockItem dockItem = _entries[i];
			double num4 = _layout.Starts[i];
			double num5 = _layout.Sizes[i];
			DockItemView dockItemView = _views[dockItem];
			if (dockItem.Kind == DockItemKind.Separator)
			{
				double u = Math.Round((num4 + num5 / 2.0) * _scale) / _scale;
				double num6 = _m.Pad * 0.4;
				dockItemView.Arrange(ToWindow(u, _m.EdgeGap + num6 - num2, 1.0 / _scale, _m.PlateThickness - 2.0 * num6), Rect.Empty, dockItem.Presence);
			}
			else if (_dragging && dockItem == _dragItem)
			{
				double iconSize = _m.IconSize;
				double val = _thickness - iconSize - (double)((Edge == KutiDock.Mac.Core.DockEdge.Bottom) ? 34 : 0);
				_dragRect = ToWindow(_dragU - _dragFracU * iconSize, Math.Min(_dragV - _dragFracV * iconSize, val), iconSize, iconSize);
				dockItemView.Arrange(_dragRect, new Rect(0.0, 0.0, 0.0, 0.0), 1.0);
			}
			else
			{
				double num7 = dockItem.Bounce.Offset(now) * _m.IconSize;
				dockItemView.Arrange(ToWindow(num4, num3 + num7, num5, num5), ToWindow(num4 + (num5 - dotSize) / 2.0, v, dotSize, dotSize), dockItem.Presence);
			}
		}
		UpdatePlate(num2);
		UpdateHitZone();
		UpdateLabel(num3);
	}

	private void UpdatePlate(double slide)
	{
		double num = Math.Max(0.0, _m.EdgeGap - slide);
		double num2 = _m.EdgeGap + _m.PlateThickness - slide;
		bool flag = !_fullscreen && num2 - num > 0.5;
		if (flag)
		{
			Rect rect = ToWindow(_layout.PlateStart, num, _layout.PlateEnd - _layout.PlateStart, num2 - num);
			_backdrop.SetBounds(new RECT(_windowPx.Left + (int)Math.Round(rect.Left * _scale), _windowPx.Top + (int)Math.Round(rect.Top * _scale), _windowPx.Left + (int)Math.Round(rect.Right * _scale), _windowPx.Top + (int)Math.Round(rect.Bottom * _scale)));
		}
		_backdrop.SetVisible(flag);
	}

	private void UpdateHitZone()
	{
		if (_hide > 0.99)
		{
			_zone = (U0: _layout.RestPlateStart, U1: _layout.RestPlateEnd, V0: 0.0, V1: 2.0);
		}
		else
		{
			double num = _m.EdgeGap + _m.PlateThickness;
			if (_hovered || _magnify > 0.001)
			{
				double num2 = ((_layout.Sizes.Length != 0) ? _layout.Sizes.Max() : _m.IconSize);
				num = Math.Max(num, _m.EdgeGap + _m.Pad + num2 + 6.0);
			}
			_zone = (U0: _layout.PlateStart, U1: _layout.PlateEnd, V0: 0.0, V1: num);
		}
		Rect rect = ToWindow(_zone.U0, _zone.V0, _zone.U1 - _zone.U0, _zone.V1 - _zone.V0);
		Canvas.SetLeft(_hitArea, rect.X);
		Canvas.SetTop(_hitArea, rect.Y);
		_hitArea.Width = Math.Max(0.0, rect.Width);
		_hitArea.Height = Math.Max(0.0, rect.Height);
	}

	private void UpdateLabel(double iconBase)
	{
		if (_dragging)
		{
			if (!_dragRemove)
			{
				_label.Visibility = Visibility.Collapsed;
				return;
			}
			_labelText.Tag = null;
			_labelText.Text = Loc.T("Remove");
			_label.Visibility = Visibility.Visible;
			_label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Size desiredSize = _label.DesiredSize;
			Canvas.SetLeft(_label, Math.Round(Math.Clamp(_dragRect.X + _dragRect.Width / 2.0 - desiredSize.Width / 2.0, 0.0, Math.Max(0.0, _canvas.Width - desiredSize.Width))));
			Canvas.SetTop(_label, Math.Round(Math.Max(0.0, _dragRect.Y - desiredSize.Height - 6.0)));
			return;
		}
		int hoverIndex = _hoverIndex;
		if (hoverIndex < 0 || _hide > 0.02 || _menuOpen || _entries[hoverIndex].Bounce.IsActive)
		{
			_label.Visibility = Visibility.Collapsed;
			return;
		}
		DockItem dockItem = _entries[hoverIndex];
		if (_labelText.Tag != dockItem)
		{
			_labelText.Tag = dockItem;
			_labelText.Text = dockItem.Name;
		}
		_label.Visibility = Visibility.Visible;
		_label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
		Size desiredSize2 = _label.DesiredSize;
		double num = _layout.Starts[hoverIndex] + _layout.Sizes[hoverIndex] / 2.0;
		double num2 = iconBase + _layout.Sizes[hoverIndex] + 10.0;
		double a;
		double a2;
		switch (Edge)
		{
		case KutiDock.Mac.Core.DockEdge.Left:
			a = num2;
			a2 = num - desiredSize2.Height / 2.0;
			break;
		case KutiDock.Mac.Core.DockEdge.Right:
			a = _thickness - num2 - desiredSize2.Width;
			a2 = num - desiredSize2.Height / 2.0;
			break;
		default:
			a = Math.Clamp(num - desiredSize2.Width / 2.0, 4.0, Math.Max(4.0, _length - desiredSize2.Width - 4.0));
			a2 = _thickness - num2 - desiredSize2.Height;
			break;
		}
		Canvas.SetLeft(_label, Math.Round(a));
		Canvas.SetTop(_label, Math.Round(a2));
	}

	private Rect ToWindow(double u, double v, double lengthU, double lengthV)
	{
		return Edge switch
		{
			KutiDock.Mac.Core.DockEdge.Left => new Rect(v, u, lengthV, lengthU), 
			KutiDock.Mac.Core.DockEdge.Right => new Rect(_thickness - v - lengthV, u, lengthV, lengthU), 
			_ => new Rect(u, _thickness - v - lengthV, lengthU, lengthV), 
		};
	}

	private (double U, double V) ToDock(Point p)
	{
		return Edge switch
		{
			KutiDock.Mac.Core.DockEdge.Left => (U: p.Y, V: p.X), 
			KutiDock.Mac.Core.DockEdge.Right => (U: p.Y, V: _thickness - p.X), 
			_ => (U: p.X, V: _thickness - p.Y), 
		};
	}

	private bool InZone(double u, double v)
	{
		if (u >= _zone.U0 && u <= _zone.U1 && v >= _zone.V0 - 1.0)
		{
			return v <= _zone.V1;
		}
		return false;
	}

	private DockItem? AppAt(MouseEventArgs e)
	{
		var (u, v) = ToDock(e.GetPosition(_canvas));
		if (!InZone(u, v) || _hide > 0.02)
		{
			return null;
		}
		int num = _layout.ItemAt(u);
		if (num < 0 || _entries[num].Kind != DockItemKind.App || !(_entries[num].TargetPresence > 0.0))
		{
			return null;
		}
		return _entries[num];
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		Point position = e.GetPosition(_canvas);
		(double U, double V) tuple = ToDock(position);
		double item = tuple.U;
		double item2 = tuple.V;
		DockItem pressed = _pressed;
		if (pressed != null && pressed.Pinned && !pressed.IsStart && e.LeftButton == MouseButtonState.Pressed)
		{
			if (!_dragging && (Math.Abs(position.X - _pressPos.X) >= 5.0 || Math.Abs(position.Y - _pressPos.Y) >= 5.0))
			{
				BeginDrag(item, item2);
			}
			if (_dragging)
			{
				UpdateDrag(item, item2);
				return;
			}
		}
		if (!InZone(item, item2) && _pressed == null)
		{
			SetHovered(hovered: false);
			return;
		}
		SetHovered(hovered: true);
		DockItem dockItem = AppAt(e);
		if (dockItem != _previewItem)
		{
			_previewItem = dockItem;
			_previewTimer.Stop();
			if (dockItem != null && dockItem.IsRunning && !_dragging)
			{
				_previewTimer.Start();
			}
		}
		if (_hide < 0.99)
		{
			_pointer = item;
		}
		EnsureAnimating();
	}

	protected override void OnMouseLeave(MouseEventArgs e)
	{
		base.OnMouseLeave(e);
		if (_pressed == null)
		{
			SetHovered(hovered: false);
		}
	}

	protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
	{
		base.OnMouseLeftButtonDown(e);
		_previewTimer.Stop();
		WindowPreviewDismissed?.Invoke();
		DockItem dockItem = AppAt(e);
		if (dockItem != null)
		{
			_foregroundAtPress = NativeMethods.GetForegroundWindow();
			_startOpenAtPress = dockItem.IsStart && StartMenu.IsOpen(_foregroundAtPress);
			_pressed = dockItem;
			_pressPos = e.GetPosition(_canvas);
			_views[dockItem].SetPressed(pressed: true);
			CaptureMouse();
			e.Handled = true;
		}
	}

	protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
	{
		base.OnMouseLeftButtonUp(e);
		if (_pressed != null)
		{
			DockItem pressed = _pressed;
			_pressed = null;
			if (_views.TryGetValue(pressed, out DockItemView value))
			{
				value.SetPressed(pressed: false);
			}
			ReleaseMouseCapture();
			if (_dragging)
			{
				FinishDrag(pressed, e.GetPosition(_canvas));
			}
			else if (AppAt(e) == pressed)
			{
				OnItemClicked(pressed);
			}
			else
			{
				SetHovered(hovered: false);
			}
			e.Handled = true;
		}
	}

	protected override void OnMouseUp(MouseButtonEventArgs e)
	{
		base.OnMouseUp(e);
		if (e.ChangedButton == MouseButton.Middle)
		{
			DockItem dockItem = AppAt(e);
			if (dockItem != null)
			{
				Launch(dockItem);
				e.Handled = true;
			}
		}
	}

	protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
	{
		base.OnMouseRightButtonDown(e);
		_foregroundAtPress = NativeMethods.GetForegroundWindow();
		_previewTimer.Stop();
		WindowPreviewDismissed?.Invoke();
	}

	protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
	{
		base.OnMouseRightButtonUp(e);
		var (u, v) = ToDock(e.GetPosition(_canvas));
		if (!InZone(u, v) || _hide > 0.02)
		{
			return;
		}
		DockItem dockItem = AppAt(e);
		if (dockItem != null && dockItem.IsStart)
		{
			StartMenu.ShowQuickLinkMenu();
			e.Handled = true;
			return;
		}
		DockMenu obj = ((dockItem != null) ? BuildItemMenu(dockItem) : BuildDockMenu());
		obj.Closed += delegate
		{
			_menuOpen = false;
			if (!base.IsMouseOver)
			{
				SetHovered(hovered: false);
			}
			EnsureAnimating();
		};
		_menuOpen = true;
		obj.Show(this, _hwnd, _foregroundAtPress);
		EnsureAnimating();
		e.Handled = true;
	}

	private void BeginDrag(double u, double v)
	{
		DockItem pressed = _pressed;
		int num = _entries.IndexOf(pressed);
		if (num >= 0)
		{
			double num2 = Math.Max(1.0, _layout.Sizes[num]);
			_dragFracU = Math.Clamp((u - _layout.Starts[num]) / num2, 0.0, 1.0);
			_dragFracV = Math.Clamp((v - _iconBase) / num2, 0.0, 1.0);
			_dragItem = pressed;
			_dragging = true;
			_dragRemove = false;
			_views[pressed].SetPressed(pressed: false);
			_views[pressed].SetTopmost(topmost: true);
			EnsureAnimating();
		}
	}

	private void UpdateDrag(double u, double v)
	{
		DockItem dragItem = _dragItem;
		_dragU = u;
		_dragV = v;
		_pointer = u;
		bool flag = v > _m.EdgeGap + _m.PlateThickness + _m.IconSize * 0.6;
		if (flag != _dragRemove)
		{
			_dragRemove = flag;
			dragItem.TargetPresence = ((!flag) ? 1 : 0);
			EnsureAnimating();
		}
		if (!flag)
		{
			MovePinnedTo(dragItem, u);
		}
		UpdateFrame();
	}

	private void FinishDrag(DockItem item, Point pos)
	{
		bool dragRemove = _dragRemove;
		_dragging = false;
		_dragRemove = false;
		_dragItem = null;
		if (_views.TryGetValue(item, out DockItemView value))
		{
			value.SetTopmost(topmost: false);
		}
		item.TargetPresence = 1.0;
		if (dragRemove)
		{
			Puff(new Point(_dragRect.X + _dragRect.Width / 2.0, _dragRect.Y + _dragRect.Height / 2.0));
			Unpin(item);
		}
		else
		{
			CommitPinnedOrder();
		}
		var (u, v) = ToDock(pos);
		if (!InZone(u, v))
		{
			SetHovered(hovered: false);
		}
		UpdateFrame();
		EnsureAnimating();
	}

	private List<DockItem> ListOf(DockItem item)
	{
		if (!_folders.Contains(item))
		{
			return _pinned;
		}
		return _folders;
	}

	private void MovePinnedTo(DockItem item, double u)
	{
		List<DockItem> list = ListOf(item);
		int num = list.IndexOf(item);
		if (num < 0)
		{
			return;
		}
		int num2 = ((list == _pinned) ? _pinned.TakeWhile((DockItem p) => p.IsStart).Count() : 0);
		int num3 = list.Count - 1;
		int num4 = _layout.ItemAt(u);
		int value;
		if (num4 >= 0)
		{
			int num5 = list.IndexOf(_entries[num4]);
			if (num5 >= 0)
			{
				value = num5;
				goto IL_00d4;
			}
		}
		value = ((num4 < 0) ? ((u < (_layout.PlateStart + _layout.PlateEnd) / 2.0) ? num2 : num3) : ((num4 > _entries.IndexOf(item)) ? num3 : num2));
		goto IL_00d4;
		IL_00d4:
		value = Math.Clamp(value, num2, num3);
		if (value != num)
		{
			list.RemoveAt(num);
			list.Insert(value, item);
			RebuildEntries();
		}
	}

	private void CommitPinnedOrder()
	{
		_config.Items.Clear();
		_config.Items.AddRange(from p in _pinned
			where !p.IsGhost
			select p.Config);
		_config.Folders.Clear();
		_config.Folders.AddRange(from p in _folders
			where !p.IsGhost
			select p.Config);
		_config.Save();
	}

	private void Puff(Point at)
	{
		double iconSize = _m.IconSize;
		Random random = new Random();
		for (int i = 0; i < 7; i++)
		{
			double num = ((double)i + random.NextDouble() * 0.6) * 2.0 * Math.PI / 7.0;
			double num2 = iconSize * (0.4 + random.NextDouble() * 0.2);
			TranslateTransform translateTransform = new TranslateTransform();
			ScaleTransform scaleTransform = new ScaleTransform(0.5, 0.5, num2 / 2.0, num2 / 2.0);
			Ellipse cloud = new Ellipse
			{
				Width = num2,
				Height = num2,
				IsHitTestVisible = false,
				Fill = new RadialGradientBrush(Color.FromArgb(230, 244, 244, 246), Color.FromArgb(0, 244, 244, 246)),
				RenderTransform = new TransformGroup
				{
					Children = 
					{
						(Transform)scaleTransform,
						(Transform)translateTransform
					}
				}
			};
			Canvas.SetLeft(cloud, at.X - num2 / 2.0);
			Canvas.SetTop(cloud, at.Y - num2 / 2.0);
			Panel.SetZIndex(cloud, 900);
			_canvas.Children.Add(cloud);
			QuadraticEase easingFunction = new QuadraticEase
			{
				EasingMode = EasingMode.EaseOut
			};
			TimeSpan timeSpan = TimeSpan.FromMilliseconds(380 + random.Next(120));
			translateTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0.0, Math.Cos(num) * iconSize * 0.6, timeSpan)
			{
				EasingFunction = easingFunction
			});
			translateTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0.0, Math.Sin(num) * iconSize * 0.6, timeSpan)
			{
				EasingFunction = easingFunction
			});
			scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.5, 1.6, timeSpan)
			{
				EasingFunction = easingFunction
			});
			scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.5, 1.6, timeSpan)
			{
				EasingFunction = easingFunction
			});
			DoubleAnimation doubleAnimation = new DoubleAnimation(1.0, 0.0, timeSpan);
			doubleAnimation.Completed += delegate
			{
				_canvas.Children.Remove(cloud);
			};
			cloud.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
		}
	}

	private static List<string> DroppedPaths(IDataObject data)
	{
		if (data.GetDataPresent(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop) is string[] source)
		{
			return source.Where((string f) => Directory.Exists(f) || DroppableExtensions.Contains<string>(System.IO.Path.GetExtension(f), StringComparer.OrdinalIgnoreCase)).ToList();
		}
		if (data.GetDataPresent("Shell IDList Array") && data.GetData("Shell IDList Array") is MemoryStream memoryStream)
		{
			return ShellItems.FromIdListArray(memoryStream.ToArray()).Where(ShellItems.IsVirtual).ToList();
		}
		return new List<string>();
	}

	private bool IsPinnedTarget(string path)
	{
		AppIdentity identity = AppIdentity.FromTarget(path);
		return _pinned.Concat(_folders).Any((DockItem p) => !p.IsGhost && (string.Equals(p.Target, path, StringComparison.OrdinalIgnoreCase) || (identity.Key != null && p.Identity.Matches(identity))));
	}

	protected override void OnDragEnter(DragEventArgs e)
	{
		base.OnDragEnter(e);
		HandleDragOver(e);
	}

	protected override void OnDragOver(DragEventArgs e)
	{
		base.OnDragOver(e);
		HandleDragOver(e);
	}

	protected override void OnDragLeave(DragEventArgs e)
	{
		base.OnDragLeave(e);
		SetTrashDropHover(hover: false);
		DropGhostAway();
	}

	private static List<string> AllDroppedPaths(IDataObject data)
	{
		if (!data.GetDataPresent(DataFormats.FileDrop) || !(data.GetData(DataFormats.FileDrop) is string[] array))
		{
			return new List<string>();
		}
		string[] array2 = array;
		int num = array2.Length;
		List<string> list = new List<string>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<string> span = CollectionsMarshal.AsSpan(list);
		int num2 = 0;
		ReadOnlySpan<string> readOnlySpan = new ReadOnlySpan<string>(array2);
		readOnlySpan.CopyTo(span.Slice(num2, readOnlySpan.Length));
		num2 += readOnlySpan.Length;
		return list;
	}

	private bool OverTrash(DragEventArgs e)
	{
		var (u, v) = ToDock(e.GetPosition(_canvas));
		if (!InZone(u, v))
		{
			return false;
		}
		int num = _layout.ItemAt(u);
		if (num >= 0)
		{
			return _entries[num].IsTrash;
		}
		return false;
	}

	private void SetTrashDropHover(bool hover)
	{
		if (_trashDropHover != hover)
		{
			_trashDropHover = hover;
			if (_views.TryGetValue(_trash, out DockItemView value))
			{
				value.SetPressed(hover);
			}
		}
	}

	private void HandleDragOver(DragEventArgs e)
	{
		e.Handled = true;
		if (AllDroppedPaths(e.Data).Count > 0 && OverTrash(e))
		{
			e.Effects = (e.AllowedEffects.HasFlag(DragDropEffects.Move) ? DragDropEffects.Move : DragDropEffects.Link);
			SetTrashDropHover(hover: true);
			DropGhostAway();
			return;
		}
		SetTrashDropHover(hover: false);
		List<string> list = DroppedPaths(e.Data);
		if (list.Count == 0 || IsPinnedTarget(list[0]))
		{
			e.Effects = DragDropEffects.None;
			DropGhostAway();
			return;
		}
		e.Effects = DragDropEffects.Link;
		if (_dropGhost == null)
		{
			_dropGhost = NewPinned(list[0], ghost: true);
			(Directory.Exists(list[0]) ? _folders : _pinned).Add(_dropGhost);
			RebuildEntries();
		}
		MovePinnedTo(_dropGhost, ToDock(e.GetPosition(_canvas)).U);
		UpdateFrame();
		EnsureAnimating();
	}

	protected override void OnDrop(DragEventArgs e)
	{
		base.OnDrop(e);
		e.Handled = true;
		if (_trashDropHover)
		{
			SetTrashDropHover(hover: false);
			RecycleBin.Recycle(AllDroppedPaths(e.Data), _hwnd);
			CheckTrash();
			e.Effects = DragDropEffects.Link;
			return;
		}
		List<string> list = (from p in DroppedPaths(e.Data)
			where !IsPinnedTarget(p)
			select p).ToList();
		DockItem dockItem = _dropGhost;
		_dropGhost = null;
		if (list.Count == 0)
		{
			if (dockItem != null)
			{
				dockItem.TargetPresence = 0.0;
			}
			EnsureAnimating();
			return;
		}
		if (dockItem != null)
		{
			dockItem.IsGhost = false;
		}
		else
		{
			dockItem = NewPinned(list[0], ghost: false);
			(Directory.Exists(list[0]) ? _folders : _pinned).Add(dockItem);
		}
		List<DockItem> list2 = ListOf(dockItem);
		int num = list2.IndexOf(dockItem);
		foreach (string item2 in list.Skip(1))
		{
			DockItem item = NewPinned(item2, ghost: false);
			if (Directory.Exists(item2) == (list2 == _folders))
			{
				list2.Insert(++num, item);
			}
			else
			{
				(Directory.Exists(item2) ? _folders : _pinned).Add(item);
			}
		}
		CommitPinnedOrder();
		RebuildEntries();
		SyncWindows();
		e.Effects = DragDropEffects.Link;
	}

	private void DropGhostAway()
	{
		if (_dropGhost != null)
		{
			_dropGhost.TargetPresence = 0.0;
			_dropGhost = null;
			EnsureAnimating();
		}
	}

	private static DockItem NewPinned(string path, bool ghost)
	{
		return new DockItem(new DockItemConfig
		{
			Target = path
		})
		{
			IsGhost = ghost,
			Presence = 0.0,
			TargetPresence = 1.0
		};
	}

	private void OnItemClicked(DockItem item)
	{
		if (item.IsStart)
		{
			if (!_startOpenAtPress || StartMenu.IsOpen(NativeMethods.GetForegroundWindow()))
			{
				StartMenu.Toggle();
			}
			return;
		}
		if (item.IsTrash)
		{
			Launcher.Launch(item);
			return;
		}
		if (item.IsFolder)
		{
			ToggleStack(item);
			return;
		}
		if (!item.IsRunning || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
		{
			Launch(item);
			return;
		}
		List<TrackedWindow> windows = item.Windows;
		if (!windows.Any((TrackedWindow w) => w.Handle == _foregroundAtPress))
		{
			ActivateWindow(windows[0].Handle);
		}
		else if (windows.Count == 1)
		{
			MinimizeWindow(windows[0].Handle);
		}
		else
		{
			ActivateWindow(windows[windows.Count - 1].Handle);
		}
	}

	private void Launch(DockItem item)
	{
		if (item.IsStart)
		{
			StartMenu.Toggle();
		}
		else if (!string.IsNullOrEmpty(item.Target))
		{
			Launcher.Launch(item);
			if (!item.IsRunning)
			{
				item.Bounce.Start(KutiDock.Mac.Core.BounceKind.Launch, Now);
			}
			EnsureAnimating();
		}
	}

	private DockMenu BuildItemMenu(DockItem item)
	{
		DockMenu dockMenu = new DockMenu();
		if (item.IsTrash)
		{
			dockMenu.Add(Loc.T("Open"), delegate
			{
				Launcher.Launch(item);
			});
			dockMenu.Add(Loc.T("Empty Recycle Bin"), delegate
			{
				RecycleBin.Empty(_hwnd);
				CheckTrash();
			}, isChecked: false, !_trashEmpty);
			return dockMenu;
		}
		if (item.IsFolder)
		{
			dockMenu.Add(Loc.T("Open"), delegate
			{
				Launcher.Launch(item);
			});
			dockMenu.Add(Loc.T("Show in File Explorer"), delegate
			{
				Reveal(Environment.ExpandEnvironmentVariables(item.Target));
			});
			dockMenu.AddSeparator();
			dockMenu.Add(Loc.T("Remove from Dock"), delegate
			{
				Unpin(item);
			});
			return dockMenu;
		}
		if (!item.IsStart)
		{
			DockMenu.Section section = dockMenu.AddSubmenu(Loc.T("Options"));
			bool enabled = item.Pinned || !string.IsNullOrEmpty(item.Target);
			section.Add(Loc.T("Keep in Dock"), delegate
			{
				if (item.Pinned)
				{
					Unpin(item);
				}
				else
				{
					Pin(item);
				}
			}, item.Pinned, enabled);
			if (item.Pinned)
			{
				bool atStart = item.Config.OpenAtStart;
				section.Add(Loc.T("Open at Login"), delegate
				{
					item.Config.OpenAtStart = !atStart;
					_config.Save();
				}, atStart);
			}
			string revealPath = RevealPathOf(item);
			section.Add(Loc.T("Show in File Explorer"), delegate
			{
				Reveal(revealPath);
			}, isChecked: false, revealPath != null);
			dockMenu.AddSeparator();
		}
		List<RecentItem> list = (item.IsStart ? new List<RecentItem>() : JumpList.Recent(item.Identity.Aumid));
		if (list.Count > 0)
		{
			dockMenu.AddHeader(Loc.T("Recent"));
			foreach (RecentItem item2 in list)
			{
				string path = item2.Path;
				dockMenu.Add((item2.Name.Length > 50) ? (item2.Name.Substring(0, 47) + "…") : item2.Name, delegate
				{
					JumpList.Open(path);
				});
			}
			dockMenu.AddSeparator();
		}
		if (item.Windows.Count > 0)
		{
			foreach (TrackedWindow window in item.Windows)
			{
				window.Title = NativeMethods.GetWindowTitle(window.Handle);
				string text = ((window.Title.Length > 60) ? (window.Title.Substring(0, 57) + "…") : window.Title);
				nint handle = window.Handle;
				dockMenu.Add((text.Length > 0) ? text : item.Name, delegate
				{
					ActivateWindow(handle);
				}, handle == _foregroundAtPress);
			}
			dockMenu.AddSeparator();
		}
		if (!string.IsNullOrEmpty(item.Target))
		{
			dockMenu.Add(item.IsRunning ? Loc.T("New Window") : Loc.T("Open"), delegate
			{
				Launch(item);
			});
		}
		if (Launcher.CanRunAsAdmin(item))
		{
			dockMenu.Add(item.IsRunning ? Loc.T("New Window as Administrator") : Loc.T("Open as Administrator"), delegate
			{
				NativeMethods.SetForegroundWindow(_hwnd);
				Launcher.LaunchAsAdmin(item, _hwnd);
			});
		}
		if (item.IsRunning)
		{
			List<nint> handles = item.Windows.Select((TrackedWindow w) => w.Handle).ToList();
			dockMenu.Add(Loc.T("Show All Windows"), delegate
			{
				for (int num = handles.Count - 1; num >= 0; num--)
				{
					WindowActions.Activate(handles[num]);
				}
			});
			dockMenu.Add(Loc.T("Hide"), delegate
			{
				handles.ForEach(WindowActions.Minimize);
			});
			dockMenu.AddSeparator();
			dockMenu.Add(Loc.T("Quit"), delegate
			{
				handles.ForEach(WindowActions.Close);
			});
		}
		return dockMenu;
	}

	private static string? RevealPathOf(DockItem item)
	{
		string text = Environment.ExpandEnvironmentVariables(item.Target);
		if (File.Exists(text) || Directory.Exists(text))
		{
			return text;
		}
		string exePath = item.Identity.ExePath;
		if (exePath == null || !File.Exists(exePath))
		{
			return null;
		}
		return exePath;
	}

	private static void Reveal(string path)
	{
		try
		{
			string arguments = (Directory.Exists(path) ? ("\"" + path + "\"") : ("/select,\"" + path + "\""));
			Process.Start(new ProcessStartInfo("explorer.exe", arguments)
			{
				UseShellExecute = true
			})?.Dispose();
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Show in Explorer for " + path);
		}
	}

	private void ToggleStack(DockItem item)
	{
		bool num = _stack?.Item == item;
		bool flag = _stackClosedItem == item && Environment.TickCount64 - _stackClosedAt < 400;
		_stack?.Close();
		if (num || flag)
		{
			return;
		}
		int num2 = _entries.IndexOf(item);
		if (num2 < 0)
		{
			return;
		}
		Rect rect = ToWindow(_layout.Starts[num2], _iconBase, _layout.Sizes[num2], _layout.Sizes[num2]);
		(_stack = new StackWindow(anchor: new RECT(_windowPx.Left + (int)Math.Round(rect.Left * _scale), _windowPx.Top + (int)Math.Round(rect.Top * _scale), _windowPx.Left + (int)Math.Round(rect.Right * _scale), _windowPx.Top + (int)Math.Round(rect.Bottom * _scale)), item: item, scale: _scale, edge: Edge, folderStackView: _config.Settings.FolderStackView, closed: delegate(bool byOutsideClick)
		{
			if (byOutsideClick)
			{
				_stackClosedItem = item;
				_stackClosedAt = Environment.TickCount64;
			}
			if (_stack?.Item == item)
			{
				_stack = null;
			}
		})).Show();
	}

	private void StartTrashWatch()
	{
		_trashWatch = RecycleBin.WatchChanges(delegate
		{
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				if (TrashDiagnostics && !_trashDebounce.IsEnabled)
				{
					Log.Info("Recycle Bin: change on disk");
				}
				_trashDebounce.Stop();
				_trashDebounce.Start();
			});
		});
		if (_trashWatch.Drives == 0)
		{
			Log.Info("Recycle Bin: folders cannot be watched, polling instead");
		}
		_trashTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds((_trashWatch.Drives > 0) ? 60 : 5)
		};
		_trashTimer.Tick += delegate
		{
			CheckTrash();
		};
		_trashTimer.Start();
		CheckTrash();
	}

	private void CheckTrash()
	{
		if (_trashChecking)
		{
			_trashRecheck = true;
			return;
		}
		_trashChecking = true;
		_trashCheckedAt = Environment.TickCount64;
		Task.Run(() => RecycleBin.IsEmpty).ContinueWith((Task<bool> t) => base.Dispatcher.BeginInvoke((Action)delegate
		{
			_trashChecking = false;
			if (t.IsCompletedSuccessfully && t.Result != _trashEmpty)
			{
				_trashEmpty = t.Result;
				_trash.Icon = ShellItems.Icon("shell:RecycleBinFolder") ?? _trash.Icon;
				if (_views.TryGetValue(_trash, out DockItemView value))
				{
					value.Refresh();
				}
				if (TrashDiagnostics)
				{
					Log.Info("Recycle Bin: " + (_trashEmpty ? "empty" : "full"));
				}
			}
			if (_trashRecheck)
			{
				_trashRecheck = false;
				CheckTrash();
			}
		}));
	}

	private void OnNumberShortcut(int number)
	{
		List<DockItem> list = _entries.Where((DockItem e) => e.Kind == DockItemKind.App && !e.IsStart && !e.IsTrash && !e.IsFolder && e.TargetPresence > 0.0 && !e.IsGhost).ToList();
		if (number <= list.Count)
		{
			_foregroundAtPress = NativeMethods.GetForegroundWindow();
			OnItemClicked(list[number - 1]);
		}
	}

	private void ShowSettings()
	{
		if (_settingsWindow != null)
		{
			_settingsWindow.Activate();
			return;
		}
		_settingsWindow = new SettingsWindow(_config.Settings, ApplySettings);
		_settingsWindow.Closed += delegate
		{
			_settingsWindow = null;
		};
		_settingsWindow.Show();
		_settingsWindow.Activate();
	}

	private void ApplySettings()
	{
		DockSettings settings = _config.Settings;
		settings.Clamp();
		_config.Save();
		ApplyGlass();
		Loc.Init(settings.Language);
		_m = BuildMetrics();
		TaskbarReplacer replacer = _replacer;
		if (replacer != null && replacer.Enabled != settings.ReplaceTaskbar)
		{
			replacer.SetEnabled(settings.ReplaceTaskbar);
		}
		if (settings.MenuBar)
		{
			ShowMenuBar();
		}
		else
		{
			HideMenuBar();
		}
		_menuBars?.SetAllDisplays(settings.MenuBarOnAllDisplays);
		if (_chosenDisplay != settings.Display)
		{
			_displayName = (_chosenDisplay = settings.Display);
		}
		UpdateFollowTimer();
		if (AutoStart.IsEnabled != settings.StartWithWindows)
		{
			AutoStart.Set(settings.StartWithWindows);
		}
		if (settings.NumberShortcuts && _numberShortcuts == null)
		{
			_numberShortcuts = new NumberShortcuts(OnNumberShortcut);
		}
		else if (!settings.NumberShortcuts)
		{
			_numberShortcuts?.Dispose();
			_numberShortcuts = null;
		}
		SetHideRequested(settings.AutoHide);
		Place();
		UpdateFrame();
		EnsureAnimating();
	}

	private void ApplyGlass()
	{
		DockSettings settings = _config.Settings;
		LiquidGlassPreset? preset = (settings.GlassPreset.Equals("off", StringComparison.OrdinalIgnoreCase) ? null : LiquidGlassPresets.ById(settings.GlassPreset));
		_backdrop.ApplyGlass(preset, settings.GlassIntensity);
		if (_menuBars != null)
		{
			_menuBars.GlassPreset = settings.GlassPreset;
			_menuBars.GlassIntensity = settings.GlassIntensity;
			_menuBars.ApplyTheme();
		}
	}

	private void LaunchOpenAtStartItems()
	{
		foreach (DockItem item in _pinned.Where((DockItem p) => p.Config.OpenAtStart && !p.IsStart && !p.IsRunning).ToList())
		{
			Launch(item);
		}
	}

	private void Unpin(DockItem item)
	{
		if (_folders.Remove(item))
		{
			_config.Folders.Remove(item.Config);
			_config.Save();
			RebuildEntries();
		}
		else if (_pinned.Remove(item))
		{
			_config.Items.Remove(item.Config);
			_config.Save();
			SyncWindows();
		}
	}

	private void Pin(DockItem item)
	{
		if (_running.Remove(item))
		{
			_pinned.Add(new DockItem(new DockItemConfig
			{
				Name = item.Name,
				Target = item.Target
			}));
			CommitPinnedOrder();
			SyncWindows();
		}
	}

	private DockMenu BuildDockMenu()
	{
		DockMenu dockMenu = new DockMenu();
		TaskbarReplacer replacer = _replacer;
		dockMenu.Add(Loc.T("{0} Settings…", "Kuti Dock"), ShowSettings);
		dockMenu.AddSeparator();
		dockMenu.Add(Loc.T("Replace the Windows Taskbar"), delegate
		{
			_config.Settings.ReplaceTaskbar = !replacer.Enabled;
			_config.Save();
			replacer.SetEnabled(_config.Settings.ReplaceTaskbar);
		}, replacer.Enabled);
		if (replacer.Enabled)
		{
			dockMenu.Add(replacer.TemporarilyShown ? Loc.T("Hide the Windows Taskbar") : Loc.T("Show the Windows Taskbar"), replacer.ToggleTemporarilyShown, isChecked: false, enabled: true, _taskbarHotkey?.Text);
		}
		dockMenu.Add(Loc.T("Menu Bar"), delegate
		{
			_config.Settings.MenuBar = _menuBars == null;
			_config.Save();
			if (_config.Settings.MenuBar)
			{
				ShowMenuBar();
			}
			else
			{
				HideMenuBar();
			}
		}, _menuBars != null);
		bool autoStart = AutoStart.IsEnabled;
		dockMenu.Add(Loc.T("Start with Windows"), delegate
		{
			_config.Settings.StartWithWindows = !autoStart;
			_config.Save();
			AutoStart.Set(!autoStart);
		}, autoStart);
		Action kutiSettingsRequested = KutiSettingsRequested;
		if (kutiSettingsRequested != null)
		{
			dockMenu.Add("Widget ve Kuti ayarları…", kutiSettingsRequested);
		}
		dockMenu.AddSeparator();
		dockMenu.Add(Loc.T("Quit {0}", "Kuti Dock"), delegate
		{
			Application.Current.Shutdown();
		});
		return dockMenu;
	}

	private void SetHovered(bool hovered)
	{
		if (_hovered == hovered)
		{
			return;
		}
		_hovered = hovered;
		if (hovered)
		{
			_hideTimer.Stop();
			if (_hideRequested)
			{
				_revealTimer.Start();
			}
			if (Environment.TickCount64 - _trashCheckedAt > 10000)
			{
				CheckTrash();
			}
			if (_pauseReasons.Count > 0)
			{
				Log.Info("Pause never ended (" + string.Join(", ", _pauseReasons) + "): resuming");
				List<string> list = _pauseReasons.ToList();
				foreach (string item in list.Skip(1))
				{
					_pauseReasons.Remove(item);
				}
				Resume(list[0]);
			}
		}
		else
		{
			_revealTimer.Stop();
			_previewTimer.Stop();
			_previewItem = null;
			_hoverIndex = -1;
			if (_config.Settings.AutoHide)
			{
				_hideTimer.Start();
			}
		}
		EnsureAnimating();
	}

	private void SetHideRequested(bool hide)
	{
		if (_hideRequested != hide)
		{
			_hideRequested = hide;
			EnsureAnimating();
		}
	}

	private void ScheduleDisplayCheck()
	{
		_displayCheck.Stop();
		_displayCheck.Start();
	}

	private void CheckDisplays()
	{
		string text = Displays.Layout();
		if (!(text == _displayLayout))
		{
			_displayLayout = text;
			Log.Info("Displays changed: " + text);
			_appBar?.ForgetPosition();
			Place();
			UpdateFrame();
			_menuBars?.Sync();
			UpdateFollowTimer();
		}
	}

	private void UpdateFollowTimer()
	{
		bool flag = _config.Settings.FollowPointer && _pauseReasons.Count == 0 && Displays.All().Count > 1;
		if (flag && !_followTimer.IsEnabled)
		{
			_followTimer.Start();
		}
		else if (!flag)
		{
			_followTimer.Stop();
		}
		_edgeDwell = 0;
	}

	private void FollowPointer()
	{
		if (!NativeMethods.GetCursorPos(out var point) || _dragging || _menuOpen || _fullscreen)
		{
			return;
		}
		if (NativeMethods.MonitorFromPoint(point, 2u) == _placedMonitor || (NativeMethods.GetAsyncKeyState(1) & 0x8000) != 0 || (NativeMethods.GetAsyncKeyState(2) & 0x8000) != 0)
		{
			_edgeDwell = 0;
			return;
		}
		Display display = Displays.FromPoint(point);
		if (Edge switch
		{
			KutiDock.Mac.Core.DockEdge.Left => (point.X <= display.Bounds.Left) ? 1 : 0, 
			KutiDock.Mac.Core.DockEdge.Right => (point.X >= display.Bounds.Right - 1) ? 1 : 0, 
			_ => (point.Y >= display.Bounds.Bottom - 1) ? 1 : 0, 
		} == 0 || display.HasNeighbourBeyond(Edge, point))
		{
			_edgeDwell = 0;
		}
		else
		{
			if (++_edgeDwell < 3)
			{
				return;
			}
			_edgeDwell = 0;
			nint foregroundWindow = NativeMethods.GetForegroundWindow();
			RECT rect = default(RECT);
			bool flag = foregroundWindow != IntPtr.Zero && NativeMethods.GetWindowRect(foregroundWindow, out rect);
			if (flag)
			{
				string className = NativeMethods.GetClassName(foregroundWindow);
				bool flag2 = ((className == "Progman" || className == "WorkerW") ? true : false);
				flag = !flag2;
			}
			if (!flag || rect.Left > display.Bounds.Left || rect.Top > display.Bounds.Top || rect.Right < display.Bounds.Right || rect.Bottom < display.Bounds.Bottom)
			{
				_displayName = display.DeviceName;
				Place();
				SetHideRequested(hide: false);
				if (_config.Settings.AutoHide)
				{
					_hideTimer.Start();
				}
				UpdateFrame();
				EnsureAnimating();
			}
		}
	}

	private void Pause(string reason)
	{
		if (_pauseReasons.Add(reason) && _pauseReasons.Count <= 1)
		{
			Log.Info("Paused (" + reason + ")");
			_tracker?.SetPaused(paused: true);
			_menuBars?.SetPaused(paused: true);
			_trashTimer?.Stop();
			_followTimer.Stop();
			_fullscreenScanTimer.Stop();
			_stack?.Close();
			SetHovered(hovered: false);
		}
	}

	private void Resume(string reason)
	{
		if (_pauseReasons.Remove(reason) && _pauseReasons.Count <= 0)
		{
			Log.Info("Resumed (" + reason + ")");
			_tracker?.SetPaused(paused: false);
			_menuBars?.SetPaused(paused: false);
			_fullscreenScanTimer.Start();
			_trashTimer?.Start();
			Revalidate();
			_settleTimer.Stop();
			_settleTimer.Start();
		}
	}

	private void Revalidate()
	{
		uint num = TaskbarState.ExplorerProcessId();
		if (num != 0 && num != _explorerPid)
		{
			_explorerPid = num;
			_replacer?.OnTaskbarCreated();
			_appBar?.Reregister();
		}
		Theme.Refresh();
		ApplyTheme();
		_tracker?.RefreshNow();
		SyncWindows();
		_displayLayout = Displays.Layout();
		_appBar?.ForgetPosition();
		Place();
		UpdateFrame();
		_backdrop.Reactivate();
		_menuBars?.Refresh();
		CheckTrash();
		UpdateFollowTimer();
	}

	private void OnSessionChange(int change)
	{
		switch (change)
		{
		case 7:
			Pause("lock");
			break;
		case 8:
			Resume("lock");
			break;
		case 2:
		case 4:
			Pause("user switch");
			break;
		case 1:
		case 3:
			Resume("user switch");
			break;
		case 5:
		case 6:
			break;
		}
	}

	private void OnPowerBroadcast(int kind, nint data)
	{
		switch (kind)
		{
		case 4:
			Pause("sleep");
			break;
		case 7:
		case 18:
			Resume("sleep");
			break;
		case 32787:
			if (data == IntPtr.Zero || Marshal.PtrToStructure<Guid>(data) != NativeMethods.GUID_CONSOLE_DISPLAY_STATE)
			{
				break;
			}
			switch (Marshal.ReadInt32(data, 20))
			{
			case 0:
				Pause("display off");
				break;
			case 1:
				if (_pauseReasons.Contains("display off"))
				{
					Resume("display off");
					DockWindow.DisplayOn?.Invoke();
				}
				break;
			}
			break;
		}
	}

	private void StartDiagnostics()
	{
		LogDiagnostics();
		_diagTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMinutes(5.0)
		};
		_diagTimer.Tick += delegate
		{
			Log.Info("RESOURCES " + Diagnostics.Resources() + " | events: " + _tracker?.TakeEventCounts());
		};
		_diagTimer.Start();
		Log.Info("RESOURCES " + Diagnostics.Resources());
	}

	private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
	{
		switch (msg)
		{
		case 33:
			handled = true;
			return 3;
		case 26:
			if (lParam != IntPtr.Zero && Marshal.PtrToStringUni(lParam) == "ImmersiveColorSet")
			{
				Theme.Refresh();
				ApplyTheme();
			}
			break;
		case 126:
			SchedulePlace();
			ScheduleDisplayCheck();
			break;
		case 736:
			ScheduleDisplayCheck();
			break;
		case 689:
			OnSessionChange((int)wParam);
			break;
		case 536:
			OnPowerBroadcast((int)wParam, lParam);
			break;
		case 30:
			_menuBars?.UpdateClock();
			break;
		case 71:
			_appBar?.NotifyWindowPosChanged();
			break;
		case 786:
			if ((int)wParam == 1)
			{
				_replacer?.ToggleTemporarilyShown();
				handled = true;
				return IntPtr.Zero;
			}
			break;
		case 17:
			Log.Info("Session ending: restoring the taskbar");
			_replacer?.SetSessionEnding(ending: true);
			break;
		case 22:
			if (wParam == IntPtr.Zero)
			{
				Log.Info("Session end cancelled");
				_replacer?.SetSessionEnding(ending: false);
			}
			else
			{
				ReleaseShell();
			}
			break;
		}
		nint? num = _tracker?.HandleMinimizeRect(msg, wParam, lParam);
		if (num.HasValue)
		{
			nint valueOrDefault = num.GetValueOrDefault();
			handled = true;
			return valueOrDefault;
		}
		if (_tracker != null && _tracker.HandleMessage(msg, wParam, lParam))
		{
			handled = true;
		}
		else if (msg == _taskbarCreatedMessage && _taskbarCreatedMessage != 0)
		{
			uint num2 = TaskbarState.ExplorerProcessId();
			if (num2 != 0 && num2 != _explorerPid)
			{
				_explorerPid = num2;
				_replacer?.OnTaskbarCreated();
				_appBar?.Reregister();
				SchedulePlace();
			}
		}
		else if (msg == _quitMessage && _quitMessage != 0)
		{
			Log.Info("Quit requested from the command line");
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				Application.Current.Shutdown();
			});
			handled = true;
		}
		else if (WindowTracker.Diagnostics && msg == _genieTestMessage && _genieTestMessage != 0)
		{
			if (wParam == IntPtr.Zero)
			{
				MinimizeWindow(lParam);
			}
			else
			{
				ActivateWindow(lParam);
			}
			handled = true;
		}
		else if (_appBar != null && msg == _appBar.CallbackMessage)
		{
			switch ((int)wParam)
			{
			case 1:
				SchedulePlace();
				break;
			case 2:
				OnFullscreenApp(lParam != IntPtr.Zero);
				break;
			}
		}
		return IntPtr.Zero;
	}

	private void OnFullscreenApp(bool fullscreen)
	{
		_explorerFullscreen = fullscreen;
		RecheckFullscreen();
	}

	private void RecheckFullscreen()
	{
		if (_hwnd == IntPtr.Zero)
		{
			return;
		}
		bool scanCovered = false;
		MONITORINFO info = new MONITORINFO
		{
			cbSize = Marshal.SizeOf<MONITORINFO>()
		};
		nint num = ((_placedMonitor != IntPtr.Zero) ? _placedMonitor : NativeMethods.MonitorFromWindow(_hwnd, 2u));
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
		nint foregroundWindow = NativeMethods.GetForegroundWindow();
		bool flag = foregroundWindow != IntPtr.Zero;
		if (flag)
		{
			string className = NativeMethods.GetClassName(foregroundWindow);
			bool flag2 = ((className == "Progman" || className == "WorkerW") ? true : false);
			flag = flag2;
		}
		bool foregroundIsDesktop = flag;
		bool explorerFullscreen = _explorerFullscreen && Displays.IsFullscreenAppOn(_hwnd);
		bool flag3 = FullscreenDecision.Hides(foregroundCovers: false, scanCovered, explorerFullscreen, singleMonitor: true, foregroundIsDesktop);
		if (_fullscreen != flag3)
		{
			_fullscreen = flag3;
			Log.Info("Dock: " + (flag3 ? "hidden (full-screen app)" : "shown"));
			if (flag3)
			{
				NativeMethods.ShowWindow(_hwnd, 0);
				_backdrop.SetVisible(visible: false);
			}
			else
			{
				NativeMethods.ShowWindow(_hwnd, 4);
				NativeMethods.SetWindowPos(_hwnd, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0, 19u);
				UpdateFrame();
			}
		}
	}

	private void ApplyTheme()
	{
		bool isDark = Theme.IsDark;
		_label.Background = new SolidColorBrush(isDark ? Color.FromArgb(235, 43, 43, 45) : Color.FromArgb(242, 238, 238, 238));
		_label.BorderBrush = new SolidColorBrush(isDark ? Color.FromArgb(51, byte.MaxValue, byte.MaxValue, byte.MaxValue) : Color.FromArgb(31, 0, 0, 0));
		_labelText.Foreground = new SolidColorBrush(isDark ? Color.FromRgb(245, 245, 247) : Color.FromRgb(29, 29, 31));
		foreach (DockItemView value in _views.Values)
		{
			value.Refresh();
		}
		_backdrop.ApplyTheme();
		_menuBars?.ApplyTheme();
	}

	private void LogDiagnostics()
	{
		foreach (DockItem item in _pinned)
		{
			Log.Info($"PINNED  {item.Name,-28} aumid={item.Identity.Aumid} exe={item.Identity.ExePath}");
		}
		foreach (TrackedWindow window in _tracker.Windows)
		{
			DockItem dockItem = OwnerOf(window);
			Log.Info($"WINDOW  {window.Title,-40} aumid={window.Identity.Aumid} exe={window.Identity.ExePath} -> {dockItem?.Name ?? "(none)"}{((dockItem != null && !dockItem.Pinned) ? " [not pinned]" : "")}");
		}
	}
}
