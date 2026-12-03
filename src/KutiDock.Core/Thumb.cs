using System;

namespace KutiDock.Core;

public static class Thumb
{
	public static (double X, double Y, double W, double H) Fit(double boxX, double boxY, double boxW, double boxH, double srcW, double srcH)
	{
		if (srcW <= 0.0 || srcH <= 0.0)
		{
			return (X: boxX, Y: boxY, W: boxW, H: boxH);
		}
		double num = Math.Min(boxW / srcW, boxH / srcH);
		double num2 = srcW * num;
		double num3 = srcH * num;
		return (X: boxX + (boxW - num2) / 2.0, Y: boxY + (boxH - num3) / 2.0, W: num2, H: num3);
	}
}
