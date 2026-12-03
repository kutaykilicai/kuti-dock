using System;
using System.Collections.Generic;

namespace KutiDock.Mac.Core;

internal sealed class DockLayout
{
	private double[] _restStarts = Array.Empty<double>();

	private double[] _restSlots = Array.Empty<double>();

	private double[] _magSlots = Array.Empty<double>();

	public double[] Starts { get; private set; } = Array.Empty<double>();

	public double[] Sizes { get; private set; } = Array.Empty<double>();

	public double PlateStart { get; private set; }

	public double PlateEnd { get; private set; }

	public double RestPlateStart { get; private set; }

	public double RestPlateEnd { get; private set; }

	public void Compute(DockMetrics m, IReadOnlyList<DockSlot> slots, double length, double? pointer, double amount)
	{
		int count = slots.Count;
		if (Starts.Length != count)
		{
			Starts = new double[count];
			Sizes = new double[count];
			_restStarts = new double[count];
			_restSlots = new double[count];
			_magSlots = new double[count];
		}
		double iconSize = m.IconSize;
		double gap = m.Gap;
		double num = 0.0;
		for (int i = 0; i < count; i++)
		{
			double num2 = (slots[i].IsIcon ? iconSize : m.SeparatorWidth);
			_restSlots[i] = (num2 + gap) * slots[i].Presence;
			num += _restSlots[i];
		}
		double num3 = Math.Max(iconSize, num - gap);
		double num4 = (length - num3) / 2.0;
		RestPlateStart = num4 - m.Pad;
		RestPlateEnd = num4 + num3 + m.Pad;
		double num5 = num4;
		double num6 = 0.0;
		for (int j = 0; j < count; j++)
		{
			_restStarts[j] = num5;
			double num7 = 1.0;
			if (slots[j].IsIcon && pointer.HasValue)
			{
				double valueOrDefault = pointer.GetValueOrDefault();
				if (amount > 0.0)
				{
					double num8 = Math.Abs(valueOrDefault - (num5 + iconSize * slots[j].Presence / 2.0));
					if (num8 < m.Range)
					{
						num7 += (m.MaxSize / iconSize - 1.0) * (1.0 + Math.Cos(Math.PI * num8 / m.Range)) / 2.0 * amount;
					}
				}
			}
			_magSlots[j] = _restSlots[j] * num7;
			Sizes[j] = (slots[j].IsIcon ? iconSize : m.SeparatorWidth) * slots[j].Presence * num7;
			num6 += _magSlots[j];
			num5 += _restSlots[j];
		}
		double num9 = Math.Max(iconSize, num6 - gap);
		double num10 = (length - num9) / 2.0;
		if (pointer.HasValue)
		{
			double valueOrDefault2 = pointer.GetValueOrDefault();
			if (amount > 0.0 && count > 0)
			{
				num10 = valueOrDefault2 - MapRestToMagnified(valueOrDefault2, num4, num3, num9);
			}
		}
		if (num10 - m.Pad < 0.0)
		{
			num10 = m.Pad;
		}
		if (num10 + num9 + m.Pad > length)
		{
			num10 = length - num9 - m.Pad;
		}
		num5 = num10;
		for (int k = 0; k < count; k++)
		{
			Starts[k] = num5;
			num5 += _magSlots[k];
		}
		PlateStart = num10 - m.Pad;
		PlateEnd = num10 + num9 + m.Pad;
	}

	private double MapRestToMagnified(double p, double restStart, double restLength, double magLength)
	{
		if (p <= restStart)
		{
			return p - restStart;
		}
		if (p >= restStart + restLength)
		{
			return magLength + (p - restStart - restLength);
		}
		double num = 0.0;
		for (int i = 0; i < _restSlots.Length; i++)
		{
			double num2 = p - _restStarts[i];
			if (num2 < _restSlots[i] || i == _restSlots.Length - 1)
			{
				return num + ((_restSlots[i] > 0.0) ? (num2 / _restSlots[i] * _magSlots[i]) : 0.0);
			}
			num += _magSlots[i];
		}
		return num;
	}

	public int ItemAt(double u)
	{
		for (int i = 0; i < Starts.Length; i++)
		{
			if (!(_magSlots[i] <= 0.01))
			{
				double num = _magSlots[i] - Sizes[i];
				double num2 = ((i == 0) ? 0.0 : (_magSlots[i - 1] - Sizes[i - 1]));
				if (u >= Starts[i] - num2 / 2.0 && u <= Starts[i] + Sizes[i] + num / 2.0)
				{
					return i;
				}
			}
		}
		return -1;
	}
}
