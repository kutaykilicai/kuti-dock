using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace KutiDock.Core;

public static class AiBalances
{
	public static readonly TimeSpan RefreshEvery = TimeSpan.FromMinutes(10.0);

	public static readonly TimeSpan PanelMinGap = TimeSpan.FromSeconds(30.0);

	public static readonly AiProvider[] Order = new AiProvider[4]
	{
		AiProvider.AllModels,
		AiProvider.OpenRouter,
		AiProvider.Kimi,
		AiProvider.Gemini
	};

	public const string KimiBalanceUrl = "https://api.moonshot.ai/v1/users/me/balance";

	public const string AllModelsBalanceUrl = "https://api.allmodels.io/account/balance";

	public const string OpenRouterCreditsUrl = "https://openrouter.ai/api/v1/credits";

	public const string OpenRouterKeyUrl = "https://openrouter.ai/api/v1/key";

	public const string GeminiNote = "Resmi API yok · 5 saatte bir yenilenir, haftalık limit var";

	public static string Name(AiProvider p)
	{
		return p switch
		{
			AiProvider.AllModels => "AllModels", 
			AiProvider.OpenRouter => "OpenRouter", 
			AiProvider.Kimi => "Kimi (Moonshot)", 
			_ => "Gemini", 
		};
	}

	public static string PageUrl(AiProvider p)
	{
		return p switch
		{
			AiProvider.AllModels => "https://dash.allmodels.io/overview", 
			AiProvider.OpenRouter => "https://openrouter.ai/settings/credits", 
			AiProvider.Kimi => "https://platform.kimi.ai/console/account", 
			_ => "https://gemini.google.com/usage", 
		};
	}

	public static string KeyName(AiProvider p)
	{
		return p switch
		{
			AiProvider.AllModels => "allmodels", 
			AiProvider.OpenRouter => "openrouter", 
			AiProvider.Kimi => "moonshot", 
			_ => null, 
		};
	}

	private static JsonElement Root(string json)
	{
		return JsonDocument.Parse(json).RootElement;
	}

	private static double? Num(JsonElement o, string name)
	{
		if (o.ValueKind != JsonValueKind.Object || !o.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Number)
		{
			return null;
		}
		return value.GetDouble();
	}

	public static double? ParseKimi(string json)
	{
		if (!Root(json).TryGetProperty("data", out var value))
		{
			return null;
		}
		return Num(value, "available_balance");
	}

	public static double? ParseAllModels(string json)
	{
		JsonElement o = Root(json);
		double? num = Num(o, "paid_balance_usd");
		if (num.HasValue)
		{
			return num.GetValueOrDefault();
		}
		num = Num(o, "spendable_paid_credits");
		if (num.HasValue)
		{
			double valueOrDefault = num.GetValueOrDefault();
			return valueOrDefault / 1000000.0;
		}
		return null;
	}

	public static double? ParseOpenRouterCredits(string json)
	{
		if (!Root(json).TryGetProperty("data", out var value))
		{
			return null;
		}
		double? num = Num(value, "total_credits");
		if (num.HasValue)
		{
			double valueOrDefault = num.GetValueOrDefault();
			num = Num(value, "total_usage");
			if (num.HasValue)
			{
				double valueOrDefault2 = num.GetValueOrDefault();
				return Math.Round(valueOrDefault - valueOrDefault2, 6);
			}
		}
		return null;
	}

	public static double? ParseOpenRouterKey(string json)
	{
		if (!Root(json).TryGetProperty("data", out var value))
		{
			return null;
		}
		return Num(value, "limit_remaining");
	}

	public static string Money(double? v)
	{
		if (!v.HasValue)
		{
			return "—";
		}
		return "$" + v.GetValueOrDefault().ToString("0.00", CultureInfo.InvariantCulture);
	}

	public static string Status(AiBalance b, DateTimeOffset now)
	{
		if (b == null)
		{
			return "okunuyor…";
		}
		List<string> list = new List<string>();
		DateTimeOffset? updatedAt = b.UpdatedAt;
		if (updatedAt.HasValue)
		{
			list.Add("güncellendi " + updatedAt.GetValueOrDefault().ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture));
		}
		if (!string.IsNullOrEmpty(b.Note))
		{
			list.Add(b.Note);
		}
		if (list.Count != 0)
		{
			return string.Join(" · ", list);
		}
		return "—";
	}

	public static Dictionary<string, string> ParseKeys(string json)
	{
		HashSet<string> hashSet = (from n in Order.Select(KeyName)
			where n != null
			select n).ToHashSet<string>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		JsonElement jsonElement = Root(json);
		if (jsonElement.ValueKind != JsonValueKind.Object)
		{
			return dictionary;
		}
		foreach (JsonProperty item in jsonElement.EnumerateObject())
		{
			if (hashSet.Contains(item.Name) && item.Value.ValueKind == JsonValueKind.String)
			{
				string text = item.Value.GetString()?.Trim();
				if (text != null && text.Length > 0)
				{
					dictionary[item.Name.ToLowerInvariant()] = text;
				}
			}
		}
		return dictionary;
	}

	public static Dictionary<string, string> Merge(IDictionary<string, string> old, IDictionary<string, string> incoming)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(old ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
		foreach (KeyValuePair<string, string> item in incoming ?? new Dictionary<string, string>())
		{
			dictionary[item.Key] = item.Value;
		}
		return dictionary;
	}

	public static string SerializeKeys(IDictionary<string, string> keys)
	{
		return JsonSerializer.Serialize(keys);
	}
}
