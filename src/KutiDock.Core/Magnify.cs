using System;

namespace KutiDock.Core;

public static class Magnify
{
	public const double TauGrow = 0.045;

	public const double TauShrink = 0.075;

	public const double TauShowHide = 0.065;

	public const double ClassicIcon = 28.0;

	public const double ClassicMax = 44.0;

	public const double ClassicPitch = 42.0;

	public static double Range(double iconSize)
	{
		return iconSize * 3.2;
	}

	public static double Scale(double distance, double iconSize, double maxSize, double amount)
	{
		double num = Range(iconSize);
		double num2 = Math.Abs(distance);
		if (num2 >= num || amount <= 0.0)
		{
			return 1.0;
		}
		return 1.0 + (maxSize / iconSize - 1.0) * (1.0 + Math.Cos(Math.PI * num2 / num)) / 2.0 * amount;
	}

	public static double Approach(double current, double target, double dt, double tau)
	{
		double num = current + (target - current) * (1.0 - Math.Exp((0.0 - dt) / tau));
		if (!(Math.Abs(target - num) < 0.002))
		{
			return num;
		}
		return target;
	}
}
