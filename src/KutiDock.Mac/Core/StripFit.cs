using System;

namespace KutiDock.Mac.Core;

internal static class StripFit
{
	public static (double Left, double Right) Sides(double width, double need, double left, double right, double gap)
	{
		left = Math.Max(0.0, left);
		right = Math.Max(0.0, right);
		double num = ((left > 0.0) ? gap : 0.0) + ((right > 0.0) ? gap : 0.0);
		double num2 = width - Math.Max(0.0, need) - num;
		if (left + right <= 0.0 || num2 >= left + right)
		{
			return (Left: left, Right: right);
		}
		if (num2 <= 0.0)
		{
			return (Left: 0.0, Right: 0.0);
		}
		double num3 = num2 / (left + right);
		return (Left: Math.Floor(left * num3), Right: Math.Floor(right * num3));
	}

	public static (double Start, double End) DockRange(double start, double end, double left, double right, double gap)
	{
		return (Start: start + ((left > 0.0) ? (left + gap) : 0.0), End: end - ((right > 0.0) ? (right + gap) : 0.0));
	}
}
