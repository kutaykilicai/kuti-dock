using System;

namespace KutiDock.Core;

public static class DockMonitors
{
	public static bool AtOuterEdge(DockEdge edge, int x, int y, Box monitor, Func<int, int, bool> onAnyMonitor, int band = 2)
	{
		if (!AutoHide.AtEdge(edge, x, y, monitor, band))
		{
			return false;
		}
		var (arg, arg2) = edge switch
		{
			DockEdge.Ust => (x, monitor.Top - 1), 
			DockEdge.Sol => (monitor.Left - 1, y), 
			DockEdge.Sag => (monitor.Right, y), 
			_ => (x, monitor.Bottom), 
		};
		return !onAnyMonitor(arg, arg2);
	}

	public static long Choose(long current, long cursorMonitor, long primary, bool follow, bool primaryOnly, bool cursorAtOuterEdge, bool fullscreenOnCursorMonitor)
	{
		if (primaryOnly)
		{
			return primary;
		}
		if (!follow)
		{
			return current;
		}
		if (cursorMonitor != 0L && cursorMonitor != current && cursorAtOuterEdge && !fullscreenOnCursorMonitor)
		{
			return cursorMonitor;
		}
		return current;
	}

	public static long FullscreenProbe(bool follow, long dockMonitor, long windowMonitor)
	{
		if (!follow || dockMonitor == 0L)
		{
			return windowMonitor;
		}
		return dockMonitor;
	}

	public static int ToPixels(double dip, uint monitorDpi)
	{
		return (int)Math.Round(dip * (double)monitorDpi / 96.0);
	}
}
