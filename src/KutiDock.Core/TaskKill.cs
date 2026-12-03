using System;
using System.Collections.Generic;
using System.Linq;

namespace KutiDock.Core;

public static class TaskKill
{
	public const string MenuText = "Görevi sonlandır";

	private static readonly HashSet<string> ShellAndSystem = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"explorer", "kutidock", "applicationframehost", "dwm", "csrss", "winlogon", "wininit", "lsass", "services", "smss",
		"svchost", "sihost", "fontdrvhost", "ctfmon", "conhost", "runtimebroker", "shellexperiencehost", "startmenuexperiencehost", "searchhost", "searchapp",
		"textinputhost", "lockapp", "logonui", "taskhostw", "dllhost", "system", "registry", "idle", "securityhealthsystray", "securityhealthservice",
		"msmpeng", "wudfhost", "spoolsv", "userinit"
	};

	public static readonly TimeSpan PwaCloseWait = TimeSpan.FromSeconds(3.0);

	public static bool IsProtected(string name, string? path)
	{
		string text = StripExe(name);
		if (ShellAndSystem.Contains(text))
		{
			return true;
		}
		if (OptimizeRules.IsProtected(text, path))
		{
			return true;
		}
		return path?.Replace('/', '\\').Contains(":\\windows\\", StringComparison.OrdinalIgnoreCase) ?? false;
	}

	private static string StripExe(string name)
	{
		if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			return name;
		}
		return name.Substring(0, name.Length - 4);
	}

	public static KillKind KindFor(string key, int windowCount, IReadOnlyCollection<ProcInfo> owners)
	{
		if (windowCount <= 0 || owners.Count == 0)
		{
			return KillKind.None;
		}
		if (key.StartsWith("crx:", StringComparison.OrdinalIgnoreCase))
		{
			return KillKind.ClosePwaWindows;
		}
		if (owners.Any((ProcInfo o) => IsProtected(o.Name, o.Path)))
		{
			return KillKind.None;
		}
		return KillKind.KillProcesses;
	}

	public static List<int> Targets(string key, IEnumerable<ProcInfo> owners, IEnumerable<ProcInfo> all, int selfPid)
	{
		List<int> set = new List<int>();
		foreach (ProcInfo owner in owners)
		{
			Add(owner);
		}
		if (!key.StartsWith("crx:", StringComparison.OrdinalIgnoreCase) && !key.StartsWith("aumid:", StringComparison.OrdinalIgnoreCase))
		{
			foreach (ProcInfo item in all)
			{
				if (item.Path != null && item.Path.Equals(key, StringComparison.OrdinalIgnoreCase))
				{
					Add(item);
				}
			}
		}
		return set;
		void Add(ProcInfo p)
		{
			if (p.Pid > 4 && p.Pid != selfPid && !IsProtected(p.Name, p.Path) && !set.Contains(p.Pid))
			{
				set.Add(p.Pid);
			}
		}
	}

	public static bool CanKillPwaProcess(int otherVisibleWindowsOfProcess)
	{
		return otherVisibleWindowsOfProcess == 0;
	}

	public static string TaskkillArgs(IEnumerable<int> pids)
	{
		return "/F /T " + string.Join(" ", pids.Select((int p) => "/PID " + p));
	}
}
