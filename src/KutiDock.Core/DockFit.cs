using System;
using System.Collections.Generic;
using System.Linq;

namespace KutiDock.Core;

public static class DockFit
{
	public const double MinScale = 0.7;

	public const double CompactScale = 0.5;

	public static readonly string[] CompactIds = new string[4] { "network", "warp", "storage", "system" };

	public static readonly string[] Essential = new string[4] { "clock", "volume", "apps", "start" };

	public static readonly string[] HideOrder = new string[6] { "screenshot", "battery", "tray", "compact", "ai", "search" };

	public static double Width(IReadOnlyList<FitItem> items, bool compact, IReadOnlyCollection<string> hidden, double overhead, double overflowButton)
	{
		double num = overhead;
		List<double> list = new List<double>();
		foreach (FitItem item in items)
		{
			if (hidden.Contains(item.Id))
			{
				continue;
			}
			if (compact && CompactIds.Contains(item.Id))
			{
				if (!hidden.Contains("compact"))
				{
					list.Add(item.Width);
				}
			}
			else
			{
				num += item.Width;
			}
		}
		if (list.Count > 0)
		{
			num += (double)((list.Count + 1) / 2) * list.Max() * 0.5;
		}
		if (hidden.Count > 0)
		{
			num += overflowButton;
		}
		return num;
	}

	private static double Floor3(double v, int _ = 3)
	{
		return Math.Floor(v * 1000.0) / 1000.0;
	}

	public static FitPlan Plan(double available, IReadOnlyList<FitItem> items, double overhead, double overflowButton = 44.0)
	{
		if (available <= 0.0 || items.Count == 0)
		{
			return FitPlan.Natural;
		}
		string[] hidden = Array.Empty<string>();
		double num = Width(items, compact: false, (IReadOnlyCollection<string>)(object)hidden, overhead, overflowButton);
		if (num <= available)
		{
			return FitPlan.Natural;
		}
		double num2 = available / num;
		if (num2 >= 0.7)
		{
			return new FitPlan(Floor3(num2), Compact: false, hidden);
		}
		bool flag = items.Any((FitItem i) => CompactIds.Contains(i.Id));
		double num3 = (flag ? Width(items, compact: true, (IReadOnlyCollection<string>)(object)hidden, overhead, overflowButton) : num);
		if (flag && available / num3 >= 0.7)
		{
			return new FitPlan(Floor3(Math.Min(1.0, available / num3)), Compact: true, hidden);
		}
		List<string> list = new List<string>();
		string[] hideOrder = HideOrder;
		foreach (string id in hideOrder)
		{
			if (!((id == "compact") ? (!items.Any((FitItem i) => CompactIds.Contains(i.Id))) : (!items.Any((FitItem i) => i.Id == id))))
			{
				list.Add(id);
				double num5 = Width(items, flag, list, overhead, overflowButton);
				if (available / num5 >= 0.7)
				{
					return new FitPlan(Floor3(Math.Min(1.0, available / num5)), flag, list);
				}
			}
		}
		double num6 = Width(items, flag, list, overhead, overflowButton);
		return new FitPlan(Floor3(Math.Max(0.3, available / num6)), flag, list);
	}
}
