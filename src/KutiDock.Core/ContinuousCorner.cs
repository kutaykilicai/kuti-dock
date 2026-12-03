using System;
using System.Collections.Generic;

namespace KutiDock.Core;

public static class ContinuousCorner
{
	public const double Smoothing = 0.6;

	public static List<(double X, double Y)> RoundedRect(double w, double h, double r, double smoothing = 0.6, int perCorner = 12)
	{
		List<(double, double)> list = new List<(double, double)>();
		if (w <= 0.0 || h <= 0.0)
		{
			return list;
		}
		smoothing = Math.Max(0.0, smoothing);
		perCorner = Math.Max(1, perCorner);
		if (r <= 0.0)
		{
			list.Add((0.0, 0.0));
			list.Add((w, 0.0));
			list.Add((w, h));
			list.Add((0.0, h));
			return list;
		}
		double num = 2.0 + 3.0 * smoothing;
		double y = 2.0 / num;
		double num2 = Math.Min(r * (1.0 + smoothing * 0.88), Math.Min(w / 2.0, h / 2.0));
		for (int num3 = perCorner; num3 >= 0; num3--)
		{
			double num4 = Math.PI / 2.0 * (double)num3 / (double)perCorner;
			double num5 = num2 * Math.Pow(Math.Cos(num4), y);
			double num6 = num2 * Math.Pow(Math.Sin(num4), y);
			list.Add((Math.Clamp(w - num2 + num5, 0.0, w), Math.Clamp(num2 - num6, 0.0, h)));
		}
		for (int i = 0; i <= perCorner; i++)
		{
			double num7 = Math.PI / 2.0 * (double)i / (double)perCorner;
			double num8 = num2 * Math.Pow(Math.Cos(num7), y);
			double num9 = num2 * Math.Pow(Math.Sin(num7), y);
			list.Add((Math.Clamp(w - num2 + num8, 0.0, w), Math.Clamp(h - num2 + num9, 0.0, h)));
		}
		for (int num10 = perCorner; num10 >= 0; num10--)
		{
			double num11 = Math.PI / 2.0 * (double)num10 / (double)perCorner;
			double num12 = num2 * Math.Pow(Math.Cos(num11), y);
			double num13 = num2 * Math.Pow(Math.Sin(num11), y);
			list.Add((Math.Clamp(num2 - num12, 0.0, w), Math.Clamp(h - num2 + num13, 0.0, h)));
		}
		for (int j = 0; j <= perCorner; j++)
		{
			double num14 = Math.PI / 2.0 * (double)j / (double)perCorner;
			double num15 = num2 * Math.Pow(Math.Cos(num14), y);
			double num16 = num2 * Math.Pow(Math.Sin(num14), y);
			list.Add((Math.Clamp(num2 - num15, 0.0, w), Math.Clamp(num2 - num16, 0.0, h)));
		}
		return list;
	}
}
