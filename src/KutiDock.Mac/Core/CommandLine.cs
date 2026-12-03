using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

namespace KutiDock.Mac.Core;

internal static class CommandLine
{
	public const string QuitMessageName = "KutiDock.Quit";

	private static bool _attached;

	public static string Version
	{
		get
		{
			AssemblyInformationalVersionAttribute? assemblyInformationalVersionAttribute = typeof(CommandLine).Assembly.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), inherit: false).OfType<AssemblyInformationalVersionAttribute>().FirstOrDefault();
			return ((assemblyInformationalVersionAttribute != null) ? assemblyInformationalVersionAttribute.InformationalVersion.Split('+')[0] : null) ?? "0.0.0";
		}
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern nint FindWindow(string? className, string? windowName);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern uint RegisterWindowMessage(string message);

	[DllImport("user32.dll")]
	private static extern bool PostMessage(nint hwnd, uint msg, nint wParam, nint lParam);

	[DllImport("kernel32.dll")]
	private static extern bool AttachConsole(int processId);

	public static int? Run(string[] args)
	{
		switch (args.FirstOrDefault())
		{
		case "--quit":
			return (!Quit()) ? 1 : 0;
		case "--uninstall":
			Quit();
			TaskbarState.Restore(null, force: true);
			AutoStart.Set(enabled: false);
			AutoStart.SetRestoreFallback(enabled: false);
			return 0;
		case "--set-autostart":
			return SetAutostart(args.ElementAtOrDefault(1));
		case "--selftest":
			return SelfTest();
		case "--version":
			Print(Version);
			return 0;
		default:
			return null;
		}
	}

	private static bool Quit()
	{
		List<Process> list = (from p in Process.GetProcessesByName("Kuti Dock")
			where p.Id != Environment.ProcessId
			select p).ToList();
		if (list.Count == 0)
		{
			return true;
		}
		nint num = FindWindow(null, "Kuti Dock");
		if (num != IntPtr.Zero)
		{
			PostMessage(num, RegisterWindowMessage("KutiDock.Quit"), IntPtr.Zero, IntPtr.Zero);
		}
		if (!list.All((Process p) => p.WaitForExit(8000)))
		{
			foreach (Process item in list.Where((Process p) => !p.HasExited))
			{
				item.Kill();
			}
		}
		Process[] processesByName = Process.GetProcessesByName("Kuti DockGuard");
		for (int num2 = 0; num2 < processesByName.Length; num2++)
		{
			processesByName[num2].WaitForExit(5000);
		}
		return true;
	}

	private static int SetAutostart(string? value)
	{
		bool flag;
		switch (value)
		{
		case "on":
		case "1":
		case "true":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		bool flag2 = flag;
		DockConfig dockConfig = DockConfig.LoadOrCreate();
		dockConfig.Settings.StartWithWindows = flag2;
		dockConfig.Save();
		AutoStart.Set(flag2);
		return 0;
	}

	private static int SelfTest()
	{
		int failures = 0;
		Print("Kuti Dock " + Version + " self-test");
		Check("displays", delegate
		{
			List<Display> list = Displays.All();
			if (list.Count == 0)
			{
				throw new InvalidOperationException("no display");
			}
			return string.Join(", ", list.Select((Display d) => $"{d.DeviceName} {d.Bounds.Width}x{d.Bounds.Height} @{d.Scale:0.##}"));
		});
		Check("language", delegate
		{
			Loc.Init("tr");
			string text = Loc.T("Quit {0}", "Kuti Dock");
			Loc.Init("en");
			string text2 = Loc.T("Quit {0}", "Kuti Dock");
			if (text == text2)
			{
				throw new InvalidOperationException("Italian table not used");
			}
			return text2 + " / " + text;
		});
		Check("layout", delegate
		{
			DockMetrics m = new DockMetrics(48.0, 80.0, DockEdge.Bottom);
			DockLayout dockLayout = new DockLayout();
			List<DockSlot> slots = Enumerable.Repeat(new DockSlot(IsIcon: true, 1.0), 10).ToList();
			dockLayout.Compute(m, slots, 1920.0, 960.0, 1.0);
			if (dockLayout.PlateStart < 0.0 || dockLayout.PlateEnd > 1920.0)
			{
				throw new InvalidOperationException("plate off screen");
			}
			return $"plate {dockLayout.PlateStart:0}..{dockLayout.PlateEnd:0}";
		});
		Check("shell icons", delegate
		{
			BitmapSource bitmapSource = ShellItems.Icon(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));
			if (bitmapSource == null)
			{
				throw new InvalidOperationException("no icon");
			}
			return $"{bitmapSource.Width}x{bitmapSource.Height}";
		});
		Check("taskbar", () => (TaskbarState.FindExplorerTray() == IntPtr.Zero) ? "no Explorer taskbar (service session)" : "Explorer taskbar found");
		Print((failures == 0) ? "passed" : $"{failures} failed");
		return (failures != 0) ? 1 : 0;
		void Check(string name, Func<string> test)
		{
			try
			{
				Print("ok    " + name + ": " + test());
			}
			catch (Exception ex)
			{
				failures++;
				Print($"FAIL  {name}: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	private static void Print(string line)
	{
		if (!_attached)
		{
			AttachConsole(-1);
			_attached = true;
		}
		try
		{
			Console.WriteLine(line);
		}
		catch (IOException)
		{
		}
	}
}
