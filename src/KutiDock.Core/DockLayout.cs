using System;

namespace KutiDock.Core;

public static class DockLayout
{
	public static bool Vertical(DockEdge e)
	{
		if ((uint)(e - 2) <= 1u)
		{
			return true;
		}
		return false;
	}

	public static (double X, double Y) Position(DockEdge e, double areaX, double areaY, double areaW, double areaH, double w, double h, double margin)
	{
		return e switch
		{
			DockEdge.Ust => (X: areaX + (areaW - w) / 2.0, Y: areaY + margin), 
			DockEdge.Sol => (X: areaX + margin, Y: areaY + (areaH - h) / 2.0), 
			DockEdge.Sag => (X: areaX + areaW - w - margin, Y: areaY + (areaH - h) / 2.0), 
			_ => (X: areaX + (areaW - w) / 2.0, Y: areaY + areaH - h - margin), 
		};
	}

	public static (double X, double Y) Popup(DockEdge e, double ax, double ay, double aw, double ah, double w, double h, double gap, double areaX, double areaY, double areaW, double areaH)
	{
		double num;
		double num2;
		switch (e)
		{
		case DockEdge.Ust:
			num = ax + aw / 2.0 - w / 2.0;
			num2 = ay + ah + gap;
			break;
		case DockEdge.Sol:
			num = ax + aw + gap;
			num2 = ay + ah / 2.0 - h / 2.0;
			break;
		case DockEdge.Sag:
			num = ax - w - gap;
			num2 = ay + ah / 2.0 - h / 2.0;
			break;
		default:
			num = ax + aw / 2.0 - w / 2.0;
			num2 = ay - h - gap;
			break;
		}
		if (Vertical(e))
		{
			num2 = Math.Max(areaY + 4.0, Math.Min(num2, areaY + areaH - h - 4.0));
		}
		else
		{
			num = Math.Max(areaX + 4.0, Math.Min(num, areaX + areaW - w - 4.0));
		}
		return (X: num, Y: num2);
	}

	public static (double X, double Y) ZoomOrigin(DockEdge e)
	{
		return e switch
		{
			DockEdge.Ust => (X: 0.5, Y: 0.25), 
			DockEdge.Sol => (X: 0.25, Y: 0.5), 
			DockEdge.Sag => (X: 0.75, Y: 0.5), 
			_ => (X: 0.5, Y: 0.75), 
		};
	}
}
