using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Core;

namespace KutiDock;

internal sealed class AppBar
{
	private readonly nint _hwnd;

	private bool _registered;

	private Native.RECT _rc;

	private static int? _originalState;

	private static bool _fallback;

	private static DispatcherTimer _poll;

	private static readonly HashSet<nint> _hiddenBars = new HashSet<nint>();

	private static bool _revealed;

	private static Box? DockReserve;

	private static DateTime _lastReclaim;

	public AppBar(nint hwnd)
	{
		_hwnd = hwnd;
	}

	private Native.APPBARDATA Data()
	{
		return new Native.APPBARDATA
		{
			cbSize = Marshal.SizeOf<Native.APPBARDATA>(),
			hWnd = _hwnd
		};
	}

	public void Reserve(bool top, int heightPx)
	{
		Native.APPBARDATA d = Data();
		if (!_registered)
		{
			d.uCallbackMessage = 1101u;
			Native.SHAppBarMessage(0u, ref d);
			_registered = true;
		}
		int right = (int)Math.Round(SystemParameters.PrimaryScreenWidth * Dpi().x);
		int num = (int)Math.Round(SystemParameters.PrimaryScreenHeight * Dpi().y);
		d.uEdge = (top ? 1u : 3u);
		d.rc = new Native.RECT
		{
			Left = 0,
			Right = right,
			Top = ((!top) ? (num - heightPx) : 0),
			Bottom = (top ? heightPx : num)
		};
		Native.SHAppBarMessage(2u, ref d);
		if (top)
		{
			d.rc.Bottom = d.rc.Top + heightPx;
		}
		else
		{
			d.rc.Top = d.rc.Bottom - heightPx;
		}
		Native.SHAppBarMessage(3u, ref d);
		_rc = d.rc;
		DockReserve = B(_rc);
	}

	private (double x, double y) Dpi()
	{
		Matrix? matrix = HwndSource.FromHwnd(_hwnd)?.CompositionTarget?.TransformToDevice;
		if (!matrix.HasValue)
		{
			return (x: 1.0, y: 1.0);
		}
		return (x: matrix.Value.M11, y: matrix.Value.M22);
	}

	public Rect? ReservedRect(double sx, double sy)
	{
		if (!_registered)
		{
			return null;
		}
		return new Rect((double)_rc.Left / sx, (double)_rc.Top / sy, (double)(_rc.Right - _rc.Left) / sx, (double)(_rc.Bottom - _rc.Top) / sy);
	}

	public void Remove()
	{
		if (_registered)
		{
			Native.APPBARDATA d = Data();
			Native.SHAppBarMessage(1u, ref d);
			_registered = false;
			DockReserve = null;
		}
	}

	private static Native.APPBARDATA TrayData()
	{
		return new Native.APPBARDATA
		{
			cbSize = Marshal.SizeOf<Native.APPBARDATA>(),
			hWnd = TaskbarState.FindExplorerTray()
		};
	}

	private static int GetState()
	{
		Native.APPBARDATA d = TrayData();
		return (int)((UIntPtr)Native.SHAppBarMessage(4u, ref d)).ToUInt32();
	}

	private static void SetState(int st)
	{
		Native.APPBARDATA d = TrayData();
		d.lParam = new IntPtr(st);
		Native.SHAppBarMessage(10u, ref d);
	}

	public static void SetTaskbarAutoHide(bool on)
	{
		int state = GetState();
		int valueOrDefault = _originalState.GetValueOrDefault();
		if (!_originalState.HasValue)
		{
			valueOrDefault = state;
			_originalState = valueOrDefault;
		}
		if (!on)
		{
			RestoreTaskbar();
		}
		else if ((state & 1) == 0)
		{
			SetState(state | 1);
			if ((GetState() & 1) == 0)
			{
				StartFallback();
			}
		}
	}

	public static void RestoreTaskbar()
	{
		StopFallback();
		int? originalState = _originalState;
		if (originalState.HasValue)
		{
			int valueOrDefault = originalState.GetValueOrDefault();
			if (GetState() != valueOrDefault)
			{
				SetState(valueOrDefault);
			}
		}
	}

	public static void ShowAllTaskbars()
	{
		foreach (nint item in Taskbars())
		{
			if (!Native.IsWindowVisible(item))
			{
				Native.ShowWindow(item, 8);
			}
		}
	}

	private static List<nint> Taskbars()
	{
		List<nint> list = new List<nint>();
		Native.EnumWindows(delegate(nint h, nint _)
		{
			string text = Native.ClassName(h);
			if ((text == "Shell_TrayWnd" || text == "Shell_SecondaryTrayWnd") && Native.GetWindowThreadProcessId(h, out var pid) != 0 && pid != Environment.ProcessId)
			{
				list.Add(h);
			}
			return true;
		}, IntPtr.Zero);
		return list;
	}

	private static void StartFallback()
	{
		_fallback = true;
		HideBars();
		ReclaimWorkArea();
		if (_poll == null)
		{
			_poll = new DispatcherTimer
			{
				Interval = TimeSpan.FromMilliseconds(150.0)
			};
		}
		_poll.Tick -= Poll;
		_poll.Tick += Poll;
		_poll.Start();
	}

	private static void StopFallback()
	{
		if (!_fallback)
		{
			return;
		}
		_fallback = false;
		_poll?.Stop();
		foreach (nint hiddenBar in _hiddenBars)
		{
			Native.ShowWindow(hiddenBar, 8);
		}
		_hiddenBars.Clear();
		_revealed = false;
		foreach (nint item in Taskbars())
		{
			if (Native.GetWindowRect(item, out var r) && Monitor(item, out var mon, out var work))
			{
				SetWork(work, WorkArea.Subtract(WorkArea.WhileTaskbarHidden(mon, DockReserve), B(r), mon));
			}
		}
	}

	private static void HideBars()
	{
		foreach (nint item in Taskbars())
		{
			if (Native.IsWindowVisible(item))
			{
				Native.ShowWindow(item, 0);
				_hiddenBars.Add(item);
			}
		}
		_revealed = false;
	}

	private static void ReclaimWorkArea()
	{
		foreach (nint item in Taskbars())
		{
			if (Monitor(item, out var mon, out var work))
			{
				SetWork(work, WorkArea.WhileTaskbarHidden(mon, DockReserve));
			}
		}
	}

	private static bool Monitor(nint h, out Box mon, out Box work)
	{
		Native.MONITORINFO mi = new Native.MONITORINFO
		{
			cbSize = Marshal.SizeOf<Native.MONITORINFO>()
		};
		bool monitorInfo = Native.GetMonitorInfo(Native.MonitorFromWindow(h, 2u), ref mi);
		mon = B(mi.rcMonitor);
		work = B(mi.rcWork);
		return monitorInfo;
	}

	private static void SetWork(Box current, Box want)
	{
		if (!(current == want))
		{
			Native.RECT rc = new Native.RECT
			{
				Left = want.Left,
				Top = want.Top,
				Right = want.Right,
				Bottom = want.Bottom
			};
			Native.SystemParametersInfo(47u, 0u, ref rc, 2u);
		}
	}

	private static Box B(Native.RECT r)
	{
		return new Box(r.Left, r.Top, r.Right, r.Bottom);
	}

	private static void Poll(object sender, EventArgs e)
	{
		if (TaskbarRemover.Suppressing || TaskbarRemover.Active || !Native.GetCursorPos(out var p))
		{
			return;
		}
		List<nint> list = Taskbars();
		bool flag = false;
		foreach (nint item in list)
		{
			if (Native.GetWindowRect(item, out var r))
			{
				Native.MONITORINFO mi = new Native.MONITORINFO
				{
					cbSize = Marshal.SizeOf<Native.MONITORINFO>()
				};
				if (Native.GetMonitorInfo(Native.MonitorFromWindow(item, 2u), ref mi) && (TaskbarGeometry.TriggerStrip(B(r), B(mi.rcMonitor)).Contains(p.X, p.Y) || (_revealed && B(r).Contains(p.X, p.Y, 8))))
				{
					flag = true;
					break;
				}
			}
		}
		bool flag2;
		switch (Native.ClassName(Native.GetForegroundWindow()))
		{
		case "Shell_TrayWnd":
		case "Shell_SecondaryTrayWnd":
		case "NotifyIconOverflowWindow":
		case "TopLevelWindowForOverflowXamlIsland":
		case "Windows.UI.Core.CoreWindow":
		case "Xaml_WindowedPopupClass":
			flag2 = true;
			break;
		default:
			flag2 = false;
			break;
		}
		bool flag3 = flag2;
		bool flag4 = flag || flag3;
		if (flag4 && !_revealed)
		{
			foreach (nint item2 in list)
			{
				Native.ShowWindow(item2, 8);
				_hiddenBars.Add(item2);
			}
			_revealed = true;
		}
		else
		{
			if (flag4)
			{
				return;
			}
			foreach (nint item3 in list)
			{
				if (Native.IsWindowVisible(item3))
				{
					Native.ShowWindow(item3, 0);
					_hiddenBars.Add(item3);
				}
			}
			_revealed = false;
			if (DateTime.Now - _lastReclaim > TimeSpan.FromSeconds(1.0))
			{
				_lastReclaim = DateTime.Now;
				ReclaimWorkArea();
			}
		}
	}
}
