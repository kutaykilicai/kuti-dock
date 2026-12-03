using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal sealed class WindowTracker : IDisposable
{
	private static readonly HashSet<string> IgnoredClasses = new HashSet<string> { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow" };

	private readonly nint _hwnd;

	private readonly uint _shellHookMessage;

	private readonly uint _ownPid = (uint)Environment.ProcessId;

	private readonly Dictionary<nint, TrackedWindow> _windows = new Dictionary<nint, TrackedWindow>();

	private readonly DispatcherTimer _refreshTimer;

	private readonly DispatcherTimer _safetyTimer;

	private readonly List<nint> _hooks = new List<nint>();

	private readonly NativeMethods.WinEventProc _winEventProc;

	private long _activation;

	private const int HSHELL_GETMINRECT = 5;

	private readonly Dictionary<uint, int> _eventCounts = new Dictionary<uint, int>();

	public IReadOnlyCollection<TrackedWindow> Windows => _windows.Values;

	public static bool Diagnostics { get; } = Environment.GetCommandLineArgs().Contains("--diag");

	public Func<nint, RECT?>? MinimizeTarget { get; set; }

	public event Action? Changed;

	public event Action<TrackedWindow>? AttentionRequested;

	public event Action<TrackedWindow>? Activated;

	public WindowTracker(nint hwnd)
	{
		_hwnd = hwnd;
		_shellHookMessage = NativeMethods.RegisterWindowMessage("SHELLHOOK");
		NativeMethods.RegisterShellHookWindow(hwnd);
		_refreshTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(80.0)
		};
		_refreshTimer.Tick += delegate
		{
			_refreshTimer.Stop();
			Refresh();
		};
		_safetyTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(2.0)
		};
		_safetyTimer.Tick += delegate
		{
			Refresh();
		};
		_safetyTimer.Start();
		_winEventProc = OnWinEvent;
		(uint, uint)[] array = new(uint, uint)[4]
		{
			(3u, 3u),
			(22u, 23u),
			(32770u, 32771u),
			(32791u, 32792u)
		};
		for (int num = 0; num < array.Length; num++)
		{
			(uint, uint) tuple = array[num];
			uint item = tuple.Item1;
			uint item2 = tuple.Item2;
			nint num2 = NativeMethods.SetWinEventHook(item, item2, IntPtr.Zero, _winEventProc, 0u, 0u, 2u);
			if (num2 != IntPtr.Zero)
			{
				_hooks.Add(num2);
			}
		}
		Refresh();
		MarkActivated(NativeMethods.GetForegroundWindow());
	}

	public nint? HandleMinimizeRect(int msg, nint wParam, nint lParam)
	{
		if (msg != _shellHookMessage || _shellHookMessage == 0 || (int)wParam != 5 || lParam == IntPtr.Zero)
		{
			return null;
		}
		try
		{
			nint arg = Marshal.ReadIntPtr(lParam);
			RECT? rECT = MinimizeTarget?.Invoke(arg);
			if (rECT.HasValue)
			{
				RECT valueOrDefault = rECT.GetValueOrDefault();
				int size = IntPtr.Size;
				Marshal.WriteInt32(lParam, size, valueOrDefault.Left);
				Marshal.WriteInt32(lParam, size + 4, valueOrDefault.Top);
				Marshal.WriteInt32(lParam, size + 8, valueOrDefault.Right);
				Marshal.WriteInt32(lParam, size + 12, valueOrDefault.Bottom);
				return 1;
			}
			return null;
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Minimize target");
			return null;
		}
	}

	public bool HandleMessage(int msg, nint wParam, nint lParam)
	{
		if (msg != _shellHookMessage || _shellHookMessage == 0)
		{
			return false;
		}
		if (Diagnostics)
		{
			Log.Info($"SHELLHOOK 0x{wParam:X} hwnd={lParam} tracked={_windows.ContainsKey(lParam)}");
		}
		switch ((int)wParam)
		{
		case 4:
		case 32772:
			MarkActivated(lParam);
			break;
		case 32774:
		{
			if (_windows.TryGetValue(lParam, out TrackedWindow value))
			{
				this.AttentionRequested?.Invoke(value);
			}
			break;
		}
		case 6:
			UpdateTitle(lParam);
			break;
		default:
			ScheduleRefresh();
			break;
		}
		return true;
	}

	public void Dispose()
	{
		_refreshTimer.Stop();
		_safetyTimer.Stop();
		foreach (nint hook in _hooks)
		{
			NativeMethods.UnhookWinEvent(hook);
		}
		_hooks.Clear();
		NativeMethods.DeregisterShellHookWindow(_hwnd);
	}

	public void SetPaused(bool paused)
	{
		if (paused)
		{
			_safetyTimer.Stop();
		}
		else if (!_safetyTimer.IsEnabled)
		{
			_safetyTimer.Start();
		}
	}

	public void RefreshNow()
	{
		Refresh();
	}

	public string TakeEventCounts()
	{
		string text = string.Join(", ", from kv in _eventCounts
			orderby kv.Value descending
			select $"0x{kv.Key:X}={kv.Value}");
		_eventCounts.Clear();
		if (text.Length <= 0)
		{
			return "nessuno";
		}
		return text;
	}

	private void OnWinEvent(nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint thread, uint time)
	{
		if (Diagnostics)
		{
			_eventCounts[eventType] = _eventCounts.GetValueOrDefault(eventType) + 1;
		}
		if (idObject == 0 && idChild == 0 && hwnd != IntPtr.Zero)
		{
			if (eventType == 3)
			{
				MarkActivated(hwnd);
			}
			else if (_windows.ContainsKey(hwnd) || NativeMethods.GetAncestor(hwnd, 2u) == hwnd)
			{
				ScheduleRefresh();
			}
		}
	}

	private void ScheduleRefresh()
	{
		if (!_refreshTimer.IsEnabled)
		{
			_refreshTimer.Start();
		}
	}

	private void MarkActivated(nint hwnd)
	{
		if (!_windows.TryGetValue(hwnd, out TrackedWindow value))
		{
			Refresh();
			if (!_windows.TryGetValue(hwnd, out value))
			{
				return;
			}
		}
		value.LastActivated = ++_activation;
		this.Activated?.Invoke(value);
	}

	private void UpdateTitle(nint hwnd)
	{
		if (_windows.TryGetValue(hwnd, out TrackedWindow value))
		{
			value.Title = NativeMethods.GetWindowTitle(hwnd);
		}
	}

	private void Refresh()
	{
		List<nint> seen = new List<nint>();
		NativeMethods.EnumWindows(delegate(nint hwnd, nint _)
		{
			if (IsTaskbarWindow(hwnd))
			{
				seen.Add(hwnd);
			}
			return true;
		}, IntPtr.Zero);
		bool flag = false;
		HashSet<nint> alive = new HashSet<nint>(seen);
		foreach (nint item in _windows.Keys.Where((nint h) => !alive.Contains(h)).ToList())
		{
			_windows.Remove(item);
			flag = true;
		}
		for (int num = seen.Count - 1; num >= 0; num--)
		{
			nint num2 = seen[num];
			if (_windows.TryGetValue(num2, out TrackedWindow value))
			{
				value.Title = NativeMethods.GetWindowTitle(num2);
			}
			else
			{
				TrackedWindow value2 = new TrackedWindow(num2, AppIdentity.FromWindow(num2, NativeMethods.GetClassName(num2)))
				{
					Title = NativeMethods.GetWindowTitle(num2),
					LastActivated = ++_activation
				};
				_windows.Add(num2, value2);
				flag = true;
			}
		}
		if (flag)
		{
			this.Changed?.Invoke();
		}
	}

	private bool IsTaskbarWindow(nint hwnd)
	{
		if (hwnd == _hwnd || !NativeMethods.IsWindowVisible(hwnd))
		{
			return false;
		}
		NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
		if (processId == _ownPid)
		{
			return false;
		}
		long num = NativeMethods.GetWindowLongPtr(hwnd, -20);
		if ((num & 0x40000) == 0)
		{
			if (NativeMethods.GetWindow(hwnd, 4u) != IntPtr.Zero)
			{
				return false;
			}
			if ((num & 0x8000080) != 0L)
			{
				return false;
			}
			if (NativeMethods.GetWindowTextLength(hwnd) == 0)
			{
				return false;
			}
		}
		if (NativeMethods.IsCloaked(hwnd))
		{
			return false;
		}
		return !IgnoredClasses.Contains(NativeMethods.GetClassName(hwnd));
	}
}
