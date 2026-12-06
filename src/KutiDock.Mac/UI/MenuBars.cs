using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.UI;

internal sealed class MenuBars : IDisposable
{
	private static readonly HashSet<string> TransientProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "StartMenuExperienceHost", "SearchHost", "SearchApp", "ShellExperienceHost", "ShellHost", "LockApp" };

	private readonly Func<nint, string?> _dockNameFor;

	private readonly SystemStatus _status = new SystemStatus();

	private readonly DispatcherTimer _clockTimer = new DispatcherTimer();

	private readonly NativeMethods.WinEventProc _winEventProc;

	private readonly Dictionary<string, string> _nameCache = new Dictionary<string, string>();

	public string GlassPreset { get; set; } = "frosted";

	public int GlassIntensity { get; set; } = 60;

	private readonly List<MenuBarWindow> _bars = new List<MenuBarWindow>();

	private TrayIconsPanel? _tray;

	private nint _foregroundHook;

	private readonly NativeMethods.WinEventProc _locationProc;

	private readonly DispatcherTimer _fullscreenTimer = new DispatcherTimer
	{
		Interval = MenuBarFullscreen.BurstInterval
	};

	private readonly DispatcherTimer _scanTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(FullscreenDecision.PollIntervalMs(hidden: false))
	};

	private nint _locationHook;

	private uint _locationPid;

	private DateTime _burstUntil;

	private bool _fullscreenCheckPending;

	private bool _allDisplays;

	private bool _paused;

	private bool _disposed;

	private string _barsKey = "";

	private string? _lastLanguage;

	private int _languageShownCount = -1;

	private static string DesktopName => Loc.T("File Explorer");

	public string AppName { get; private set; }

	public nint ActiveWindow { get; private set; }

	public bool ActiveIsDesktop { get; private set; } = true;

	public SystemStatus Status => _status;

	public string ClockText { get; private set; } = "";

	public string ClockTip { get; private set; } = "";

	public MenuBars(Func<nint, string?> dockNameFor, bool allDisplays)
	{
		_dockNameFor = dockNameFor;
		_allDisplays = allDisplays;
		_status.Changed += delegate
		{
			_bars.ForEach(delegate(MenuBarWindow b)
			{
				b.ShowStatus(_status);
			});
		};
		_clockTimer.Tick += delegate
		{
			UpdateClock();
		};
		_winEventProc = delegate(nint _, uint _, nint hwnd, int idObject, int _, uint _, uint _)
		{
			if (idObject == 0)
			{
				UpdateActiveApp(hwnd);
				WatchForeground(hwnd);
			}
		};
		_foregroundHook = NativeMethods.SetWinEventHook(3u, 3u, IntPtr.Zero, _winEventProc, 0u, 0u, 0u);
		_locationProc = delegate(nint _, uint _, nint hwnd, int idObject, int idChild, uint _, uint _)
		{
			if (idObject == 0 && idChild == 0 && hwnd == NativeMethods.GetForegroundWindow())
			{
				ScheduleFullscreenCheck(burst: false);
			}
		};
		_fullscreenTimer.Tick += delegate
		{
			CheckFullscreen();
			if (DateTime.UtcNow >= _burstUntil)
			{
				_fullscreenTimer.Stop();
			}
		};
		_scanTimer.Tick += delegate
		{
			CheckFullscreen();
		};
		_scanTimer.Start();
		AppName = "";
		UpdateActiveApp(NativeMethods.GetForegroundWindow());
		Sync();
		UpdateClock();
		WatchForeground(NativeMethods.GetForegroundWindow());
	}

	public void SetAllDisplays(bool all)
	{
		if (_allDisplays != all)
		{
			_allDisplays = all;
			Sync();
		}
	}

	public void Sync()
	{
		if (_disposed)
		{
			return;
		}
		List<Display> list;
		if (!_allDisplays)
		{
			int num = 1;
			list = new List<Display>(num);
			CollectionsMarshal.SetCount(list, num);
			Span<Display> span = CollectionsMarshal.AsSpan(list);
			int num2 = 0;
			span[num2] = Displays.Primary();
			num2++;
		}
		else
		{
			list = Displays.All();
		}
		List<Display> source = list;
		string text = string.Join(";", source.Select((Display d) => d.DeviceName + (d.IsPrimary ? "*" : "")));
		if (text == _barsKey && _bars.Count > 0)
		{
			foreach (MenuBarWindow bar in _bars)
			{
				bar.SchedulePlace(forget: true);
			}
			return;
		}
		_barsKey = text;
		foreach (MenuBarWindow bar2 in _bars)
		{
			bar2.Close();
		}
		_bars.Clear();
		foreach (Display item in source.OrderByDescending((Display d) => d.IsPrimary))
		{
			object obj;
			if (!item.IsPrimary)
			{
				obj = null;
			}
			else
			{
				obj = _tray;
				if (obj == null)
				{
					TrayIconsPanel obj2 = new TrayIconsPanel
					{
						Margin = new Thickness(0.0, 2.0, 4.0, 2.0)
					};
					TrayIconsPanel trayIconsPanel = obj2;
					_tray = obj2;
					obj = trayIconsPanel;
				}
			}
			TrayIconsPanel tray = (TrayIconsPanel)obj;
			MenuBarWindow menuBarWindow = new MenuBarWindow(this, item.DeviceName, tray);
			_bars.Add(menuBarWindow);
			menuBarWindow.Show();
			menuBarWindow.ShowStatus(_status);
		}
		Log.Info($"Menu bar on {_bars.Count} displays");
		ScheduleFullscreenCheck(burst: false);
	}

	public void ApplyTheme()
	{
		_bars.ForEach(delegate(MenuBarWindow b)
		{
			b.ApplyTheme();
		});
	}

	private void WatchForeground(nint foreground)
	{
		if (_disposed)
		{
			return;
		}
		uint processId = 0u;
		if (foreground != IntPtr.Zero)
		{
			NativeMethods.GetWindowThreadProcessId(foreground, out processId);
		}
		if (processId == Environment.ProcessId)
		{
			processId = 0u;
		}
		if (processId != _locationPid)
		{
			if (_locationHook != IntPtr.Zero)
			{
				NativeMethods.UnhookWinEvent(_locationHook);
			}
			_locationHook = IntPtr.Zero;
			_locationPid = processId;
			if (processId != 0)
			{
				_locationHook = NativeMethods.SetWinEventHook(32779u, 32779u, IntPtr.Zero, _locationProc, processId, 0u, 0u);
			}
		}
		ScheduleFullscreenCheck(burst: true);
	}

	public void ScheduleFullscreenCheck(bool burst)
	{
		if (_disposed)
		{
			return;
		}
		if (burst)
		{
			_burstUntil = DateTime.UtcNow + MenuBarFullscreen.BurstLength;
			if (!_fullscreenTimer.IsEnabled)
			{
				_fullscreenTimer.Start();
			}
		}
		if (!_fullscreenCheckPending)
		{
			_fullscreenCheckPending = true;
			_clockTimer.Dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)delegate
			{
				_fullscreenCheckPending = false;
				CheckFullscreen();
			});
		}
	}

	private void CheckFullscreen()
	{
		if (_disposed)
		{
			return;
		}
		foreach (MenuBarWindow bar in _bars)
		{
			bar.UpdateFullscreen();
		}
		_status.SetBarsVisible(_bars.Any((MenuBarWindow b) => !b.IsFullscreenHidden) && !_paused);
		UpdateLanguage();
	}

	private void UpdateLanguage()
	{
		try
		{
			nint foregroundWindow = NativeMethods.GetForegroundWindow();
			uint processId;
			uint num = ((foregroundWindow != IntPtr.Zero) ? NativeMethods.GetWindowThreadProcessId(foregroundWindow, out processId) : 0u);
			int num2 = (int)((num != 0) ? ((long)NativeMethods.GetKeyboardLayout(num) & 0xFFFFL) : 0);
			string text = ((num2 == 0) ? _lastLanguage : InputLanguage.Short(num2));
			if (text == _lastLanguage && _languageShownCount == _bars.Count)
			{
				return;
			}
			_lastLanguage = text;
			_languageShownCount = _bars.Count;
			bool multiple = NativeMethods.GetKeyboardLayoutList(0, null) > 1;
			foreach (MenuBarWindow bar in _bars)
			{
				bar.ShowLanguage(text, multiple);
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Input language");
		}
	}

	public void Refresh()
	{
		UpdateClock();
		UpdateActiveApp(NativeMethods.GetForegroundWindow());
		_status.Poll(force: true);
		Sync();
		foreach (MenuBarWindow bar in _bars)
		{
			bar.Reactivate();
		}
	}

	public void SetPaused(bool paused)
	{
		_paused = paused;
		_status.SetPaused(paused);
		_status.SetBarsVisible(_bars.Any((MenuBarWindow b) => !b.IsFullscreenHidden) && !paused);
		if (paused)
		{
			_scanTimer.Stop();
		}
		else if (!_disposed)
		{
			_scanTimer.Start();
		}
	}

	public void UpdateClock()
	{
		DateTime now = DateTime.Now;
		CultureInfo currentCulture = CultureInfo.CurrentCulture;
		string text = now.ToString("ddd", currentCulture);
		if (text.Length > 0)
		{
			ReadOnlySpan<char> readOnlySpan = new ReadOnlySpan<char>(char.ToUpper(text[0], currentCulture));
			string text2 = text;
			text = string.Concat(readOnlySpan, text2.Substring(1, text2.Length - 1));
		}
		ClockText = $"{text} {now.ToString("d MMM", currentCulture)}   {now.ToString("t", currentCulture)}";
		ClockTip = now.ToString("D", currentCulture);
		foreach (MenuBarWindow bar in _bars)
		{
			bar.ShowClock(ClockText, ClockTip);
		}
		_clockTimer.Stop();
		_clockTimer.Interval = TimeSpan.FromSeconds(60 - now.Second) - TimeSpan.FromMilliseconds(now.Millisecond - 20);
		_clockTimer.Start();
	}

	public void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		GlassFlyoutWindow.Close_();
		ControlPanelWindow.Close_();
		_clockTimer.Stop();
		if (_foregroundHook != IntPtr.Zero)
		{
			NativeMethods.UnhookWinEvent(_foregroundHook);
		}
		_foregroundHook = IntPtr.Zero;
		_fullscreenTimer.Stop();
		_scanTimer.Stop();
		if (_locationHook != IntPtr.Zero)
		{
			NativeMethods.UnhookWinEvent(_locationHook);
		}
		_locationHook = IntPtr.Zero;
		foreach (MenuBarWindow bar in _bars)
		{
			bar.Close();
		}
		_bars.Clear();
		_tray?.Dispose();
		_tray = null;
		_status.Dispose();
	}

	private void UpdateActiveApp(nint foreground)
	{
		if (foreground == IntPtr.Zero)
		{
			return;
		}
		nint num = NativeMethods.GetAncestor(foreground, 3u);
		if (num == IntPtr.Zero)
		{
			num = foreground;
		}
		string className = NativeMethods.GetClassName(num);
		bool flag = ((className == "Progman" || className == "WorkerW") ? true : false);
		bool flag2 = flag;
		string value;
		if (flag2)
		{
			value = DesktopName;
		}
		else
		{
			NativeMethods.GetWindowThreadProcessId(num, out var processId);
			if (processId == Environment.ProcessId)
			{
				return;
			}
			string processName;
			try
			{
				using Process process = Process.GetProcessById((int)processId);
				processName = process.ProcessName;
			}
			catch (Exception)
			{
				return;
			}
			if (TransientProcesses.Contains(processName) || (processName.Equals("explorer", StringComparison.OrdinalIgnoreCase) && className != "CabinetWClass"))
			{
				return;
			}
			value = _dockNameFor(num);
			if (value == null)
			{
				AppIdentity appIdentity = AppIdentity.FromWindow(num, className);
				string key = appIdentity.Key ?? processName;
				if (!_nameCache.TryGetValue(key, out value))
				{
					if (_nameCache.Count > 200)
					{
						_nameCache.Clear();
					}
					value = (_nameCache[key] = DockItem.ResolveName(appIdentity, processName));
				}
			}
		}
		ActiveWindow = (flag2 ? IntPtr.Zero : num);
		ActiveIsDesktop = flag2;
		if (value == AppName)
		{
			return;
		}
		AppName = value;
		foreach (MenuBarWindow bar in _bars)
		{
			bar.ShowAppName(value);
		}
	}
}
