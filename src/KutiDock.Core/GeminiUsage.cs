using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace KutiDock.Core;

public static class GeminiUsage
{
	public const int Port = 47615;

	public const string SecretHeader = "X-KutiDock-Gizli";

	public const int MaxBody = 16384;

	public const string StoreFile = "gemini-kullanim.json";

	public const string SecretFile = "gemini-gizli.txt";

	public const string ExtensionSecretFile = "dock-gizli.json";

	public const string ExtensionFolderName = "KutiDock-Gemini-Eklenti";

	public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(30.0);

	private static readonly Regex CurrentHead = new Regex("Current usage|Geçerli kullanım|Mevcut kullanım|Güncel kullanım", RegexOptions.IgnoreCase);

	private static readonly Regex WeeklyHead = new Regex("Weekly limit|Weekly usage|Haftalık (?:sınır|limit|kullanım)", RegexOptions.IgnoreCase);

	private static readonly Regex Pct = new Regex("(?:(\\d{1,3}(?:[.,]\\d+)?)\\s*%|%\\s*(\\d{1,3}(?:[.,]\\d+)?))");

	private static readonly Regex Time = new Regex("(\\d{1,2})[:.](\\d{2})\\s*(AM|PM|ÖÖ|ÖS)?", RegexOptions.IgnoreCase);

	private static readonly Regex ResetPart = new Regex("(?:Resets?|Sıfırlan\\w*|Yenilen\\w*)[^\\n]*|[^\\n]*(?:sıfırlanır|yenilenir)", RegexOptions.IgnoreCase);

	private static readonly Regex InRel = new Regex("in\\s+(\\d+)\\s*(hours?|hrs?|h|minutes?|mins?|m)\\b|(\\d+)\\s*(saat|dakika|dk)\\s*(?:içinde|sonra)", RegexOptions.IgnoreCase);

	private static readonly string[] MonEn = new string[12]
	{
		"jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct",
		"nov", "dec"
	};

	private static readonly string[] MonTr = new string[12]
	{
		"oca", "şub", "mar", "nis", "may", "haz", "tem", "ağu", "eyl", "eki",
		"kas", "ara"
	};

	private static readonly Regex DateEn = new Regex("\\b(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*\\.?\\s+(\\d{1,2})\\b", RegexOptions.IgnoreCase);

	private static readonly Regex DateTr = new Regex("\\b(\\d{1,2})\\s+(Oca|Şub|Mar|Nis|May|Haz|Tem|Ağu|Eyl|Eki|Kas|Ara)\\w*", RegexOptions.IgnoreCase);

	public static (GeminiLimit Current, GeminiLimit Weekly)? Parse(string text, DateTime readAtLocal)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		Match match = CurrentHead.Match(text);
		Match match2 = WeeklyHead.Match(text);
		if (!match.Success || !match2.Success)
		{
			return null;
		}
		string s;
		int index;
		if (match.Index >= match2.Index)
		{
			index = match.Index;
			s = text.Substring(index, Math.Min(text.Length, match.Index + 300) - index);
		}
		else
		{
			index = match.Index;
			s = text.Substring(index, match2.Index - index);
		}
		index = match2.Index;
		string s2 = text.Substring(index, Math.Min(text.Length, match2.Index + 300) - index);
		if (match2.Index < match.Index)
		{
			index = match2.Index;
			s2 = text.Substring(index, match.Index - index);
		}
		GeminiLimit geminiLimit = Card(s, readAtLocal);
		GeminiLimit geminiLimit2 = Card(s2, readAtLocal);
		if (!geminiLimit.Percent.HasValue && !geminiLimit2.Percent.HasValue)
		{
			return null;
		}
		return (geminiLimit, geminiLimit2);
	}

	private static GeminiLimit Card(string s, DateTime now)
	{
		double? percent = null;
		Match match = Pct.Match(s);
		if (match.Success && double.TryParse((match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && result >= 0.0 && result <= 100.0)
		{
			percent = result;
		}
		Match match2 = ResetPart.Match(s);
		string text = (match2.Success ? match2.Value.Trim() : null);
		return new GeminiLimit(percent, (text != null) ? ParseReset(text, now) : ((DateTime?)null), text);
	}

	public static DateTime? ParseReset(string s, DateTime now)
	{
		if (string.IsNullOrWhiteSpace(s))
		{
			return null;
		}
		Match match = InRel.Match(s);
		if (match.Success)
		{
			int num = int.Parse(match.Groups[1].Success ? match.Groups[1].Value : match.Groups[3].Value, CultureInfo.InvariantCulture);
			string text = (match.Groups[2].Success ? match.Groups[2].Value : match.Groups[4].Value).ToLowerInvariant();
			return (text.StartsWith("h") || text == "saat") ? now.AddHours(num) : now.AddMinutes(num);
		}
		Match match2 = Time.Match(s);
		if (!match2.Success)
		{
			return null;
		}
		int num2 = int.Parse(match2.Groups[1].Value, CultureInfo.InvariantCulture);
		int num3 = int.Parse(match2.Groups[2].Value, CultureInfo.InvariantCulture);
		string text2 = match2.Groups[3].Value.ToUpperInvariant();
		bool flag = ((text2 == "PM" || text2 == "ÖS") ? true : false);
		if (flag && num2 < 12)
		{
			num2 += 12;
		}
		flag = ((text2 == "AM" || text2 == "ÖÖ") ? true : false);
		if (flag && num2 == 12)
		{
			num2 = 0;
		}
		if (num2 > 23 || num3 > 59)
		{
			return null;
		}
		int? num4 = null;
		int? num5 = null;
		Match match3 = DateEn.Match(s);
		if (match3.Success)
		{
			num4 = Array.IndexOf(MonEn, match3.Groups[1].Value.Substring(0, 3).ToLowerInvariant()) + 1;
			num5 = int.Parse(match3.Groups[2].Value, CultureInfo.InvariantCulture);
		}
		else
		{
			Match match4 = DateTr.Match(s);
			if (match4.Success)
			{
				num4 = Array.IndexOf(MonTr, match4.Groups[2].Value.Substring(0, 3).ToLower(new CultureInfo("tr-TR"))) + 1;
				num5 = int.Parse(match4.Groups[1].Value, CultureInfo.InvariantCulture);
			}
		}
		if (num4.HasValue)
		{
			int valueOrDefault = num4.GetValueOrDefault();
			if (valueOrDefault > 0 && num5.HasValue)
			{
				int valueOrDefault2 = num5.GetValueOrDefault();
				try
				{
					DateTime dateTime = new DateTime(now.Year, valueOrDefault, valueOrDefault2, num2, num3, 0);
					if (dateTime < now.AddDays(-180.0))
					{
						dateTime = dateTime.AddYears(1);
					}
					return dateTime;
				}
				catch (ArgumentOutOfRangeException)
				{
					return null;
				}
			}
		}
		DateTime dateTime2 = new DateTime(now.Year, now.Month, now.Day, num2, num3, 0);
		return (dateTime2 < now.AddMinutes(-1.0)) ? dateTime2.AddDays(1.0) : dateTime2;
	}

	public static string Line(string name, GeminiLimit l, DateTime nowLocal)
	{
		if (l == null)
		{
			return name + " —";
		}
		double? percent = l.Percent;
		string text = ((!percent.HasValue) ? "—" : ("%" + percent.GetValueOrDefault().ToString("0.#", CultureInfo.InvariantCulture)));
		DateTime? resetsAt = l.ResetsAt;
		object obj;
		if (resetsAt.HasValue)
		{
			DateTime valueOrDefault = resetsAt.GetValueOrDefault();
			obj = ((valueOrDefault.Date == nowLocal.Date) ? valueOrDefault.ToString("HH:mm", CultureInfo.InvariantCulture) : valueOrDefault.ToString("d MMM HH:mm", new CultureInfo("tr-TR")));
		}
		else
		{
			obj = null;
		}
		string text2 = (string)obj;
		if (text2 != null)
		{
			return $"{name} {text} · sıfırlanma {text2}";
		}
		return name + " " + text;
	}

	public static bool IsStale(GeminiUsageData d, DateTimeOffset now)
	{
		if (!(d == null))
		{
			return now - d.At > StaleAfter;
		}
		return true;
	}

	public static string NewSecret()
	{
		return Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
	}

	public static bool SecretMatches(string expected, string given)
	{
		if (!string.IsNullOrEmpty(expected) && given != null)
		{
			return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(given));
		}
		return false;
	}
}
