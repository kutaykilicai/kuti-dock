using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using KutiDock.Core;

namespace KutiDock;

internal static class TaskKiller
{
	public static List<ProcInfo> Owners(IEnumerable<nint> windows)
	{
		List<ProcInfo> list = new List<ProcInfo>();
		foreach (nint window in windows)
		{
			Native.GetWindowThreadProcessId(window, out var pid);
			string text = Native.ProcessPath(pid);
			if (text != null && Path.GetFileName(text).Equals("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase))
			{
				uint num = FrameChildPid(window, pid);
				if (num == 0)
				{
					continue;
				}
				pid = num;
				text = Native.ProcessPath(pid);
			}
			if (pid != 0 && !list.Any((ProcInfo p) => p.Pid == pid))
			{
				list.Add(new ProcInfo((int)pid, (text != null) ? Path.GetFileNameWithoutExtension(text) : "", text));
			}
		}
		return list;
	}

	public static KillKind Kind(string key, IReadOnlyCollection<nint> windows)
	{
		return TaskKill.KindFor(key, windows.Count, Owners(windows));
	}

	public static void End(string key, string name, IReadOnlyCollection<nint> windows)
	{
		List<nint> wins = windows.ToList();
		KillKind kind = Kind(key, wins);
		Task.Run(async delegate
		{
			try
			{
				if (kind == KillKind.ClosePwaWindows)
				{
					await EndPwa(name, wins);
				}
				else if (kind == KillKind.KillProcesses)
				{
					KillAll(key, name, wins);
				}
			}
			catch (Exception ex)
			{
				Trace($"Görevi sonlandır ({name}): hata {ex.GetType().Name}: {ex.Message}");
			}
		});
	}

	private static void KillAll(string key, string name, List<nint> wins)
	{
		List<ProcInfo> owners = Owners(wins);
		List<ProcInfo> list = new List<ProcInfo>();
		Process[] processes = Process.GetProcesses();
		foreach (Process process in processes)
		{
			try
			{
				list.Add(new ProcInfo(process.Id, process.ProcessName, Native.ProcessPath((uint)process.Id)));
			}
			catch (Exception)
			{
			}
			finally
			{
				process.Dispose();
			}
		}
		List<int> list2 = TaskKill.Targets(key, owners, list, Environment.ProcessId);
		List<int> list3 = new List<int>();
		int num = 0;
		foreach (int item in list2)
		{
			try
			{
				using Process process2 = Process.GetProcessById(item);
				process2.Kill(entireProcessTree: true);
				num++;
			}
			catch (Win32Exception)
			{
				list3.Add(item);
			}
			catch (ArgumentException)
			{
			}
			catch (InvalidOperationException)
			{
			}
			catch (AggregateException)
			{
				list3.Add(item);
			}
		}
		Trace($"Görevi sonlandır ({name}): {list2.Count} süreç, {num} kapatıldı" + ((list3.Count > 0) ? $", {list3.Count} yönetici ile deneniyor" : ""));
		if (list3.Count == 0)
		{
			return;
		}
		try
		{
			using Process process3 = Process.Start(new ProcessStartInfo("taskkill.exe", TaskKill.TaskkillArgs(list3))
			{
				UseShellExecute = true,
				Verb = "runas",
				WindowStyle = ProcessWindowStyle.Hidden
			});
			process3?.WaitForExit(10000);
			Trace($"Görevi sonlandır ({name}): taskkill (yönetici) çıkış kodu {process3?.ExitCode}");
		}
		catch (Win32Exception)
		{
			Trace("Görevi sonlandır (" + name + "): yönetici izni verilmedi");
		}
	}

	private static async Task EndPwa(string name, List<nint> wins)
	{
		foreach (nint win in wins)
		{
			Native.PostMessage(win, 16u, IntPtr.Zero, IntPtr.Zero);
		}
		await Task.Delay(TaskKill.PwaCloseWait);
		List<nint> list = wins.Where(IsWindow).ToList();
		if (list.Count == 0)
		{
			Trace("Görevi sonlandır (" + name + ", PWA): pencere kapandı");
			return;
		}
		foreach (nint item in list)
		{
			Native.GetWindowThreadProcessId(item, out var pid);
			int num = VisibleWindowsOf(pid).Count((nint w) => !wins.Contains(w));
			if (TaskKill.CanKillPwaProcess(num))
			{
				try
				{
					using Process process = Process.GetProcessById((int)pid);
					process.Kill(entireProcessTree: false);
				}
				catch (Exception)
				{
				}
				Trace("Görevi sonlandır (" + name + ", PWA): pencere yanıt vermedi, yalnızca kendi süreci sonlandırıldı");
			}
			else
			{
				Trace($"Görevi sonlandır ({name}, PWA): pencere yanıt vermedi; süreci tarayıcının {num} başka penceresini de taşıdığı için sonlandırılmadı");
			}
		}
	}

	private static List<nint> VisibleWindowsOf(uint pid)
	{
		List<nint> list = new List<nint>();
		Native.EnumWindows(delegate(nint h, nint _)
		{
			if (Native.IsWindowVisible(h))
			{
				Native.GetWindowThreadProcessId(h, out var pid2);
				if (pid2 == pid)
				{
					list.Add(h);
				}
			}
			return true;
		}, IntPtr.Zero);
		return list;
	}

	private static uint FrameChildPid(nint frame, uint framePid)
	{
		uint found = 0u;
		EnumChildWindows(frame, delegate(nint c, nint _)
		{
			Native.GetWindowThreadProcessId(c, out var pid);
			if (pid != 0 && pid != framePid)
			{
				found = pid;
				return false;
			}
			return true;
		}, IntPtr.Zero);
		return found;
	}

	private static void Trace(string line)
	{
		try
		{
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}

	[DllImport("user32.dll")]
	private static extern bool IsWindow(nint h);

	[DllImport("user32.dll")]
	private static extern bool EnumChildWindows(nint parent, Native.EnumWindowsProc cb, nint l);
}
