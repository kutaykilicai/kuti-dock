using System;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal sealed class GenieAnimation
{
	private const string ClassName = "KutiDockGenie";

	private static bool _registered;

	private readonly GenieCapture _capture;

	private readonly RECT _target;

	private readonly DockEdge _edge;

	private readonly bool _expand;

	private readonly Action? _started;

	private readonly Action? _finished;

	private readonly int _durationMs;

	private readonly int _lingerMs;

	private nint _hwnd;

	public event Action? Ended;

	public GenieAnimation(GenieCapture capture, RECT target, DockEdge edge, bool expand, Action? started, Action? finished, int durationMs, int lingerMs)
	{
		_capture = capture;
		_target = target;
		_edge = edge;
		_expand = expand;
		_started = started;
		_finished = finished;
		_durationMs = durationMs;
		_lingerMs = lingerMs;
	}

	public bool Start(nint insertAfter)
	{
		if (!GenieRenderer.Instance.Available)
		{
			return false;
		}
		RECT bounds = _capture.Bounds;
		RECT area = new RECT(Math.Min(bounds.Left, _target.Left), Math.Min(bounds.Top, _target.Top), Math.Max(bounds.Right, _target.Right), Math.Max(bounds.Bottom, _target.Bottom));
		if (area.Width < 1 || area.Height < 1 || area.Width > 16384 || area.Height > 16384)
		{
			return false;
		}
		_hwnd = CreateOverlay(area, insertAfter);
		if (_hwnd == IntPtr.Zero)
		{
			return false;
		}
		GenieRenderer.Instance.Enqueue(new GenieJob
		{
			Capture = _capture,
			Target = _target,
			Edge = _edge,
			Expand = _expand,
			DurationMs = _durationMs,
			LingerMs = _lingerMs,
			Window = _hwnd,
			Area = area,
			Dispatcher = Dispatcher.CurrentDispatcher,
			Started = _started,
			Finished = _finished,
			Ended = delegate
			{
				NativeMethods.DestroyWindow(_hwnd);
				_hwnd = IntPtr.Zero;
				this.Ended?.Invoke();
			}
		});
		return true;
	}

	private static nint CreateOverlay(RECT area, nint insertAfter)
	{
		if (!_registered)
		{
			WNDCLASSEX cls = new WNDCLASSEX
			{
				cbSize = Marshal.SizeOf<WNDCLASSEX>(),
				lpfnWndProc = NativeMethods.GetProcAddress(NativeMethods.GetModuleHandleW("user32.dll"), "DefWindowProcW"),
				hInstance = NativeMethods.GetModuleHandleW(null),
				lpszClassName = "KutiDockGenie"
			};
			if (NativeMethods.RegisterClassEx(ref cls) == 0 && Marshal.GetLastWin32Error() != 1410)
			{
				return IntPtr.Zero;
			}
			_registered = true;
		}
		nint num = NativeMethods.CreateWindowEx(136315048u, "KutiDockGenie", "Kuti Dock genie", 2147483648u, area.Left, area.Top, area.Width, area.Height, IntPtr.Zero, IntPtr.Zero, NativeMethods.GetModuleHandleW(null), IntPtr.Zero);
		if (num == IntPtr.Zero)
		{
			return IntPtr.Zero;
		}
		NativeMethods.SetWindowPos(num, (insertAfter != IntPtr.Zero) ? insertAfter : NativeMethods.HWND_TOPMOST, area.Left, area.Top, area.Width, area.Height, 16u);
		NativeMethods.ShowWindow(num, 4);
		return num;
	}
}
