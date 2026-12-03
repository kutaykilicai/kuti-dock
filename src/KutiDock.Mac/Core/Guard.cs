using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace KutiDock.Mac.Core;

internal static class Guard
{
	public const string SpawnArg = "--guard-spawn";

	public const string WatchArg = "--guard";

	private static string ExePath
	{
		get
		{
			string text = Path.Combine(AppContext.BaseDirectory, "KutiDockGuard.exe");
			if (!File.Exists(text))
			{
				return Environment.ProcessPath;
			}
			return text;
		}
	}

	public static Process? Start()
	{
		try
		{
			using Process process = Process.GetCurrentProcess();
			using Process process2 = Process.Start(new ProcessStartInfo(ExePath)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				ArgumentList = 
				{
					"--guard-spawn",
					process.Id.ToString(),
					process.StartTime.Ticks.ToString()
				}
			});
			if (process2 == null || !process2.WaitForExit(15000))
			{
				return null;
			}
			return (process2.ExitCode > 0) ? Process.GetProcessById(process2.ExitCode) : null;
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Starting the guard");
			return null;
		}
	}

	public static int RunSpawner(string[] args)
	{
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(Environment.ProcessPath)
			{
				UseShellExecute = false,
				CreateNoWindow = true
			};
			processStartInfo.ArgumentList.Add("--guard");
			foreach (string item in args.Skip(1))
			{
				processStartInfo.ArgumentList.Add(item);
			}
			using Process process = Process.Start(processStartInfo);
			return process?.Id ?? 0;
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Starting the guard (intermediate process)");
			return 0;
		}
	}

	public static int RunGuard(string[] args)
	{
		if (args.Length < 3 || !int.TryParse(args[1], out var result) || !long.TryParse(args[2], out var result2))
		{
			return 1;
		}
		try
		{
			using Process process = Process.GetProcessById(result);
			if (process.StartTime.Ticks == result2)
			{
				process.WaitForExit();
			}
		}
		catch (Exception)
		{
		}
		if (TaskbarState.Restore(result))
		{
			Log.Info("The guard restored the taskbar after Kuti Dock ended abnormally");
		}
		return 0;
	}
}
