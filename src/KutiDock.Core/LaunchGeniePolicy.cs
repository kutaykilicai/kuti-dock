using System;
using System.Collections.Generic;

namespace KutiDock.Core;

public static class LaunchGeniePolicy
{
	public readonly record struct LaunchPlay(string Key, int ProcessId, DateTime AtUtc);

	public enum HideHow
	{
		None,
		Cloak,
		Alpha
	}

	public const int WindowTimeoutMs = 5000;

	public const int PaintTimeoutMs = 4000;

	public const int PollMs = 70;

	private static readonly HashSet<string> Blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "Credential Dialog Xaml Host", "$$$Secure UAP Dummy Window Class For Interim Dialog", "#32768", "tooltips_class32",
		"Chrome_WidgetWin_2"
	};

	private static readonly HashSet<string> BlockedProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "consent", "credentialuibroker", "LogonUI", "ShellExperienceHost", "StartMenuExperienceHost", "SearchHost", "LockApp" };

	private static readonly HashSet<string> Uac = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Credential Dialog Xaml Host", "$$$Secure UAP Dummy Window Class For Interim Dialog" };

	public const int PerAppCooldownMs = 4000;

	public const int PerProcessMs = 43200000;

	public static bool Watch(bool animations, bool fullscreen)
	{
		if (animations)
		{
			return !fullscreen;
		}
		return false;
	}

	public static bool AcceptsAny(string expectedKey)
	{
		if (!expectedKey.StartsWith("crx:", StringComparison.Ordinal) && !expectedKey.StartsWith("aumid:", StringComparison.Ordinal))
		{
			return !expectedKey.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static bool Matches(string expectedKey, string windowKey)
	{
		if (!AcceptsAny(expectedKey))
		{
			return AppGrouping.SameKey(expectedKey, windowKey);
		}
		return true;
	}

	public static bool IsUac(string className, string processName)
	{
		if (!Uac.Contains(className) && !processName.Equals("consent", StringComparison.OrdinalIgnoreCase))
		{
			return processName.Equals("credentialuibroker", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static bool MainWindowShape(bool toolOrOwned, bool hasFrame, int width, int height, string className)
	{
		if (!toolOrOwned && hasFrame && width >= 200 && height >= 120)
		{
			return !Blocked.Contains(className);
		}
		return false;
	}

	public static bool Candidate(bool ownProcess, bool toolOrOwned, bool hasFrame, int width, int height, string className, string processName, bool game)
	{
		if (!ownProcess && !toolOrOwned && hasFrame && !game && width >= 200 && height >= 120 && !Blocked.Contains(className))
		{
			return !BlockedProcesses.Contains(processName);
		}
		return false;
	}

	public static bool AlreadyPlayed(IEnumerable<LaunchPlay> recent, string key, int processId, DateTime nowUtc)
	{
		return AlreadyPlayed(recent, key, processId, nowUtc, freshLaunch: false);
	}

	public static bool AlreadyPlayed(IEnumerable<LaunchPlay> recent, string key, int processId, DateTime nowUtc, bool freshLaunch)
	{
		foreach (LaunchPlay item in recent)
		{
			if (!freshLaunch && item.ProcessId == processId && nowUtc - item.AtUtc < TimeSpan.FromMilliseconds(43200000.0))
			{
				return true;
			}
			if (AppGrouping.SameKey(item.Key, key) && nowUtc - item.AtUtc < TimeSpan.FromMilliseconds(4000.0))
			{
				return true;
			}
		}
		return false;
	}

	public static HideHow Hide(int cloakHr, bool layeredStuck, bool alphaApplied)
	{
		if (cloakHr != 0)
		{
			if (!(layeredStuck && alphaApplied))
			{
				return HideHow.None;
			}
			return HideHow.Alpha;
		}
		return HideHow.Cloak;
	}
}
