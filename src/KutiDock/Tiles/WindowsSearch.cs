using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal static class WindowsSearch
{
	private static List<(string Name, string Target)> _apps;

	private static DateTime _appsAt;

	private static readonly string[] StartMenuRoots = new string[2]
	{
		Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
		Environment.GetFolderPath(Environment.SpecialFolder.StartMenu)
	};

	private static List<(string Name, string Target)> AllApps()
	{
		if (_apps != null && DateTime.Now - _appsAt < TimeSpan.FromMinutes(2.0))
		{
			return _apps;
		}
		List<(string, string)> list = new List<(string, string)>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			object obj = Call(Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")), "NameSpace", "shell:::{4234d49b-0245-4df3-b780-3893943456e1}");
			object obj2 = ((obj == null) ? null : Call(obj, "Items"));
			int num = ((obj2 != null) ? Convert.ToInt32(Get(obj2, "Count")) : 0);
			for (int i = 0; i < num; i++)
			{
				object obj3 = Call(obj2, "Item", i);
				if (obj3 != null)
				{
					string text = Get(obj3, "Name") as string;
					string text2 = Get(obj3, "Path") as string;
					if (!string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(text2) && hashSet.Add(text))
					{
						list.Add((text, "shell:AppsFolder\\" + text2));
					}
				}
			}
		}
		catch (Exception)
		{
		}
		string[] array = new string[2]
		{
			Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
			Environment.GetFolderPath(Environment.SpecialFolder.StartMenu)
		};
		foreach (string text3 in array)
		{
			try
			{
				if (string.IsNullOrEmpty(text3) || !Directory.Exists(text3))
				{
					continue;
				}
				foreach (string item in Directory.EnumerateFiles(text3, "*.lnk", SearchOption.AllDirectories))
				{
					string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(item);
					if (!fileNameWithoutExtension.Contains("uninstall", StringComparison.OrdinalIgnoreCase) && !fileNameWithoutExtension.Contains("kaldır", StringComparison.OrdinalIgnoreCase) && !fileNameWithoutExtension.Equals("readme", StringComparison.OrdinalIgnoreCase) && !fileNameWithoutExtension.Equals("help", StringComparison.OrdinalIgnoreCase) && !fileNameWithoutExtension.Equals("yardım", StringComparison.OrdinalIgnoreCase) && hashSet.Add(fileNameWithoutExtension))
					{
						list.Add((fileNameWithoutExtension, item));
					}
				}
			}
			catch (Exception)
			{
			}
		}
		_appsAt = DateTime.Now;
		return _apps = StartSearch.DistinctApps(list);
	}

	public static IEnumerable<QuickHit> Apps(string q, int take)
	{
		return from a in WinSearch.Rank(AllApps(), ((string Name, string Target) a) => a.Name, q, take)
			select new QuickHit(HitKind.App, a.Name, "Uygulama", a.Target);
	}

	private static object Call(object o, string name, params object[] args)
	{
		return o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, args);
	}

	private static object Get(object o, string name)
	{
		return o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null);
	}

	public static IEnumerable<QuickHit> Settings(string q, int take)
	{
		List<QuickHit> list = (from e in SettingsCatalog.Find(q, take)
			select new QuickHit(HitKind.Setting, e.Name, "Ayarlar", e.Uri)).ToList();
		if (list.Count < take)
		{
			list.AddRange(from c in WinSearch.Rank(WinSearch.ControlPanelItems, ((string Name, string Target) c) => c.Name, q, take - list.Count)
				select new QuickHit(HitKind.Setting, c.Name, "Denetim Masası", c.Target));
		}
		return list;
	}

	[DllImport("shell32.dll")]
	private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, nint token, out nint path);

	public static List<string> UserRoots()
	{
		string text = null;
		try
		{
			if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0u, IntPtr.Zero, out var path) == 0)
			{
				text = Marshal.PtrToStringUni(path);
				Marshal.FreeCoTaskMem(path);
			}
		}
		catch (Exception)
		{
		}
		if (text == null)
		{
			text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
		}
		return new string[4]
		{
			Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
			Environment.GetFolderPath(Environment.SpecialFolder.Personal),
			text,
			Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
		}.Where((string r) => !string.IsNullOrEmpty(r)).Distinct<string>(StringComparer.OrdinalIgnoreCase).ToList();
	}

	public static List<string> FixedDriveRoots()
	{
		try
		{
			return (from d in DriveInfo.GetDrives()
				where d.DriveType == DriveType.Fixed
				select d.Name).ToList();
		}
		catch (Exception)
		{
			return new List<string> { "C:\\" };
		}
	}

	public static Task<List<IndexedDocument>> DocumentsAsync(string q, int max = 80)
	{
		return Task.Run(delegate
		{
			bool requireKind = true;
			List<IndexedDocument> list;
			try
			{
				list = WindowsIndex.Documents(q, max);
			}
			catch (Exception)
			{
				list = new List<IndexedDocument>();
				try
				{
					using OleDbConnection oleDbConnection = new OleDbConnection("Provider=Search.CollatorDSO;Extended Properties='Application=Windows';");
					oleDbConnection.Open();
					string value = q.Replace("'", "''").Replace("%", "");
					using OleDbCommand oleDbCommand = new OleDbCommand($"SELECT TOP {max} System.ItemUrl, System.ItemNameDisplay, System.Kind, System.Search.Rank, System.DateModified FROM SystemIndex WHERE System.ItemUrl LIKE 'file:%' AND System.ItemNameDisplay LIKE '%{value}%' " + "AND (System.Kind = 'document' OR System.Kind = 'picture' OR System.Kind = 'music' OR System.Kind = 'video' OR System.Kind = 'folder') ORDER BY System.Search.Rank DESC, System.DateModified DESC", oleDbConnection);
					using OleDbDataReader oleDbDataReader = oleDbCommand.ExecuteReader();
					while (oleDbDataReader.Read())
					{
						string text = StartSearch.ToFilePath(oleDbDataReader.IsDBNull(0) ? null : (oleDbDataReader.GetValue(0) as string));
						if (!string.IsNullOrEmpty(text))
						{
							string text2 = ((oleDbDataReader.FieldCount > 1 && !oleDbDataReader.IsDBNull(1)) ? (oleDbDataReader.GetValue(1) as string) : null);
							string kind = ((oleDbDataReader.FieldCount > 2 && !oleDbDataReader.IsDBNull(2)) ? WindowsIndex.FormatKind(oleDbDataReader.GetValue(2)) : null);
							int rank = ((oleDbDataReader.FieldCount > 3 && !oleDbDataReader.IsDBNull(3)) ? Convert.ToInt32(oleDbDataReader.GetValue(3)) : 0);
							DateTime dateModifiedUtc = ((oleDbDataReader.FieldCount > 4 && !oleDbDataReader.IsDBNull(4)) ? Convert.ToDateTime(oleDbDataReader.GetValue(4)).ToUniversalTime() : DateTime.MinValue);
							list.Add(new IndexedDocument(text, string.IsNullOrEmpty(text2) ? Path.GetFileName(text) : text2, kind, rank, dateModifiedUtc));
						}
					}
				}
				catch (Exception)
				{
					requireKind = false;
				}
			}
			if (list.Count > 0 && list.All((IndexedDocument r) => string.IsNullOrWhiteSpace(r.Kind)))
			{
				requireKind = false;
			}
			return WinSearch.FilterAndRankDocuments(list.Where((IndexedDocument d) => StartSearch.ShowAsFile(d.Path, StartMenuRoots)).ToList(), q, max, requireKind);
		});
	}

	public static async Task<GroupedSearchResult> SearchGroupedAsync(string q)
	{
		if (string.IsNullOrWhiteSpace(q))
		{
			return new GroupedSearchResult(null, Array.Empty<QuickHit>(), Array.Empty<QuickHit>(), Array.Empty<QuickHit>());
		}
		List<QuickHit> apps = Apps(q, 16).ToList();
		List<QuickHit> settings = Settings(q, 16).ToList();
		List<IndexedDocument> list = await DocumentsAsync(q);
		return WinSearch.BuildGroupedResults(q, apps, settings, list, list.Any((IndexedDocument d) => !string.IsNullOrWhiteSpace(d.Kind)));
	}

	public static async Task<List<QuickHit>> FilesAsync(string q, int take)
	{
		return (from d in (await DocumentsAsync(q, Math.Max(take * 4, 24))).Take(take)
			select new QuickHit(HitKind.File, d.Name, Path.GetDirectoryName(d.Path) ?? "", d.Path)).ToList();
	}

	public static List<QuickHit> Recent(int take)
	{
		List<QuickHit> list = new List<QuickHit>();
		try
		{
			foreach (FileInfo item in from f in new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.Recent)).GetFiles("*.lnk")
				orderby f.LastWriteTime descending
				select f)
			{
				string text = ShellIcons.LinkTarget(item.FullName);
				if (text != null && File.Exists(text))
				{
					list.Add(new QuickHit(HitKind.File, Path.GetFileName(text), Path.GetDirectoryName(text) ?? "", text));
					if (list.Count >= take)
					{
						break;
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return list;
	}
}
