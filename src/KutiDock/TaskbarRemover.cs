using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Windows.Threading;
using KutiDock.Mac.Core;
using Microsoft.Win32;

namespace KutiDock;

internal static class TaskbarRemover
{
	private delegate void WinEventProc(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time);

	private sealed record Marker(int OriginalState, int OwnerPid);

	private sealed class MutexLock : IDisposable
	{
		private readonly Mutex _m;

		private readonly bool _owned;

		public MutexLock(Mutex m)
		{
			_m = m;
			try
			{
				_owned = m.WaitOne(TimeSpan.FromSeconds(5.0));
			}
			catch (AbandonedMutexException)
			{
				_owned = true;
			}
		}

		public void Dispose()
		{
			if (_owned)
			{
				_m.ReleaseMutex();
			}
			_m.Dispose();
		}
	}

	public const string GuardArg = "--gorev-cubugu-bekci";

	private const string Primary = "Shell_TrayWnd";

	private const string Secondary = "Shell_SecondaryTrayWnd";

	private const uint EVENT_OBJECT_SHOW = 32770u;

	private const uint WINEVENT_OUTOFCONTEXT = 0u;

	private const uint WINEVENT_SKIPOWNPROCESS = 2u;

	private const int OBJID_WINDOW = 0;

	private static readonly WinEventProc Proc = OnShow;

	private static nint _hook;

	private static DispatcherTimer _enforce;

	private static Process _guard;

	private static bool _active;

	private static int _suppress;

	private static volatile bool _hideNow;

	private static Dispatcher _hookThread;

	private static string MarkerPath => Path.Combine(Services.DataDir, "gorev-cubugu.json");

	public static bool Active => _active;

	public static bool Suppressing => _suppress > 0;

	[DllImport("user32.dll")]
	private static extern nint SetWinEventHook(uint min, uint max, nint mod, WinEventProc proc, uint pid, uint tid, uint flags);

	[DllImport("user32.dll")]
	private static extern bool UnhookWinEvent(nint hook);

	public static void SetEnabled(bool on)
	{
		if (on == _active)
		{
			return;
		}
		_active = on;
		if (on)
		{
			Hide();
			Hook();
			if (_enforce == null)
			{
				_enforce = new DispatcherTimer
				{
					Interval = TimeSpan.FromSeconds(1.0)
				};
			}
			_enforce.Tick -= Enforce;
			_enforce.Tick += Enforce;
			_enforce.Start();
			StartGuard();
		}
		else
		{
			_enforce?.Stop();
			if (_suppress == 0)
			{
				Unhook();
			}
			Restore(Environment.ProcessId);
		}
	}

	public static void RestoreOrphaned()
	{
		Marker marker = ReadMarker();
		if (marker != null && !IsRunning(marker.OwnerPid))
		{
			Restore(marker.OwnerPid);
		}
	}

	public static void OpenStart()
	{
		if (_active)
		{
			Native.PressKeys(91);
			return;
		}
		List<nint> wasVisible = new List<nint>();
		foreach (nint item in Bars())
		{
			if (Native.IsWindowVisible(item))
			{
				wasVisible.Add(item);
				Native.ShowWindow(item, 0);
			}
		}
		_suppress++;
		Hook();
		Native.PressKeys(91);
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(200.0)
		};
		DateTime started = DateTime.Now;
		t.Tick += delegate
		{
			TimeSpan timeSpan = DateTime.Now - started;
			if (!(timeSpan < TimeSpan.FromMinutes(5.0)) || (!(timeSpan < TimeSpan.FromSeconds(1.0)) && !StartIsOpen()))
			{
				t.Stop();
				_suppress--;
				if (_suppress == 0 && !_active)
				{
					Unhook();
				}
				if (!_active)
				{
					foreach (nint item2 in wasVisible)
					{
						Native.ShowWindow(item2, 8);
					}
				}
			}
		};
		t.Start();
	}

	private static bool StartIsOpen()
	{
		Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out var pid);
		try
		{
			using Process process = Process.GetProcessById((int)pid);
			bool result;
			switch (process.ProcessName)
			{
			case "StartMenuExperienceHost":
			case "SearchHost":
			case "SearchApp":
				result = true;
				break;
			default:
				result = false;
				break;
			}
			return result;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static void OnShow(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time)
	{
		if (obj == 0 && child == 0 && _hideNow)
		{
			string text = Native.ClassName(hwnd);
			if ((text == "Shell_TrayWnd" || text == "Shell_SecondaryTrayWnd") ? true : false)
			{
				Native.ShowWindowAsync(hwnd, 0);
			}
		}
	}

	private static void Hook()
	{
		_hideNow = true;
		if (_hook != IntPtr.Zero)
		{
			return;
		}
		if (_hookThread == null)
		{
			ManualResetEventSlim ready = new ManualResetEventSlim();
			Thread thread = new Thread((ThreadStart)delegate
			{
				_hookThread = Dispatcher.CurrentDispatcher;
				ready.Set();
				Dispatcher.Run();
			});
			thread.IsBackground = true;
			thread.Name = "Kuti Dock görev çubuğu";
			thread.SetApartmentState(ApartmentState.STA);
			thread.Start();
			ready.Wait(2000);
		}
		_hookThread?.Invoke(delegate
		{
			if (_hook == IntPtr.Zero)
			{
				_hook = SetWinEventHook(32770u, 32770u, IntPtr.Zero, Proc, 0u, 0u, 2u);
			}
		});
	}

	private static void Unhook()
	{
		_hideNow = false;
		if (_hook != IntPtr.Zero)
		{
			nint h = _hook;
			_hook = IntPtr.Zero;
			_hookThread?.Invoke(() => UnhookWinEvent(h));
		}
	}

	private static void Enforce(object sender, EventArgs e)
	{
		if (!_active)
		{
			return;
		}
		nint num = Tray();
		if (num != IntPtr.Zero)
		{
			if ((GetState(num) & 1) == 0)
			{
				Hide();
			}
			else
			{
				HideBars();
			}
			if (_hook == IntPtr.Zero)
			{
				Hook();
			}
			if (_guard == null || _guard.HasExited)
			{
				StartGuard();
			}
		}
	}

	private static void Hide()
	{
		nint num = Tray();
		if (num == IntPtr.Zero)
		{
			return;
		}
		using (Lock())
		{
			Marker marker = ReadMarker();
			if (marker == null || marker.OwnerPid != Environment.ProcessId)
			{
				WriteMarker(new Marker(marker?.OriginalState ?? GetState(num), Environment.ProcessId));
			}
			if ((GetState(num) & 1) == 0)
			{
				SetState(num, 3);
			}
		}
		HideBars();
	}

	private static nint Tray()
	{
		return TaskbarState.FindExplorerTray();
	}

	private static void HideBars()
	{
		foreach (nint item in Bars())
		{
			if (Native.IsWindowVisible(item))
			{
				Native.ShowWindow(item, 0);
			}
		}
	}

	private static List<nint> Bars()
	{
		List<nint> list = new List<nint>();
		nint num = Tray();
		if (num != IntPtr.Zero)
		{
			list.Add(num);
		}
		num = IntPtr.Zero;
		while ((num = Native.FindWindowEx(IntPtr.Zero, num, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
		{
			list.Add(num);
		}
		return list;
	}

	public static void TransferOwner(int newPid)
	{
		if (newPid <= 0)
		{
			return;
		}
		using (Lock())
		{
			Marker marker = ReadMarker();
			if (!(marker == null) && marker.OwnerPid == Environment.ProcessId)
			{
				WriteMarker(new Marker(marker.OriginalState, newPid));
			}
		}
	}

	public static bool Restore(int ownerPid)
	{
		using (Lock())
		{
			Marker marker = ReadMarker();
			if (marker == null || marker.OwnerPid != ownerPid)
			{
				return false;
			}
			nint num = Tray();
			if (num == IntPtr.Zero)
			{
				return false;
			}
			SetState(num, marker.OriginalState);
			PersistAutoHide((marker.OriginalState & 1) != 0);
			foreach (nint item in Bars())
			{
				Native.ShowWindow(item, 8);
			}
			try
			{
				File.Delete(MarkerPath);
			}
			catch (Exception)
			{
			}
			return true;
		}
	}

	private static void PersistAutoHide(bool autoHide)
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StuckRects3", writable: true);
			if (registryKey?.GetValue("Settings") is byte[] array && array.Length > 8)
			{
				byte b = (byte)(autoHide ? (array[8] | 1) : (array[8] & -2));
				if (b != array[8])
				{
					array[8] = b;
					registryKey.SetValue("Settings", array, RegistryValueKind.Binary);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static void StartGuard()
	{
		try
		{
			using Process process = Process.GetCurrentProcess();
			_guard = Process.Start(new ProcessStartInfo(Environment.ProcessPath)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				ArgumentList = 
				{
					"--gorev-cubugu-bekci",
					process.Id.ToString(),
					process.StartTime.Ticks.ToString()
				}
			});
		}
		catch (Exception)
		{
			_guard = null;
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
		for (int i = 0; i < 60; i++)
		{
			if (Restore(result))
			{
				break;
			}
			Marker marker = ReadMarker();
			if ((object)marker == null || marker.OwnerPid != result)
			{
				break;
			}
			Thread.Sleep(1000);
		}
		return 0;
	}

	private static bool IsRunning(int pid)
	{
		try
		{
			using Process process = Process.GetProcessById(pid);
			return process.ProcessName.Equals("KutiDock", StringComparison.OrdinalIgnoreCase);
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static int GetState(nint tray)
	{
		Native.APPBARDATA d = new Native.APPBARDATA
		{
			cbSize = Marshal.SizeOf<Native.APPBARDATA>(),
			hWnd = tray
		};
		return (int)((UIntPtr)Native.SHAppBarMessage(4u, ref d)).ToUInt32();
	}

	private static void SetState(nint tray, int st)
	{
		Native.APPBARDATA d = new Native.APPBARDATA
		{
			cbSize = Marshal.SizeOf<Native.APPBARDATA>(),
			hWnd = tray,
			lParam = new IntPtr(st)
		};
		Native.SHAppBarMessage(10u, ref d);
	}

	private static Marker ReadMarker()
	{
		try
		{
			return File.Exists(MarkerPath) ? JsonSerializer.Deserialize<Marker>(File.ReadAllText(MarkerPath)) : null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static void WriteMarker(Marker m)
	{
		try
		{
			Directory.CreateDirectory(Services.DataDir);
			File.WriteAllText(MarkerPath + ".tmp", JsonSerializer.Serialize(m));
			File.Move(MarkerPath + ".tmp", MarkerPath, overwrite: true);
		}
		catch (Exception)
		{
		}
	}

	private static IDisposable Lock()
	{
		return new MutexLock(new Mutex(initiallyOwned: false, "Local\\KutiDock.GorevCubugu"));
	}
}
