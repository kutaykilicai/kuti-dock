using System;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal readonly record struct Display(nint Handle, string DeviceName, RECT Bounds, RECT Work, bool IsPrimary, double Scale)
{
	public bool HasNeighbourBeyond(DockEdge edge, POINT p)
	{
		return NativeMethods.MonitorFromPoint(edge switch
		{
			DockEdge.Left => new POINT
			{
				X = Bounds.Left - 1,
				Y = p.Y
			}, 
			DockEdge.Right => new POINT
			{
				X = Bounds.Right,
				Y = p.Y
			}, 
			_ => new POINT
			{
				X = p.X,
				Y = Bounds.Bottom
			}, 
		}, 0u) != IntPtr.Zero;
	}
}
