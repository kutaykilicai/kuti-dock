using System;
using System.Windows;
using System.Windows.Media;

namespace KutiDock;

internal sealed class Bar : FrameworkElement
{
	public double Value;

	public Brush Fill = Theme.Green;

	public Brush Track = Theme.B("#33FFFFFF");

	protected override void OnRender(DrawingContext dc)
	{
		double actualHeight = base.ActualHeight;
		double actualWidth = base.ActualWidth;
		dc.DrawRoundedRectangle(Track, null, new Rect(0.0, 0.0, actualWidth, actualHeight), actualHeight / 2.0, actualHeight / 2.0);
		double width = Math.Max(actualHeight, actualWidth * Math.Clamp(Value, 0.0, 1.0));
		if (Value > 0.001)
		{
			dc.DrawRoundedRectangle(Fill, null, new Rect(0.0, 0.0, width, actualHeight), actualHeight / 2.0, actualHeight / 2.0);
		}
	}
}
