using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace KutiDock.Core;

public static class AgyUsage
{
	public static readonly TimeSpan StaleAfter = TimeSpan.FromHours(6.0);

	public static readonly TimeSpan CliRefreshInterval = TimeSpan.FromMinutes(10.0);

	public const string CacheFileName = "agy-usage.json";

	private static readonly string[] TrDays = new string[7] { "Paz", "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt" };

	public static string DefaultCachePath(string? localAppData = null)
	{
		return Path.Combine(string.IsNullOrWhiteSpace(localAppData) ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) : localAppData, "KutiDock", "agy-usage.json");
	}

	public static AgyUsageReport? Parse(string? json, DateTimeOffset fetchedAtUtc)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return null;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind != JsonValueKind.Object)
			{
				return null;
			}
			if (!rootElement.TryGetProperty("status", out var value) || !string.Equals(value.GetString(), "SUCCESS", StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			if (!rootElement.TryGetProperty("command", out var value2) || value2.ValueKind != JsonValueKind.Object)
			{
				return null;
			}
			if (!value2.TryGetProperty("data", out var value3) || value3.ValueKind != JsonValueKind.Object)
			{
				return null;
			}
			if (!value3.TryGetProperty("groups", out var value4) || value4.ValueKind != JsonValueKind.Array)
			{
				return null;
			}
			string text = null;
			AgyQuotaBucket agyQuotaBucket = null;
			AgyQuotaBucket agyQuotaBucket2 = null;
			List<(string, AgyQuotaBucket, AgyQuotaBucket)> list = new List<(string, AgyQuotaBucket, AgyQuotaBucket)>();
			foreach (JsonElement item2 in value4.EnumerateArray())
			{
				if (item2.ValueKind != JsonValueKind.Object)
				{
					continue;
				}
				JsonElement value5;
				string item = ((item2.TryGetProperty("name", out value5) && value5.ValueKind == JsonValueKind.String) ? (value5.GetString() ?? "") : "");
				if (!item2.TryGetProperty("buckets", out var value6) || value6.ValueKind != JsonValueKind.Array)
				{
					continue;
				}
				AgyQuotaBucket agyQuotaBucket3 = null;
				AgyQuotaBucket agyQuotaBucket4 = null;
				foreach (JsonElement item3 in value6.EnumerateArray())
				{
					if (item3.ValueKind != JsonValueKind.Object)
					{
						continue;
					}
					JsonElement value7;
					string id = ((item3.TryGetProperty("id", out value7) && value7.ValueKind == JsonValueKind.String) ? (value7.GetString() ?? "") : "");
					JsonElement value8;
					string window = ((item3.TryGetProperty("window", out value8) && value8.ValueKind == JsonValueKind.String) ? (value8.GetString() ?? "") : "");
					if (!item3.TryGetProperty("remaining_fraction", out var value9) || !value9.TryGetDouble(out var value10) || double.IsNaN(value10) || double.IsInfinity(value10))
					{
						continue;
					}
					value10 = Math.Clamp(value10, 0.0, 1.0);
					DateTimeOffset? resetTime = null;
					if (item3.TryGetProperty("reset_time", out var value11) && value11.ValueKind == JsonValueKind.String)
					{
						string text2 = value11.GetString();
						if (!string.IsNullOrWhiteSpace(text2) && DateTimeOffset.TryParse(text2, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var result))
						{
							resetTime = result;
						}
					}
					AgyQuotaBucket agyQuotaBucket5 = new AgyQuotaBucket(id, window, value10, resetTime);
					if (IsFiveHourBucket(agyQuotaBucket5))
					{
						if ((object)agyQuotaBucket3 == null || agyQuotaBucket5.RemainingFraction < agyQuotaBucket3.RemainingFraction)
						{
							agyQuotaBucket3 = agyQuotaBucket5;
						}
					}
					else if (IsWeeklyBucket(agyQuotaBucket5) && ((object)agyQuotaBucket4 == null || agyQuotaBucket5.RemainingFraction < agyQuotaBucket4.RemainingFraction))
					{
						agyQuotaBucket4 = agyQuotaBucket5;
					}
				}
				if ((object)agyQuotaBucket3 != null || (object)agyQuotaBucket4 != null)
				{
					list.Add((item, agyQuotaBucket3, agyQuotaBucket4));
				}
			}
			if (list.Count == 0)
			{
				return null;
			}
			(string, AgyQuotaBucket, AgyQuotaBucket) tuple = list[0];
			foreach (var item4 in list)
			{
				if (item4.Item1.Contains("gemini", StringComparison.OrdinalIgnoreCase))
				{
					tuple = item4;
					break;
				}
			}
			object obj;
			if (!string.IsNullOrWhiteSpace(tuple.Item1))
			{
				(obj, _, _) = tuple;
			}
			else
			{
				obj = "Antigravity";
			}
			text = (string)obj;
			agyQuotaBucket = tuple.Item2;
			agyQuotaBucket2 = tuple.Item3;
			if ((object)agyQuotaBucket == null)
			{
				foreach (var item5 in list)
				{
					if ((object)item5.Item2 != null)
					{
						agyQuotaBucket = item5.Item2;
						break;
					}
				}
			}
			if ((object)agyQuotaBucket2 == null)
			{
				foreach (var item6 in list)
				{
					if ((object)item6.Item3 != null)
					{
						agyQuotaBucket2 = item6.Item3;
						break;
					}
				}
			}
			if ((object)agyQuotaBucket == null && (object)agyQuotaBucket2 == null)
			{
				return null;
			}
			return new AgyUsageReport(text, agyQuotaBucket, agyQuotaBucket2, fetchedAtUtc);
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static bool IsFiveHourBucket(AgyQuotaBucket b)
	{
		if (!b.Window.Equals("5h", StringComparison.OrdinalIgnoreCase) && !b.Window.Equals("5_hour", StringComparison.OrdinalIgnoreCase))
		{
			return b.Id.EndsWith("-5h", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static bool IsWeeklyBucket(AgyQuotaBucket b)
	{
		if (!b.Window.Equals("weekly", StringComparison.OrdinalIgnoreCase) && !b.Window.Equals("7d", StringComparison.OrdinalIgnoreCase))
		{
			return b.Id.EndsWith("-weekly", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static string? FormatPill(AgyUsageReport? report, DateTimeOffset now)
	{
		if ((object)report == null || !report.HasData)
		{
			return null;
		}
		AgyQuotaBucket fiveHour = report.FiveHour;
		if ((object)fiveHour != null)
		{
			if (!fiveHour.IsResetPassed(now))
			{
				return $"AG %{fiveHour.RemainingPercent}";
			}
			return "AG yenilendi?";
		}
		AgyQuotaBucket weekly = report.Weekly;
		if ((object)weekly != null)
		{
			return $"AG %{weekly.RemainingPercent}";
		}
		return null;
	}

	public static string FormatBucketValue(AgyQuotaBucket? bucket, bool isFiveHour, DateTimeOffset now)
	{
		if ((object)bucket == null)
		{
			return "—";
		}
		if (!isFiveHour || !bucket.IsResetPassed(now))
		{
			return $"%{bucket.RemainingPercent}";
		}
		return "yenilendi?";
	}

	public static string FormatResetTime(DateTimeOffset? resetTime, DateTimeOffset now, TimeZoneInfo? localTimeZone = null)
	{
		if (resetTime.HasValue)
		{
			DateTimeOffset valueOrDefault = resetTime.GetValueOrDefault();
			TimeZoneInfo destinationTimeZone = localTimeZone ?? TimeZoneInfo.Local;
			DateTimeOffset dateTimeOffset = TimeZoneInfo.ConvertTime(valueOrDefault, destinationTimeZone);
			DateTimeOffset dateTimeOffset2 = TimeZoneInfo.ConvertTime(now, destinationTimeZone);
			if (dateTimeOffset.Date == dateTimeOffset2.Date)
			{
				return dateTimeOffset.ToString("HH:mm", CultureInfo.InvariantCulture);
			}
			return TrDays[(int)dateTimeOffset.DayOfWeek] + " " + dateTimeOffset.ToString("HH:mm", CultureInfo.InvariantCulture);
		}
		return "";
	}

	public static string FormatTooltip(AgyUsageReport? report, DateTimeOffset now, TimeZoneInfo? localTimeZone = null)
	{
		if ((object)report == null || !report.HasData)
		{
			return "Antigravity: veri yok";
		}
		List<string> list = new List<string> { report.GroupName };
		AgyQuotaBucket fiveHour = report.FiveHour;
		if ((object)fiveHour != null)
		{
			string text = FormatBucketValue(fiveHour, isFiveHour: true, now);
			string text2 = FormatResetTime(fiveHour.ResetTime, now, localTimeZone);
			list.Add(string.IsNullOrEmpty(text2) ? ("5 saatlik: " + text) : ("5 saatlik: " + text + " · " + text2));
		}
		AgyQuotaBucket weekly = report.Weekly;
		if ((object)weekly != null)
		{
			string text3 = FormatBucketValue(weekly, isFiveHour: false, now);
			string text4 = FormatResetTime(weekly.ResetTime, now, localTimeZone);
			list.Add(string.IsNullOrEmpty(text4) ? ("Haftalık: " + text3) : ("Haftalık: " + text3 + " · " + text4));
		}
		if (report.IsStale(now))
		{
			list.Add("Durum: eski (>6 saat)");
		}
		return string.Join("\n", list);
	}

	public static bool ShouldRunCli(bool cliAvailable, bool controlCenterOpen, bool pillVisible, bool paused, DateTimeOffset nowUtc, DateTimeOffset lastAttemptUtc)
	{
		if (!cliAvailable || paused)
		{
			return false;
		}
		if (!controlCenterOpen && !pillVisible)
		{
			return false;
		}
		if (lastAttemptUtc == DateTimeOffset.MinValue)
		{
			return true;
		}
		if (nowUtc < lastAttemptUtc)
		{
			return false;
		}
		return nowUtc - lastAttemptUtc >= CliRefreshInterval;
	}
}
