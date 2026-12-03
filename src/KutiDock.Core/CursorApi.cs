using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace KutiDock.Core;

public static class CursorApi
{
	public const string LoginBase = "https://cursor.com/loginDeepControl";

	public const string PollBase = "https://api2.cursor.sh/auth/poll";

	public const string SandUrl = "https://cursor.com/api/dashboard/get-sand-usage-status";

	public const string SummaryUrl = "https://cursor.com/api/usage-summary";

	public const string Origin = "https://cursor.com";

	public static string NewVerifier()
	{
		return B64Url(RandomNumberGenerator.GetBytes(32));
	}

	public static string Challenge(string verifier)
	{
		return B64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
	}

	public static string LoginUrl(string challenge, Guid uuid)
	{
		return $"{"https://cursor.com/loginDeepControl"}?challenge={Uri.EscapeDataString(challenge)}&uuid={uuid}&mode=login";
	}

	public static string PollUrl(Guid uuid, string verifier)
	{
		return $"{"https://api2.cursor.sh/auth/poll"}?uuid={uuid}&verifier={Uri.EscapeDataString(verifier)}";
	}

	private static string B64Url(byte[] b)
	{
		return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	public static string? ParsePoll(string json)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			JsonElement? jsonElement = Find(jsonDocument.RootElement, "accessToken");
			object result;
			if (jsonElement.HasValue)
			{
				JsonElement valueOrDefault = jsonElement.GetValueOrDefault();
				if (valueOrDefault.ValueKind == JsonValueKind.String)
				{
					string text = valueOrDefault.GetString();
					if (text != null && text.Length > 0)
					{
						result = text;
						goto IL_0055;
					}
				}
			}
			result = null;
			goto IL_0055;
			IL_0055:
			return (string?)result;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public static string? SessionCookie(string accessToken)
	{
		string[] array = accessToken.Split('.');
		if (array.Length < 2)
		{
			return null;
		}
		try
		{
			string text = array[1].Replace('-', '+').Replace('_', '/');
			text = text.PadRight(text.Length + (4 - text.Length % 4) % 4, '=');
			using JsonDocument jsonDocument = JsonDocument.Parse(Convert.FromBase64String(text));
			if (jsonDocument.RootElement.TryGetProperty("sub", out var value))
			{
				string text2 = value.GetString();
				if (text2 != null && text2.Length > 0)
				{
					string text3;
					if (!text2.Contains('|'))
					{
						text3 = text2;
					}
					else
					{
						string text4 = text2;
						int num = text2.LastIndexOf('|') + 1;
						text3 = text4.Substring(num, text4.Length - num);
					}
					string text5 = text3;
					return "WorkosCursorSessionToken=" + text5 + "%3A%3A" + accessToken;
				}
			}
			return null;
		}
		catch (Exception ex) when (((ex is FormatException || ex is JsonException || ex is ArgumentException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	public static SandUsage? ParseSand(string json)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			JsonElement rootElement = jsonDocument.RootElement;
			bool flag = Bool(rootElement, "isEnabled") ?? true;
			if (Bool(rootElement, "includedLimitZero") == true || Bool(rootElement, "hasNonZeroIncludedLimit") == false)
			{
				flag = false;
			}
			double? num = Num(rootElement, "usagePercent") ?? Num(rootElement, "totalPercentUsed");
			bool enabled = flag;
			double? percent;
			if (num.HasValue)
			{
				double valueOrDefault = num.GetValueOrDefault();
				percent = Math.Clamp(valueOrDefault, 0.0, 100.0);
			}
			else
			{
				percent = null;
			}
			return new SandUsage(enabled, percent, Time(rootElement, "nextResetTimestampUtc"));
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public static UsageSummary? ParseSummary(string json)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			JsonElement rootElement = jsonDocument.RootElement;
			JsonElement? jsonElement = Find(rootElement, "plan");
			JsonElement jsonElement2;
			if (jsonElement.HasValue)
			{
				JsonElement valueOrDefault = jsonElement.GetValueOrDefault();
				if (valueOrDefault.ValueKind == JsonValueKind.Object)
				{
					jsonElement2 = valueOrDefault;
					goto IL_0044;
				}
			}
			jsonElement2 = rootElement;
			goto IL_0044;
			IL_007c:
			JsonElement obj;
			JsonElement r = (JsonElement)obj;
			JsonElement r2;
			double? num = Num(r2, "used");
			double? num2 = Num(r2, "limit");
			double? num3 = Num(r2, "totalPercentUsed");
			double? obj2;
			if (!num3.HasValue)
			{
				if (num.HasValue)
				{
					double valueOrDefault2 = num.GetValueOrDefault();
					if (num2.HasValue && num2.GetValueOrDefault() > 0.0)
					{
						obj2 = valueOrDefault2 / num2.Value * 100.0;
						goto IL_0104;
					}
				}
				obj2 = null;
			}
			else
			{
				obj2 = num3;
			}
			goto IL_0104;
			IL_0104:
			double? totalPercent = obj2;
			return new UsageSummary(Find(rootElement, "membershipType")?.GetString(), totalPercent, Num(r2, "autoPercentUsed"), Num(r2, "apiPercentUsed"), num / 100.0, num2 / 100.0, r.ValueKind == JsonValueKind.Object && Bool(r, "enabled") == true, (r.ValueKind != JsonValueKind.Object) ? ((double?)null) : (Num(r, "used") / 100.0), (r.ValueKind != JsonValueKind.Object) ? ((double?)null) : (Num(r, "limit") / 100.0), Time(rootElement, "billingCycleEnd"));
			IL_0044:
			r2 = jsonElement2;
			jsonElement = Find(rootElement, "onDemand");
			if (jsonElement.HasValue)
			{
				JsonElement valueOrDefault3 = jsonElement.GetValueOrDefault();
				if (valueOrDefault3.ValueKind == JsonValueKind.Object)
				{
					obj = valueOrDefault3;
					goto IL_007c;
				}
			}
			obj = default(JsonElement);
			goto IL_007c;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public static string Shape(string json)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			return Shape(jsonDocument.RootElement, 0);
		}
		catch (JsonException)
		{
			return "json değil";
		}
	}

	private static string Shape(JsonElement e, int depth)
	{
		switch (e.ValueKind)
		{
		case JsonValueKind.Object:
			if (depth >= 5)
			{
				return "{…}";
			}
			return "{" + string.Join(",", from p in e.EnumerateObject().Take(40)
				select p.Name + ":" + Shape(p.Value, depth + 1)) + "}";
		case JsonValueKind.Array:
			return (e.GetArrayLength() == 0) ? "[]" : ("[" + Shape(e[0], depth + 1) + "]");
		case JsonValueKind.String:
			return "str";
		case JsonValueKind.Number:
			return "num";
		case JsonValueKind.True:
		case JsonValueKind.False:
			return "bool";
		default:
			return "null";
		}
	}

	private static JsonElement? Find(JsonElement root, string name)
	{
		Queue<JsonElement> queue = new Queue<JsonElement>();
		queue.Enqueue(root);
		while (queue.Count > 0)
		{
			JsonElement jsonElement = queue.Dequeue();
			if (jsonElement.ValueKind == JsonValueKind.Object)
			{
				foreach (JsonProperty item in jsonElement.EnumerateObject())
				{
					if (item.NameEquals(name))
					{
						return item.Value;
					}
					queue.Enqueue(item.Value);
				}
			}
			else
			{
				if (jsonElement.ValueKind != JsonValueKind.Array)
				{
					continue;
				}
				foreach (JsonElement item2 in jsonElement.EnumerateArray())
				{
					queue.Enqueue(item2);
				}
			}
		}
		return null;
	}

	private static double? Num(JsonElement r, string name)
	{
		JsonElement? jsonElement = Find(r, name);
		if (jsonElement.HasValue)
		{
			JsonElement valueOrDefault = jsonElement.GetValueOrDefault();
			switch (valueOrDefault.ValueKind)
			{
			case JsonValueKind.Number:
			{
				JsonElement jsonElement3 = valueOrDefault;
				return jsonElement3.GetDouble();
			}
			case JsonValueKind.String:
			{
				JsonElement jsonElement2 = valueOrDefault;
				if (double.TryParse(jsonElement2.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
				{
					return result;
				}
				break;
			}
			}
		}
		return null;
	}

	private static bool? Bool(JsonElement r, string name)
	{
		JsonElement? jsonElement = Find(r, name);
		if (jsonElement.HasValue)
		{
			switch (jsonElement.GetValueOrDefault().ValueKind)
			{
			case JsonValueKind.True:
				return true;
			case JsonValueKind.False:
				return false;
			}
		}
		return null;
	}

	private static DateTimeOffset? Time(JsonElement r, string name)
	{
		JsonElement? jsonElement = Find(r, name);
		if (jsonElement.HasValue)
		{
			JsonElement valueOrDefault = jsonElement.GetValueOrDefault();
			string text = ((valueOrDefault.ValueKind == JsonValueKind.String) ? valueOrDefault.GetString() : ((valueOrDefault.ValueKind == JsonValueKind.Number) ? valueOrDefault.GetRawText() : null));
			if (string.IsNullOrEmpty(text))
			{
				return null;
			}
			if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				return (result > 100000000000L) ? DateTimeOffset.FromUnixTimeMilliseconds(result) : DateTimeOffset.FromUnixTimeSeconds(result);
			}
			if (!DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var result2))
			{
				return null;
			}
			return result2;
		}
		return null;
	}
}
