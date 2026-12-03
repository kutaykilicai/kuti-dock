using System;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using KutiDock.Core;

namespace KutiDock;

internal static class Anim
{
	public static bool Enabled = true;

	private static readonly ConditionalWeakTable<UIElement, SpringRun> Runs = new ConditionalWeakTable<UIElement, SpringRun>();

	private static Point Origin(DockEdge e)
	{
		return e switch
		{
			DockEdge.Ust => new Point(0.5, 0.0), 
			DockEdge.Sol => new Point(0.0, 0.5), 
			DockEdge.Sag => new Point(1.0, 0.5), 
			_ => new Point(0.5, 1.0), 
		};
	}

	private static UIElement Body(UIElement el)
	{
		if (!(el is Window window))
		{
			return el;
		}
		return window.Content as UIElement;
	}

	public static void PopIn(UIElement el, DockEdge edge, bool menu = false)
	{
		el = Body(el);
		if (!Enabled || el == null)
		{
			return;
		}
		double from = (menu ? 0.94 : 0.86);
		double blurMax = (menu ? 3.0 : 6.0);
		ScaleTransform st = (el.RenderTransform as ScaleTransform) ?? new ScaleTransform();
		el.RenderTransform = st;
		el.RenderTransformOrigin = Origin(edge);
		el.BeginAnimation(UIElement.OpacityProperty, null);
		BlurEffect effect = new BlurEffect
		{
			Radius = blurMax,
			KernelType = KernelType.Gaussian,
			RenderingBias = RenderingBias.Performance
		};
		if (!Runs.TryGetValue(el, out var value))
		{
			value = new SpringRun(0.0, null);
			Runs.Add(el, value);
		}
		UIElement e0 = el;
		value.Apply = delegate(double p)
		{
			ScaleTransform scaleTransform = st;
			double scaleX = (st.ScaleY = Math.Max(0.01, from + (1.0 - from) * p));
			scaleTransform.ScaleX = scaleX;
			e0.Opacity = AppleMotion.Opacity(p);
			double num2 = AppleMotion.Blur(p, blurMax);
			if (num2 > 0.3)
			{
				if (e0.Effect is BlurEffect blurEffect)
				{
					blurEffect.Radius = num2;
				}
			}
			else if (e0.Effect is BlurEffect)
			{
				e0.Effect = null;
			}
		};
		if (value.Target == 0.0 && value.Value == 0.0)
		{
			value.Jump(0.0);
		}
		if (value.Value < 0.7)
		{
			el.Effect = effect;
		}
		value.To(1.0, AppleMotion.PanelOpen);
	}

	public static void PopOut(UIElement el, Action close)
	{
		el = Body(el);
		if (!Enabled || el == null || !Runs.TryGetValue(el, out var run))
		{
			close();
			return;
		}
		run.To(0.0, AppleMotion.PanelClose, delegate
		{
			close();
			run.Jump(0.0);
		});
	}

	public static void Hop(FrameworkElement el, DockEdge edge, double height)
	{
		if (!Enabled)
		{
			return;
		}
		TranslateTransform tt = (el.RenderTransform as TranslateTransform) ?? new TranslateTransform();
		el.RenderTransform = tt;
		bool flag = (uint)(edge - 2) <= 1u;
		bool side = flag;
		flag = ((edge == DockEdge.Alt || edge == DockEdge.Sag) ? true : false);
		double num = ((!flag) ? 1 : (-1));
		if (!Runs.TryGetValue(el, out var value))
		{
			value = new SpringRun(0.0, delegate(double x)
			{
				if (side)
				{
					tt.X = x;
				}
				else
				{
					tt.Y = x;
				}
			});
			Runs.Add(el, value);
		}
		value.Kick(num * height * 1.9 * 2.0 * Math.PI / AppleMotion.Press.Response, AppleMotion.Press);
	}

	public static void Slide(Window w, FrameworkElement body, DockEdge edge, bool show, Action done = null, double distance = 14.0)
	{
		w.BeginAnimation(UIElement.OpacityProperty, null);
		TranslateTransform tt = (body.RenderTransform as TranslateTransform) ?? new TranslateTransform();
		body.RenderTransform = tt;
		if (!Enabled)
		{
			TranslateTransform translateTransform = tt;
			double x = (tt.Y = 0.0);
			translateTransform.X = x;
			w.Opacity = 1.0;
			done?.Invoke();
			return;
		}
		if (!Runs.TryGetValue(w, out var value))
		{
			value = new SpringRun((!show) ? 1 : 0, null);
			Runs.Add(w, value);
		}
		value.Apply = delegate(double p)
		{
			var (x2, y) = SlideMath.PlateOffsetDip(edge, p, distance);
			tt.X = x2;
			tt.Y = y;
			w.Opacity = AppleMotion.SlideOpacity(p, distance > 20.0);
		};
		if (show && !w.IsVisible)
		{
			value.Jump(0.0);
		}
		else
		{
			value.Apply(value.Value);
		}
		value.To(show ? 1 : 0, show ? AppleMotion.DockShow : AppleMotion.DockHide, delegate
		{
			done?.Invoke();
			if (!show)
			{
				w.Opacity = 1.0;
			}
		});
	}

	public static void ResetSlide(Window w)
	{
		if (Runs.TryGetValue(w, out var value))
		{
			value.Apply = null;
			value.Jump(0.0);
		}
	}
}
