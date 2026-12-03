using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace KutiDock.Core;

public static class CommandPalette
{
	public const string DefaultHotkey = "Alt+Space";

	public const string FallbackHotkey = "Ctrl+Space";

	public const int DebounceMs = 120;

	public const double WidthDip = 680.0;

	public const double CornerRadiusDip = 18.0;

	public static string NormalizeHotkey(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return "Alt+Space";
		}
		string text = value.Trim().Replace(" ", "");
		if (!text.Equals("Ctrl+Space", StringComparison.OrdinalIgnoreCase) && !text.Equals("Control+Space", StringComparison.OrdinalIgnoreCase))
		{
			return "Alt+Space";
		}
		return "Ctrl+Space";
	}

	public static PaletteQuery Parse(string? raw)
	{
		string text = raw ?? "";
		string text2 = text.TrimStart();
		if (text2.StartsWith('='))
		{
			string text3 = text2;
			return new PaletteQuery(PaletteMode.Calculator, text3.Substring(1, text3.Length - 1).Trim(), text);
		}
		if (text2.StartsWith('>'))
		{
			string text3 = text2;
			return new PaletteQuery(PaletteMode.RunCommand, text3.Substring(1, text3.Length - 1).Trim(), text);
		}
		if (text2.StartsWith('<'))
		{
			string text3 = text2;
			return new PaletteQuery(PaletteMode.SwitchWindow, text3.Substring(1, text3.Length - 1).Trim(), text);
		}
		return new PaletteQuery(PaletteMode.Search, text2.Trim(), text);
	}

	public static string GoogleSearchUrl(string query)
	{
		return "https://www.google.com/search?q=" + Uri.EscapeDataString(query.Trim());
	}

	public static List<PaletteItem> BuildCalculatorItems(string body)
	{
		Span<PaletteItem> span;
		int num;
		int num2;
		if (string.IsNullOrWhiteSpace(body))
		{
			num = 1;
			List<PaletteItem> list = new List<PaletteItem>(num);
			CollectionsMarshal.SetCount(list, num);
			span = CollectionsMarshal.AsSpan(list);
			num2 = 0;
			span[num2] = new PaletteItem(PaletteItemKind.Calculator, "Hesap makinesi", "İfade yazın (ör. (12 + 8) * sqrt(16) / pi)", "Desteklenenler: + - * / ^ %  ·  sin, cos, sqrt, pi", "", null, 0L, IsFile: false, Selectable: false);
			num2++;
			return list;
		}
		CalcResult calcResult = Calculator.Evaluate(body);
		if (!calcResult.Ok)
		{
			num2 = 1;
			List<PaletteItem> list2 = new List<PaletteItem>(num2);
			CollectionsMarshal.SetCount(list2, num2);
			span = CollectionsMarshal.AsSpan(list2);
			num = 0;
			span[num] = new PaletteItem(PaletteItemKind.Calculator, "Hesap makinesi", "Geçersiz ifade", calcResult.Error ?? body, "", null, 0L, IsFile: false, Selectable: false);
			num++;
			return list2;
		}
		num = 1;
		List<PaletteItem> list3 = new List<PaletteItem>(num);
		CollectionsMarshal.SetCount(list3, num);
		span = CollectionsMarshal.AsSpan(list3);
		num2 = 0;
		span[num2] = new PaletteItem(PaletteItemKind.Calculator, "Hesap makinesi", calcResult.Formatted, body + " = " + calcResult.Formatted + "  ·  Enter ile panoya kopyala", calcResult.Formatted, calcResult.Formatted, 0L);
		num2++;
		return list3;
	}

	public static List<PaletteItem> BuildCommandItems(string body)
	{
		int num2;
		Span<PaletteItem> span;
		int num;
		if (string.IsNullOrWhiteSpace(body))
		{
			num = 1;
			List<PaletteItem> list = new List<PaletteItem>(num);
			CollectionsMarshal.SetCount(list, num);
			span = CollectionsMarshal.AsSpan(list);
			num2 = 0;
			span[num2] = new PaletteItem(PaletteItemKind.Command, "Komut çalıştır", "Çalıştırılacak komut veya uygulama adı yazın", "Enter ile normal kullanıcı penceresi olarak başlatılır", "", null, 0L, IsFile: false, Selectable: false);
			num2++;
			return list;
		}
		num2 = 1;
		List<PaletteItem> list2 = new List<PaletteItem>(num2);
		CollectionsMarshal.SetCount(list2, num2);
		span = CollectionsMarshal.AsSpan(list2);
		num = 0;
		span[num] = new PaletteItem(PaletteItemKind.Command, "Komut çalıştır", body, "Normal pencerede başlat (Enter)", body, null, 0L);
		num++;
		return list2;
	}

	public static List<PaletteItem> BuildWindowItems(string body, IEnumerable<OpenWindow> windows, int max = 14)
	{
		List<OpenWindow> source = MenuBarWindows.PrepareFlat(windows);
		IEnumerable<(OpenWindow, int)> source2 = ((!string.IsNullOrWhiteSpace(body)) ? (from w in source
			select (Win: w, Score: Math.Max(WinSearch.Score(w.AppName, body), WinSearch.Score(w.Title, body))) into x
			where x.Score > 0
			orderby x.Score descending, x.Win.Foreground descending, x.Win.Minimized
			select x) : source.Select((OpenWindow w) => (Win: w, Score: 100)));
		List<PaletteItem> list = (from x in source2.Take(Math.Max(1, max))
			select new PaletteItem(PaletteItemKind.Window, "Açık pencereler", OpenWindowList.Label(x.Item1, 64), x.Item1.AppName + (x.Item1.Foreground ? " · Önde" : (x.Item1.Minimized ? " · Küçültülmüş" : "")), x.Item1.AppKey, null, x.Item1.Handle)).ToList();
		if (list.Count == 0)
		{
			list.Add(new PaletteItem(PaletteItemKind.Window, "Açık pencereler", "Eşleşen açık pencere yok", "", "", null, 0L, IsFile: false, Selectable: false));
		}
		return list;
	}

	public static List<PaletteItem> BuildSearchItems(string query, GroupedSearchResult grouped, bool includeInlineCalc = true)
	{
		List<PaletteItem> list = new List<PaletteItem>();
		if (string.IsNullOrWhiteSpace(query))
		{
			return list;
		}
		if (includeInlineCalc)
		{
			CalcResult calcResult = Calculator.TryEvaluateInline(query);
			if ((object)calcResult != null && calcResult.Ok)
			{
				list.Add(new PaletteItem(PaletteItemKind.Calculator, "Hesap makinesi", calcResult.Formatted, query + " = " + calcResult.Formatted + "  ·  Enter ile panoya kopyala", calcResult.Formatted, calcResult.Formatted, 0L));
			}
		}
		QuickHit bestMatch = grouped.BestMatch;
		if ((object)bestMatch != null)
		{
			list.Add(ToPaletteItem(bestMatch, "En iyi eşleşme", PaletteItemKind.BestMatch));
		}
		foreach (QuickHit app in grouped.Apps)
		{
			list.Add(ToPaletteItem(app, "Uygulamalar", PaletteItemKind.App));
		}
		foreach (QuickHit setting in grouped.Settings)
		{
			list.Add(ToPaletteItem(setting, "Ayarlar", PaletteItemKind.Setting));
		}
		foreach (QuickHit document in grouped.Documents)
		{
			list.Add(ToPaletteItem(document, "Belgeler", PaletteItemKind.File));
		}
		list.Add(BuildWebSearchItem(query));
		return list;
	}

	public static List<PaletteItem> BuildEverythingItems(string query, IEnumerable<QuickHit> apps, IEnumerable<QuickHit> settings, IEnumerable<SearchHit> everythingHits, bool includeInlineCalc = true)
	{
		List<PaletteItem> list = new List<PaletteItem>();
		if (string.IsNullOrWhiteSpace(query))
		{
			return list;
		}
		if (includeInlineCalc)
		{
			CalcResult calcResult = Calculator.TryEvaluateInline(query);
			if ((object)calcResult != null && calcResult.Ok)
			{
				list.Add(new PaletteItem(PaletteItemKind.Calculator, "Hesap makinesi", calcResult.Formatted, query + " = " + calcResult.Formatted + "  ·  Enter ile panoya kopyala", calcResult.Formatted, calcResult.Formatted, 0L));
			}
		}
		foreach (QuickHit item in apps.Take(4))
		{
			list.Add(ToPaletteItem(item, "Uygulamalar", PaletteItemKind.App));
		}
		foreach (QuickHit item2 in settings.Take(4))
		{
			list.Add(ToPaletteItem(item2, "Ayarlar", PaletteItemKind.Setting));
		}
		foreach (SearchHit item3 in everythingHits.Take(50))
		{
			list.Add(new PaletteItem(PaletteItemKind.File, "Everything", item3.Name, item3.Folder, item3.FullPath, null, 0L, IsFile: true));
		}
		list.Add(BuildWebSearchItem(query));
		return list;
	}

	public static PaletteItem BuildWebSearchItem(string query)
	{
		return new PaletteItem(PaletteItemKind.WebSearch, "Web", "Web'de ara: " + query.Trim(), "Varsayılan tarayıcıda Google araması aç", GoogleSearchUrl(query), null, 0L);
	}

	private static PaletteItem ToPaletteItem(QuickHit hit, string groupTitle, PaletteItemKind kind)
	{
		bool isFile = hit.Kind == HitKind.File || (hit.Kind == HitKind.App && File.Exists(hit.Target));
		return new PaletteItem(kind, groupTitle, hit.Name, hit.Detail, hit.Target, null, 0L, isFile);
	}

	public static int JumpGroup(IReadOnlyList<PaletteItem> items, int currentIndex, bool reverse = false)
	{
		List<int> list = new List<int>();
		for (int i = 0; i < items.Count; i++)
		{
			if (items[i].Selectable)
			{
				list.Add(i);
			}
		}
		if (list.Count == 0)
		{
			return -1;
		}
		List<(string, int)> list2 = new List<(string, int)>();
		string b = null;
		foreach (int item in list)
		{
			string groupTitle = items[item].GroupTitle;
			if (!string.Equals(groupTitle, b, StringComparison.Ordinal))
			{
				list2.Add((groupTitle, item));
				b = groupTitle;
			}
		}
		if (list2.Count == 0)
		{
			return -1;
		}
		if (currentIndex < 0 || currentIndex >= items.Count || !items[currentIndex].Selectable)
		{
			return list2[0].Item2;
		}
		string currentGroup = items[currentIndex].GroupTitle;
		int num = list2.FindIndex(((string Group, int FirstIndex) g) => string.Equals(g.Group, currentGroup, StringComparison.Ordinal));
		if (num < 0)
		{
			return list2[0].Item2;
		}
		int index = (reverse ? ((num - 1 + list2.Count) % list2.Count) : ((num + 1) % list2.Count));
		return list2[index].Item2;
	}
}
