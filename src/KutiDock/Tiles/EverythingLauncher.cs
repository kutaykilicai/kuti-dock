using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal static class EverythingLauncher
{
	private static readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

	internal static string ExePath => Exe;

	private static string Exe => EverythingIpc.FindExe(File.Exists, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));

	private static string OwnerPath => Path.Combine(Services.DataDir, "everything-dock.txt");

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern nint FindWindow(string cls, string name);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(nint h);

	[DllImport("user32.dll")]
	private static extern nint SendMessageTimeout(nint h, int msg, nint w, nint l, int flags, int timeout, out nint result);

	public static bool DbLoaded()
	{
		nint num = FindWindow("EVERYTHING_TASKBAR_NOTIFICATION", null);
		if (num == IntPtr.Zero)
		{
			return false;
		}
		if (SendMessageTimeout(num, 1024, new IntPtr(401), IntPtr.Zero, 2, 1000, out var result) != IntPtr.Zero)
		{
			return result != IntPtr.Zero;
		}
		return false;
	}

	public static bool MainWindowVisible()
	{
		nint num = FindWindow("EVERYTHING", null);
		if (num != IntPtr.Zero)
		{
			return IsWindowVisible(num);
		}
		return false;
	}

	public static async Task<bool> EnsureRunning(bool waitForDb = true)
	{
		await _gate.WaitAsync();
		try
		{
			if (!EverythingClient.Running)
			{
				string exe = Exe;
				if (exe == null)
				{
					Trace("bulunamadı (Program Files\\Everything\\Everything.exe yok)");
					return false;
				}
				try
				{
					using Process process = Process.Start(new ProcessStartInfo(exe, "-startup")
					{
						UseShellExecute = false,
						CreateNoWindow = true
					});
					if (process != null)
					{
						Directory.CreateDirectory(Services.DataDir);
						File.WriteAllText(OwnerPath, new OwnedEverything(process.Id, process.StartTime.ToUniversalTime()).Serialize());
						Trace($"arka planda başlatıldı (pid {process.Id})");
					}
				}
				catch (Exception ex)
				{
					Trace("başlatılamadı: " + ex.Message);
					return false;
				}
				Stopwatch sw = Stopwatch.StartNew();
				while (!EverythingClient.Running && sw.Elapsed < EverythingPolicy.WindowWait)
				{
					await Task.Delay(100);
				}
				if (!EverythingClient.Running)
				{
					Trace("başlatıldı ama IPC penceresi gelmedi");
					return false;
				}
			}
			if (waitForDb)
			{
				Stopwatch sw = Stopwatch.StartNew();
				while (!DbLoaded() && sw.Elapsed < EverythingPolicy.DbWait)
				{
					await Task.Delay(200);
				}
				if (!DbLoaded())
				{
					Trace("veritabanı 20 sn'de yüklenmedi; arama yine de denenecek");
				}
			}
			return true;
		}
		finally
		{
			_gate.Release();
		}
	}

	public static void StopIfStartedByDock()
	{
		OwnedEverything ownedEverything = null;
		try
		{
			if (File.Exists(OwnerPath))
			{
				ownedEverything = OwnedEverything.Parse(File.ReadAllText(OwnerPath));
			}
		}
		catch (Exception)
		{
		}
		if (ownedEverything == null)
		{
			Trace("kapatılmadı: dock başlatmamış (Kutay'ın kendi açtığı ya da çalışmıyor)");
			return;
		}
		int? runningPid = null;
		DateTime? runningStartUtc = null;
		try
		{
			using Process process = Process.GetProcessById(ownedEverything.Pid);
			if (process.ProcessName.Equals("Everything", StringComparison.OrdinalIgnoreCase))
			{
				runningPid = process.Id;
				runningStartUtc = process.StartTime.ToUniversalTime();
			}
		}
		catch (Exception)
		{
		}
		bool flag = MainWindowVisible();
		if (!EverythingPolicy.ShouldExit(ownedEverything, runningPid, runningStartUtc, flag))
		{
			Trace((flag && runningPid.HasValue) ? "kapatılmadı: Everything penceresi açık (kullanılıyor)" : "kapatılmadı: dock'un başlattığı süreç artık çalışmıyor");
			if (!flag || !runningPid.HasValue)
			{
				TryDelete();
			}
			return;
		}
		string exe = Exe;
		if (exe != null)
		{
			try
			{
				Process.Start(new ProcessStartInfo(exe, "-exit")
				{
					UseShellExecute = false,
					CreateNoWindow = true
				})?.Dispose();
				Trace($"anahtar kapatıldı: dock'un başlattığı Everything kapatıldı (pid {ownedEverything.Pid})");
			}
			catch (Exception ex3)
			{
				Trace("kapatılamadı: " + ex3.Message);
			}
			TryDelete();
		}
	}

	private static void TryDelete()
	{
		try
		{
			File.Delete(OwnerPath);
		}
		catch (Exception)
		{
		}
	}

	private static void Trace(string line)
	{
		try
		{
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} Everything: {line}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}
}
