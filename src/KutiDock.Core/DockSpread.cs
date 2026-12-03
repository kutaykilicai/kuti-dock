using System;
using System.Collections.Generic;

namespace KutiDock.Core;

public static class DockSpread
{
	public const double Classic = 0.5;

	public static double[] Offsets(IReadOnlyList<double> scales, double pitch, double factor)
	{
		int count = scales.Count;
		if (count == 0 || factor == 0.0)
		{
			return new double[count];
		}
		double[] array = new double[count];
		Array.Fill(array, pitch);
		return Offsets(scales, array, factor);
	}

	public static double[] Offsets(IReadOnlyList<double> scales, IReadOnlyList<double> sizes, double factor)
	{
		int count = scales.Count;
		if (sizes.Count != count)
		{
			throw new ArgumentException("Ölçek ve boyut listelerinin uzunluğu eşit olmalı.", "sizes");
		}
		double[] array = new double[count];
		if (count == 0 || factor == 0.0)
		{
			return array;
		}
		double num = 0.0;
		for (int i = 0; i < count; i++)
		{
			num += (scales[i] - 1.0) * sizes[i];
		}
		double num2 = 0.0;
		for (int j = 0; j < count; j++)
		{
			double num3 = (scales[j] - 1.0) * sizes[j];
			array[j] = factor * (num2 + num3 / 2.0 - num / 2.0);
			num2 += num3;
		}
		return array;
	}

	public static double Reserve(double icon, double max, double pitch, double factor)
	{
		if (icon <= 0.0 || max <= icon || pitch <= 0.0 || factor <= 0.0)
		{
			return 0.0;
		}
		double num = 0.0;
		for (int i = 0; i < 16; i++)
		{
			double num2 = (double)i * (pitch / 16.0);
			double num3 = 0.0;
			for (int j = -12; j <= 12; j++)
			{
				num3 += (Magnify.Scale(num2 - (double)j * pitch, icon, max, 1.0) - 1.0) * pitch;
			}
			double num4 = factor * num3 / 2.0;
			if (num4 > num)
			{
				num = num4;
			}
		}
		return Math.Ceiling(num);
	}

	public static double MaxAbs(double[] o)
	{
		double num = 0.0;
		foreach (double value in o)
		{
			num = Math.Max(num, Math.Abs(value));
		}
		return num;
	}
}
