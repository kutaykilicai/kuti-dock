using System;

namespace KutiDock.Core;

public static class MinimizeGeniePolicy
{
	public static readonly TimeSpan FirstCapture = TimeSpan.FromMilliseconds(300.0);

	public static readonly TimeSpan Refresh = TimeSpan.FromSeconds(2.5);

	public static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(30.0);

	public static bool Track(bool enabled, bool ownWindow, bool appWindow, bool fullscreen, bool gameRunning)
	{
		if (enabled && !ownWindow && appWindow && !fullscreen)
		{
			return !gameRunning;
		}
		return false;
	}

	public static bool Usable(DateTime capturedAt, DateTime now)
	{
		if (now - capturedAt <= MaxAge)
		{
			return now >= capturedAt;
		}
		return false;
	}
}
