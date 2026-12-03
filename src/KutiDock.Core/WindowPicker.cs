using System;

namespace KutiDock.Core;

public static class WindowPicker
{
	private static readonly string[] Suffixes = new string[3] { " - Dosya Gezgini", " - Windows Gezgini", " - File Explorer" };

	public static AppClick Decide(int visibleWindows, bool oneIsInFront)
	{
		if (visibleWindows > 0)
		{
			if (visibleWindows <= 1)
			{
				if (!oneIsInFront)
				{
					return AppClick.Restore;
				}
				return AppClick.MinimizeFront;
			}
			return AppClick.Picker;
		}
		return AppClick.Launch;
	}

	public static string CardTitle(string? title)
	{
		string text = (title ?? "").Trim();
		string[] suffixes = Suffixes;
		foreach (string text2 in suffixes)
		{
			if (text.Length > text2.Length && text.EndsWith(text2, StringComparison.OrdinalIgnoreCase))
			{
				string text3 = text;
				int length = text2.Length;
				return text3.Substring(0, text3.Length - length).TrimEnd();
			}
		}
		return text;
	}

	public static string? Tooltip(int windows, string? firstTitle, string? name)
	{
		if (windows <= 1)
		{
			if (windows != 1)
			{
				return name;
			}
			return firstTitle;
		}
		return null;
	}
}
