using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using KutiDock.Core;

namespace KutiDock;

internal sealed class SmoothPlate : Border
{
	public Brush Rim;

	private double _w = -1.0;

	private double _h = -1.0;

	private double _r = -1.0;

	private double _t = -1.0;

	private StreamGeometry _clipGeo;

	private StreamGeometry _strokeGeo;

	private StreamGeometry _rimGeo;

	private Brush _penBrush;

	private Brush _rimBrush;

	private double _penThick = -1.0;

	private Pen _pen;

	private Pen _rimPen;

	private void EnsureGeometry(double w, double h)
	{
		double topLeft = base.CornerRadius.TopLeft;
		double left = base.BorderThickness.Left;
		if (w <= 0.0 || h <= 0.0)
		{
			_clipGeo = (_strokeGeo = (_rimGeo = null));
			_w = w;
			_h = h;
			_r = topLeft;
			_t = left;
		}
		else if (w != _w || h != _h || topLeft != _r || left != _t)
		{
			_w = w;
			_h = h;
			_r = topLeft;
			_t = left;
			_clipGeo = BuildGeometry(w, h, topLeft, 0.0);
			_strokeGeo = ((left > 0.0 && w > left && h > left) ? BuildGeometry(w, h, topLeft, left / 2.0) : null);
			_rimGeo = ((w > 3.0 && h > 3.0) ? BuildGeometry(w, h, topLeft, 1.5) : null);
		}
	}

	private static StreamGeometry BuildGeometry(double w, double h, double r, double inset)
	{
		double num = w - inset * 2.0;
		double num2 = h - inset * 2.0;
		if (num <= 0.0 || num2 <= 0.0)
		{
			return null;
		}
		List<(double, double)> list = ContinuousCorner.RoundedRect(num, num2, Math.Max(0.0, r - inset));
		if (list.Count < 3)
		{
			return null;
		}
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(new Point(list[0].Item1 + inset, list[0].Item2 + inset), isFilled: true, isClosed: true);
			for (int i = 1; i < list.Count; i++)
			{
				streamGeometryContext.LineTo(new Point(list[i].Item1 + inset, list[i].Item2 + inset), isStroked: true, isSmoothJoin: false);
			}
		}
		streamGeometry.Freeze();
		return streamGeometry;
	}

	private void UpdateClip(double w, double h)
	{
		EnsureGeometry(w, h);
		if (base.Clip != _clipGeo)
		{
			base.Clip = _clipGeo;
		}
	}

	protected override Size ArrangeOverride(Size finalSize)
	{
		Size result = base.ArrangeOverride(finalSize);
		UpdateClip(result.Width, result.Height);
		return result;
	}

	protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
	{
		base.OnRenderSizeChanged(sizeInfo);
		UpdateClip(sizeInfo.NewSize.Width, sizeInfo.NewSize.Height);
		InvalidateVisual();
	}

	protected override void OnRender(DrawingContext dc)
	{
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		if (actualWidth <= 0.0 || actualHeight <= 0.0)
		{
			return;
		}
		EnsureGeometry(actualWidth, actualHeight);
		if (_clipGeo == null)
		{
			return;
		}
		if (base.Background != null)
		{
			dc.DrawGeometry(base.Background, null, _clipGeo);
		}
		double left = base.BorderThickness.Left;
		if (base.BorderBrush != null && left > 0.0 && _strokeGeo != null)
		{
			if (_penBrush != base.BorderBrush || _penThick != left)
			{
				_penBrush = base.BorderBrush;
				_penThick = left;
				_pen = new Pen(base.BorderBrush, left)
				{
					LineJoin = PenLineJoin.Round
				};
				if (_pen.CanFreeze)
				{
					_pen.Freeze();
				}
			}
			dc.DrawGeometry(null, _pen, _strokeGeo);
		}
		if (Rim == null || _rimGeo == null)
		{
			return;
		}
		if (_rimBrush != Rim)
		{
			_rimBrush = Rim;
			_rimPen = new Pen(Rim, 1.0)
			{
				LineJoin = PenLineJoin.Round
			};
			if (_rimPen.CanFreeze)
			{
				_rimPen.Freeze();
			}
		}
		dc.DrawGeometry(null, _rimPen, _rimGeo);
	}
}
