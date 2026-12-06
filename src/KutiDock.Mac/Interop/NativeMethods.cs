using System;
using System.Runtime.InteropServices;
using System.Text;

namespace KutiDock.Mac.Interop;

internal static class NativeMethods
{
	public delegate bool MonitorEnumProc(nint monitor, nint hdc, ref RECT rect, nint data);

	public struct SYSTEM_FILETIME
	{
		public uint Low;

		public uint High;

		public readonly ulong Value => ((ulong)High << 32) | Low;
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

	public delegate bool EnumWindowsProc(nint hwnd, nint lParam);

	public delegate void WinEventProc(nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint thread, uint time);

	public const uint MONITOR_DEFAULTTONULL = 0u;

	public const uint MONITOR_DEFAULTTONEAREST = 2u;

	public const uint MONITORINFOF_PRIMARY = 1u;

	public const int WM_TIMECHANGE = 30;

	public const int WM_POWERBROADCAST = 536;

	public const int WM_WTSSESSION_CHANGE = 689;

	public const int WM_DPICHANGED = 736;

	public const int PBT_APMSUSPEND = 4;

	public const int PBT_APMRESUMESUSPEND = 7;

	public const int PBT_APMRESUMEAUTOMATIC = 18;

	public const int PBT_POWERSETTINGCHANGE = 32787;

	public const int WTS_CONSOLE_CONNECT = 1;

	public const int WTS_CONSOLE_DISCONNECT = 2;

	public const int WTS_REMOTE_CONNECT = 3;

	public const int WTS_REMOTE_DISCONNECT = 4;

	public const int WTS_SESSION_LOCK = 7;

	public const int WTS_SESSION_UNLOCK = 8;

	public static readonly Guid GUID_CONSOLE_DISPLAY_STATE = new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47");

	public const uint PW_RENDERFULLCONTENT = 2u;

	public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;

	public const int DWMWA_TRANSITIONS_FORCEDISABLED = 3;

	public const uint WS_POPUP = 2147483648u;

	public const uint WS_EX_LAYERED = 524288u;

	public const uint WS_EX_TRANSPARENT = 32u;

	public const uint ULW_ALPHA = 2u;

	public const uint DIB_RGB_COLORS = 0u;

	public const uint SRCCOPY = 13369376u;

	public const int SW_MINIMIZE = 6;

	public const int SW_SHOWMINNOACTIVE = 7;

	public const int GWL_STYLE = -16;

	public const int GWL_EXSTYLE = -20;

	public const long WS_SYSMENU = 524288L;

	public const long WS_MINIMIZEBOX = 131072L;

	public const long WS_MAXIMIZEBOX = 65536L;

	public const long WS_EX_TOOLWINDOW = 128L;

	public const long WS_EX_APPWINDOW = 262144L;

	public const long WS_EX_NOACTIVATE = 134217728L;

	public const uint SWP_NOSIZE = 1u;

	public const uint SWP_NOMOVE = 2u;

	public const uint SWP_NOZORDER = 4u;

	public const uint SWP_NOACTIVATE = 16u;

	public const uint SWP_NOOWNERZORDER = 512u;

	public static readonly nint HWND_TOPMOST = new IntPtr(-1);

	public const int SW_HIDE = 0;

	public const int SW_SHOWNOACTIVATE = 4;

	public const int SW_SHOWNA = 8;

	public const int WM_ACTIVATE = 6;

	public const int WM_QUERYENDSESSION = 17;

	public const int WM_ENDSESSION = 22;

	public const int WM_HOTKEY = 786;

	public const int WM_SETTINGCHANGE = 26;

	public const int WM_MOUSEACTIVATE = 33;

	public const int WM_GETMINMAXINFO = 36;

	public const int WM_WINDOWPOSCHANGED = 71;

	public const int WM_DISPLAYCHANGE = 126;

	public const int WM_NCACTIVATE = 134;

	public const int MA_NOACTIVATE = 3;

	public const uint MONITOR_DEFAULTTOPRIMARY = 1u;

	public const int MDT_EFFECTIVE_DPI = 0;

	public const uint ABM_NEW = 0u;

	public const uint ABM_REMOVE = 1u;

	public const uint ABM_QUERYPOS = 2u;

	public const uint ABM_SETPOS = 3u;

	public const uint ABM_ACTIVATE = 6u;

	public const uint ABM_WINDOWPOSCHANGED = 9u;

	public const int ABN_POSCHANGED = 1;

	public const int ABN_FULLSCREENAPP = 2;

	public const uint ABE_LEFT = 0u;

	public const uint ABE_RIGHT = 2u;

	public const uint ABE_BOTTOM = 3u;

	public const uint ABM_GETSTATE = 4u;

	public const uint ABM_SETSTATE = 10u;

	public const int ABS_AUTOHIDE = 1;

	public const int ABS_ALWAYSONTOP = 2;

	public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

	public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;

	public const int DWMWA_BORDER_COLOR = 34;

	public const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

	public const int DWMWCP_ROUND = 2;

	public const int DWMSBT_TRANSIENTWINDOW = 3;

	public const int SIIGBF_RESIZETOFIT = 0;

	public const int SIIGBF_ICONONLY = 4;

	public const uint SIGDN_NORMALDISPLAY = 0u;

	public const uint MOD_ALT = 1u;

	public const uint MOD_CONTROL = 2u;

	public const uint MOD_SHIFT = 4u;

	public const uint MOD_WIN = 8u;

	public const uint MOD_NOREPEAT = 16384u;

	public const byte VK_LWIN = 91;

	public const uint KEYEVENTF_KEYUP = 2u;

	public const int eRender = 0;

	public const int eMultimedia = 1;

	public const int CLSCTX_ALL = 23;

	public const byte BATTERY_FLAG_NO_BATTERY = 128;

	public const byte BATTERY_FLAG_UNKNOWN = byte.MaxValue;

	public const uint ABE_TOP = 1u;

	public const uint GA_ROOTOWNER = 3u;

	public const int DWMWCP_DONOTROUND = 1;

	public const int DWMWA_COLOR_NONE = -2;

	public const int WM_WINDOWPOSCHANGING = 70;

	public const int WLAN_INTF_OPCODE_CURRENT_CONNECTION = 7;

	public const int WLAN_SIGNAL_QUALITY_OFFSET = 576;

	public static readonly PROPERTYKEY PKEY_AppUserModel_ID = new PROPERTYKEY(new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), 5u);

	public static readonly PROPERTYKEY PKEY_Link_TargetParsingPath = new PROPERTYKEY(new Guid("B9B4B3FC-2B51-4A42-B5D8-324146AFCF25"), 2u);

	public const long WS_EX_TOPMOST = 8L;

	public const uint GW_OWNER = 4u;

	public const uint GA_ROOT = 2u;

	public const int DWMWA_CLOAKED = 14;

	public const ushort VT_LPWSTR = 31;

	public const int WM_SYSCOMMAND = 274;

	public const int SC_MINIMIZE = 61472;

	public const int SC_CLOSE = 61536;

	public const int SW_RESTORE = 9;

	public const int HSHELL_WINDOWCREATED = 1;

	public const int HSHELL_WINDOWDESTROYED = 2;

	public const int HSHELL_WINDOWACTIVATED = 4;

	public const int HSHELL_REDRAW = 6;

	public const int HSHELL_RUDEAPPACTIVATED = 32772;

	public const int HSHELL_FLASH = 32774;

	public const int HSHELL_WINDOWREPLACED = 13;

	public const uint EVENT_SYSTEM_FOREGROUND = 3u;

	public const uint EVENT_SYSTEM_MINIMIZESTART = 22u;

	public const uint EVENT_SYSTEM_MINIMIZEEND = 23u;

	public const uint EVENT_OBJECT_SHOW = 32770u;

	public const uint EVENT_OBJECT_HIDE = 32771u;

	public const uint EVENT_OBJECT_NAMECHANGE = 32780u;

	public const uint EVENT_OBJECT_CLOAKED = 32791u;

	public const uint EVENT_OBJECT_UNCLOAKED = 32792u;

	public const uint EVENT_OBJECT_LOCATIONCHANGE = 32779u;

	public const int SM_CMONITORS = 80;

	public const long WS_CAPTION = 12582912L;

	public const uint WINEVENT_OUTOFCONTEXT = 0u;

	public const uint WINEVENT_SKIPOWNPROCESS = 2u;

	public const int OBJID_WINDOW = 0;

	public const uint PROCESS_QUERY_LIMITED_INFORMATION = 4096u;

	public const int VK_LBUTTON = 1;

	public const int VK_RBUTTON = 2;

	public const int VK_MBUTTON = 4;

	[DllImport("user32.dll")]
	public static extern bool EnumDisplayMonitors(nint hdc, nint clip, MonitorEnumProc callback, nint data);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")]
	public static extern bool GetMonitorInfoEx(nint monitor, ref MONITORINFOEX info);

	[DllImport("user32.dll")]
	public static extern nint MonitorFromWindow(nint hwnd, uint flags);

	[DllImport("wtsapi32.dll")]
	public static extern bool WTSRegisterSessionNotification(nint hwnd, int flags);

	[DllImport("wtsapi32.dll")]
	public static extern bool WTSUnRegisterSessionNotification(nint hwnd);

	[DllImport("user32.dll")]
	public static extern nint RegisterPowerSettingNotification(nint recipient, ref Guid setting, int flags);

	[DllImport("user32.dll")]
	public static extern bool UnregisterPowerSettingNotification(nint handle);

	[DllImport("user32.dll")]
	public static extern bool IsZoomed(nint hwnd);

	[DllImport("user32.dll")]
	public static extern uint GetDpiForWindow(nint hwnd);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern bool PrintWindow(nint hwnd, nint hdc, uint flags);

	[DllImport("dwmapi.dll")]
	public static extern int DwmGetWindowAttribute(nint hwnd, int attr, out RECT value, int size);

	[DllImport("dwmapi.dll")]
	public static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int value, int size, int unused = 0);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern ushort RegisterClassEx(ref WNDCLASSEX cls);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern nint CreateWindowEx(uint exStyle, string className, string? title, uint style, int x, int y, int w, int h, nint parent, nint menu, nint instance, nint param);

	[DllImport("user32.dll")]
	public static extern bool DestroyWindow(nint hwnd);

	[DllImport("user32.dll")]
	public static extern bool UpdateLayeredWindow(nint hwnd, nint hdcDst, ref POINT dst, ref SIZE size, nint hdcSrc, ref POINT src, int colorKey, ref BLENDFUNCTION blend, uint flags);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	public static extern nint GetModuleHandleW(string? name);

	[DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
	public static extern nint GetProcAddress(nint module, string name);

	[DllImport("gdi32.dll")]
	public static extern nint CreateCompatibleDC(nint hdc);

	[DllImport("gdi32.dll")]
	public static extern bool DeleteDC(nint hdc);

	[DllImport("gdi32.dll")]
	public static extern nint SelectObject(nint hdc, nint obj);

	[DllImport("gdi32.dll")]
	public static extern nint CreateDIBSection(nint hdc, ref BITMAPINFO bmi, uint usage, out nint bits, nint section, uint offset);

	[DllImport("gdi32.dll")]
	public static extern bool BitBlt(nint dst, int x, int y, int w, int h, nint src, int sx, int sy, uint rop);

	[DllImport("gdi32.dll")]
	public static extern bool StretchBlt(nint dst, int x, int y, int w, int h, nint src, int sx, int sy, int sw, int sh, uint rop);

	[DllImport("gdi32.dll")]
	public static extern bool SetStretchBltMode(nint hdc, int mode);

	[DllImport("user32.dll")]
	public static extern bool SetWindowDisplayAffinity(nint hwnd, uint affinity);

	public const uint WDA_NONE = 0u;

	public const uint WDA_EXCLUDEFROMCAPTURE = 17u;

	public const int HALFTONE = 4;

	public const int COLORONCOLOR = 3;

	[DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
	public static extern nint GetWindowLongPtr(nint hWnd, int nIndex);

	[DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
	public static extern nint SetWindowLongPtr(nint hWnd, int nIndex, nint dwNewLong);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

	[DllImport("user32.dll")]
	public static extern bool ShowWindow(nint hWnd, int nCmdShow);

	[DllImport("user32.dll")]
	public static extern nint GetForegroundWindow();

	[DllImport("user32.dll")]
	public static extern nint SendMessage(nint hWnd, int msg, nint wParam, nint lParam);

	[DllImport("user32.dll")]
	public static extern nint DefWindowProc(nint hWnd, int msg, nint wParam, nint lParam);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int GetClassName(nint hWnd, StringBuilder name, int maxCount);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern nint FindWindow(string? className, string? windowName);

	[DllImport("user32.dll")]
	public static extern nint MonitorFromPoint(POINT pt, uint flags);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern bool GetMonitorInfo(nint hMonitor, ref MONITORINFO info);

	[DllImport("shcore.dll")]
	public static extern int GetDpiForMonitor(nint hMonitor, int dpiType, out uint dpiX, out uint dpiY);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern uint RegisterWindowMessage(string message);

	[DllImport("shell32.dll")]
	public static extern nuint SHAppBarMessage(uint msg, ref APPBARDATA data);

	[DllImport("dwmapi.dll")]
	public static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int value, int size);

	[DllImport("dwmapi.dll")]
	public static extern int DwmExtendFrameIntoClientArea(nint hwnd, ref MARGINS margins);

	[DllImport("gdi32.dll")]
	public static extern bool DeleteObject(nint hObject);

	[DllImport("gdi32.dll")]
	public static extern int GetObject(nint hObject, int size, out BITMAP bitmap);

	[DllImport("gdi32.dll")]
	public static extern int GetDIBits(nint hdc, nint hbm, uint start, uint lines, [Out] byte[] bits, ref BITMAPINFO bmi, uint usage);

	[DllImport("user32.dll")]
	public static extern nint GetDC(nint hWnd);

	[DllImport("user32.dll")]
	public static extern int ReleaseDC(nint hWnd, nint hdc);

	[DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
	public static extern void SHCreateItemFromParsingName(string path, nint pbc, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern bool RegisterHotKey(nint hWnd, int id, uint modifiers, uint vk);

	[DllImport("user32.dll")]
	public static extern bool UnregisterHotKey(nint hWnd, int id);

	[DllImport("user32.dll")]
	public static extern void keybd_event(byte vk, byte scan, uint flags, nuint extraInfo);

	public static void MakeToolWindow(nint hwnd)
	{
		long num = GetWindowLongPtr(hwnd, -20);
		num |= 0x8000080;
		num &= -262145;
		SetWindowLongPtr(hwnd, -20, (nint)num);
	}

	public static string GetClassName(nint hwnd)
	{
		StringBuilder stringBuilder = new StringBuilder(256);
		GetClassName(hwnd, stringBuilder, stringBuilder.Capacity);
		return stringBuilder.ToString();
	}

	[DllImport("kernel32.dll")]
	public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS status);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern nint FindWindowEx(nint parent, nint childAfter, string? className, string? windowName);

	[DllImport("user32.dll")]
	public static extern uint GetDoubleClickTime();

	[DllImport("user32.dll")]
	public static extern bool GetWindowRect(nint hWnd, out RECT rect);

	[DllImport("wlanapi.dll")]
	public static extern uint WlanOpenHandle(uint clientVersion, nint reserved, out uint negotiatedVersion, out nint handle);

	[DllImport("wlanapi.dll")]
	public static extern uint WlanCloseHandle(nint handle, nint reserved);

	[DllImport("wlanapi.dll")]
	public static extern uint WlanEnumInterfaces(nint handle, nint reserved, out nint interfaceList);

	[DllImport("wlanapi.dll")]
	public static extern uint WlanQueryInterface(nint handle, ref Guid interfaceGuid, int opCode, nint reserved, out uint dataSize, out nint data, nint opcodeValueType);

	[DllImport("wlanapi.dll")]
	public static extern void WlanFreeMemory(nint memory);

	[DllImport("kernel32.dll")]
	public static extern bool GetSystemTimes(out SYSTEM_FILETIME idleTime, out SYSTEM_FILETIME kernelTime, out SYSTEM_FILETIME userTime);

	[DllImport("kernel32.dll")]
	public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX buffer);

	[DllImport("user32.dll")]
	public static extern nint GetKeyboardLayout(uint threadId);

	[DllImport("user32.dll")]
	public static extern int GetKeyboardLayoutList(int size, nint[]? list);

	[DllImport("user32.dll")]
	public static extern int GetSystemMetrics(int index);

	[DllImport("user32.dll")]
	public static extern short GetAsyncKeyState(int key);

	[DllImport("user32.dll")]
	public static extern bool GetCursorPos(out POINT point);

	[DllImport("user32.dll")]
	public static extern bool EnumWindows(EnumWindowsProc callback, nint lParam);

	[DllImport("user32.dll")]
	public static extern bool EnumChildWindows(nint parent, EnumWindowsProc callback, nint lParam);

	[DllImport("user32.dll")]
	public static extern bool IsWindowVisible(nint hwnd);

	[DllImport("user32.dll")]
	public static extern bool IsWindow(nint hwnd);

	[DllImport("user32.dll")]
	public static extern bool IsIconic(nint hwnd);

	[DllImport("user32.dll")]
	public static extern nint GetWindow(nint hwnd, uint cmd);

	[DllImport("user32.dll")]
	public static extern nint GetAncestor(nint hwnd, uint flags);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int GetWindowTextLength(nint hwnd);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int GetWindowText(nint hwnd, StringBuilder text, int maxCount);

	[DllImport("user32.dll")]
	public static extern uint GetWindowThreadProcessId(nint hwnd, out uint processId);

	[DllImport("user32.dll")]
	public static extern bool SetForegroundWindow(nint hwnd);

	[DllImport("user32.dll")]
	public static extern void SwitchToThisWindow(nint hwnd, bool altTab);

	[DllImport("user32.dll")]
	public static extern bool ShowWindowAsync(nint hwnd, int cmd);

	[DllImport("user32.dll")]
	public static extern bool PostMessage(nint hwnd, int msg, nint wParam, nint lParam);

	[DllImport("user32.dll")]
	public static extern bool RegisterShellHookWindow(nint hwnd);

	[DllImport("user32.dll")]
	public static extern bool DeregisterShellHookWindow(nint hwnd);

	[DllImport("user32.dll")]
	public static extern nint SetWinEventHook(uint eventMin, uint eventMax, nint hmodWinEventProc, WinEventProc callback, uint idProcess, uint idThread, uint flags);

	[DllImport("user32.dll")]
	public static extern bool UnhookWinEvent(nint hook);

	[DllImport("dwmapi.dll")]
	public static extern int DwmGetWindowAttribute(nint hwnd, int attr, out int value, int size);

	[DllImport("kernel32.dll")]
	public static extern nint OpenProcess(uint access, bool inherit, uint processId);

	[DllImport("kernel32.dll")]
	public static extern bool CloseHandle(nint handle);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	public static extern bool QueryFullProcessImageName(nint process, uint flags, StringBuilder name, ref uint size);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	public static extern int GetApplicationUserModelId(nint process, ref uint length, StringBuilder? aumid);

	[DllImport("shell32.dll", PreserveSig = false)]
	public static extern void SHGetPropertyStoreForWindow(nint hwnd, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore store);

	[DllImport("ole32.dll")]
	public static extern int PropVariantClear(ref PROPVARIANT pv);

	public static string GetWindowTitle(nint hwnd)
	{
		int windowTextLength = GetWindowTextLength(hwnd);
		if (windowTextLength <= 0)
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder(windowTextLength + 1);
		GetWindowText(hwnd, stringBuilder, stringBuilder.Capacity);
		return stringBuilder.ToString();
	}

	public static bool IsCloaked(nint hwnd)
	{
		if (DwmGetWindowAttribute(hwnd, 14, out int value, 4) == 0)
		{
			return value != 0;
		}
		return false;
	}
}
