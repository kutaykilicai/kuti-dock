using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace KutiDock.Core;

public static class WinSearch
{
	public static readonly (string Name, string Uri)[] SettingsPages = new(string, string)[30]
	{
		("Ekran", "ms-settings:display"),
		("Ses", "ms-settings:sound"),
		("Bluetooth ve cihazlar", "ms-settings:bluetooth"),
		("Wi-Fi", "ms-settings:network-wifi"),
		("Ağ ve İnternet", "ms-settings:network"),
		("VPN", "ms-settings:network-vpn"),
		("Bildirimler", "ms-settings:notifications"),
		("Güç ve pil", "ms-settings:powersleep"),
		("Depolama", "ms-settings:storagesense"),
		("Uygulamalar", "ms-settings:appsfeatures"),
		("Varsayılan uygulamalar", "ms-settings:defaultapps"),
		("Başlangıç uygulamaları", "ms-settings:startupapps"),
		("Windows Update", "ms-settings:windowsupdate"),
		("Kişiselleştirme", "ms-settings:personalization"),
		("Arka plan", "ms-settings:personalization-background"),
		("Renkler", "ms-settings:colors"),
		("Görev çubuğu", "ms-settings:taskbar"),
		("Fare", "ms-settings:mousetouchpad"),
		("Klavye", "ms-settings:keyboard"),
		("Yazıcılar", "ms-settings:printers"),
		("Hesaplar", "ms-settings:yourinfo"),
		("Tarih ve saat", "ms-settings:dateandtime"),
		("Dil ve bölge", "ms-settings:regionlanguage"),
		("Oyun modu", "ms-settings:gaming-gamemode"),
		("Gizlilik ve güvenlik", "ms-settings:privacy"),
		("Windows Güvenliği", "windowsdefender:"),
		("Sistem hakkında", "ms-settings:about"),
		("Odak", "ms-settings:quiethours"),
		("Pano", "ms-settings:clipboard"),
		("Gece ışığı", "ms-settings:nightlight")
	};

	public static readonly (string Name, string Target)[] ControlPanelItems = new(string, string)[11]
	{
		("Denetim Masası", "control.exe"),
		("Programlar ve Özellikler", "appwiz.cpl"),
		("Ağ Bağlantıları", "ncpa.cpl"),
		("Aygıt Yöneticisi", "devmgmt.msc"),
		("Ses (klasik)", "mmsys.cpl"),
		("Güç Seçenekleri", "powercfg.cpl"),
		("Sistem Özellikleri", "sysdm.cpl"),
		("Disk Yönetimi", "diskmgmt.msc"),
		("Görev Yöneticisi", "taskmgr.exe"),
		("Hizmetler", "services.msc"),
		("Kullanıcı Hesapları", "control.exe /name Microsoft.UserAccounts")
	};

	private static readonly char[] WordSeparators = new char[7] { ' ', '-', '_', '.', '(', ')', '&' };

	public static readonly string[] ExcludedSegments = new string[17]
	{
		"appdata", ".grok", "tools", "dist", "node_modules", ".git", "$recycle.bin", "windows", "program files", "program files (x86)",
		"programdata", "system volume information", "bin", "obj", ".vs", ".nuget", ".cache"
	};

	public const int MaxPerGroup = 4;

	public static readonly string[] AllowedDocumentKinds = new string[5] { "document", "picture", "music", "video", "folder" };

	public static readonly string[] ExcludedDocumentPathSegments = new string[27]
	{
		"appdata", "winsxs", "windows", "program files", "program files (x86)", "programdata", "windowsapps", "node_modules", ".git", ".hg",
		".svn", "extracted", "$recycle.bin", "system volume information", "bin", "obj", ".vs", ".vscode", ".idea", ".nuget",
		".cache", "packages", "target", "dist", "__pycache__", ".venv", "venv"
	};

	public static readonly string[] ExcludedDocumentExtensions = new string[123]
	{
		".h", ".hpp", ".hh", ".hxx", ".inl", ".c", ".cc", ".cpp", ".cxx", ".cs",
		".csx", ".vb", ".fs", ".fsx", ".js", ".jsx", ".mjs", ".cjs", ".ts", ".tsx",
		".py", ".pyw", ".pyc", ".pyd", ".pyo", ".java", ".class", ".jar", ".kt", ".kts",
		".go", ".rs", ".rb", ".php", ".swift", ".m", ".mm", ".lua", ".sh", ".bash",
		".ps1", ".psm1", ".bat", ".cmd", ".vbs", ".json", ".jsonc", ".jsonl", ".xml", ".xaml",
		".xsd", ".xslt", ".xsl", ".yaml", ".yml", ".toml", ".ini", ".cfg", ".conf", ".env",
		".properties", ".plist", ".css", ".scss", ".sass", ".less", ".map", ".sql", ".db", ".sqlite",
		".sqlite3", ".mdb", ".dll", ".exe", ".sys", ".drv", ".ocx", ".cpl", ".scr", ".msi",
		".msix", ".appx", ".cab", ".pdb", ".obj", ".o", ".a", ".lib", ".exp", ".ilk",
		".pch", ".ipch", ".res", ".tlb", ".winmd", ".csproj", ".vbproj", ".fsproj", ".vcxproj", ".sln",
		".props", ".targets", ".nuspec", ".nupkg", ".lock", ".log", ".tmp", ".temp", ".bak", ".old",
		".cache", ".dmp", ".etl", ".dat", ".reg", ".manifest", ".cat", ".inf", ".pnf", ".mui",
		".lnk", ".url", ".desktop"
	};

	private static readonly HashSet<string> AllowedKindsSet = new HashSet<string>(AllowedDocumentKinds, StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> ExcludedPathSet = new HashSet<string>(ExcludedDocumentPathSegments, StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> ExcludedExtSet = new HashSet<string>(ExcludedDocumentExtensions, StringComparer.OrdinalIgnoreCase);

	private static readonly string[] NoiseFileNames = new string[3] { "desktop.ini", "thumbs.db", ".ds_store" };

	public static int Score(string name, string query)
	{
		if (string.IsNullOrWhiteSpace(query) || string.IsNullOrEmpty(name))
		{
			return 0;
		}
		int num = ScoreFolded(name.ToLower(Format.Tr), query.Trim().ToLower(Format.Tr));
		if (num > 0)
		{
			return num;
		}
		int num2 = ScoreFolded(Fold(name), Fold(query.Trim()));
		if (num2 <= 0)
		{
			return 0;
		}
		return Math.Max(1, num2 - 5);
	}

	public static string Fold(string s)
	{
		StringBuilder stringBuilder = new StringBuilder(s.Length);
		string text = s.ToLower(Format.Tr);
		foreach (char c in text)
		{
			StringBuilder stringBuilder2 = stringBuilder;
			stringBuilder2.Append(c switch
			{
				'ı' => 'i', 
				'ö' => 'o', 
				'ü' => 'u', 
				'ş' => 's', 
				'ç' => 'c', 
				'ğ' => 'g', 
				'â' => 'a', 
				'î' => 'i', 
				'û' => 'u', 
				_ => c, 
			});
		}
		return stringBuilder.ToString();
	}

	private static int ScoreFolded(string n, string q)
	{
		if (n == q)
		{
			return 100;
		}
		string[] words = n.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries);
		if (words.Contains(q))
		{
			return 90;
		}
		if (n.StartsWith(q))
		{
			return 80;
		}
		if (words.Any((string w) => w.StartsWith(q)))
		{
			return 60;
		}
		string[] array = q.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length > 1 && array.All((string t) => words.Any((string w) => w.StartsWith(t))))
		{
			return 55;
		}
		if (q.Length >= 2 && !q.Contains(' ') && string.Concat(words.Select((string w) => w[0])).StartsWith(q))
		{
			return 50;
		}
		if (!n.Contains(q))
		{
			return 0;
		}
		return 40;
	}

	public static List<QuickHit> Merge(IEnumerable<QuickHit> apps, IEnumerable<QuickHit> settings, IEnumerable<QuickHit> files)
	{
		return (from h in apps.Concat(settings).Concat(files)
			orderby (int)h.Kind
			select h).ToList();
	}

	public static bool AllowedFile(string path, IEnumerable<string> roots)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return false;
		}
		string text = path.Replace('/', '\\').TrimEnd('\\');
		foreach (string root in roots)
		{
			if (string.IsNullOrWhiteSpace(root))
			{
				continue;
			}
			string text2 = root.Replace('/', '\\').TrimEnd('\\');
			if (text.StartsWith(text2 + "\\", StringComparison.OrdinalIgnoreCase))
			{
				string[] array = text.Substring(text2.Length + 1).Split('\\');
				return !array.Take(array.Length - 1).Any((string seg) => ExcludedSegments.Contains(seg.ToLowerInvariant()));
			}
		}
		return false;
	}

	public static string EverythingQuery(string query, IEnumerable<string> roots)
	{
		List<string> list = (from r in roots ?? Enumerable.Empty<string>()
			where !string.IsNullOrWhiteSpace(r)
			select "\"" + r.Replace("\"", "").TrimEnd('\\') + "\\\"").ToList();
		string text = query.Trim();
		if (list.Count != 0)
		{
			return "<" + string.Join("|", list) + "> " + text;
		}
		return text;
	}

	public static List<T> Rank<T>(IEnumerable<T> items, Func<T, string> name, string query, int take)
	{
		return (from x in (from i in items
				select (i: i, s: Score(name(i), query)) into x
				where x.s > 0
				orderby x.s descending, name(x.i).Length
				select x).Take(take)
			select x.i).ToList();
	}

	public static string IndexSql(string query, int top, IEnumerable<string> roots = null)
	{
		List<string> list = (from r in roots ?? Enumerable.Empty<string>()
			where !string.IsNullOrWhiteSpace(r)
			select "SCOPE='file:" + r.Replace('\\', '/').TrimEnd('/').Replace("'", "''") + "'").ToList();
		string value = ((list.Count == 0) ? "SCOPE='file:'" : ("(" + string.Join(" OR ", list) + ")"));
		return $"SELECT TOP {top} System.ItemPathDisplay, System.ItemNameDisplay FROM SystemIndex WHERE {value} AND System.ItemNameDisplay LIKE '%{query.Replace("'", "''").Replace("%", "")}%' " + "ORDER BY System.DateModified DESC";
	}

	public static bool IsAllowedDocumentKind(string? kind, bool requireKind = true)
	{
		if (string.IsNullOrWhiteSpace(kind))
		{
			return !requireKind;
		}
		string[] array = kind.Split(new char[4] { ';', ',', '|', ' ' }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			if (AllowedKindsSet.Contains(text.Trim()))
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsExcludedDocumentExtension(string? path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return false;
		}
		string extension = Path.GetExtension(path);
		if (!string.IsNullOrEmpty(extension))
		{
			return ExcludedExtSet.Contains(extension);
		}
		return false;
	}

	public static bool HasExcludedDocumentPath(string? path, bool isFolder = false)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return true;
		}
		string[] array = path.Replace('/', '\\').Trim().Split('\\', StringSplitOptions.RemoveEmptyEntries);
		if (array.Length == 0)
		{
			return true;
		}
		string text = array[^1];
		if (!isFolder && NoiseFileNames.Contains(text.ToLowerInvariant()))
		{
			return true;
		}
		int num = (isFolder ? array.Length : Math.Max(0, array.Length - 1));
		for (int i = 0; i < num; i++)
		{
			string text2 = array[i].Trim();
			if (text2.Length != 0 && !text2.EndsWith(":", StringComparison.Ordinal))
			{
				if (ExcludedPathSet.Contains(text2))
				{
					return true;
				}
				if (text2.Contains("extracted", StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool IsAllowedUserDocument(string? path, string? kind, bool requireKind = true)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return false;
		}
		if (!IsAllowedDocumentKind(kind, requireKind))
		{
			return false;
		}
		bool flag = !string.IsNullOrWhiteSpace(kind) && kind.Split(new char[4] { ';', ',', '|', ' ' }, StringSplitOptions.RemoveEmptyEntries).Any((string t) => t.Equals("folder", StringComparison.OrdinalIgnoreCase));
		if (HasExcludedDocumentPath(path, flag))
		{
			return false;
		}
		if (!flag && IsExcludedDocumentExtension(path))
		{
			return false;
		}
		return true;
	}

	public static bool IsDocumentPrefixMatch(string? nameOrPath, string? query)
	{
		if (string.IsNullOrWhiteSpace(nameOrPath) || string.IsNullOrWhiteSpace(query))
		{
			return false;
		}
		string fileName = Path.GetFileName(nameOrPath.Trim());
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
		string text = query.Trim();
		string value = text.ToLower(Format.Tr);
		string value2 = Fold(text);
		if (!fileName.ToLower(Format.Tr).StartsWith(value, StringComparison.Ordinal) && !fileNameWithoutExtension.ToLower(Format.Tr).StartsWith(value, StringComparison.Ordinal) && !Fold(fileName).StartsWith(value2, StringComparison.Ordinal))
		{
			return Fold(fileNameWithoutExtension).StartsWith(value2, StringComparison.Ordinal);
		}
		return true;
	}

	public static List<IndexedDocument> FilterAndRankDocuments(IEnumerable<IndexedDocument> candidates, string query, int take = 4, bool requireKind = true)
	{
		if (string.IsNullOrWhiteSpace(query) || take <= 0)
		{
			return new List<IndexedDocument>();
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		List<IndexedDocument> list = new List<IndexedDocument>();
		foreach (IndexedDocument candidate in candidates)
		{
			if (IsAllowedUserDocument(candidate.Path, candidate.Kind, requireKind))
			{
				string item = candidate.Path.Replace('/', '\\').TrimEnd('\\');
				if (hashSet.Add(item))
				{
					list.Add(candidate);
				}
			}
		}
		return (from d in list
			orderby IsDocumentPrefixMatch((d.Name.Length > 0) ? d.Name : d.Path, query) descending, d.Rank descending, d.DateModifiedUtc descending, ((d.Name.Length > 0) ? d.Name : Path.GetFileName(d.Path)).Length
			select d).Take(take).ToList();
	}

	public static int BestMatchScore(QuickHit hit, string query, int docRank = 0)
	{
		if (string.IsNullOrWhiteSpace(query))
		{
			return 0;
		}
		string text = query.Trim();
		string text2 = Fold(text);
		string text3 = Fold(hit.Name.Trim());
		if (hit.Kind == HitKind.Setting)
		{
			int num = Score(hit.Name, text) * 10;
			if (num > 0 && (text3 == text2 || text3.StartsWith(text2 + " ", StringComparison.Ordinal)))
			{
				num += 50;
			}
			return Math.Max(num, 150);
		}
		if (hit.Kind == HitKind.App)
		{
			int num2 = Score(hit.Name, text) * 10;
			if (num2 > 0 && (text3 == text2 || text3.StartsWith(text2 + " ", StringComparison.Ordinal)))
			{
				num2 += 40;
			}
			return num2;
		}
		if (IsDocumentPrefixMatch(hit.Name, text))
		{
			if (!(Fold(Path.GetFileNameWithoutExtension(hit.Name)) == text2))
			{
				return 750;
			}
			return 850;
		}
		return 450 + Math.Clamp(docRank / 10, 0, 100);
	}

	public static GroupedSearchResult BuildGroupedResults(string query, IEnumerable<QuickHit> apps, IEnumerable<QuickHit> settings, IEnumerable<IndexedDocument> documents, bool requireDocumentKind = true)
	{
		if (string.IsNullOrWhiteSpace(query))
		{
			return new GroupedSearchResult(null, Array.Empty<QuickHit>(), Array.Empty<QuickHit>(), Array.Empty<QuickHit>());
		}
		List<QuickHit> list = (from g in apps.Where((QuickHit a) => a.Kind == HitKind.App).GroupBy<QuickHit, string>((QuickHit a) => NormalizeTarget(a.Target), StringComparer.OrdinalIgnoreCase)
			select g.First()).ToList();
		List<QuickHit> list2 = (from g in settings.Where((QuickHit s) => s.Kind == HitKind.Setting).GroupBy<QuickHit, string>((QuickHit s) => NormalizeTarget(s.Target), StringComparer.OrdinalIgnoreCase)
			select g.First()).ToList();
		List<(QuickHit, int)> list3 = (from d in FilterAndRankDocuments(documents, query, 5, requireDocumentKind)
			select (Hit: new QuickHit(HitKind.File, string.IsNullOrWhiteSpace(d.Name) ? Path.GetFileName(d.Path) : d.Name, Path.GetDirectoryName(d.Path) ?? "", d.Path), Rank: d.Rank)).ToList();
		QuickHit quickHit = null;
		int num = 0;
		foreach (QuickHit item3 in list)
		{
			int num2 = BestMatchScore(item3, query);
			if (num2 > num)
			{
				num = num2;
				quickHit = item3;
			}
		}
		foreach (QuickHit item4 in list2)
		{
			int num3 = BestMatchScore(item4, query);
			if (num3 > num)
			{
				num = num3;
				quickHit = item4;
			}
		}
		foreach (var item5 in list3)
		{
			QuickHit item = item5.Item1;
			int item2 = item5.Item2;
			int num4 = BestMatchScore(item, query, item2);
			if (num4 > num)
			{
				num = num4;
				quickHit = item;
			}
		}
		string bestKey = (((object)quickHit == null) ? null : $"{quickHit.Kind}:{NormalizeTarget(quickHit.Target)}");
		List<QuickHit> apps2 = list.Where((QuickHit a) => bestKey == null || $"{a.Kind}:{NormalizeTarget(a.Target)}" != bestKey).Take(4).ToList();
		List<QuickHit> settings2 = list2.Where((QuickHit s) => bestKey == null || $"{s.Kind}:{NormalizeTarget(s.Target)}" != bestKey).Take(4).ToList();
		List<QuickHit> documents2 = (from x in list3
			select x.Item1 into d
			where bestKey == null || $"{d.Kind}:{NormalizeTarget(d.Target)}" != bestKey
			select d).Take(4).ToList();
		return new GroupedSearchResult(quickHit, apps2, settings2, documents2);
	}

	private static string NormalizeTarget(string? target)
	{
		return (target ?? "").Trim().Replace('/', '\\').TrimEnd('\\');
	}
}
