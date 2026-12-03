using System;
using System.Collections.Generic;

namespace KutiDock.Core;

public static class FullscreenScan
{
	private static readonly HashSet<string> Desktop = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow" };

	public static bool Covered(IEnumerable<ScanWindow> zOrderTopFirst, Box monitor)
	{
		long num = Area(monitor);
		if (num <= 0)
		{
			return false;
		}
		bool flag;
		foreach (ScanWindow item in zOrderTopFirst)
		{
			if (item.Ignorable)
			{
				continue;
			}
			if (Desktop.Contains(item.ClassName))
			{
				string className = item.ClassName;
				flag = ((className == "Progman" || className == "WorkerW") ? true : false);
				if (!flag)
				{
					continue;
				}
				flag = false;
				goto IL_0162;
			}
			long num2 = Area(Intersect(item.Rect, monitor));
			if (num2 <= 0)
			{
				continue;
			}
			bool num3;
			if (item.Rect.Left > monitor.Left || item.Rect.Top > monitor.Top || item.Rect.Right < monitor.Right || item.Rect.Bottom < monitor.Bottom)
			{
				if (item.HasCaption)
				{
					goto IL_013d;
				}
				num3 = num2 * 100 >= num * 98;
			}
			else
			{
				if (!item.Maximized)
				{
					goto IL_0138;
				}
				num3 = !item.HasCaption;
			}
			if (num3)
			{
				goto IL_0138;
			}
			goto IL_013d;
			IL_013d:
			if (num2 * 2 < num)
			{
				continue;
			}
			flag = false;
			goto IL_0162;
			IL_0138:
			flag = true;
			goto IL_0162;
		}
		return false;
		IL_0162:
		return flag;
	}

	public static Box Intersect(Box a, Box b)
	{
		int num = Math.Max(a.Left, b.Left);
		int num2 = Math.Max(a.Top, b.Top);
		int num3 = Math.Min(a.Right, b.Right);
		int num4 = Math.Min(a.Bottom, b.Bottom);
		if (num3 > num && num4 > num2)
		{
			return new Box(num, num2, num3, num4);
		}
		return new Box(0, 0, 0, 0);
	}

	public static long Area(Box b)
	{
		if (b.Right > b.Left && b.Bottom > b.Top)
		{
			return (long)(b.Right - b.Left) * (long)(b.Bottom - b.Top);
		}
		return 0L;
	}
}
