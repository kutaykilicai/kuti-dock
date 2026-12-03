using System;
using System.Numerics;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class GenieMesh
{
	public struct Vertex
	{
		public Vector2 Position;

		public Vector2 Uv;
	}

	public const int Rows = 256;

	private static double Smooth(double x)
	{
		return x * x * (3.0 - 2.0 * x);
	}

	public static void Compute(RECT win, RECT icon, DockEdge edge, double p, RECT area, Span<Vertex> vertices)
	{
		bool flag = (uint)(edge - 1) <= 1u;
		bool flag2 = flag;
		int num = ((edge != DockEdge.Left) ? 1 : (-1));
		double num2 = edge switch
		{
			DockEdge.Left => win.Right, 
			DockEdge.Right => win.Left, 
			_ => win.Top, 
		};
		double num3 = (flag2 ? win.Width : win.Height);
		double num4 = (flag2 ? win.Top : win.Left);
		double num5 = (flag2 ? win.Bottom : win.Right);
		double num6 = (flag2 ? ((double)(icon.Left + icon.Right) / 2.0) : ((double)(icon.Top + icon.Bottom) / 2.0));
		double num7 = (flag2 ? icon.Height : icon.Width);
		double num8 = (flag2 ? ((double)(icon.Top + icon.Bottom) / 2.0) : ((double)(icon.Left + icon.Right) / 2.0));
		double num9 = num8 - num7 * 0.4;
		double num10 = num8 + num7 * 0.4;
		double num11 = Math.Max((double)num * (num6 - num2), num3 * 0.5 + 1.0);
		double num12 = Smooth(Math.Clamp(p / 0.5, 0.0, 1.0));
		double num13 = Math.Clamp((p - 0.25) / 0.75, 0.0, 1.0);
		double num14 = 0.55 * num13 * num13 + 0.45 * Smooth(num13);
		double aw = area.Width;
		double ah = area.Height;
		for (int i = 0; i < 256; i++)
		{
			double num15 = (double)i / 255.0;
			double num16 = Math.Min(num15 * num3 + num14 * num11, num11);
			double num17 = num12 * Smooth(Math.Clamp(num16 / num11, 0.0, 1.0));
			double num18 = num4 + (num9 - num4) * num17;
			double num19 = num5 + (num10 - num5) * num17;
			double num20 = num2 + (double)num * num16;
			Vector2 px;
			Vector2 px2;
			Vector2 uv;
			Vector2 uv2;
			if (flag2)
			{
				px = new Vector2((float)num20, (float)num18);
				px2 = new Vector2((float)num20, (float)num19);
				float x = (float)((num > 0) ? num15 : (1.0 - num15));
				uv = new Vector2(x, 0f);
				uv2 = new Vector2(x, 1f);
			}
			else
			{
				px = new Vector2((float)num18, (float)num20);
				px2 = new Vector2((float)num19, (float)num20);
				uv = new Vector2(0f, (float)num15);
				uv2 = new Vector2(1f, (float)num15);
			}
			vertices[2 * i] = new Vertex
			{
				Position = ToClip(px),
				Uv = uv
			};
			vertices[2 * i + 1] = new Vertex
			{
				Position = ToClip(px2),
				Uv = uv2
			};
		}
		Vector2 ToClip(Vector2 vector)
		{
			return new Vector2((float)((double)(vector.X - (float)area.Left) / aw * 2.0 - 1.0), (float)(1.0 - (double)(vector.Y - (float)area.Top) / ah * 2.0));
		}
	}
}
