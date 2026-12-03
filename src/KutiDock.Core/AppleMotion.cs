using System;

namespace KutiDock.Core;

public static class AppleMotion
{
	public static readonly SpringSpec MagnifyGrow = new SpringSpec(0.24, 0.86);

	public static readonly SpringSpec MagnifyShrink = new SpringSpec(0.3, 1.0);

	public static readonly SpringSpec PanelOpen = new SpringSpec(0.34, 0.8);

	public static readonly SpringSpec PanelClose = new SpringSpec(0.2, 1.0);

	public static readonly SpringSpec DockShow = new SpringSpec(0.32, 0.88);

	public static readonly SpringSpec DockHide = new SpringSpec(0.24, 1.0);

	public static readonly SpringSpec Press = new SpringSpec(0.3, 0.5);

	public const double PanelFromScale = 0.86;

	public const double MenuFromScale = 0.94;

	public const double PanelBlur = 6.0;

	public static double Opacity(double progress)
	{
		return Math.Clamp(progress * 1.6, 0.0, 1.0);
	}

	public static double Blur(double progress, double max)
	{
		return max * Math.Clamp(1.0 - progress / 0.7, 0.0, 1.0);
	}

	public static double SlideOpacity(double progress, bool fullSlide)
	{
		if (!fullSlide)
		{
			return Math.Clamp(progress, 0.0, 1.0);
		}
		return Math.Clamp(progress * 4.0, 0.0, 1.0);
	}

	public static double Genie(double t, bool expand)
	{
		t = Math.Clamp(t, 0.0, 1.0);
		if (!expand)
		{
			return 0.5 * t + 0.5 * t * t * (3.0 - 2.0 * t);
		}
		double num = 1.0 - (1.0 + 7.0 * t) * Math.Exp(-7.0 * t);
		double num2 = 1.0 - 8.0 * Math.Exp(-7.0);
		return num / num2;
	}
}
