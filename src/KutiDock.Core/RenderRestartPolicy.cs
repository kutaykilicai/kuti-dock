using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace KutiDock.Core;

public static class RenderRestartPolicy
{
	public const int UceRenderThreadFailure = -2003303418;

	public const int DxgiDeviceRemoved = -2005270523;

	public const int DxgiDeviceReset = -2005270521;

	public static readonly TimeSpan MinGap = TimeSpan.FromMinutes(2.0);

	public static readonly TimeSpan Window = TimeSpan.FromHours(1.0);

	public const int MaxPerHour = 3;

	public static bool IsRenderFailure(int hresult)
	{
		if (hresult != -2003303418 && hresult != -2005270523)
		{
			return hresult == -2005270521;
		}
		return true;
	}

	public static bool IsRenderFailure(Exception? ex)
	{
		for (Exception ex2 = ex; ex2 != null; ex2 = ex2.InnerException)
		{
			if (IsRenderFailure(ex2.HResult))
			{
				return true;
			}
		}
		return false;
	}

	public static IReadOnlyList<DateTime> Parse(string? json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return Array.Empty<DateTime>();
		}
		try
		{
			string[] array = JsonSerializer.Deserialize<string[]>(json);
			if (array == null)
			{
				return Array.Empty<DateTime>();
			}
			List<DateTime> list = new List<DateTime>();
			string[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				if (DateTime.TryParse(array2[i], null, DateTimeStyles.RoundtripKind, out var result))
				{
					list.Add((result.Kind == DateTimeKind.Unspecified) ? DateTime.SpecifyKind(result, DateTimeKind.Utc) : result.ToUniversalTime());
				}
			}
			return list;
		}
		catch (JsonException)
		{
			return Array.Empty<DateTime>();
		}
	}

	public static string Serialize(IReadOnlyList<DateTime> times)
	{
		return JsonSerializer.Serialize(times.Select((DateTime t) => t.ToUniversalTime().ToString("o")).ToArray());
	}

	public static List<DateTime> Prune(IEnumerable<DateTime> previous, DateTime nowUtc)
	{
		return (from t in previous
			select t.ToUniversalTime() into t
			where nowUtc - t < Window
			select t).ToList();
	}

	public static bool ShouldRestart(IEnumerable<DateTime> previous, DateTime nowUtc)
	{
		List<DateTime> list = Prune(previous, nowUtc);
		if (list.Count >= 3)
		{
			return false;
		}
		if (list.Count > 0 && nowUtc - list.Max() < MinGap)
		{
			return false;
		}
		return true;
	}

	public static List<DateTime> Record(IEnumerable<DateTime> previous, DateTime nowUtc)
	{
		List<DateTime> list = Prune(previous, nowUtc);
		list.Add(nowUtc.ToUniversalTime());
		return list;
	}
}
