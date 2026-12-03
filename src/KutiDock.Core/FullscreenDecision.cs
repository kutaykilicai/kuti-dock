namespace KutiDock.Core;

public static class FullscreenDecision
{
	public static bool Hides(bool foregroundCovers, bool scanCovered, bool explorerFullscreen, bool singleMonitor, bool foregroundIsDesktop)
	{
		if (scanCovered)
		{
			return true;
		}
		if (foregroundIsDesktop)
		{
			return false;
		}
		if (foregroundCovers)
		{
			return true;
		}
		return explorerFullscreen && singleMonitor;
	}

	public static int PollIntervalMs(bool hidden)
	{
		if (!hidden)
		{
			return 1000;
		}
		return 1500;
	}
}
