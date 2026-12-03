using System;

namespace KutiDock.Mac.Core;

internal sealed class DockMetrics(double iconSize, double maxSize, DockEdge edge)
{
	public double IconSize { get; } = iconSize;

	public double MaxSize { get; } = maxSize;

	public DockEdge Edge { get; } = edge;

	public double EdgeGap => Math.Round(IconSize * 0.09);

	public double Pad => Math.Round(IconSize * 0.15);

	public double Gap => IconSize * 0.06;

	public double SeparatorWidth => Math.Round(IconSize * 0.22);

	public double Range => IconSize * 3.2;

	public double PlateThickness => IconSize + 2.0 * Pad;

	public double DotSize => Math.Max(3.0, Math.Round(IconSize * 0.085));

	public double TallestIcon => Math.Max(MaxSize, IconSize * 1.7);

	public double LabelRoom
	{
		get
		{
			if (Edge != DockEdge.Bottom)
			{
				return 260.0;
			}
			return 44.0 + IconSize * 1.6;
		}
	}

	public double WindowThickness => EdgeGap + Pad + TallestIcon + LabelRoom;
}
