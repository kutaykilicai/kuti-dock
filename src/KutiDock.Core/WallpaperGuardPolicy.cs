using System;
using System.Text.Json;

namespace KutiDock.Core;

public static class WallpaperGuardPolicy
{
	public static readonly TimeSpan AfterDisplayChange = TimeSpan.FromSeconds(5.0);

	public static readonly TimeSpan AfterDockStart = TimeSpan.FromSeconds(40.0);

	public static readonly TimeSpan Periodic = TimeSpan.FromMinutes(2.0);

	public static readonly TimeSpan MinGap = TimeSpan.FromMinutes(2.0);

	public static int? LayoutCount(string json)
	{
		if (json == null)
		{
			return null;
		}
		try
		{
			JsonElement rootElement = JsonDocument.Parse(json).RootElement;
			return (rootElement.ValueKind == JsonValueKind.Array) ? new int?(rootElement.GetArrayLength()) : ((int?)null);
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public static bool Missing(int? layoutCount, int livelyPlayers)
	{
		if ((layoutCount ?? 1) != 0 && livelyPlayers != 0)
		{
			if (layoutCount.HasValue)
			{
				int valueOrDefault = layoutCount.GetValueOrDefault();
				return livelyPlayers < valueOrDefault;
			}
			return false;
		}
		return true;
	}

	public static bool ShouldRestore(bool livelyRunning, int? layoutCount, int livelyPlayers, bool fullscreen, bool scriptExists, DateTime? lastRunUtc, DateTime nowUtc)
	{
		if (livelyRunning && scriptExists && !fullscreen && Missing(layoutCount, livelyPlayers))
		{
			if (lastRunUtc.HasValue)
			{
				DateTime valueOrDefault = lastRunUtc.GetValueOrDefault();
				return nowUtc - valueOrDefault >= MinGap;
			}
			return true;
		}
		return false;
	}
}
