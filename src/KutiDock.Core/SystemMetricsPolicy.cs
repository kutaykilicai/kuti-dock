namespace KutiDock.Core;

public static class SystemMetricsPolicy
{
	public const int MinSampleIntervalMs = 2000;

	public static bool ShouldSample(bool anyBarVisible, bool paused, long nowMs, long lastSampleMs)
	{
		if (!anyBarVisible || paused)
		{
			return false;
		}
		if (lastSampleMs == long.MinValue)
		{
			return true;
		}
		if (nowMs < lastSampleMs)
		{
			return false;
		}
		return nowMs - lastSampleMs >= 2000;
	}
}
