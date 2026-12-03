using System;

namespace KutiDock.Core;

public sealed record AgyQuotaBucket(string Id, string Window, double RemainingFraction, DateTimeOffset? ResetTime)
{
	public int RemainingPercent => Math.Clamp((int)Math.Round(RemainingFraction * 100.0), 0, 100);

	public bool IsResetPassed(DateTimeOffset now)
	{
		DateTimeOffset? resetTime = ResetTime;
		if (resetTime.HasValue)
		{
			DateTimeOffset valueOrDefault = resetTime.GetValueOrDefault();
			return valueOrDefault <= now;
		}
		return false;
	}
}
