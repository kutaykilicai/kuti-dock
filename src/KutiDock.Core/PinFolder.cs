using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KutiDock.Core;

public sealed class PinFolder
{
	public static readonly string[] Patterns = new string[2] { "*.lnk", "*.url" };

	private readonly string _dir;

	private readonly string _removedDir;

	private readonly Func<string, DateTime> _getTime;

	private readonly Action<string, DateTime> _setTime;

	public string Dir => _dir;

	public PinFolder(string dir, string removedDir, Func<string, DateTime>? getTime = null, Action<string, DateTime>? setTime = null)
	{
		_dir = dir;
		_removedDir = removedDir;
		_getTime = getTime ?? new Func<string, DateTime>(File.GetCreationTimeUtc);
		_setTime = setTime ?? new Action<string, DateTime>(File.SetCreationTimeUtc);
	}

	public List<string> Ordered()
	{
		if (!Directory.Exists(_dir))
		{
			return new List<string>();
		}
		return (from f in Patterns.SelectMany((string p) => Directory.GetFiles(_dir, p))
			orderby _getTime(f)
			select f).ThenBy<string, string>((string f) => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase).ToList();
	}

	public static bool CanPin(string? path)
	{
		if (string.IsNullOrEmpty(path))
		{
			return false;
		}
		if (Directory.Exists(path))
		{
			return true;
		}
		if (!File.Exists(path))
		{
			return false;
		}
		string extension = Path.GetExtension(path);
		if (!extension.Equals(".exe", StringComparison.OrdinalIgnoreCase) && !extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase))
		{
			return extension.Equals(".url", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public string FreePath(string name, string ext)
	{
		char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
		foreach (char oldChar in invalidFileNameChars)
		{
			name = name.Replace(oldChar, '_');
		}
		name = name.Trim();
		if (name.Length == 0)
		{
			name = "Uygulama";
		}
		string text = Path.Combine(_dir, name + ext);
		int num = 2;
		while (File.Exists(text))
		{
			text = Path.Combine(_dir, $"{name} ({num}){ext}");
			num++;
		}
		return text;
	}

	public string AddCopy(string source, int index)
	{
		Directory.CreateDirectory(_dir);
		string text = FreePath(Path.GetFileNameWithoutExtension(source), Path.GetExtension(source).ToLowerInvariant());
		File.Copy(source, text);
		Place(text, index);
		return text;
	}

	public string? AddNew(string name, Action<string> write, int index)
	{
		Directory.CreateDirectory(_dir);
		string text = FreePath(name, ".lnk");
		write(text);
		if (!File.Exists(text))
		{
			return null;
		}
		Place(text, index);
		return text;
	}

	public string? Remove(string path)
	{
		if (!File.Exists(path))
		{
			return null;
		}
		Directory.CreateDirectory(_removedDir);
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
		string text = Path.Combine(_removedDir, $"{fileNameWithoutExtension} {DateTime.Now:yyyyMMdd-HHmmss}{Path.GetExtension(path)}");
		int num = 2;
		while (File.Exists(text))
		{
			text = Path.Combine(_removedDir, $"{fileNameWithoutExtension} {DateTime.Now:yyyyMMdd-HHmmss} ({num}){Path.GetExtension(path)}");
			num++;
		}
		File.Move(path, text);
		return text;
	}

	public void Move(string path, int index)
	{
		Place(path, index);
	}

	private void Place(string path, int index)
	{
		List<string> list = Ordered();
		list.RemoveAll((string p) => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
		list.Insert(Math.Clamp(index, 0, list.Count), path);
		List<DateTime> list2 = Times(list.Select(_getTime).ToList());
		for (int num = 0; num < list.Count; num++)
		{
			if (_getTime(list[num]) != list2[num])
			{
				_setTime(list[num], list2[num]);
			}
		}
	}

	public static List<DateTime> Times(IReadOnlyList<DateTime> current)
	{
		bool flag = true;
		for (int i = 1; i < current.Count; i++)
		{
			if (current[i] <= current[i - 1])
			{
				flag = false;
				break;
			}
		}
		if (flag)
		{
			return current.ToList();
		}
		DateTime start = ((current.Count == 0) ? DateTime.UtcNow : current.Min());
		return (from num in Enumerable.Range(0, current.Count)
			select start.AddSeconds(num)).ToList();
	}

	public static int InsertIndex(IReadOnlyList<(double Start, double Size)> slots, double pos)
	{
		for (int i = 0; i < slots.Count; i++)
		{
			if (pos < slots[i].Start + slots[i].Size / 2.0)
			{
				return i;
			}
		}
		return slots.Count;
	}

	public static int MoveTarget(int from, int gap)
	{
		if (gap <= from)
		{
			return gap;
		}
		return gap - 1;
	}

	public static string? FindShortcut(string key, IEnumerable<string> shortcuts, Func<string, string?> keyOf)
	{
		foreach (string shortcut in shortcuts)
		{
			string a;
			try
			{
				a = keyOf(shortcut);
			}
			catch (Exception)
			{
				continue;
			}
			if (AppGrouping.SameKey(a, key))
			{
				return shortcut;
			}
		}
		return null;
	}

	public static IEnumerable<string> Shortcuts(IEnumerable<string> roots)
	{
		EnumerationOptions opts = new EnumerationOptions
		{
			RecurseSubdirectories = true,
			IgnoreInaccessible = true
		};
		foreach (string root in roots)
		{
			if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
			{
				continue;
			}
			IEnumerable<string> enumerable;
			try
			{
				enumerable = Directory.EnumerateFiles(root, "*.lnk", opts).ToList();
			}
			catch (Exception)
			{
				continue;
			}
			foreach (string item in enumerable)
			{
				yield return item;
			}
		}
	}
}
