using System;

namespace KutiDock.Mac.Core;

internal sealed class Bouncer
{
	private const double LaunchPeriod = 0.62;

	private const double LaunchHeight = 0.5;

	private const double LaunchTimeout = 12.0;

	private const double AttentionPeriod = 0.5;

	private const double AttentionHeight = 0.65;

	private const double AttentionPause = 1.1;

	private const int AttentionBounces = 3;

	private double _start;

	private bool _stopping;

	private long _stopAfterBounce;

	public BounceKind Kind { get; private set; }

	public bool IsActive => Kind != BounceKind.None;

	private static double Cycle => 2.6;

	public void Start(BounceKind kind, double now)
	{
		if (kind != BounceKind.None)
		{
			if (Kind == kind)
			{
				_stopping = false;
				return;
			}
			Kind = kind;
			_start = now;
			_stopping = false;
		}
	}

	public void Stop(double now)
	{
		if (IsActive && !_stopping)
		{
			_stopping = true;
			_stopAfterBounce = BounceIndex(now - _start);
		}
	}

	public double Offset(double now)
	{
		if (!IsActive)
		{
			return 0.0;
		}
		double num = now - _start;
		if (Kind == BounceKind.Launch && num > 12.0 && !_stopping)
		{
			Stop(now);
		}
		bool flag = Kind == BounceKind.Attention && num % Cycle >= 1.5;
		if (_stopping && (flag || BounceIndex(num) > _stopAfterBounce))
		{
			Kind = BounceKind.None;
			return 0.0;
		}
		if (flag)
		{
			return 0.0;
		}
		double num2 = ((Kind == BounceKind.Launch) ? 0.62 : 0.5);
		double num3 = ((Kind == BounceKind.Launch) ? 0.5 : 0.65);
		double num4 = ((Kind == BounceKind.Launch) ? num : (num % Cycle)) % num2 / num2;
		return num3 * 4.0 * num4 * (1.0 - num4);
	}

	private long BounceIndex(double t)
	{
		if (Kind != BounceKind.Launch)
		{
			return (long)(t / Cycle) * 3 + Math.Min(2L, (long)(t % Cycle / 0.5));
		}
		return (long)(t / 0.62);
	}
}
