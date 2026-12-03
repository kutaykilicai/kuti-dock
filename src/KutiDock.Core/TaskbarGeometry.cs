using System;

namespace KutiDock.Core;

public static class TaskbarGeometry
{
	public static Box TriggerStrip(Box bar, Box mon)
	{
		if (bar.Right - bar.Left >= bar.Bottom - bar.Top)
		{
			if (Math.Abs(bar.Top - mon.Top) > Math.Abs(mon.Bottom - bar.Bottom))
			{
				return new Box(bar.Left, mon.Bottom - 2, bar.Right, mon.Bottom);
			}
			return new Box(bar.Left, mon.Top, bar.Right, mon.Top + 2);
		}
		if (Math.Abs(bar.Left - mon.Left) > Math.Abs(mon.Right - bar.Right))
		{
			return new Box(mon.Right - 2, bar.Top, mon.Right, bar.Bottom);
		}
		return new Box(mon.Left, bar.Top, mon.Left + 2, bar.Bottom);
	}
}
