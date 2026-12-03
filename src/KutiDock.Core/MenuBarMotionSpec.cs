using System;

namespace KutiDock.Core;

public static class MenuBarMotionSpec
{
	public const int HoverFadeMs = 120;

	public const int FlyoutOpenMs = 160;

	public const double FlyoutStartScale = 0.97;

	public static int EffectiveDurationMs(int baseMs, bool animationsEnabled)
	{
		if (!animationsEnabled)
		{
			return 0;
		}
		return Math.Max(0, baseMs);
	}

	public static double FlyoutInitialScale(bool animationsEnabled)
	{
		if (!animationsEnabled)
		{
			return 1.0;
		}
		return 0.97;
	}
}
