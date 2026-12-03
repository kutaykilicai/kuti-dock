using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using KutiDock.Core;

namespace KutiDock.Mac.Interop;

internal static class GlassInterop
{
	private struct ACCENT_POLICY
	{
		public int AccentState;

		public int AccentFlags;

		public uint GradientColor;

		public int AnimationId;
	}

	private struct WINCOMPATTRDATA
	{
		public int Attribute;

		public nint Data;

		public int SizeOfData;
	}

	private struct GdiPoint
	{
		public int X;

		public int Y;
	}

	public const int DWMSBT_NONE = 1;

	public const int DWMSBT_TRANSIENTWINDOW = 3;

	private const int WCA_ACCENT_POLICY = 19;

	private const int ACCENT_DISABLED = 0;

	private const int ACCENT_ENABLE_BLURBEHIND = 3;

	private const int ACCENT_ENABLE_ACRYLICBLURBEHIND = 4;

	private const int ACCENT_FLAG_GRADIENT = 2;

	private const int WINDING = 2;

	[DllImport("user32.dll")]
	private static extern int SetWindowCompositionAttribute(nint hwnd, ref WINCOMPATTRDATA data);

	[DllImport("user32.dll")]
	private static extern int SetWindowRgn(nint hwnd, nint hRgn, bool redraw);

	[DllImport("gdi32.dll")]
	private static extern nint CreatePolygonRgn(GdiPoint[] pts, int count, int mode);

	public static int SetSystemBackdrop(nint hwnd, int backdropType)
	{
		if (hwnd == IntPtr.Zero)
		{
			return -1;
		}
		return NativeMethods.DwmSetWindowAttribute(hwnd, 38, ref backdropType, 4);
	}

	public static bool SetBlur(nint hwnd, bool on, uint abgrTint = 0u)
	{
		if (hwnd == IntPtr.Zero)
		{
			return false;
		}
		if (!on)
		{
			ApplyAccent(hwnd, new ACCENT_POLICY
			{
				AccentState = 0
			});
			return false;
		}
		if (ApplyAccent(hwnd, new ACCENT_POLICY
		{
			AccentState = 4,
			AccentFlags = 2,
			GradientColor = abgrTint
		}) != 0)
		{
			return true;
		}
		ApplyAccent(hwnd, new ACCENT_POLICY
		{
			AccentState = 3
		});
		return false;
	}

	public static void ApplySmoothRegion(nint hwnd, int widthPx, int heightPx, double radiusPx)
	{
		if (hwnd == IntPtr.Zero || widthPx <= 0 || heightPx <= 0)
		{
			return;
		}
		List<(double, double)> list = ContinuousCorner.RoundedRect(widthPx, heightPx, radiusPx);
		if (list.Count >= 3)
		{
			GdiPoint[] array = new GdiPoint[list.Count];
			for (int i = 0; i < list.Count; i++)
			{
				array[i] = new GdiPoint
				{
					X = (int)Math.Round(list[i].Item1),
					Y = (int)Math.Round(list[i].Item2)
				};
			}
			nint num = CreatePolygonRgn(array, array.Length, 2);
			if (num != IntPtr.Zero && SetWindowRgn(hwnd, num, redraw: true) == 0)
			{
				NativeMethods.DeleteObject(num);
			}
		}
	}

	public static void ClearRegion(nint hwnd)
	{
		if (hwnd != IntPtr.Zero)
		{
			SetWindowRgn(hwnd, IntPtr.Zero, redraw: true);
		}
	}

	private static int ApplyAccent(nint hwnd, ACCENT_POLICY accent)
	{
		int num = Marshal.SizeOf<ACCENT_POLICY>();
		nint num2 = Marshal.AllocHGlobal(num);
		try
		{
			Marshal.StructureToPtr(accent, num2, fDeleteOld: false);
			WINCOMPATTRDATA data = new WINCOMPATTRDATA
			{
				Attribute = 19,
				Data = num2,
				SizeOfData = num
			};
			return SetWindowCompositionAttribute(hwnd, ref data);
		}
		finally
		{
			Marshal.FreeHGlobal(num2);
		}
	}
}
