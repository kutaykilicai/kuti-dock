using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class Displays
{
	public static List<Display> All()
	{
		List<Display> result = new List<Display>();
		NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(nint monitor, nint _, ref RECT _, nint _)
		{
			Display? display2 = Describe(monitor);
			if (display2.HasValue)
			{
				Display valueOrDefault2 = display2.GetValueOrDefault();
				result.Add(valueOrDefault2);
			}
			return true;
		}, IntPtr.Zero);
		result.Sort(delegate(Display a, Display b)
		{
			if (a.IsPrimary == b.IsPrimary)
			{
				if (a.Bounds.Left == b.Bounds.Left)
				{
					return a.Bounds.Top.CompareTo(b.Bounds.Top);
				}
				return a.Bounds.Left.CompareTo(b.Bounds.Left);
			}
			return (!a.IsPrimary) ? 1 : (-1);
		});
		if (result.Count == 0)
		{
			Display? display = Describe(NativeMethods.MonitorFromPoint(default(POINT), 1u));
			if (display.HasValue)
			{
				Display valueOrDefault = display.GetValueOrDefault();
				result.Add(valueOrDefault);
			}
		}
		return result;
	}

	public static Display Primary()
	{
		return Describe(NativeMethods.MonitorFromPoint(default(POINT), 1u)) ?? All()[0];
	}

	public static Display ByNameOrPrimary(string? deviceName)
	{
		if (!string.IsNullOrEmpty(deviceName))
		{
			foreach (Display item in All())
			{
				if (string.Equals(item.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase))
				{
					return item;
				}
			}
		}
		return Primary();
	}

	public static Display FromPoint(POINT p)
	{
		return Describe(NativeMethods.MonitorFromPoint(p, 2u)) ?? Primary();
	}

	public static string Layout()
	{
		return string.Join(";", from d in All()
			select $"{d.DeviceName}{d.Bounds}{d.Scale}{(d.IsPrimary ? "*" : "")}");
	}

	public static bool IsFullscreenAppOn(nint ourWindow)
	{
		nint foregroundWindow = NativeMethods.GetForegroundWindow();
		bool flag = foregroundWindow != IntPtr.Zero;
		if (flag)
		{
			string className = NativeMethods.GetClassName(foregroundWindow);
			bool flag2 = ((className == "Progman" || className == "WorkerW") ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			return false;
		}
		if (All().Count <= 1)
		{
			return true;
		}
		if (foregroundWindow != IntPtr.Zero)
		{
			return NativeMethods.MonitorFromWindow(foregroundWindow, 2u) == NativeMethods.MonitorFromWindow(ourWindow, 2u);
		}
		return false;
	}

	public static string FriendlyName(Display d, int index)
	{
		if (!d.IsPrimary)
		{
			return Loc.T("Display {0} ({1} × {2})", index + 1, d.Bounds.Width, d.Bounds.Height);
		}
		return Loc.T("Display {0} ({1} × {2}), primary", index + 1, d.Bounds.Width, d.Bounds.Height);
	}

	private static Display? Describe(nint monitor)
	{
		if (monitor == IntPtr.Zero)
		{
			return null;
		}
		MONITORINFOEX info = new MONITORINFOEX
		{
			cbSize = Marshal.SizeOf<MONITORINFOEX>()
		};
		if (!NativeMethods.GetMonitorInfoEx(monitor, ref info))
		{
			return null;
		}
		uint dpiX;
		uint dpiY;
		double scale = ((NativeMethods.GetDpiForMonitor(monitor, 0, out dpiX, out dpiY) == 0 && dpiX != 0) ? ((double)dpiX / 96.0) : 1.0);
		return new Display(monitor, info.szDevice ?? "", info.rcMonitor, info.rcWork, (info.dwFlags & 1) != 0, scale);
	}
}
