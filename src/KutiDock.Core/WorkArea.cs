using System;

namespace KutiDock.Core;

public static class WorkArea
{
	public static Box Subtract(Box area, Box bar, Box mon)
	{
		if (bar.Right <= area.Left || bar.Left >= area.Right || bar.Bottom <= area.Top || bar.Top >= area.Bottom)
		{
			return area;
		}
		if (bar.Right - bar.Left >= bar.Bottom - bar.Top)
		{
			if (Math.Abs(bar.Top - mon.Top) > Math.Abs(mon.Bottom - bar.Bottom))
			{
				return area with
				{
					Bottom = Math.Min(area.Bottom, bar.Top)
				};
			}
			return area with
			{
				Top = Math.Max(area.Top, bar.Bottom)
			};
		}
		if (Math.Abs(bar.Left - mon.Left) > Math.Abs(mon.Right - bar.Right))
		{
			return area with
			{
				Right = Math.Min(area.Right, bar.Left)
			};
		}
		return area with
		{
			Left = Math.Max(area.Left, bar.Right)
		};
	}

	public static Box WhileTaskbarHidden(Box mon, Box? dockReserve)
	{
		if (dockReserve.HasValue)
		{
			Box valueOrDefault = dockReserve.GetValueOrDefault();
			return Subtract(mon, valueOrDefault, mon);
		}
		return mon;
	}
}
