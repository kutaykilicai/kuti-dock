using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock;

internal static class MinimizeGenie
{
	public delegate(RECT Icon, KutiDock.Mac.Core.DockEdge Edge, nint Dock)? TargetFn(nint hwnd);

	private delegate void WinEventProc(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time);

	public static TargetFn Target;

	public static Func<bool> Enabled = () => false;

	private const uint EVENT_SYSTEM_FOREGROUND = 3u;

	private const uint EVENT_SYSTEM_MINIMIZESTART = 22u;

	private const uint EVENT_SYSTEM_MINIMIZEEND = 23u;

	private const uint WINEVENT_OUTOFCONTEXT = 0u;

	private const uint WINEVENT_SKIPOWNPROCESS = 2u;

	private static readonly WinEventProc Proc = OnEvent;

	private static nint _fgHook;

	private static nint _minHook;

	private static readonly DispatcherTimer Timer = new DispatcherTimer
	{
		Interval = MinimizeGeniePolicy.Refresh
	};

	private static nint _front;

	private static bool _capturing;

	[DllImport("user32.dll")]
	private static extern nint SetWinEventHook(uint min, uint max, nint mod, WinEventProc proc, uint pid, uint tid, uint flags);

	public static void Start()
	{
		if (_fgHook == IntPtr.Zero)
		{
			_fgHook = SetWinEventHook(3u, 3u, IntPtr.Zero, Proc, 0u, 0u, 2u);
			_minHook = SetWinEventHook(22u, 23u, IntPtr.Zero, Proc, 0u, 0u, 2u);
			Timer.Tick += delegate
			{
				Snapshot();
			};
			Front(Native.GetForegroundWindow());
		}
	}

	private static void OnEvent(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time)
	{
		if (obj != 0 || child != 0)
		{
			return;
		}
		try
		{
			switch (ev)
			{
			case 3u:
				Front(hwnd);
				break;
			case 22u:
				if (Enabled())
				{
					(RECT, KutiDock.Mac.Core.DockEdge, nint)? tuple = Target?.Invoke(hwnd);
					if (tuple.HasValue)
					{
						(RECT, KutiDock.Mac.Core.DockEdge, nint) valueOrDefault = tuple.GetValueOrDefault();
						ClassicGenie.PlayMinimizing(hwnd, valueOrDefault.Item1, valueOrDefault.Item2, valueOrDefault.Item3);
					}
				}
				break;
			case 23u:
				if (hwnd != _front)
				{
					ClassicGenie.Release(hwnd);
				}
				break;
			}
		}
		catch (Exception)
		{
		}
	}

	private static void Front(nint hwnd)
	{
		if (hwnd != _front)
		{
			nint front = _front;
			_front = IntPtr.Zero;
			Timer.Stop();
			if (front != IntPtr.Zero)
			{
				ClassicGenie.Release(front);
			}
			if (Enabled() && Target != null && MinimizeGeniePolicy.Track(enabled: true, OwnWindow(hwnd), Native.IsAppWindow(hwnd), Fullscreen(), GameWindow(hwnd)) && Target(hwnd).HasValue)
			{
				_front = hwnd;
				ClassicGenie.Hold(hwnd);
				Timer.Interval = MinimizeGeniePolicy.FirstCapture;
				Timer.Start();
			}
		}
	}

	private static void Snapshot()
	{
		Timer.Interval = MinimizeGeniePolicy.Refresh;
		nint h = _front;
		if (h == IntPtr.Zero || _capturing || Native.GetForegroundWindow() != h || Native.IsIconic(h))
		{
			return;
		}
		if (Fullscreen())
		{
			ClassicGenie.Release(h);
			_front = IntPtr.Zero;
			Timer.Stop();
			return;
		}
		_capturing = true;
		Dispatcher ui = Dispatcher.CurrentDispatcher;
		uint[] buffer = ClassicGenie.TakeSpare();
		Task.Run(() => ClassicGenie.Capture(h, ref buffer)).ContinueWith(delegate(Task<GenieCapture> t)
		{
			ui.BeginInvoke((Action)delegate
			{
				_capturing = false;
				if (t.Status == TaskStatus.RanToCompletion)
				{
					GenieCapture result = t.Result;
					if (result != null && h == _front)
					{
						ClassicGenie.SetFresh(h, result);
						return;
					}
				}
				ClassicGenie.ReturnSpare(buffer);
			});
		});
	}

	private static bool GameWindow(nint h)
	{
		Native.GetWindowThreadProcessId(h, out var pid);
		string text = Native.ProcessPath(pid);
		if (text != null)
		{
			return OptimizeRules.IsGame(Path.GetFileNameWithoutExtension(text), text);
		}
		return false;
	}

	private static bool OwnWindow(nint h)
	{
		Native.GetWindowThreadProcessId(h, out var pid);
		return pid == (uint)Environment.ProcessId;
	}

	private static bool Fullscreen()
	{
		nint foregroundWindow = Native.GetForegroundWindow();
		if (foregroundWindow != IntPtr.Zero)
		{
			return Native.ForegroundIsFullscreen(Target?.Invoke(foregroundWindow)?.Dock ?? IntPtr.Zero);
		}
		return false;
	}
}
