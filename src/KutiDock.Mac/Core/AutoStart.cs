using System;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace KutiDock.Mac.Core;

internal static class AutoStart
{
	private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string RunOnceKey = "Software\\Microsoft\\Windows\\CurrentVersion\\RunOnce";

	private const string ApprovedKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run";

	private const string ValueName = "KutiDock";

	private const string FallbackValueName = "KutiDockRestoreTaskbar";

	public const string FallbackArg = "--restore-taskbar-if-orphaned";

	public const string AutoStartArg = "--autostart";

	private const string TaskName = "KutiDock";

	private static string Exe => Environment.ProcessPath;

	private static string Command => "\"" + Exe + "\" --autostart";

	public static bool IsEnabled
	{
		get
		{
			try
			{
				using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
				if (!(registryKey?.GetValue("KutiDock") is string a) || !string.Equals(a, Command, StringComparison.OrdinalIgnoreCase))
				{
					return false;
				}
				using RegistryKey registryKey2 = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run");
				return !(registryKey2?.GetValue("KutiDock") is byte[] array) || array.Length <= 0 || (array[0] & 1) == 0;
			}
			catch (Exception ex)
			{
				Log.Error(ex, "Reading the autostart entry");
				return false;
			}
		}
	}

	public static void Ensure()
	{
		RemoveLegacyEntries();
		try
		{
			using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
			{
				if (!(registryKey.GetValue("KutiDock") is string a) || !string.Equals(a, Command, StringComparison.OrdinalIgnoreCase))
				{
					registryKey.SetValue("KutiDock", Command);
					Log.Info("Autostart set: " + Command);
				}
			}
			EnsureLogonTask();
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Setting the autostart entry");
		}
	}

	private static void RemoveLegacyEntries()
	{
		try
		{
			using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true))
			{
				registryKey?.DeleteValue("WinDock", throwOnMissingValue: false);
			}
			using (RegistryKey registryKey2 = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\RunOnce", writable: true))
			{
				registryKey2?.DeleteValue("WinDockRestoreTaskbar", throwOnMissingValue: false);
			}
			using (RegistryKey registryKey3 = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run", writable: true))
			{
				registryKey3?.DeleteValue("WinDock", throwOnMissingValue: false);
			}
			if (RunSchtasks("/Query /TN \"WinDock\"").Code == 0)
			{
				RunSchtasks("/Delete /TN \"WinDock\" /F");
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Removing the autostart entries of the first version");
		}
	}

	public static void SetRestoreFallback(bool enabled)
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\RunOnce");
			if (enabled)
			{
				registryKey.SetValue("KutiDockRestoreTaskbar", Command + " --restore-taskbar-if-orphaned");
			}
			else
			{
				registryKey.DeleteValue("KutiDockRestoreTaskbar", throwOnMissingValue: false);
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Setting the sign-in taskbar restore");
		}
	}

	public static void Set(bool enabled)
	{
		try
		{
			using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
			{
				if (enabled)
				{
					registryKey.SetValue("KutiDock", Command);
				}
				else
				{
					registryKey.DeleteValue("KutiDock", throwOnMissingValue: false);
				}
			}
			using (RegistryKey registryKey2 = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run", writable: true))
			{
				registryKey2?.DeleteValue("KutiDock", throwOnMissingValue: false);
			}
			if (enabled)
			{
				EnsureLogonTask();
			}
			else
			{
				RunSchtasks("/Delete /TN \"KutiDock\" /F");
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Setting the autostart entry");
		}
	}

	private static void EnsureLogonTask()
	{
		try
		{
			string name = WindowsIdentity.GetCurrent().Name;
			string contents = $"<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n  <RegistrationInfo><Description>Starts Kuti Dock at sign-in, without the delay of Run entries.</Description></RegistrationInfo>\r\n  <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>{SecurityElement.Escape(name)}</UserId><Delay>PT0S</Delay></LogonTrigger></Triggers>\r\n  <Principals><Principal id=\"Author\"><UserId>{SecurityElement.Escape(name)}</UserId><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>\r\n  <Settings>\r\n    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\r\n    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\r\n    <Priority>4</Priority>\r\n  </Settings>\r\n  <Actions Context=\"Author\"><Exec><Command>{SecurityElement.Escape(Exe)}</Command><Arguments>{"--autostart"}</Arguments></Exec></Actions>\r\n</Task>";
			(int, string) tuple = RunSchtasks("/Query /TN \"KutiDock\" /XML");
			if (tuple.Item1 != 0 || !tuple.Item2.Contains(SecurityElement.Escape(Exe), StringComparison.OrdinalIgnoreCase))
			{
				string text = Path.Combine(Path.GetTempPath(), "gravitone-task.xml");
				File.WriteAllText(text, contents, Encoding.Unicode);
				(int, string) tuple2 = RunSchtasks($"/Create /TN \"{"KutiDock"}\" /XML \"{text}\" /F");
				File.Delete(text);
				Log.Info((tuple2.Item1 == 0) ? "Sign-in scheduled task created" : $"Scheduled task not created (code {tuple2.Item1}): {tuple2.Item2.Trim()}");
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Creating the scheduled task");
		}
	}

	private static (int Code, string Output) RunSchtasks(string args)
	{
		using Process process = Process.Start(new ProcessStartInfo("schtasks.exe", args)
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		});
		string item = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
		process.WaitForExit(15000);
		return (Code: process.ExitCode, Output: item);
	}
}
