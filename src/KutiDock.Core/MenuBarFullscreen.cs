using System;

namespace KutiDock.Core;

public static class MenuBarFullscreen
{
	public static readonly TimeSpan BurstLength = TimeSpan.FromSeconds(10.0);

	public static readonly TimeSpan BurstInterval = TimeSpan.FromMilliseconds(500.0);

	public static bool Hides(bool explorerFullscreen, bool singleMonitor, bool foregroundCoversBarMonitor, bool foregroundIsDesktop)
	{
		if (foregroundIsDesktop)
		{
			return false;
		}
		if (foregroundCoversBarMonitor)
		{
			return true;
		}
		return explorerFullscreen && singleMonitor;
	}
}
