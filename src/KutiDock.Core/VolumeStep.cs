using System;

namespace KutiDock.Core;

public static class VolumeStep
{
	public const double Notch = 0.02;

	public static double Apply(double current, int wheelDelta)
	{
		return Math.Round(Math.Clamp(current + (double)wheelDelta / 120.0 * 0.02, 0.0, 1.0), 2);
	}
}
