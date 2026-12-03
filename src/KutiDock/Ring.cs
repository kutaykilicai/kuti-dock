using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace KutiDock;

internal sealed class Ring : FrameworkElement
{
	public double Value;

	public string Label = "";

	public string Caption = "";

	public Brush Stroke = Theme.Accent;

	public Brush Track = Theme.B("#33FFFFFF");

	public Brush Fg = Brushes.White;

	public Brush Dim = Brushes.Gray;

	protected override void OnRender(DrawingContext dc)
	{
		double num = Math.Min(base.ActualWidth, base.ActualHeight);
		double num2 = Math.Max(2.5, num * 0.09);
		double num3 = num / 2.0 - num2 / 2.0;
		Point center = new Point(base.ActualWidth / 2.0, base.ActualHeight / 2.0);
		dc.DrawEllipse(null, new Pen(Track, num2), center, num3, num3);
		double num4 = Math.Clamp(Value, 0.0, 1.0);
		if (num4 > 0.001)
		{
			double num5 = num4 * 359.9 * Math.PI / 180.0;
			Point startPoint = new Point(center.X, center.Y - num3);
			Point point = new Point(center.X + num3 * Math.Sin(num5), center.Y - num3 * Math.Cos(num5));
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(startPoint, isFilled: false, isClosed: false);
				streamGeometryContext.ArcTo(point, new Size(num3, num3), 0.0, num4 > 0.5, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
			}
			dc.DrawGeometry(null, new Pen(Stroke, num2)
			{
				StartLineCap = PenLineCap.Round,
				EndLineCap = PenLineCap.Round
			}, streamGeometry);
		}
		double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
		FormattedText formattedText = new FormattedText(Label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Theme.Font, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), num * 0.32, Fg, pixelsPerDip);
		FormattedText formattedText2 = new FormattedText(Caption, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Theme.Font, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), num * 0.19, Dim, pixelsPerDip);
		dc.DrawText(formattedText, new Point(center.X - formattedText.Width / 2.0, center.Y - formattedText.Height / 2.0 - formattedText2.Height * 0.35));
		dc.DrawText(formattedText2, new Point(center.X - formattedText2.Width / 2.0, center.Y + formattedText.Height * 0.28));
	}
}
