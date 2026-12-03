using System;
using System.Runtime.InteropServices;
using KutiDock.Mac.Core;

namespace KutiDock.Mac.Interop;

internal sealed class AppBar : IDisposable
{
	private readonly nint _hwnd;

	private bool _registered;

	private uint _lastEdge = uint.MaxValue;

	private RECT _lastRect;

	public uint CallbackMessage { get; }

	public AppBar(nint hwnd)
	{
		_hwnd = hwnd;
		CallbackMessage = NativeMethods.RegisterWindowMessage("KutiDock.AppBarMessage");
	}

	public void Register()
	{
		if (!_registered)
		{
			APPBARDATA data = NewData();
			_registered = NativeMethods.SHAppBarMessage(0u, ref data) != UIntPtr.Zero;
			_lastEdge = uint.MaxValue;
		}
	}

	public void Reregister()
	{
		_registered = false;
		Register();
	}

	public void Reset()
	{
		Dispose();
		Register();
	}

	public void ForgetPosition()
	{
		_lastEdge = uint.MaxValue;
	}

	public RECT SetPosition(DockEdge edge, RECT monitor, int thickness)
	{
		return SetPosition(ToAbe(edge), monitor, thickness);
	}

	public RECT SetPosition(uint abe, RECT monitor, int thickness)
	{
		APPBARDATA data = NewData();
		data.uEdge = abe;
		data.rc = monitor;
		Shape(ref data.rc, abe, thickness);
		if (!_registered)
		{
			return data.rc;
		}
		NativeMethods.SHAppBarMessage(2u, ref data);
		Shape(ref data.rc, abe, thickness);
		if (data.uEdge == _lastEdge && data.rc.Equals(_lastRect))
		{
			return data.rc;
		}
		NativeMethods.SHAppBarMessage(3u, ref data);
		Shape(ref data.rc, abe, thickness);
		_lastEdge = data.uEdge;
		_lastRect = data.rc;
		return data.rc;
	}

	public void NotifyWindowPosChanged()
	{
		if (_registered)
		{
			APPBARDATA data = NewData();
			NativeMethods.SHAppBarMessage(9u, ref data);
		}
	}

	public void Dispose()
	{
		if (_registered)
		{
			APPBARDATA data = NewData();
			NativeMethods.SHAppBarMessage(1u, ref data);
			_registered = false;
		}
	}

	private APPBARDATA NewData()
	{
		return new APPBARDATA
		{
			cbSize = Marshal.SizeOf<APPBARDATA>(),
			hWnd = _hwnd,
			uCallbackMessage = CallbackMessage
		};
	}

	private static uint ToAbe(DockEdge edge)
	{
		return edge switch
		{
			DockEdge.Left => 0u, 
			DockEdge.Right => 2u, 
			_ => 3u, 
		};
	}

	private static void Shape(ref RECT rc, uint abe, int thickness)
	{
		switch (abe)
		{
		case 0u:
			rc.Right = rc.Left + thickness;
			break;
		case 2u:
			rc.Left = rc.Right - thickness;
			break;
		case 1u:
			rc.Bottom = rc.Top + thickness;
			break;
		default:
			rc.Top = rc.Bottom - thickness;
			break;
		}
	}
}
