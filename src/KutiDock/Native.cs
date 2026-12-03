using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using KutiDock.Core;
using KutiDock.Mac.Core;
using Microsoft.Win32;

namespace KutiDock;

internal static class Native
{
	public delegate bool EnumWindowsProc(nint hWnd, nint lParam);

	public struct RECT
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	public struct POINT
	{
		public int X;

		public int Y;
	}

	public struct MONITORINFO
	{
		public int cbSize;

		public RECT rcMonitor;

		public RECT rcWork;

		public uint dwFlags;
	}

	public struct FILETIME
	{
		public uint Low;

		public uint High;

		public ulong Value => ((ulong)High << 32) | Low;
	}

	public struct MEMORYSTATUSEX
	{
		public uint dwLength;

		public uint dwMemoryLoad;

		public ulong ullTotalPhys;

		public ulong ullAvailPhys;

		public ulong ullTotalPageFile;

		public ulong ullAvailPageFile;

		public ulong ullTotalVirtual;

		public ulong ullAvailVirtual;

		public ulong ullAvailExtendedVirtual;
	}

	public struct SYSTEM_POWER_STATUS
	{
		public byte ACLineStatus;

		public byte BatteryFlag;

		public byte BatteryLifePercent;

		public byte SystemStatusFlag;

		public int BatteryLifeTime;

		public int BatteryFullLifeTime;
	}

	public struct LASTINPUTINFO
	{
		public uint cbSize;

		public uint dwTime;
	}

	private struct ACCENT_POLICY
	{
		public int AccentState;

		public int AccentFlags;

		public int GradientColor;

		public int AnimationId;
	}

	private struct WINCOMPATTRDATA
	{
		public int Attribute;

		public nint Data;

		public int SizeOfData;
	}

	public struct APPBARDATA
	{
		public int cbSize;

		public nint hWnd;

		public uint uCallbackMessage;

		public uint uEdge;

		public RECT rc;

		public nint lParam;
	}

	[ComImport]
	[Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IPropertyStore
	{
		[PreserveSig]
		int GetCount(out uint c);

		[PreserveSig]
		int GetAt(uint i, out PROPERTYKEY k);

		[PreserveSig]
		int GetValue(ref PROPERTYKEY k, out PROPVARIANT v);
	}

	private struct PROPERTYKEY
	{
		public Guid fmtid;

		public uint pid;
	}

	[StructLayout(LayoutKind.Explicit, Size = 24)]
	private struct PROPVARIANT
	{
		[FieldOffset(0)]
		public ushort vt;

		[FieldOffset(8)]
		public nint p;
	}

	public const int GWL_STYLE = -16;

	public const int GWL_EXSTYLE = -20;

	public const int WS_EX_TOOLWINDOW = 128;

	public const int WS_EX_NOACTIVATE = 134217728;

	public const int WS_EX_APPWINDOW = 262144;

	public const int SW_RESTORE = 9;

	public const int SW_MINIMIZE = 6;

	public const int SW_SHOW = 5;

	public const uint GW_OWNER = 4u;

	public const uint GW_HWNDPREV = 3u;

	public const uint SWP_NOMOVE = 2u;

	public const int DWMWA_CLOAKED = 14;

	public const uint WM_CLOSE = 16u;

	public const uint SWP_NOSIZE = 1u;

	public const uint SWP_NOZORDER = 4u;

	public const uint SWP_NOACTIVATE = 16u;

	public const uint PROCESS_QUERY_LIMITED_INFORMATION = 4096u;

	public const int SW_HIDE = 0;

	public const int SW_SHOWNA = 8;

	public const byte VK_LWIN = 91;

	private const uint KEYUP = 2u;

	public const uint SPI_SETWORKAREA = 47u;

	public const uint SPIF_SENDCHANGE = 2u;

	public const uint ABM_NEW = 0u;

	public const uint ABM_REMOVE = 1u;

	public const uint ABM_QUERYPOS = 2u;

	public const uint ABM_SETPOS = 3u;

	public const uint ABM_GETSTATE = 4u;

	public const uint ABM_SETSTATE = 10u;

	public const uint ABE_TOP = 1u;

	public const uint ABE_BOTTOM = 3u;

	public const int ABS_AUTOHIDE = 1;

	public const int ABS_ALWAYSONTOP = 2;

	private static readonly HashSet<string> ShellClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow" };

	private const long WS_CAPTION = 12582912L;

	public const uint MONITOR_DEFAULTTONULL = 0u;

	public const uint MONITOR_DEFAULTTOPRIMARY = 1u;

	public const uint MONITOR_DEFAULTTONEAREST = 2u;

	[DllImport("user32.dll")]
	public static extern bool EnumWindows(EnumWindowsProc cb, nint lParam);

	[DllImport("user32.dll")]
	public static extern bool IsWindowVisible(nint h);

	[DllImport("user32.dll")]
	public static extern bool IsIconic(nint h);

	[DllImport("user32.dll")]
	public static extern bool ShowWindowAsync(nint h, int cmd);

	[DllImport("user32.dll")]
	public static extern nint GetWindow(nint h, uint cmd);

	[DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
	public static extern nint GetWindowLongPtr(nint h, int idx);

	[DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
	public static extern nint SetWindowLongPtr(nint h, int idx, nint v);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int GetWindowText(nint h, StringBuilder sb, int max);

	[DllImport("user32.dll")]
	public static extern int GetWindowTextLength(nint h);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int GetClassName(nint h, StringBuilder sb, int max);

	[DllImport("user32.dll")]
	public static extern uint GetWindowThreadProcessId(nint h, out uint pid);

	[DllImport("user32.dll")]
	public static extern bool ShowWindow(nint h, int cmd);

	[DllImport("user32.dll")]
	public static extern bool SetForegroundWindow(nint h);

	[DllImport("user32.dll")]
	public static extern nint GetForegroundWindow();

	[DllImport("user32.dll")]
	public static extern void SwitchToThisWindow(nint h, bool altTab);

	[DllImport("user32.dll")]
	public static extern bool PostMessage(nint h, uint msg, nint w, nint l);

	[DllImport("user32.dll")]
	public static extern bool GetWindowRect(nint h, out RECT r);

	[DllImport("user32.dll")]
	public static extern nint FindWindow(string cls, string title);

	[DllImport("dwmapi.dll")]
	public static extern int DwmGetWindowAttribute(nint h, int attr, out int val, int size);

	[DllImport("user32.dll")]
	public static extern int SetWindowRgn(nint h, nint rgn, bool redraw);

	[DllImport("user32.dll")]
	public static extern bool SetWindowPos(nint h, nint after, int x, int y, int cx, int cy, uint flags);

	[DllImport("gdi32.dll")]
	public static extern nint CreateRoundRectRgn(int x1, int y1, int x2, int y2, int w, int h);

	[DllImport("gdi32.dll")]
	public static extern bool DeleteObject(nint hObject);

	[DllImport("gdi32.dll")]
	private static extern nint CreatePolygonRgn(POINT[] pts, int n, int mode);

	public static nint SmoothRectRgn(int w, int h, double radiusPx)
	{
		if (w <= 0 || h <= 0)
		{
			return IntPtr.Zero;
		}
		List<(double, double)> list = ContinuousCorner.RoundedRect(w, h, radiusPx);
		POINT[] array = new POINT[list.Count];
		for (int i = 0; i < list.Count; i++)
		{
			array[i] = new POINT
			{
				X = (int)Math.Round(list[i].Item1),
				Y = (int)Math.Round(list[i].Item2)
			};
		}
		return CreatePolygonRgn(array, array.Length, 2);
	}

	[DllImport("kernel32.dll")]
	public static extern nint OpenProcess(uint access, bool inherit, uint pid);

	[DllImport("kernel32.dll")]
	public static extern bool CloseHandle(nint h);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	public static extern bool QueryFullProcessImageName(nint h, int flags, StringBuilder sb, ref int size);

	[DllImport("user32.dll")]
	public static extern bool GetCursorPos(out POINT p);

	[DllImport("user32.dll")]
	public static extern nint MonitorFromWindow(nint h, uint flags);

	[DllImport("user32.dll")]
	public static extern bool GetMonitorInfo(nint mon, ref MONITORINFO mi);

	[DllImport("kernel32.dll")]
	public static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

	[DllImport("kernel32.dll")]
	public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);

	[DllImport("kernel32.dll")]
	public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS s);

	[DllImport("user32.dll")]
	public static extern bool GetLastInputInfo(ref LASTINPUTINFO i);

	public static TimeSpan IdleTime()
	{
		LASTINPUTINFO i = new LASTINPUTINFO
		{
			cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>()
		};
		if (!GetLastInputInfo(ref i))
		{
			return TimeSpan.Zero;
		}
		return TimeSpan.FromMilliseconds((uint)Environment.TickCount - i.dwTime);
	}

	[DllImport("user32.dll")]
	public static extern void keybd_event(byte vk, byte scan, uint flags, nuint extra);

	public static void PressKeys(params byte[] keys)
	{
		for (int i = 0; i < keys.Length; i++)
		{
			keybd_event(keys[i], 0, 0u, UIntPtr.Zero);
		}
		for (int num = keys.Length - 1; num >= 0; num--)
		{
			keybd_event(keys[num], 0, 2u, UIntPtr.Zero);
		}
	}

	[DllImport("user32.dll")]
	private static extern int SetWindowCompositionAttribute(nint h, ref WINCOMPATTRDATA d);

	public static bool SetBlur(nint hwnd, bool on, int gradientColor = 0)
	{
		if (hwnd == IntPtr.Zero)
		{
			return false;
		}
		if (!on)
		{
			ApplyAccent(hwnd, new ACCENT_POLICY
			{
				AccentState = 0
			});
			return false;
		}
		if (ApplyAccent(hwnd, new ACCENT_POLICY
		{
			AccentState = 4,
			AccentFlags = 2,
			GradientColor = gradientColor
		}) != 0)
		{
			return true;
		}
		ApplyAccent(hwnd, new ACCENT_POLICY
		{
			AccentState = 3
		});
		return false;
	}

	private static int ApplyAccent(nint hwnd, ACCENT_POLICY accent)
	{
		int num = Marshal.SizeOf(accent);
		nint num2 = Marshal.AllocHGlobal(num);
		try
		{
			Marshal.StructureToPtr(accent, num2, fDeleteOld: false);
			WINCOMPATTRDATA d = new WINCOMPATTRDATA
			{
				Attribute = 19,
				Data = num2,
				SizeOfData = num
			};
			return SetWindowCompositionAttribute(hwnd, ref d);
		}
		finally
		{
			Marshal.FreeHGlobal(num2);
		}
	}

	public static bool SystemDark()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
			return DockMaterial.DarkFromRegistryValue(registryKey?.GetValue("SystemUsesLightTheme"));
		}
		catch (Exception)
		{
			return true;
		}
	}

	public static bool SystemTransparencyEnabled()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
			return DockMaterial.TransparencyFromRegistryValue(registryKey?.GetValue("EnableTransparency"));
		}
		catch (Exception)
		{
			return true;
		}
	}

	[DllImport("user32.dll")]
	public static extern bool SystemParametersInfo(uint action, uint param, ref RECT rc, uint winIni);

	[DllImport("shell32.dll")]
	public static extern nuint SHAppBarMessage(uint msg, ref APPBARDATA d);

	public static string WindowTitle(nint h)
	{
		int windowTextLength = GetWindowTextLength(h);
		if (windowTextLength <= 0)
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder(windowTextLength + 1);
		GetWindowText(h, stringBuilder, stringBuilder.Capacity);
		return stringBuilder.ToString();
	}

	public static string ClassName(nint h)
	{
		StringBuilder stringBuilder = new StringBuilder(256);
		GetClassName(h, stringBuilder, stringBuilder.Capacity);
		return stringBuilder.ToString();
	}

	public static string ProcessPath(uint pid)
	{
		nint num = OpenProcess(4096u, inherit: false, pid);
		if (num == IntPtr.Zero)
		{
			return null;
		}
		try
		{
			StringBuilder stringBuilder = new StringBuilder(1024);
			int size = stringBuilder.Capacity;
			return QueryFullProcessImageName(num, 0, stringBuilder, ref size) ? stringBuilder.ToString() : null;
		}
		finally
		{
			CloseHandle(num);
		}
	}

	public static List<nint> TaskbarWindows(nint exclude)
	{
		List<nint> list = new List<nint>();
		EnumWindows(delegate(nint h, nint _)
		{
			if (h != exclude && IsAppWindow(h))
			{
				list.Add(h);
			}
			return true;
		}, IntPtr.Zero);
		return list;
	}

	public static bool IsAppWindow(nint h)
	{
		if (h == IntPtr.Zero || !IsWindowVisible(h))
		{
			return false;
		}
		long num = ((IntPtr)GetWindowLongPtr(h, -20)).ToInt64();
		if ((num & 0x40000) == 0 && ((num & 0x80) != 0L || GetWindow(h, 4u) != IntPtr.Zero))
		{
			return false;
		}
		if (GetWindowTextLength(h) == 0)
		{
			return false;
		}
		if (DwmGetWindowAttribute(h, 14, out var val, 4) == 0 && val != 0)
		{
			return false;
		}
		return !ShellClasses.Contains(ClassName(h));
	}

	[DllImport("shell32.dll")]
	private static extern int SHGetPropertyStoreForWindow(nint h, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore ps);

	[DllImport("ole32.dll")]
	private static extern int PropVariantClear(ref PROPVARIANT v);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetApplicationUserModelId(nint hProcess, ref int len, StringBuilder sb);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern nint FindWindowEx(nint parent, nint after, string cls, string title);

	public static string PropertyStoreAumid(object shellObject)
	{
		try
		{
			if (!(shellObject is IPropertyStore propertyStore))
			{
				return null;
			}
			PROPERTYKEY k = new PROPERTYKEY
			{
				fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),
				pid = 5u
			};
			if (propertyStore.GetValue(ref k, out var v) != 0)
			{
				return null;
			}
			string text = ((v.vt == 31) ? Marshal.PtrToStringUni(v.p) : null);
			PropVariantClear(ref v);
			return string.IsNullOrEmpty(text) ? null : text;
		}
		catch (Exception)
		{
			return null;
		}
	}

	public static string AppUserModelId(nint h)
	{
		try
		{
			Guid riid = typeof(IPropertyStore).GUID;
			if (SHGetPropertyStoreForWindow(h, ref riid, out var ps) == 0 && ps != null)
			{
				PROPERTYKEY k = new PROPERTYKEY
				{
					fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),
					pid = 5u
				};
				if (ps.GetValue(ref k, out var v) == 0)
				{
					string text = ((v.vt == 31) ? Marshal.PtrToStringUni(v.p) : null);
					PropVariantClear(ref v);
					Marshal.ReleaseComObject(ps);
					if (!string.IsNullOrEmpty(text))
					{
						return text;
					}
				}
				else
				{
					Marshal.ReleaseComObject(ps);
				}
			}
		}
		catch (Exception)
		{
		}
		nint h2 = h;
		if (ClassName(h) == "ApplicationFrameWindow")
		{
			nint num = FindWindowEx(h, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null);
			if (num != IntPtr.Zero)
			{
				h2 = num;
			}
		}
		GetWindowThreadProcessId(h2, out var pid);
		nint num2 = OpenProcess(4096u, inherit: false, pid);
		if (num2 == IntPtr.Zero)
		{
			return null;
		}
		try
		{
			int len = 256;
			StringBuilder stringBuilder = new StringBuilder(len);
			return (GetApplicationUserModelId(num2, ref len, stringBuilder) == 0) ? stringBuilder.ToString() : null;
		}
		finally
		{
			CloseHandle(num2);
		}
	}

	public static void Activate(nint h)
	{
		if (IsIconic(h))
		{
			ShowWindow(h, 9);
		}
		if (!SetForegroundWindow(h))
		{
			SwitchToThisWindow(h, altTab: true);
		}
	}

	[DllImport("user32.dll")]
	public static extern bool IsZoomed(nint h);

	public static bool ForegroundIsFullscreen(nint self)
	{
		if (self != IntPtr.Zero && GetForegroundWindow() != self)
		{
			return ForegroundIsFullscreenOn(MonitorFromWindow(self, 2u));
		}
		return false;
	}

	public static bool ForegroundIsFullscreenOn(nint monitor)
	{
		if (ForegroundOnlyIsFullscreenOn(monitor))
		{
			return true;
		}
		try
		{
			Box monitor2;
			Box work;
			return MonitorBox(monitor, out monitor2, out work) && ZOrderScan.Covered(monitor2);
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static bool ForegroundOnlyIsFullscreenOn(nint monitor)
	{
		nint foregroundWindow = GetForegroundWindow();
		if (foregroundWindow == IntPtr.Zero || monitor == IntPtr.Zero)
		{
			return false;
		}
		GetWindowThreadProcessId(foregroundWindow, out var pid);
		if (pid == (uint)Environment.ProcessId)
		{
			return false;
		}
		if (!GetWindowRect(foregroundWindow, out var r))
		{
			return false;
		}
		if (!MonitorRect(foregroundWindow, out var box) || !MonitorBox(monitor, out var monitor2, out var _))
		{
			return false;
		}
		bool flag = (((IntPtr)GetWindowLongPtr(foregroundWindow, -16)).ToInt64() & 0xC00000) == 12582912;
		bool geometry = FullscreenRule.HidesDock(Box(r), box, monitor2, IsZoomed(foregroundWindow), ClassName(foregroundWindow), flag);
		int state;
		int quns = ((SHQueryUserNotificationState(out state) == 0) ? state : 0);
		return FullscreenRule.Decide(geometry, quns, box == monitor2 && !ShellClasses.Contains(ClassName(foregroundWindow)), flag);
	}

	[DllImport("shell32.dll")]
	private static extern int SHQueryUserNotificationState(out int state);

	public static string Describe(nint monitor)
	{
		if (!MonitorBox(monitor, out var monitor2, out var _))
		{
			return "ekran?";
		}
		return $"ekran[{monitor2.Left},{monitor2.Top},{monitor2.Right},{monitor2.Bottom}]{((monitor == PrimaryMonitor()) ? " ana" : "")}";
	}

	public static string ForegroundSummary()
	{
		nint foregroundWindow = GetForegroundWindow();
		int state;
		int value = ((SHQueryUserNotificationState(out state) == 0) ? state : 0);
		if (foregroundWindow != IntPtr.Zero)
		{
			GetWindowThreadProcessId(foregroundWindow, out var pid);
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(ProcessPath(pid) ?? "?");
			bool value2 = (((IntPtr)GetWindowLongPtr(foregroundWindow, -16)).ToInt64() & 0xC00000) == 12582912;
			RECT r;
			string value3 = (GetWindowRect(foregroundWindow, out r) ? $"[{r.Left},{r.Top},{r.Right},{r.Bottom}]" : "?");
			return $"{fileNameWithoutExtension} {ClassName(foregroundWindow)} {value3} {Describe(MonitorFromWindow(foregroundWindow, 2u))} baslik={value2} quns={value}";
		}
		return $"yok quns={value}";
	}

	private static Box Box(RECT r)
	{
		return new Box(r.Left, r.Top, r.Right, r.Bottom);
	}

	[DllImport("user32.dll")]
	public static extern nint MonitorFromPoint(POINT pt, uint flags);

	[DllImport("shcore.dll")]
	private static extern int GetDpiForMonitor(nint mon, int type, out uint dpiX, out uint dpiY);

	public static nint MonitorAt(int x, int y, uint flags)
	{
		return MonitorFromPoint(new POINT
		{
			X = x,
			Y = y
		}, flags);
	}

	public static nint PrimaryMonitor()
	{
		return MonitorAt(0, 0, 1u);
	}

	public static bool MonitorBox(nint mon, out Box monitor, out Box work)
	{
		MONITORINFO mi = new MONITORINFO
		{
			cbSize = Marshal.SizeOf<MONITORINFO>()
		};
		bool result = mon != IntPtr.Zero && GetMonitorInfo(mon, ref mi);
		monitor = Box(mi.rcMonitor);
		work = Box(mi.rcWork);
		return result;
	}

	public static Rect WorkAreaDipAt(double xPx, double yPx, double scaleX, double scaleY)
	{
		if (!MonitorBox(MonitorAt((int)xPx, (int)yPx, 2u), out var _, out var work))
		{
			return SystemParameters.WorkArea;
		}
		return new Rect((double)work.Left / scaleX, (double)work.Top / scaleY, (double)(work.Right - work.Left) / scaleX, (double)(work.Bottom - work.Top) / scaleY);
	}

	public static uint MonitorDpi(nint mon)
	{
		try
		{
			if (mon != IntPtr.Zero && GetDpiForMonitor(mon, 0, out var dpiX, out var _) == 0 && dpiX != 0)
			{
				return dpiX;
			}
		}
		catch (Exception)
		{
		}
		return 96u;
	}

	private static bool MonitorRect(nint h, out Box box)
	{
		MONITORINFO mi = new MONITORINFO
		{
			cbSize = Marshal.SizeOf<MONITORINFO>()
		};
		bool monitorInfo = GetMonitorInfo(MonitorFromWindow(h, 2u), ref mi);
		box = Box(mi.rcMonitor);
		return monitorInfo;
	}
}
