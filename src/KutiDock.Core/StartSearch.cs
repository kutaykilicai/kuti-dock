using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KutiDock.Core;

public static class StartSearch
{
	private static readonly string[] NoiseSegments = new string[4] { "\\$recycle.bin\\", "\\windowsapps\\", "\\system volume information\\", "\\appdata\\local\\temp\\" };

	private static readonly string[] AppExtensions = new string[3] { ".lnk", ".exe", ".appref-ms" };

	public static bool ShowAsFile(string? path, IEnumerable<string> startMenuRoots)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return false;
		}
		string text = path.Replace('/', '\\');
		string text2 = text.ToLowerInvariant();
		if (NoiseSegments.Any(text2.Contains))
		{
			return false;
		}
		if (text2.EndsWith("\\desktop.ini"))
		{
			return false;
		}
		foreach (string startMenuRoot in startMenuRoots)
		{
			if (!string.IsNullOrWhiteSpace(startMenuRoot))
			{
				string value = startMenuRoot.Replace('/', '\\').TrimEnd('\\') + "\\";
				if (text.StartsWith(value, StringComparison.OrdinalIgnoreCase))
				{
					return false;
				}
			}
		}
		return true;
	}

	public static List<QuickHit> AppendSecondary(IReadOnlyList<QuickHit> primary, IEnumerable<QuickHit> secondary, int take)
	{
		HashSet<string> hashSet = new HashSet<string>(primary.Select((QuickHit h) => Norm(h.Target)), StringComparer.OrdinalIgnoreCase);
		List<QuickHit> list = primary.Take(take).ToList();
		foreach (QuickHit item in secondary)
		{
			if (list.Count >= take)
			{
				break;
			}
			if (hashSet.Add(Norm(item.Target)))
			{
				list.Add(item);
			}
		}
		return list;
	}

	private static string Norm(string? p)
	{
		return (p ?? "").Replace('/', '\\').TrimEnd('\\');
	}

	public static string ToFilePath(string? urlOrPath)
	{
		if (string.IsNullOrEmpty(urlOrPath))
		{
			return "";
		}
		string text = urlOrPath;
		if (text.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
		{
			string text2 = text;
			text = text2.Substring(5, text2.Length - 5);
			string text3;
			if (!text.StartsWith("//") || text.StartsWith("///") || (text.Length > 3 && text[3] == ':'))
			{
				text3 = text.TrimStart('/');
			}
			else
			{
				text2 = text;
				text3 = "\\\\" + text2.Substring(2, text2.Length - 2);
			}
			text = text3;
		}
		text = text.Replace('/', '\\');
		if (text.Contains('%'))
		{
			try
			{
				string text4 = Uri.UnescapeDataString(text);
				if (text4 != text)
				{
					return text4;
				}
			}
			catch (Exception)
			{
			}
		}
		return text;
	}

	public static bool IsAppFile(string? path)
	{
		if (!string.IsNullOrEmpty(path))
		{
			return AppExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());
		}
		return false;
	}

	public static string AppDisplayName(string? nameOrPath)
	{
		string fileName = Path.GetFileName(nameOrPath ?? "");
		if (!IsAppFile(fileName))
		{
			return fileName;
		}
		return Path.GetFileNameWithoutExtension(fileName);
	}

	public static List<(string Name, string Target)> DistinctApps(IEnumerable<(string Name, string Target)> apps)
	{
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		return apps.Where<(string, string)>(((string Name, string Target) a) => !string.IsNullOrWhiteSpace(a.Name) && seen.Add(a.Name.Trim())).ToList();
	}
}
