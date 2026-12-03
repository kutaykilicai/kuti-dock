using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KutiDock.Mac.Core;

internal static class DefaultApps
{
	private static readonly (string? Aumid, string? Shortcut)[] Candidates = new(string, string)[12]
	{
		("Microsoft.Windows.Explorer", null),
		("MSEdge", "Microsoft Edge"),
		(null, "Google Chrome"),
		(null, "Firefox"),
		("Microsoft.WindowsStore_8wekyb3d8bbwe!App", null),
		("Microsoft.Windows.Photos_8wekyb3d8bbwe!App", null),
		(null, "Spotify"),
		(null, "Visual Studio Code"),
		("Microsoft.WindowsNotepad_8wekyb3d8bbwe!App", null),
		("Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", null),
		("Microsoft.WindowsTerminal_8wekyb3d8bbwe!App", null),
		("windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel", null)
	};

	public static List<DockItemConfig> Discover()
	{
		List<DockItemConfig> list = new List<DockItemConfig> { StartMenu.CreateConfig() };
		try
		{
			string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft\\Internet Explorer\\Quick Launch\\User Pinned\\TaskBar");
			if (Directory.Exists(path))
			{
				foreach (string item3 in Directory.GetFiles(path, "*.lnk").OrderBy(File.GetCreationTimeUtc))
				{
					list.Add(new DockItemConfig
					{
						Name = Path.GetFileNameWithoutExtension(item3),
						Target = item3
					});
				}
			}
		}
		catch (Exception)
		{
		}
		if (list.Count > 1)
		{
			return list;
		}
		(string, string)[] candidates = Candidates;
		for (int i = 0; i < candidates.Length; i++)
		{
			(string, string) tuple = candidates[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			DockItemConfig dockItemConfig = FromAumid(item) ?? FromShortcut(item2);
			if (dockItemConfig != null)
			{
				list.Add(dockItemConfig);
			}
		}
		if (list.Count == 1)
		{
			string target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
			list.Add(new DockItemConfig
			{
				Name = Loc.T("File Explorer"),
				Target = target
			});
		}
		return list;
	}

	private static DockItemConfig? FromAumid(string? aumid)
	{
		if (aumid == null)
		{
			return null;
		}
		string text = "shell:AppsFolder\\" + aumid;
		string text2 = ShellItems.DisplayName(text);
		if (!string.IsNullOrWhiteSpace(text2))
		{
			return new DockItemConfig
			{
				Name = text2,
				Target = text
			};
		}
		return null;
	}

	private static DockItemConfig? FromShortcut(string? name)
	{
		if (name == null)
		{
			return null;
		}
		EnumerationOptions enumerationOptions = new EnumerationOptions
		{
			RecurseSubdirectories = true,
			IgnoreInaccessible = true
		};
		string[] array = new string[2]
		{
			Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
			Environment.GetFolderPath(Environment.SpecialFolder.Programs)
		};
		foreach (string path in array)
		{
			if (Directory.Exists(path))
			{
				string text = Directory.EnumerateFiles(path, name + ".lnk", enumerationOptions).FirstOrDefault();
				if (text != null)
				{
					return new DockItemConfig
					{
						Name = name,
						Target = text
					};
				}
			}
		}
		return null;
	}
}
