using System;
using System.Collections.Generic;
using System.Linq;

namespace KutiDock.Core;

public static class OpenWindowList
{
	public static List<WindowGroup> Group(IEnumerable<OpenWindow> windows)
	{
		return (from g in windows.GroupBy<OpenWindow, string>((OpenWindow w) => w.AppKey, StringComparer.OrdinalIgnoreCase)
			select new WindowGroup(g.Key, g.First().AppName, g.ToList())).OrderBy<WindowGroup, string>((WindowGroup g) => g.AppName, StringComparer.CurrentCultureIgnoreCase).ToList();
	}

	public static string Label(OpenWindow w, int max = 56)
	{
		string text = (string.IsNullOrWhiteSpace(w.Title) ? w.AppName : w.Title.Trim());
		if (text.Length > max)
		{
			text = text.Substring(0, max - 1) + "…";
		}
		if (!w.Minimized)
		{
			return text;
		}
		return text + "  (küçültülmüş)";
	}
}
