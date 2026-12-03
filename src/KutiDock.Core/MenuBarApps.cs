using System;
using System.Collections.Generic;

namespace KutiDock.Core;

public static class MenuBarApps
{
	public const int DefaultMaxItems = 18;

	public static bool IsStartTarget(string? target)
	{
		if (string.IsNullOrWhiteSpace(target))
		{
			return false;
		}
		string text = target.Trim();
		if (!text.Equals("gravitone:start", StringComparison.OrdinalIgnoreCase))
		{
			return text.Equals("windock:start", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static List<MenuAppEntry> BuildList(IEnumerable<MenuAppEntry> pinned, IEnumerable<MenuAppEntry>? fallbackDefaults = null, IEnumerable<string>? runningTargets = null, int maxItems = 18)
	{
		int cap = Math.Max(1, maxItems);
		HashSet<string> runningSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (runningTargets != null)
		{
			foreach (string runningTarget in runningTargets)
			{
				if (!string.IsNullOrWhiteSpace(runningTarget))
				{
					runningSet.Add(NormalizeKey(runningTarget));
				}
			}
		}
		List<MenuAppEntry> result = new List<MenuAppEntry>();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (MenuAppEntry item2 in pinned)
		{
			TryAdd(item2);
		}
		if (result.Count == 0 && fallbackDefaults != null)
		{
			foreach (MenuAppEntry fallbackDefault in fallbackDefaults)
			{
				TryAdd(fallbackDefault);
			}
		}
		return result;
		void TryAdd(MenuAppEntry entry)
		{
			if (result.Count < cap && !string.IsNullOrWhiteSpace(entry.Target) && !IsStartTarget(entry.Target))
			{
				string text = entry.Target.Trim();
				string text2 = (string.IsNullOrWhiteSpace(entry.Name) ? DeriveName(text) : entry.Name.Trim());
				if (text2.Length == 0)
				{
					text2 = text;
				}
				string item = NormalizeKey(text);
				if (seen.Add(item))
				{
					bool running = entry.Running || runningSet.Contains(item);
					result.Add(entry with
					{
						Name = text2,
						Target = text,
						Running = running
					});
				}
			}
		}
	}

	private static string DeriveName(string target)
	{
		int num = Math.Max(target.LastIndexOf('\\'), target.LastIndexOf('/'));
		string text;
		if (num < 0)
		{
			text = target;
		}
		else
		{
			int num2 = num + 1;
			text = target.Substring(num2, target.Length - num2);
		}
		string text2 = text;
		int num3 = text2.LastIndexOf('.');
		if (num3 <= 0 || text2.Contains('!') || text2.Length - num3 > 5)
		{
			return text2;
		}
		return text2.Substring(0, num3);
	}

	private static string NormalizeKey(string target)
	{
		return target.Trim().Replace('/', '\\');
	}
}
