using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using KutiDock.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class OpenWindows
{
	private static readonly HashSet<string> Surfaces = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "NotifyIconOverflowWindow" };

	public static List<OpenWindow> Enumerate()
	{
		List<OpenWindow> list = new List<OpenWindow>();
		uint own = (uint)Environment.ProcessId;
		nint foreground = NativeMethods.GetForegroundWindow();
		Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		NativeMethods.EnumWindows(delegate(nint h, nint _)
		{
			if (!NativeMethods.IsWindowVisible(h) || NativeMethods.GetWindow(h, 4u) != IntPtr.Zero || NativeMethods.IsCloaked(h))
			{
				return true;
			}
			long num = NativeMethods.GetWindowLongPtr(h, -20);
			if ((num & 0x80) != 0L && (num & 0x40000) == 0L)
			{
				return true;
			}
			NativeMethods.GetWindowThreadProcessId(h, out var processId);
			if (processId == own)
			{
				return true;
			}
			string className = NativeMethods.GetClassName(h);
			if (Surfaces.Contains(className))
			{
				return true;
			}
			StringBuilder stringBuilder = new StringBuilder(256);
			if (NativeMethods.GetWindowText(h, stringBuilder, stringBuilder.Capacity) == 0)
			{
				return true;
			}
			AppIdentity appIdentity = AppIdentity.FromWindow(h, className);
			string text = appIdentity.Key ?? ("pid:" + processId);
			if (!names.TryGetValue(text, out string value))
			{
				string text2 = "";
				try
				{
					using Process process = Process.GetProcessById((int)processId);
					text2 = process.ProcessName;
				}
				catch (Exception)
				{
				}
				value = (names[text] = DockItem.ResolveName(appIdentity, (text2.Length > 0) ? text2 : stringBuilder.ToString()));
			}
			list.Add(new OpenWindow(((IntPtr)h).ToInt64(), text, value, stringBuilder.ToString(), NativeMethods.IsIconic(h), h == foreground));
			return true;
		}, IntPtr.Zero);
		return list;
	}
}
