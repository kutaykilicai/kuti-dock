using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace KutiDock.Mac.Core;

internal static class Launcher
{
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct SHELLEXECUTEINFO
	{
		public int cbSize;

		public uint fMask;

		public nint hwnd;

		public string? lpVerb;

		public string? lpFile;

		public string? lpParameters;

		public string? lpDirectory;

		public int nShow;

		public nint hInstApp;

		public nint lpIDList;

		public string? lpClass;

		public nint hkeyClass;

		public uint dwHotKey;

		public nint hIcon;

		public nint hProcess;
	}

	private const uint SEE_MASK_NOASYNC = 256u;

	private const uint SEE_MASK_FLAG_NO_UI = 1024u;

	private const int SW_SHOWNORMAL = 1;

	private const int ERROR_CANCELLED = 1223;

	public static bool CanRunAsAdmin(DockItem item)
	{
		string path = Environment.ExpandEnvironmentVariables(item.Target);
		if (!item.IsStart && !item.IsFolder && !item.IsTrash)
		{
			if (!File.Exists(path))
			{
				return IsWindowsTerminal(item);
			}
			return true;
		}
		return false;
	}

	private static bool IsWindowsTerminal(DockItem item)
	{
		return item.Target.Contains("Microsoft.WindowsTerminal", StringComparison.OrdinalIgnoreCase);
	}

	[DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool ShellExecuteEx(ref SHELLEXECUTEINFO info);

	public static void LaunchAsAdmin(DockItem item, nint owner)
	{
		string text = ElevationTarget(item);
		string directoryName = Path.GetDirectoryName(text);
		SHELLEXECUTEINFO info = new SHELLEXECUTEINFO
		{
			cbSize = Marshal.SizeOf<SHELLEXECUTEINFO>(),
			fMask = 1280u,
			hwnd = owner,
			lpVerb = "runas",
			lpFile = text,
			lpParameters = (string.IsNullOrEmpty(item.Config.Arguments) ? null : item.Config.Arguments),
			lpDirectory = ((File.Exists(text) && !string.IsNullOrEmpty(directoryName)) ? directoryName : null),
			nShow = 1
		};
		if (!ShellExecuteEx(ref info))
		{
			int lastWin32Error = Marshal.GetLastWin32Error();
			if (lastWin32Error != 1223)
			{
				Log.Info($"Launching {item.Name} as administrator ({text}) failed: error {lastWin32Error}");
			}
		}
	}

	private static string ElevationTarget(DockItem item)
	{
		if (IsWindowsTerminal(item))
		{
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft\\WindowsApps\\wt.exe");
			if (!File.Exists(text))
			{
				return "wt.exe";
			}
			return text;
		}
		return Environment.ExpandEnvironmentVariables(item.Target);
	}

	public static void Launch(DockItem item)
	{
		LaunchTarget(item.Target, item.Config.Arguments, item.Name);
	}

	public static void LaunchTarget(string target, string? arguments = null, string? name = null)
	{
		try
		{
			string text = Environment.ExpandEnvironmentVariables(target);
			ProcessStartInfo processStartInfo;
			if (text.StartsWith("shell:", StringComparison.OrdinalIgnoreCase) || ShellItems.IsVirtual(text))
			{
				processStartInfo = new ProcessStartInfo("explorer.exe", text)
				{
					UseShellExecute = true
				};
			}
			else
			{
				processStartInfo = new ProcessStartInfo(text)
				{
					UseShellExecute = true,
					Arguments = (arguments ?? "")
				};
				string directoryName = Path.GetDirectoryName(text);
				if (File.Exists(text) && !string.IsNullOrEmpty(directoryName))
				{
					processStartInfo.WorkingDirectory = directoryName;
				}
			}
			Process.Start(processStartInfo)?.Dispose();
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Launching " + (name ?? target));
		}
	}
}
