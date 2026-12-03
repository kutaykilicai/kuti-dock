using System;

namespace KutiDock.Core;

public static class LaunchTarget
{
	public const int PeekMs = 1500;

	public static bool ShouldPeek(bool animations, bool autoHideOn, bool autoHidden, bool userHidden, bool hiddenForFullscreen, bool fullscreenOnMonitor, bool gameForeground)
	{
		if (animations && autoHideOn && autoHidden && !userHidden && !hiddenForFullscreen && !fullscreenOnMonitor)
		{
			return !gameForeground;
		}
		return false;
	}

	public static Box ToScreen(int windowLeft, int windowTop, double x, double y, double width, double height, double scale, double slideX = 0.0, double slideY = 0.0)
	{
		double num = (double)windowLeft + (x - slideX) * scale;
		double num2 = (double)windowTop + (y - slideY) * scale;
		return new Box((int)Math.Round(num), (int)Math.Round(num2), (int)Math.Round(num + width * scale), (int)Math.Round(num2 + height * scale));
	}

	public static (double X, double Y, double W, double H) NextSlot((double X, double Y, double W, double H)? last, bool vertical, double centerX, double centerY, double size)
	{
		if (last.HasValue)
		{
			(double, double, double, double) valueOrDefault = last.GetValueOrDefault();
			if (!vertical)
			{
				return (X: valueOrDefault.Item1 + valueOrDefault.Item3, Y: valueOrDefault.Item2, W: valueOrDefault.Item3, H: valueOrDefault.Item4);
			}
			return (X: valueOrDefault.Item1, Y: valueOrDefault.Item2 + valueOrDefault.Item4, W: valueOrDefault.Item3, H: valueOrDefault.Item4);
		}
		return (X: centerX - size / 2.0, Y: centerY - size / 2.0, W: size, H: size);
	}
}
