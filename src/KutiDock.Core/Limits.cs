using System;
using System.Text.Json;

namespace KutiDock.Core;

public static class Limits
{
	public static double? Fraction(ManualLimit? l, DateTimeOffset now)
	{
		double? num = l?.Percent;
		if (num.HasValue)
		{
			double valueOrDefault = num.GetValueOrDefault();
			DateTimeOffset? resetsAt = l.ResetsAt;
			if (resetsAt.HasValue)
			{
				DateTimeOffset valueOrDefault2 = resetsAt.GetValueOrDefault();
				if (valueOrDefault2 <= now)
				{
					return null;
				}
			}
			return Format.Clamp01(valueOrDefault / 100.0);
		}
		return null;
	}

	public static string ResetLabel(ManualLimit? l, DateTimeOffset now)
	{
		DateTimeOffset? dateTimeOffset = l?.ResetsAt;
		if (dateTimeOffset.HasValue)
		{
			DateTimeOffset valueOrDefault = dateTimeOffset.GetValueOrDefault();
			if (valueOrDefault <= now)
			{
				return "sıfırlandı";
			}
			DateTimeOffset dateTimeOffset2 = valueOrDefault.ToLocalTime();
			if (!(valueOrDefault - now < TimeSpan.FromDays(1.0)))
			{
				return dateTimeOffset2.ToString("ddd HH:mm", Format.Tr);
			}
			return Format.Duration(valueOrDefault - now);
		}
		return "";
	}

	public static string Freshness(ManualLimit? l, DateTimeOffset now)
	{
		if (l == null || !l.Percent.HasValue)
		{
			return "kaynak yok · elle gir";
		}
		DateTimeOffset? updatedAt = l.UpdatedAt;
		if (updatedAt.HasValue)
		{
			DateTimeOffset valueOrDefault = updatedAt.GetValueOrDefault();
			return "elle · " + Format.Duration(now - valueOrDefault) + " önce";
		}
		return "elle girildi";
	}

	public static string LiveFreshness(DateTimeOffset fetched, DateTimeOffset now)
	{
		return "Cursor · " + Format.Duration(now - fetched) + " önce";
	}

	public static string? ParseCursorTier(string json)
	{
		try
		{
			int num = json.IndexOf('{');
			if (num < 0)
			{
				return null;
			}
			int num2 = num;
			using JsonDocument jsonDocument = JsonDocument.Parse(json.Substring(num2, json.Length - num2));
			JsonElement value;
			return (jsonDocument.RootElement.TryGetProperty("subscriptionTier", out value) && value.ValueKind == JsonValueKind.String) ? value.GetString() : null;
		}
		catch (JsonException)
		{
			return null;
		}
	}
}
