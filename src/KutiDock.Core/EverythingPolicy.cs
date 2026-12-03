using System;

namespace KutiDock.Core;

public static class EverythingPolicy
{
	public const string OwnerFile = "everything-dock.txt";

	public const int WmUser = 1024;

	public const int IpcIsDbLoaded = 401;

	public static readonly TimeSpan WindowWait = TimeSpan.FromSeconds(8.0);

	public static readonly TimeSpan DbWait = TimeSpan.FromSeconds(20.0);

	public static readonly int[] RetryDelaysMs = new int[5] { 400, 800, 1500, 3000, 5000 };

	public static bool StartWithDock(bool searchWithEverything)
	{
		return searchWithEverything;
	}

	public static bool ShouldExit(OwnedEverything? owned, int? runningPid, DateTime? runningStartUtc, bool mainWindowVisible)
	{
		if (owned == null || !runningPid.HasValue || !runningStartUtc.HasValue)
		{
			return false;
		}
		if (runningPid.Value != owned.Pid)
		{
			return false;
		}
		if (Math.Abs((runningStartUtc.Value - owned.StartUtc).TotalSeconds) > 2.0)
		{
			return false;
		}
		return !mainWindowVisible;
	}

	public static bool ShouldRetry(bool dbLoaded, int hitCount, int attempt)
	{
		if (!dbLoaded && hitCount == 0)
		{
			return attempt < RetryDelaysMs.Length;
		}
		return false;
	}
}
