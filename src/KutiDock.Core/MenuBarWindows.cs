using System;
using System.Collections.Generic;
using System.Linq;

namespace KutiDock.Core;

public static class MenuBarWindows
{
	public static List<WindowGroup> PrepareGroups(IEnumerable<OpenWindow> windows)
	{
		return (from g in windows.Where((OpenWindow w) => w.Handle != 0L && (!string.IsNullOrWhiteSpace(w.AppName) || !string.IsNullOrWhiteSpace(w.Title))).ToList().GroupBy<OpenWindow, string>((OpenWindow w) => (!string.IsNullOrWhiteSpace(w.AppKey)) ? w.AppKey : w.AppName, StringComparer.OrdinalIgnoreCase)
				.Select(delegate(IGrouping<string, OpenWindow> g)
				{
					List<OpenWindow> list = (from w in g
						orderby w.Foreground descending, w.Minimized
						select w).ToList();
					string appName = (string.IsNullOrWhiteSpace(list[0].AppName) ? "Uygulama" : list[0].AppName.Trim());
					return new WindowGroup(g.Key, appName, list);
				})
			orderby g.Windows.Any((OpenWindow w) => w.Foreground) descending, g.Windows.All((OpenWindow w) => w.Minimized)
			select g).ThenBy<WindowGroup, string>((WindowGroup g) => g.AppName, StringComparer.CurrentCultureIgnoreCase).ToList();
	}

	public static List<OpenWindow> PrepareFlat(IEnumerable<OpenWindow> windows)
	{
		return (from w in windows
			where w.Handle != 0L && (!string.IsNullOrWhiteSpace(w.AppName) || !string.IsNullOrWhiteSpace(w.Title))
			orderby w.Foreground descending, w.Minimized
			select w).ToList();
	}
}
