using System;

namespace KutiDock.Core;

public static class Spring
{
	private const double MaxStep = 1.0 / 240.0;

	public static (double X, double V) Step(double x, double v, double target, double dt, SpringSpec s)
	{
		if (dt <= 0.0)
		{
			return (X: x, V: v);
		}
		double num = Math.Pow(Math.PI * 2.0 / s.Response, 2.0);
		double num2 = Math.PI * 4.0 * s.Damping / s.Response;
		int num3 = Math.Max(1, (int)Math.Ceiling(dt / (1.0 / 240.0)));
		double num4 = dt / (double)num3;
		for (int i = 0; i < num3; i++)
		{
			v += ((0.0 - num) * (x - target) - num2 * v) * num4;
			x += v * num4;
		}
		return (X: x, V: v);
	}

	public static bool Settled(double x, double v, double target, double eps = 0.001)
	{
		if (Math.Abs(x - target) < eps)
		{
			return Math.Abs(v) < eps * 20.0;
		}
		return false;
	}
}
