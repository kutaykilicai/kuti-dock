using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using KutiDock.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class ZOrderScan
{
	private const long WS_EX_TRANSPARENT_ = 32L;

	public static bool Covered(Box monitor)
	{
		return FullscreenScan.Covered(Windows(), monitor);
	}

	public static string? Describe(Box monitor)
	{
		foreach (var (hwnd, scanWindow) in WindowsWithHandles())
		{
			if (!FullscreenScan.Covered(new ScanWindow[1] { scanWindow }, monitor))
			{
				continue;
			}
			NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
			string value = "?";
			try
			{
				using Process process = Process.GetProcessById((int)processId);
				value = process.ProcessName;
			}
			catch (Exception)
			{
			}
			return $"{value} {scanWindow.ClassName} [{scanWindow.Rect.Left},{scanWindow.Rect.Top},{scanWindow.Rect.Right},{scanWindow.Rect.Bottom}]";
		}
		return null;
	}

	private static IEnumerable<ScanWindow> Windows()
	{
		return from x in WindowsWithHandles()
			select x.Item2;
	}

	private static List<(nint, ScanWindow)> WindowsWithHandles()
	{
		List<(nint, ScanWindow)> list = new List<(nint, ScanWindow)>(64);
		uint own = (uint)Environment.ProcessId;
		NativeMethods.EnumWindows(delegate(nint h, nint _)
		{
			if (!NativeMethods.IsWindowVisible(h) || NativeMethods.IsIconic(h) || NativeMethods.IsCloaked(h))
			{
				return true;
			}
			NativeMethods.GetWindowThreadProcessId(h, out var processId);
			long num = NativeMethods.GetWindowLongPtr(h, -20);
			bool ignorable = processId == own || (num & 0x20) != 0L || ((num & 0x80) != 0L && (num & 0x40000) == 0L) || ((num & 0x8000000) != 0L && (num & 8) != 0);
			if (!NativeMethods.GetWindowRect(h, out var rect))
			{
				return true;
			}
			bool hasCaption = ((ulong)NativeMethods.GetWindowLongPtr(h, -16) & 0xC00000uL) == 12582912;
			list.Add((h, new ScanWindow(NativeMethods.GetClassName(h), new Box(rect.Left, rect.Top, rect.Right, rect.Bottom), NativeMethods.IsZoomed(h), hasCaption, ignorable)));
			return true;
		}, IntPtr.Zero);
		return list;
	}
}
