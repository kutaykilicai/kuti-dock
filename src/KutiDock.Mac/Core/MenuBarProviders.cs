using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using KutiDock.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class MenuBarProviders
{
	private const int MaxIconCache = 160;

	private static readonly Dictionary<string, ImageSource?> IconCache = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);

	private static string PinnedTaskbarDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft\\Internet Explorer\\Quick Launch\\User Pinned\\TaskBar");

	public static List<MenuAppEntry> GetApps(IReadOnlyList<OpenWindow>? openWindows = null)
	{
		List<MenuAppEntry> list = new List<MenuAppEntry>();
		try
		{
			if (Directory.Exists(PinnedTaskbarDir))
			{
				foreach (string item in Directory.GetFiles(PinnedTaskbarDir, "*.lnk").Concat(Directory.GetFiles(PinnedTaskbarDir, "*.url")).OrderBy(File.GetCreationTimeUtc))
				{
					list.Add(new MenuAppEntry(Path.GetFileNameWithoutExtension(item), item));
				}
			}
		}
		catch (Exception)
		{
		}
		try
		{
			if (File.Exists(DockConfig.FilePath))
			{
				DockConfig dockConfig = JsonSerializer.Deserialize<DockConfig>(File.ReadAllText(DockConfig.FilePath), new JsonSerializerOptions
				{
					Converters = { (JsonConverter)new JsonStringEnumConverter() }
				});
				List<DockItemConfig> list2 = dockConfig?.Items;
				if (list2 != null && list2.Count > 0)
				{
					foreach (DockItemConfig item2 in dockConfig.Items)
					{
						if (!string.IsNullOrWhiteSpace(item2.Target) && !MenuBarApps.IsStartTarget(item2.Target))
						{
							list.Add(new MenuAppEntry(item2.Name, item2.Target, item2.Arguments));
						}
					}
				}
			}
		}
		catch (Exception)
		{
		}
		List<MenuAppEntry> list3 = new List<MenuAppEntry>();
		if (list.Count == 0)
		{
			foreach (DockItemConfig item3 in DefaultApps.Discover())
			{
				if (!MenuBarApps.IsStartTarget(item3.Target))
				{
					list3.Add(new MenuAppEntry(item3.Name, item3.Target, item3.Arguments, Pinned: false));
				}
			}
		}
		List<string> list4 = new List<string>();
		if (openWindows != null)
		{
			foreach (OpenWindow openWindow in openWindows)
			{
				if (!string.IsNullOrWhiteSpace(openWindow.AppKey))
				{
					list4.Add(openWindow.AppKey);
				}
				if (!string.IsNullOrWhiteSpace(openWindow.AppName))
				{
					list4.Add(openWindow.AppName);
				}
			}
		}
		List<MenuAppEntry> list5 = MenuBarApps.BuildList(list, list3, list4);
		if (openWindows != null && openWindows.Count > 0)
		{
			HashSet<string> hashSet = new HashSet<string>(openWindows.Select((OpenWindow w) => w.AppName), StringComparer.OrdinalIgnoreCase);
			for (int num = 0; num < list5.Count; num++)
			{
				MenuAppEntry menuAppEntry = list5[num];
				if (!menuAppEntry.Running && hashSet.Contains(menuAppEntry.Name))
				{
					list5[num] = menuAppEntry with
					{
						Running = true
					};
				}
			}
		}
		return list5;
	}

	public static ImageSource? IconFor(string? target)
	{
		if (string.IsNullOrWhiteSpace(target))
		{
			return null;
		}
		if (IconCache.TryGetValue(target, out ImageSource value))
		{
			return value;
		}
		if (IconCache.Count >= 160)
		{
			IconCache.Clear();
		}
		BitmapSource bitmapSource = ShellItems.Icon(target);
		IconCache[target] = bitmapSource;
		return bitmapSource;
	}

	public static ImageSource? IconForWindow(OpenWindow w)
	{
		if (string.IsNullOrWhiteSpace(w.AppKey))
		{
			return null;
		}
		string target = null;
		if (w.AppKey.StartsWith("aumid:", StringComparison.OrdinalIgnoreCase))
		{
			string appKey = w.AppKey;
			target = "shell:AppsFolder\\" + appKey.Substring(6, appKey.Length - 6);
		}
		else if (File.Exists(w.AppKey))
		{
			target = w.AppKey;
		}
		else if (w.Handle != 0L)
		{
			AppIdentity appIdentity = AppIdentity.FromWindow(new IntPtr(w.Handle), "");
			target = ((appIdentity.Aumid != null) ? ("shell:AppsFolder\\" + appIdentity.Aumid) : appIdentity.ExePath);
		}
		return IconFor(target);
	}

	public static void ExecuteWindowAction(nint target, string appName, bool isDesktop, MenuBarWindowActionItem item, Action<AboutInfo> showAbout)
	{
		switch (item.Kind)
		{
		case MenuBarWindowActionKind.Minimize:
			if (NativeMethods.IsWindow(target))
			{
				WindowActions.Minimize(target);
			}
			break;
		case MenuBarWindowActionKind.ToggleMaximize:
			WindowActions.ToggleMaximize(target);
			break;
		case MenuBarWindowActionKind.SnapLeft:
		case MenuBarWindowActionKind.SnapRight:
			DeliverShortcutAsync(target, item.Arg, isDesktop);
			break;
		case MenuBarWindowActionKind.CloseWindow:
			if (NativeMethods.IsWindow(target))
			{
				WindowActions.Close(target);
			}
			break;
		case MenuBarWindowActionKind.About:
			showAbout(MenuCommands.About(target, appName));
			break;
		case MenuBarWindowActionKind.RevealLocation:
		{
			AboutInfo aboutInfo = MenuCommands.About(target, appName);
			if (!aboutInfo.CanReveal(Exists) || !MenuCommands.Reveal(aboutInfo.ExePath))
			{
				showAbout(aboutInfo);
			}
			break;
		}
		case MenuBarWindowActionKind.HideAllAppWindows:
		{
			foreach (nint item2 in WindowActions.AppWindows(target, same: true))
			{
				WindowActions.Minimize(item2);
			}
			break;
		}
		case MenuBarWindowActionKind.HideOthers:
		{
			foreach (nint item3 in WindowActions.AppWindows(target, same: false))
			{
				WindowActions.Minimize(item3);
			}
			break;
		}
		case MenuBarWindowActionKind.QuitApp:
		{
			foreach (nint item4 in WindowActions.AppWindows(target, same: true))
			{
				WindowActions.Close(item4);
			}
			break;
		}
		case MenuBarWindowActionKind.OpenExplorer:
			ShellStart("explorer.exe");
			break;
		case MenuBarWindowActionKind.OpenFolder:
			if (!string.IsNullOrWhiteSpace(item.Arg))
			{
				ShellStart("explorer.exe", item.Arg);
			}
			break;
		case MenuBarWindowActionKind.OpenTaskManager:
			ShellStart("taskmgr.exe");
			break;
		}
		static bool Exists(string p)
		{
			if (!File.Exists(p))
			{
				return Directory.Exists(p);
			}
			return true;
		}
	}

	private static async Task DeliverShortcutAsync(nint target, string? shortcut, bool desktop)
	{
		try
		{
			await MenuCommands.SendShortcutAsync(target, shortcut, desktop);
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Window shortcut " + shortcut);
		}
	}

	private static void ShellStart(string file, string? args = null)
	{
		try
		{
			Process.Start(new ProcessStartInfo(file, args ?? "")
			{
				UseShellExecute = true
			})?.Dispose();
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Starting " + file);
		}
	}
}
