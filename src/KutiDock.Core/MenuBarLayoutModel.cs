using System;
using System.Collections.Generic;

namespace KutiDock.Core;

public static class MenuBarLayoutModel
{
	public const int DefaultAppNameMaxChars = 28;

	public static IReadOnlyList<MenuBarSegmentSpec> LeftSegments(string? frontAppName, int openWindowCount, int? cpuPercent, int? ramPercent)
	{
		string text = TruncateAppName(frontAppName);
		int num = Math.Max(0, openWindowCount);
		string label = ((num > 0) ? $"Pencereler ({num})" : "Pencereler");
		string text2 = MenuBarStatsText.FormatPill(cpuPercent, ramPercent);
		return new _003C_003Ez__ReadOnlyArray<MenuBarSegmentSpec>(new MenuBarSegmentSpec[5]
		{
			new MenuBarSegmentSpec(MenuBarSegmentKind.Start, "Başlat", "Başlat menüsü"),
			new MenuBarSegmentSpec(MenuBarSegmentKind.FrontApp, text, "Öndeki uygulama: " + text),
			new MenuBarSegmentSpec(MenuBarSegmentKind.Apps, "Uygulamalar", "Sabitlenmiş ve sık uygulamalar", IsPillGrouped: true),
			new MenuBarSegmentSpec(MenuBarSegmentKind.Windows, label, $"Açık pencereler ({num})", IsPillGrouped: true),
			new MenuBarSegmentSpec(MenuBarSegmentKind.SystemStats, text2, "Sistem durumu: " + text2)
		});
	}

	public static string TruncateAppName(string? name, int maxChars = 28)
	{
		string text = (name ?? "").Trim();
		if (text.Length == 0)
		{
			return "Masaüstü";
		}
		if (maxChars >= 4 && text.Length > maxChars)
		{
			return text.Substring(0, maxChars - 1).TrimEnd() + "…";
		}
		return text;
	}
}
