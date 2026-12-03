using System;
using System.Collections.Generic;

namespace KutiDock.Core;

public static class GpuUsage
{
	public static bool Is3D(string instance)
	{
		return instance.EndsWith("engtype_3D", StringComparison.OrdinalIgnoreCase);
	}

	public static double Percent(IReadOnlyDictionary<string, (long Raw, long Time)> previous, IReadOnlyDictionary<string, (long Raw, long Time)> current)
	{
		double num = 0.0;
		foreach (var (text2, tuple2) in current)
		{
			if (Is3D(text2) && previous.TryGetValue(text2, out (long, long) value))
			{
				long num2 = tuple2.Item2 - value.Item2;
				long num3 = tuple2.Item1 - value.Item1;
				if (num2 > 0 && num3 > 0)
				{
					num += 100.0 * (double)num3 / (double)num2;
				}
			}
		}
		return Math.Min(100.0, num);
	}
}
