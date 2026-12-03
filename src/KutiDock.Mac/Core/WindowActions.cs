using System;
using System.Collections.Generic;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class WindowActions
{
	private const int SC_MAXIMIZE = 61488;

	private const int SC_RESTORE = 61728;

	public static void Activate(nint hwnd)
	{
		if (NativeMethods.IsIconic(hwnd))
		{
			NativeMethods.ShowWindowAsync(hwnd, 9);
		}
		if (!NativeMethods.SetForegroundWindow(hwnd))
		{
			NativeMethods.SwitchToThisWindow(hwnd, altTab: true);
		}
	}

	public static void Minimize(nint hwnd)
	{
		NativeMethods.PostMessage(hwnd, 274, 61472, IntPtr.Zero);
	}

	public static void ToggleMaximize(nint hwnd)
	{
		if (hwnd != IntPtr.Zero && NativeMethods.IsWindow(hwnd))
		{
			NativeMethods.PostMessage(hwnd, 274, NativeMethods.IsZoomed(hwnd) ? 61728 : 61488, IntPtr.Zero);
		}
	}

	public static void Close(nint hwnd)
	{
		NativeMethods.PostMessage(hwnd, 274, 61536, IntPtr.Zero);
	}

	public static List<nint> AppWindows(nint target, bool same)
	{
		List<nint> list = new List<nint>();
		if (target == IntPtr.Zero || !NativeMethods.IsWindow(target))
		{
			return list;
		}
		AppIdentity me = AppIdentity.FromWindow(target, NativeMethods.GetClassName(target));
		uint own = (uint)Environment.ProcessId;
		NativeMethods.EnumWindows(delegate(nint h, nint _)
		{
			if (!NativeMethods.IsWindowVisible(h) || NativeMethods.GetWindow(h, 4u) != IntPtr.Zero || NativeMethods.GetWindowTextLength(h) == 0)
			{
				return true;
			}
			if (((ulong)NativeMethods.GetWindowLongPtr(h, -20) & 0x80uL) != 0L)
			{
				return true;
			}
			NativeMethods.GetWindowThreadProcessId(h, out var processId);
			if (processId == own)
			{
				return true;
			}
			string className = NativeMethods.GetClassName(h);
			bool flag;
			switch (className)
			{
			case "Progman":
			case "WorkerW":
			case "Shell_TrayWnd":
			case "Shell_SecondaryTrayWnd":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				return true;
			}
			if (AppIdentity.FromWindow(h, className).Matches(me) == same)
			{
				list.Add(h);
			}
			return true;
		}, IntPtr.Zero);
		return list;
	}
}
