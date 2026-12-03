using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows.Media;

namespace KutiDock.Mac.Core;

internal sealed class DockItem
{
	public DockItemKind Kind { get; }

	public bool Pinned { get; }

	public bool IsGhost { get; set; }

	public bool IsStart { get; }

	public bool IsFolder { get; }

	public bool IsTrash { get; }

	public DockItemConfig Config { get; }

	public AppIdentity Identity { get; }

	public string Name => Config.Name;

	public string Target => Config.Target;

	public ImageSource? Icon { get; set; }

	public List<TrackedWindow> Windows { get; } = new List<TrackedWindow>();

	public bool IsRunning => Windows.Count > 0;

	public double Presence { get; set; } = 1.0;

	public double TargetPresence { get; set; } = 1.0;

	public Bouncer Bounce { get; } = new Bouncer();

	private DockItem()
	{
		Kind = DockItemKind.Separator;
		Config = new DockItemConfig();
		Identity = AppIdentity.None;
	}

	public DockItem(DockItemConfig config)
	{
		Kind = DockItemKind.App;
		Pinned = true;
		Config = config;
		if (StartMenu.IsTarget(config.Target))
		{
			IsStart = true;
			Icon = StartMenu.Icon;
			Identity = AppIdentity.None;
			if (string.IsNullOrWhiteSpace(config.Name))
			{
				config.Name = "Start";
			}
			return;
		}
		string path = Environment.ExpandEnvironmentVariables(config.Target);
		IsFolder = Directory.Exists(path);
		Icon = ShellItems.Icon(config.Target);
		Identity = (IsFolder ? AppIdentity.None : AppIdentity.FromTarget(config.Target));
		if (IsFolder && string.IsNullOrWhiteSpace(config.Name))
		{
			config.Name = ShellItems.DisplayName(config.Target) ?? Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
		}
		else if (string.IsNullOrWhiteSpace(config.Name))
		{
			config.Name = ((config.Target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(config.Target)) ? ResolveName(Identity, Path.GetFileNameWithoutExtension(config.Target)) : (ShellItems.DisplayName(config.Target) ?? Path.GetFileNameWithoutExtension(config.Target)));
		}
	}

	public DockItem(TrackedWindow window)
	{
		Kind = DockItemKind.App;
		Identity = window.Identity;
		string aumid = window.Identity.Aumid;
		string text = ((aumid != null) ? ("shell:AppsFolder\\" + aumid) : null);
		string text2 = ((text != null && ShellItems.Exists(text)) ? text : (window.Identity.ExePath ?? ""));
		Config = new DockItemConfig
		{
			Target = text2,
			Name = ResolveName(window.Identity, window.Title)
		};
		Icon = ((text2.Length > 0) ? ShellItems.Icon(text2) : null);
		Presence = 0.0;
	}

	public static DockItem CreateSeparator()
	{
		return new DockItem
		{
			Presence = 0.0,
			TargetPresence = 0.0
		};
	}

	public static DockItem CreateTrash()
	{
		return new DockItem(trash: true)
		{
			Icon = ShellItems.Icon("shell:RecycleBinFolder")
		};
	}

	private DockItem(bool trash)
	{
		Kind = DockItemKind.App;
		IsTrash = trash;
		Config = new DockItemConfig
		{
			Name = Loc.T("Recycle Bin"),
			Target = "shell:RecycleBinFolder"
		};
		Identity = AppIdentity.None;
	}

	public static string ResolveName(AppIdentity identity, string fallback)
	{
		string aumid = identity.Aumid;
		if (aumid != null)
		{
			string text = ShellItems.DisplayName("shell:AppsFolder\\" + aumid);
			if (text != null && text.Length > 0)
			{
				return text;
			}
		}
		string exePath = identity.ExePath;
		if (exePath != null && File.Exists(exePath))
		{
			try
			{
				FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(exePath);
				if (!string.IsNullOrWhiteSpace(versionInfo.FileDescription))
				{
					return versionInfo.FileDescription.Trim();
				}
				if (!string.IsNullOrWhiteSpace(versionInfo.ProductName))
				{
					return versionInfo.ProductName.Trim();
				}
			}
			catch (Exception)
			{
			}
			return Path.GetFileNameWithoutExtension(exePath);
		}
		return fallback;
	}
}
