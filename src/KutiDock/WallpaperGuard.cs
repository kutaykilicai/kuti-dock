using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using KutiDock.Core;
using Microsoft.Win32;

namespace KutiDock;

internal sealed class WallpaperGuard
{
	private static readonly string Layout = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Lively Wallpaper", "WallpaperLayout.json");

	private readonly DispatcherTimer _periodic;

	private readonly DispatcherTimer _once;

	private DateTime? _lastRun;

	private string _reason = "açılış";

	private static string Script => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "LivelyGeriYukle", "LivelyGeriYukle.ps1"));

	public WallpaperGuard(Dispatcher d)
	{
		_periodic = new DispatcherTimer(WallpaperGuardPolicy.Periodic, DispatcherPriority.Background, delegate
		{
			Check("periyodik");
		}, d);
		_once = new DispatcherTimer(DispatcherPriority.Background, d);
		_once.Tick += delegate
		{
			_once.Stop();
			Check(_reason);
		};
	}

	public void Start()
	{
		Schedule(WallpaperGuardPolicy.AfterDockStart, "dock açılışı");
		_periodic.Start();
		SystemEvents.DisplaySettingsChanged += delegate
		{
			Wake("ekran değişikliği");
		};
		SystemEvents.PowerModeChanged += delegate(object _, PowerModeChangedEventArgs e)
		{
			if (e.Mode == PowerModes.Resume)
			{
				Wake("uyanış");
			}
		};
	}

	public void Wake(string reason)
	{
		_once.Dispatcher.BeginInvoke((Action)delegate
		{
			Schedule(WallpaperGuardPolicy.AfterDisplayChange, reason);
		});
	}

	private void Schedule(TimeSpan after, string reason)
	{
		_reason = reason;
		_once.Stop();
		_once.Interval = after;
		_once.Start();
	}

	private void Check(string reason)
	{
		try
		{
			bool flag = Process.GetProcessesByName("Lively").Length != 0;
			if (!flag)
			{
				return;
			}
			int num = 0;
			Process[] processesByName = Process.GetProcessesByName("mpv");
			foreach (Process process in processesByName)
			{
				try
				{
					ProcessModule? mainModule = process.MainModule;
					if (mainModule != null && mainModule.FileName?.Contains("Lively Wallpaper", StringComparison.OrdinalIgnoreCase) == true)
					{
						num++;
					}
				}
				catch (Exception)
				{
					num++;
				}
				finally
				{
					process.Dispose();
				}
			}
			int? num2 = null;
			try
			{
				num2 = (File.Exists(Layout) ? WallpaperGuardPolicy.LayoutCount(File.ReadAllText(Layout)) : ((int?)null));
			}
			catch (Exception)
			{
			}
			nint foregroundWindow = Native.GetForegroundWindow();
			bool flag2 = foregroundWindow != IntPtr.Zero && Native.ForegroundIsFullscreenOn(Native.MonitorFromWindow(foregroundWindow, 2u));
			string script = Script;
			if (!WallpaperGuardPolicy.ShouldRestore(flag, num2, num, flag2, File.Exists(script), _lastRun, DateTime.UtcNow))
			{
				if (WallpaperGuardPolicy.Missing(num2, num))
				{
					Log($"eksik ama çalıştırılmadı ({reason}; tam ekran={flag2}, betik={File.Exists(script)})");
				}
			}
			else
			{
				_lastRun = DateTime.UtcNow;
				Log($"duvar kağıdı eksik ({reason}; düzen={num2?.ToString() ?? "?"}, oynatıcı={num}); geri yükleme betiği çalıştırıldı");
				Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + script + "\" -Mod Kontrol")
				{
					UseShellExecute = false,
					CreateNoWindow = true,
					WorkingDirectory = Path.GetDirectoryName(script)
				})?.Dispose();
			}
		}
		catch (Exception ex3)
		{
			Log("kontrol hatası (" + ex3.GetType().Name + ")");
		}
	}

	private static void Log(string msg)
	{
		try
		{
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} Duvar kağıdı bekçisi: {msg}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}
}
