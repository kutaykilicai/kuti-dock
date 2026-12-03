using System;

namespace KutiDock.Core;

public static class SlideMath
{
	public readonly record struct SlideAppearance(bool BlurActive, bool UseSlideFill);

	public static (double dx, double dy) PlateOffsetDip(DockEdge edge, double progress, double distanceDip)
	{
		bool flag = ((edge == DockEdge.Alt || edge == DockEdge.Sag) ? true : false);
		double num = (flag ? 1.0 : (-1.0));
		double num2 = distanceDip * num * (1.0 - progress);
		if (num2 == 0.0)
		{
			num2 = 0.0;
		}
		if ((uint)(edge - 2) > 1u)
		{
			return (dx: 0.0, dy: num2);
		}
		return (dx: num2, dy: 0.0);
	}

	public static double VisibleFraction(double width, double height, double dx, double dy)
	{
		if (width <= 0.0 || height <= 0.0)
		{
			return 0.0;
		}
		double num = Math.Max(0.0, width - Math.Abs(dx));
		double num2 = Math.Max(0.0, height - Math.Abs(dy));
		return num * num2 / (width * height);
	}

	public static SlideAppearance Backdrop(bool themeUsesBlur, bool shown, bool sliding, bool hiding)
	{
		if (themeUsesBlur)
		{
			if (!(!shown || sliding || hiding))
			{
				return new SlideAppearance(BlurActive: true, UseSlideFill: false);
			}
			return new SlideAppearance(BlurActive: false, UseSlideFill: true);
		}
		return new SlideAppearance(BlurActive: false, UseSlideFill: false);
	}
}
