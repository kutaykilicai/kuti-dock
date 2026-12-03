using System;
using System.Collections.Generic;
using System.Linq;

namespace KutiDock.Core;

public static class TvStatus
{
	public const string ToolExe = "TvEkranGecis.exe";

	public static readonly int[] RecheckAfterClickMs = new int[3] { 700, 1800, 4000 };

	public static bool IsTvTool(string? target)
	{
		if (!string.IsNullOrWhiteSpace(target))
		{
			return FileName(target).Equals("TvEkranGecis.exe", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	private static string FileName(string path)
	{
		string text = path.Trim().Trim('"');
		int num = text.LastIndexOfAny(new char[2] { '\\', '/' });
		if (num < 0)
		{
			return text;
		}
		string text2 = text;
		int num2 = num + 1;
		return text2.Substring(num2, text2.Length - num2);
	}

	public static bool? IsOn(IEnumerable<TvPath> paths, TvHint hint)
	{
		List<TvPath> source = paths.Where((TvPath p) => !string.IsNullOrWhiteSpace(p.FriendlyName) || !string.IsNullOrWhiteSpace(p.DevicePath)).ToList();
		List<TvPath> list = new List<TvPath>();
		if (!string.IsNullOrWhiteSpace(hint.DevicePathContains))
		{
			list = source.Where((TvPath p) => p.DevicePath.Contains(hint.DevicePathContains, StringComparison.OrdinalIgnoreCase)).ToList();
		}
		if (list.Count == 0 && !string.IsNullOrWhiteSpace(hint.FriendlyName))
		{
			list = source.Where((TvPath p) => p.FriendlyName.Equals(hint.FriendlyName, StringComparison.OrdinalIgnoreCase)).ToList();
		}
		if (list.Count == 0)
		{
			List<TvPath> list2 = source.Where((TvPath p) => p.FriendlyName.Contains("TV", StringComparison.OrdinalIgnoreCase)).ToList();
			List<string> list3 = list2.Select(Identity).Distinct<string>(StringComparer.OrdinalIgnoreCase).ToList();
			if (list3.Count > 1)
			{
				list2 = list2.Where((TvPath p) => p.Hdmi).ToList();
				list3 = list2.Select(Identity).Distinct<string>(StringComparer.OrdinalIgnoreCase).ToList();
			}
			if (list3.Count == 1)
			{
				list = list2;
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		return list.Any((TvPath p) => p.Active);
	}

	private static string Identity(TvPath p)
	{
		if (!string.IsNullOrWhiteSpace(p.DevicePath))
		{
			return p.DevicePath;
		}
		return p.FriendlyName;
	}

	public static string Tooltip(bool? on)
	{
		if (on.HasValue)
		{
			if (on == true)
			{
				return "TV: Açık";
			}
			return "TV: Kapalı";
		}
		return "TV: Durum okunamadı";
	}

	public static string? Badge(bool? on)
	{
		if (on != false)
		{
			return null;
		}
		return "kapalı";
	}
}
