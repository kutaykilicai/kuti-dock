using System;
using System.Collections.Generic;

namespace KutiDock.Core;

public static class FullscreenRule
{
	private static readonly HashSet<string> Desktop = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow" };

	public const int QunsBusy = 2;

	public const int QunsD3DFullScreen = 3;

	public const int QunsPresentation = 4;

	public static bool HidesDock(Box window, Box windowMonitor, Box dockMonitor, bool maximized, string className, bool hasCaption = true)
	{
		if (Desktop.Contains(className))
		{
			return false;
		}
		if (windowMonitor != dockMonitor)
		{
			return false;
		}
		if (maximized && hasCaption)
		{
			return false;
		}
		if (window.Left <= dockMonitor.Left && window.Top <= dockMonitor.Top && window.Right >= dockMonitor.Right)
		{
			return window.Bottom >= dockMonitor.Bottom;
		}
		return false;
	}

	public static bool Decide(bool geometry, int quns, bool foregroundOnDockMonitor, bool foregroundHasCaption = false)
	{
		bool flag = geometry;
		if (!flag)
		{
			bool flag2 = (uint)(quns - 2) <= 2u;
			flag = flag2 && foregroundOnDockMonitor && !foregroundHasCaption;
		}
		return flag;
	}
}
