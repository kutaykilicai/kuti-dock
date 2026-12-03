using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.UI;

internal static class MenuBarGlassTheme
{
	public sealed class GlassPill : Border
	{
		private readonly Border _hoverLayer;

		private readonly Border _activeLayer;

		private bool _hovered;

		private bool _active;

		private readonly Border _idleBorderOverlay;

		public bool ShowIdleSurface { get; }

		public GlassPill(UIElement child, double horizontalPadding, bool showIdleSurface = true, double cornerRadius = 10.5, Thickness? margin = null)
		{
			ShowIdleSurface = showIdleSurface;
			base.CornerRadius = new CornerRadius(cornerRadius);
			base.BorderThickness = new Thickness(0.0);
			base.Margin = margin ?? new Thickness(2.0, 2.0, 2.0, 2.0);
			base.Height = 21.0;
			base.VerticalAlignment = VerticalAlignment.Center;
			base.ClipToBounds = true;
			base.Cursor = Cursors.Hand;
			_hoverLayer = new Border
			{
				CornerRadius = new CornerRadius(cornerRadius),
				BorderThickness = new Thickness(1.0),
				Opacity = 0.0,
				IsHitTestVisible = false
			};
			_activeLayer = new Border
			{
				CornerRadius = new CornerRadius(cornerRadius),
				BorderThickness = new Thickness(1.0),
				Opacity = 0.0,
				IsHitTestVisible = false
			};
			Border element = (_idleBorderOverlay = new Border
			{
				CornerRadius = new CornerRadius(cornerRadius),
				BorderThickness = new Thickness(1.0),
				IsHitTestVisible = false
			});
			Border element2 = new Border
			{
				Padding = new Thickness(horizontalPadding, 0.0, horizontalPadding, 0.0),
				Child = child,
				VerticalAlignment = VerticalAlignment.Center
			};
			Child = new Grid
			{
				Children = 
				{
					(UIElement)element,
					(UIElement)_hoverLayer,
					(UIElement)_activeLayer,
					(UIElement)element2
				}
			};
			ToolTipService.SetInitialShowDelay(this, 600);
			base.MouseEnter += delegate
			{
				_hovered = true;
				SyncState(animate: true);
			};
			base.MouseLeave += delegate
			{
				_hovered = false;
				SyncState(animate: true);
			};
		}

		public void SetActive(bool active)
		{
			if (_active != active)
			{
				_active = active;
				SyncState(animate: true);
			}
		}

		public void ApplySpec(MenuBarGlassSpec spec)
		{
			base.Background = (ShowIdleSurface ? FrozenBrush(spec.PillFillArgb) : Brushes.Transparent);
			_hoverLayer.Background = FrozenBrush(spec.PillHoverArgb);
			_hoverLayer.BorderBrush = FrozenBrush(spec.PillHoverBorderArgb);
			_activeLayer.Background = FrozenBrush(spec.PillActiveArgb);
			_activeLayer.BorderBrush = FrozenBrush(spec.PillActiveBorderArgb);
			_idleBorderOverlay.BorderBrush = (ShowIdleSurface ? FrozenBrush(spec.PillBorderArgb) : Brushes.Transparent);
			SyncState(animate: false);
		}

		private void SyncState(bool animate)
		{
			_idleBorderOverlay.Opacity = ((!_active && !_hovered && ShowIdleSurface) ? 1.0 : 0.0);
			if (animate)
			{
				AnimateHoverOpacity(_hoverLayer, _hovered && !_active);
				AnimateHoverOpacity(_activeLayer, _active);
				return;
			}
			_hoverLayer.BeginAnimation(UIElement.OpacityProperty, null);
			_hoverLayer.Opacity = ((_hovered && !_active) ? 1.0 : 0.0);
			_activeLayer.BeginAnimation(UIElement.OpacityProperty, null);
			_activeLayer.Opacity = (_active ? 1.0 : 0.0);
		}
	}

	public sealed class GlassPlate : Border
	{
		private double _w = -1.0;

		private double _h = -1.0;

		private double _r = -1.0;

		private double _t = -1.0;

		private StreamGeometry? _clipGeo;

		private StreamGeometry? _strokeGeo;

		private StreamGeometry? _rimGeo;

		private Brush? _penBrush;

		private Brush? _rimBrush;

		private double _penThick = -1.0;

		private Pen? _pen;

		private Pen? _rimPen;

		public Brush? RimBrush { get; set; }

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

		private static StreamGeometry? BuildGeometry(double w, double h, double r, double inset)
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
			if (RimBrush == null || _rimGeo == null)
			{
				return;
			}
			if (_rimBrush != RimBrush)
			{
				_rimBrush = RimBrush;
				_rimPen = new Pen(RimBrush, 1.0)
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

	public static readonly FontFamily Font = new FontFamily("Segoe UI Variable Text, Segoe UI");

	public static readonly FontFamily Icons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

	public static bool AnimationsEnabled => SystemParameters.ClientAreaAnimation;

	public static MenuBarGlassSpec CurrentSpec()
	{
		return KutiDock.Core.MenuBarGlass.For(Theme.IsDark, Theme.TransparencyEnabled);
	}

	public static Color FromArgb(uint argb)
	{
		return Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
	}

	public static SolidColorBrush FrozenBrush(uint argb)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(FromArgb(argb));
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	public static LinearGradientBrush VerticalGradient((double Offset, uint Argb)[] stops, bool ensureHitTest = false)
	{
		bool flag = !ensureHitTest;
		(double, uint)[] array;
		if (ensureHitTest)
		{
			array = stops;
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i].Item2 >> 24 != 0)
				{
					flag = true;
					break;
				}
			}
		}
		GradientStopCollection gradientStopCollection = new GradientStopCollection(stops.Length);
		array = stops;
		for (int i = 0; i < array.Length; i++)
		{
			var (offset, num) = array[i];
			gradientStopCollection.Add(new GradientStop(FromArgb(flag ? num : 16777216u), offset));
		}
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush(gradientStopCollection, new Point(0.0, 0.0), new Point(0.0, 1.0));
		linearGradientBrush.Freeze();
		return linearGradientBrush;
	}

	public static Brush PopupRimBrush(MenuBarGlassSpec spec)
	{
		return VerticalGradient(new(double, uint)[2]
		{
			(0.0, spec.PopupRimTopArgb),
			(1.0, spec.PopupRimBottomArgb)
		});
	}

	public static void AnimateHoverOpacity(UIElement overlay, bool show)
	{
		double num = (show ? 1.0 : 0.0);
		int num2 = MenuBarMotionSpec.EffectiveDurationMs(120, AnimationsEnabled);
		if (num2 <= 0)
		{
			overlay.BeginAnimation(UIElement.OpacityProperty, null);
			overlay.Opacity = num;
			return;
		}
		CubicEase easingFunction = new CubicEase
		{
			EasingMode = EasingMode.EaseOut
		};
		overlay.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(num, TimeSpan.FromMilliseconds(num2))
		{
			EasingFunction = easingFunction
		});
	}

	public static void AnimateFlyoutOpen(Window window, FrameworkElement panel, Action? onSettled = null)
	{
		bool animationsEnabled = AnimationsEnabled;
		double num = MenuBarMotionSpec.FlyoutInitialScale(animationsEnabled);
		ScaleTransform scaleTransform = (panel.RenderTransform as ScaleTransform) ?? new ScaleTransform(num, num);
		scaleTransform.ScaleX = num;
		scaleTransform.ScaleY = num;
		panel.RenderTransform = scaleTransform;
		if (!animationsEnabled)
		{
			window.BeginAnimation(UIElement.OpacityProperty, null);
			window.Opacity = 1.0;
			onSettled?.Invoke();
			return;
		}
		TimeSpan timeSpan = TimeSpan.FromMilliseconds(160.0);
		CubicEase easingFunction = new CubicEase
		{
			EasingMode = EasingMode.EaseOut
		};
		window.Opacity = 0.0;
		DoubleAnimation doubleAnimation = new DoubleAnimation(1.0, timeSpan)
		{
			EasingFunction = easingFunction
		};
		if (onSettled != null)
		{
			doubleAnimation.Completed += delegate
			{
				onSettled();
			};
		}
		window.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
		scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, timeSpan)
		{
			EasingFunction = easingFunction
		});
		scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, timeSpan)
		{
			EasingFunction = easingFunction
		});
	}

	public static void ApplyPopupBackdrop(nint hwnd, Border panel, double cornerRadiusDip, double scale, MenuBarGlassSpec spec, bool settled)
	{
		if (hwnd != IntPtr.Zero)
		{
			int widthPx = Math.Max(1, (int)Math.Round(panel.ActualWidth * scale));
			int heightPx = Math.Max(1, (int)Math.Round(panel.ActualHeight * scale));
			double radiusPx = Math.Max(0.0, cornerRadiusDip * scale);
			GlassInterop.ApplySmoothRegion(hwnd, widthPx, heightPx, radiusPx);
			if (spec.Acrylic && settled)
			{
				panel.Background = VerticalGradient(spec.PopupFillStops, ensureHitTest: true);
				GlassInterop.SetBlur(hwnd, on: true, spec.PopupAcrylicTintAbgr);
			}
			else if (spec.Acrylic)
			{
				panel.Background = VerticalGradient(spec.PopupSlideFillStops, ensureHitTest: true);
				GlassInterop.SetBlur(hwnd, on: false);
			}
			else
			{
				panel.Background = FrozenBrush(spec.PopupOpaqueFillArgb);
				GlassInterop.SetBlur(hwnd, on: false);
			}
		}
	}

	public static Style CreateFocusVisualStyle(uint accentArgb, double radius = 8.0)
	{
		FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border));
		frameworkElementFactory.SetValue(Border.BorderBrushProperty, FrozenBrush(accentArgb));
		frameworkElementFactory.SetValue(Border.BorderThicknessProperty, new Thickness(2.0));
		frameworkElementFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
		frameworkElementFactory.SetValue(FrameworkElement.MarginProperty, new Thickness(-1.0));
		ControlTemplate value = new ControlTemplate
		{
			VisualTree = frameworkElementFactory
		};
		Style style = new Style();
		style.Setters.Add(new Setter(Control.TemplateProperty, value));
		style.Seal();
		return style;
	}

	public static void MakeAccessibleButton(FrameworkElement el, string automationName, Action onActivate, double focusRadius = 10.0)
	{
		AutomationProperties.SetName(el, automationName);
		el.Focusable = true;
		el.FocusVisualStyle = CreateFocusVisualStyle(4278879487u, focusRadius);
		el.Cursor = Cursors.Hand;
		el.KeyDown += delegate(object _, KeyEventArgs e)
		{
			Key key = e.Key;
			if ((key == Key.Return || key == Key.Space) ? true : false)
			{
				onActivate();
				e.Handled = true;
			}
		};
	}

	public static bool ShouldCloseOnOutsideInput(nint hwnd)
	{
		if (hwnd == IntPtr.Zero)
		{
			return false;
		}
		if ((NativeMethods.GetAsyncKeyState(27) & 0x8000) != 0)
		{
			return true;
		}
		if (((NativeMethods.GetAsyncKeyState(1) & 0x8000) == 0 && (NativeMethods.GetAsyncKeyState(2) & 0x8000) == 0 && (NativeMethods.GetAsyncKeyState(4) & 0x8000) == 0) || !NativeMethods.GetCursorPos(out var point) || !NativeMethods.GetWindowRect(hwnd, out var rect))
		{
			return false;
		}
		if (point.X >= rect.Left && point.X <= rect.Right && point.Y >= rect.Top)
		{
			return point.Y > rect.Bottom;
		}
		return true;
	}
}
