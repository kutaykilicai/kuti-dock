using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using KutiDock.Core;

namespace KutiDock;

internal static class Optimizer
{
	public sealed record TempScan(long UserBytes, int UserFiles, long WinBytes, int WinFiles)
	{
		public long Total => UserBytes + WinBytes;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	private struct TOKEN_PRIVILEGES
	{
		public int Count;

		public long Luid;

		public int Attributes;
	}

	public const string AdminArg = "--yonetici-optimizasyon";

	private const uint PROCESS_SET_QUOTA = 256u;

	private static readonly TimeSpan MinAge = TimeSpan.FromHours(24.0);

	private static string WinTemp => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");

	private static string UserTemp => Path.GetTempPath();

	[DllImport("psapi.dll")]
	private static extern bool EmptyWorkingSet(nint h);

	[DllImport("dnsapi.dll")]
	private static extern bool DnsFlushResolverCache();

	public static bool FlushDns()
	{
		try
		{
			return DnsFlushResolverCache();
		}
		catch (Exception)
		{
			return false;
		}
	}

	public static string RunningGame()
	{
		Process[] processes = Process.GetProcesses();
		foreach (Process process in processes)
		{
			try
			{
				string path = (OptimizeRules.IsGame(process.ProcessName, null) ? null : Native.ProcessPath((uint)process.Id));
				if (OptimizeRules.IsGame(process.ProcessName, path))
				{
					return process.ProcessName;
				}
			}
			catch (Exception)
			{
			}
			finally
			{
				process.Dispose();
			}
		}
		return null;
	}

	public static int TrimWorkingSets()
	{
		int num = 0;
		int processId = Environment.ProcessId;
		Process[] processes = Process.GetProcesses();
		foreach (Process process in processes)
		{
			try
			{
				if (process.Id == processId || process.Id <= 4)
				{
					continue;
				}
				string path = Native.ProcessPath((uint)process.Id);
				if (OptimizeRules.IsProtected(process.ProcessName, path))
				{
					continue;
				}
				nint num2 = Native.OpenProcess(4352u, inherit: false, (uint)process.Id);
				if (num2 == IntPtr.Zero)
				{
					continue;
				}
				try
				{
					if (EmptyWorkingSet(num2))
					{
						num++;
					}
				}
				finally
				{
					Native.CloseHandle(num2);
				}
			}
			catch (Exception)
			{
			}
			finally
			{
				process.Dispose();
			}
		}
		return num;
	}

	public static Task<bool> PurgeStandbyAsync()
	{
		return RunElevated("standby");
	}

	public static async Task<TempScan> ScanAsync()
	{
		(long, int) tuple = await Task.Run(() => Measure(UserTemp));
		long ub = tuple.Item1;
		int uf = tuple.Item2;
		long wb = 0L;
		int wf = 0;
		string tmp = Path.Combine(Path.GetTempPath(), "kutaydock-wintemp.txt");
		try
		{
			File.Delete(tmp);
			if (await RunElevated("scan", tmp) && File.Exists(tmp))
			{
				string[] array = File.ReadAllText(tmp).Split(';');
				long.TryParse(array[0], out wb);
				if (array.Length > 1)
				{
					int.TryParse(array[1], out wf);
				}
			}
		}
		catch (Exception)
		{
		}
		finally
		{
			try
			{
				File.Delete(tmp);
			}
			catch (Exception)
			{
			}
		}
		return new TempScan(ub, uf, wb, wf);
	}

	public static async Task<long> CleanAsync(bool windowsTemp)
	{
		long freed = await Task.Run(() => Delete(UserTemp));
		if (windowsTemp)
		{
			await RunElevated("clean");
		}
		try
		{
			DnsFlushResolverCache();
		}
		catch (Exception)
		{
		}
		return freed;
	}

	private static (long bytes, int files) Measure(string dir)
	{
		long num = 0L;
		int num2 = 0;
		foreach (FileInfo item in Files(dir))
		{
			num += item.Length;
			num2++;
		}
		return (bytes: num, files: num2);
	}

	private static long Delete(string dir)
	{
		long num = 0L;
		foreach (FileInfo item in Files(dir))
		{
			try
			{
				long length = item.Length;
				item.Delete();
				num += length;
			}
			catch (Exception)
			{
			}
		}
		foreach (string item2 in from x in SafeDirs(dir)
			orderby x.Length descending
			select x)
		{
			try
			{
				if (!Directory.EnumerateFileSystemEntries(item2).Any())
				{
					Directory.Delete(item2);
				}
			}
			catch (Exception)
			{
			}
		}
		return num;
	}

	private static IEnumerable<FileInfo> Files(string dir)
	{
		DateTime cutoff = DateTime.Now - MinAge;
		EnumerationOptions enumerationOptions = new EnumerationOptions
		{
			RecurseSubdirectories = true,
			IgnoreInaccessible = true,
			AttributesToSkip = (FileAttributes.System | FileAttributes.ReparsePoint)
		};
		IEnumerable<FileInfo> enumerable;
		try
		{
			enumerable = new DirectoryInfo(dir).EnumerateFiles("*", enumerationOptions);
		}
		catch (Exception)
		{
			yield break;
		}
		foreach (FileInfo item in enumerable)
		{
			bool flag;
			try
			{
				flag = item.LastWriteTime < cutoff && item.LastAccessTime < cutoff;
			}
			catch (Exception)
			{
				continue;
			}
			if (flag)
			{
				yield return item;
			}
		}
	}

	private static IEnumerable<string> SafeDirs(string dir)
	{
		try
		{
			return Directory.EnumerateDirectories(dir, "*", new EnumerationOptions
			{
				RecurseSubdirectories = true,
				IgnoreInaccessible = true,
				AttributesToSkip = FileAttributes.ReparsePoint
			}).ToList();
		}
		catch (Exception)
		{
			return Array.Empty<string>();
		}
	}

	private static Task<bool> RunElevated(params string[] args)
	{
		return Task.Run(delegate
		{
			try
			{
				using Process process = Process.Start(new ProcessStartInfo(Environment.ProcessPath)
				{
					UseShellExecute = true,
					Verb = "runas",
					WindowStyle = ProcessWindowStyle.Hidden,
					Arguments = "--yonetici-optimizasyon " + string.Join(" ", args.Select((string a) => "\"" + a + "\""))
				});
				if (process == null || !process.WaitForExit(120000))
				{
					return false;
				}
				return process.ExitCode == 0;
			}
			catch (Exception)
			{
				return false;
			}
		});
	}

	[DllImport("ntdll.dll")]
	private static extern int NtSetSystemInformation(int cls, ref int info, int len);

	[DllImport("advapi32.dll", SetLastError = true)]
	private static extern bool OpenProcessToken(nint p, uint access, out nint token);

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool LookupPrivilegeValue(string sys, string name, out long luid);

	[DllImport("advapi32.dll", SetLastError = true)]
	private static extern bool AdjustTokenPrivileges(nint t, bool disableAll, ref TOKEN_PRIVILEGES np, int len, nint prev, nint retLen);

	public static int RunAdmin(string[] args)
	{
		try
		{
			switch ((args.Length > 1) ? args[1] : "")
			{
			case "standby":
			{
				Enable("SeProfileSingleProcessPrivilege");
				int info = 4;
				return (NtSetSystemInformation(80, ref info, 4) != 0) ? 2 : 0;
			}
			case "scan":
				var (value, value2) = Measure(WinTemp);
				File.WriteAllText(args[2], $"{value};{value2}");
				return 0;
			case "clean":
				Delete(WinTemp);
				return 0;
			}
		}
		catch (Exception)
		{
		}
		return 1;
	}

	private static void Enable(string privilege)
	{
		if (!OpenProcessToken(Process.GetCurrentProcess().Handle, 40u, out var token))
		{
			return;
		}
		try
		{
			if (LookupPrivilegeValue(null, privilege, out var luid))
			{
				TOKEN_PRIVILEGES np = new TOKEN_PRIVILEGES
				{
					Count = 1,
					Luid = luid,
					Attributes = 2
				};
				AdjustTokenPrivileges(token, disableAll: false, ref np, 0, IntPtr.Zero, IntPtr.Zero);
			}
		}
		finally
		{
			Native.CloseHandle(token);
		}
	}
}
