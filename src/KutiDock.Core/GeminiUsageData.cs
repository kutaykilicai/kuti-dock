using System;
using System.Text.Json;

namespace KutiDock.Core;

public sealed record GeminiUsageData(GeminiLimit Current, GeminiLimit Weekly, DateTimeOffset At, string Source, bool BackgroundOk)
{
	public string ToJson()
	{
		return JsonSerializer.Serialize(this);
	}

	public static GeminiUsageData FromJson(string json)
	{
		try
		{
			return JsonSerializer.Deserialize<GeminiUsageData>(json);
		}
		catch (Exception)
		{
			return null;
		}
	}
}
