using System;
using System.Collections.Generic;
using System.Linq;

namespace KutiDock.Core;

public static class FolderSizes
{
	public static List<FolderEntry> Aggregate(string root, IEnumerable<(string Folder, string Name, long Size)> files, int top = 30)
	{
		string r = root.TrimEnd('\\') + "\\";
		Dictionary<string, (long, int, bool)> dictionary = new Dictionary<string, (long, int, bool)>(StringComparer.OrdinalIgnoreCase);
		foreach (var (text, text2, num) in files)
		{
			if (num <= 0)
			{
				continue;
			}
			string text3 = text.TrimEnd('\\') + "\\";
			string key;
			bool item;
			if (text3.Equals(r, StringComparison.OrdinalIgnoreCase))
			{
				key = text2;
				item = false;
			}
			else
			{
				if (!text3.StartsWith(r, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				string text4 = text3;
				int length = r.Length;
				string text5 = text4.Substring(length, text4.Length - length);
				key = text5.Substring(0, text5.IndexOf('\\'));
				item = true;
			}
			dictionary.TryGetValue(key, out var value);
			dictionary[key] = (value.Item1 + num, value.Item2 + 1, item);
		}
		return (from kv in dictionary
			select new FolderEntry(kv.Key, r + kv.Key, kv.Value.Item1, kv.Value.Item3, kv.Value.Item2) into e
			orderby e.Bytes descending
			select e).Take(top).ToList();
	}

	public static string Query(string root, long minBytes)
	{
		return "file: \"" + root.TrimEnd('\\') + "\\\"" + ((minBytes > 0) ? $" size:>{minBytes}" : "");
	}

	public static string? Parent(string path)
	{
		string text = path.TrimEnd('\\');
		int num = text.LastIndexOf('\\');
		if (num >= 0)
		{
			if (num != 2 || text[1] != ':')
			{
				return text.Substring(0, num);
			}
			return text.Substring(0, 3);
		}
		return null;
	}
}
