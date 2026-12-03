using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace KutiDock;

internal sealed class Spark : FrameworkElement
{
	public IList<double> Values = Array.Empty<double>();

	public Brush Stroke = Theme.Accent;

	protected override void OnRender(DrawingContext dc)
	{
		int count = Values.Count;
		if (count == 0)
		{
			return;
		}
		double num = 0.0;
		foreach (double value in Values)
		{
			num = Math.Max(num, value);
		}
		if (num <= 0.0)
		{
			num = 1.0;
		}
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			for (int i = 0; i < count; i++)
			{
				Point point = new Point((count == 1) ? 0.0 : ((double)i * actualWidth / (double)(count - 1)), actualHeight - 1.0 - (actualHeight - 2.0) * Values[i] / num);
				if (i == 0)
				{
					streamGeometryContext.BeginFigure(point, isFilled: false, isClosed: false);
				}
				else
				{
					streamGeometryContext.LineTo(point, isStroked: true, isSmoothJoin: true);
				}
			}
		}
		dc.DrawGeometry(null, new Pen(Stroke, 1.4)
		{
			LineJoin = PenLineJoin.Round
		}, streamGeometry);
	}
}
