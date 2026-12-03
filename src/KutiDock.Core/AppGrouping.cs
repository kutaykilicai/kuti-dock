using System;
using System.Collections.Generic;
using System.Linq;

namespace KutiDock.Core;

public static class AppGrouping
{
	public static string? CrxId(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		string[] array = new string[2] { "_crx_", "--app-id=" };
		foreach (string text2 in array)
		{
			int num = text.IndexOf(text2, StringComparison.OrdinalIgnoreCase);
			if (num >= 0)
			{
				int num2 = num + text2.Length;
				int j;
				for (j = num2; j < text.Length && char.IsLetterOrDigit(text[j]); j++)
				{
				}
				if (j - num2 >= 16)
				{
					int num3 = num2;
					return text.Substring(num3, j - num3).ToLowerInvariant();
				}
			}
		}
		return null;
	}

	public static string WindowKey(string exePath, string? windowAumid, bool packaged)
	{
		string text = CrxId(windowAumid);
		if (text != null)
		{
			return "crx:" + text;
		}
		if (packaged && !string.IsNullOrEmpty(windowAumid))
		{
			return "aumid:" + windowAumid.ToLowerInvariant();
		}
		return exePath.ToLowerInvariant();
	}

	public static string PinnedKey(string lnkPath, string? target, string? arguments, string? linkAumid, string? appsFolderAumid = null)
	{
		string text = CrxId(arguments) ?? CrxId(linkAumid) ?? CrxId(appsFolderAumid);
		if (text == null)
		{
			if (target != null || string.IsNullOrEmpty(appsFolderAumid))
			{
				return (target ?? lnkPath).ToLowerInvariant();
			}
			return "aumid:" + appsFolderAumid.ToLowerInvariant();
		}
		return "crx:" + text;
	}

	public static bool SameCrx(string? a, string? b)
	{
		if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b))
		{
			return false;
		}
		a = a.ToLowerInvariant();
		b = b.ToLowerInvariant();
		if (a == b)
		{
			return true;
		}
		string text3;
		string text4;
		if (a.Length >= b.Length)
		{
			string? text = b;
			string text2 = a;
			text3 = text2;
			text4 = text;
		}
		else
		{
			string? text5 = a;
			string text2 = b;
			text3 = text2;
			text4 = text5;
		}
		if (text4.Length < 16 || text4.Length == text3.Length)
		{
			return false;
		}
		for (int i = 4; i <= text4.Length - 4; i++)
		{
			if (text3.StartsWith(text4.Substring(0, i), StringComparison.Ordinal))
			{
				string text6 = text3;
				string text2 = text4;
				int num = i;
				if (text6.EndsWith(text2.Substring(num, text2.Length - num), StringComparison.Ordinal))
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool SameKey(string? a, string? b)
	{
		if (a == null || b == null)
		{
			return false;
		}
		if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (a.StartsWith("crx:", StringComparison.OrdinalIgnoreCase) && b.StartsWith("crx:", StringComparison.OrdinalIgnoreCase))
		{
			string text = a;
			string a2 = text.Substring(4, text.Length - 4);
			text = b;
			return SameCrx(a2, text.Substring(4, text.Length - 4));
		}
		return false;
	}

	public static string Resolve(string windowKey, string? title, bool chromium, IEnumerable<(string Key, string Name)> pinned)
	{
		IList<(string, string)> list = (pinned as IList<(string, string)>) ?? pinned.ToList();
		if (windowKey.StartsWith("crx:", StringComparison.Ordinal))
		{
			foreach (var item in list)
			{
				if (SameKey(item.Item1, windowKey))
				{
					return item.Item1;
				}
			}
		}
		if (chromium && !string.IsNullOrWhiteSpace(title))
		{
			foreach (var item2 in list)
			{
				if (item2.Item1.StartsWith("crx:", StringComparison.Ordinal) && string.Equals(item2.Item2, title.Trim(), StringComparison.OrdinalIgnoreCase))
				{
					return item2.Item1;
				}
			}
		}
		foreach (var item3 in list)
		{
			if (SameKey(item3.Item1, windowKey))
			{
				return item3.Item1;
			}
		}
		return windowKey;
	}
}
