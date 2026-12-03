using System;
using System.Runtime.InteropServices;
using KutiDock.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal sealed class GenieCapture
{
	public int Width;

	public int Height;

	public required uint[] Pixels;

	public RECT Bounds;

	public static string LastFailure { get; private set; } = "";

	public static GenieCapture? From(nint hwnd)
	{
		uint[] buffer = null;
		return From(hwnd, ref buffer);
	}

	public unsafe static GenieCapture? From(nint hwnd, ref uint[]? buffer)
	{
		if (!NativeMethods.GetWindowRect(hwnd, out var rect))
		{
			return Fail("invalid window");
		}
		if (NativeMethods.DwmGetWindowAttribute(hwnd, 9, out RECT value, Marshal.SizeOf<RECT>()) != 0)
		{
			value = rect;
		}
		int width = rect.Width;
		int height = rect.Height;
		if (width < 60 || height < 40 || width > 10000 || height > 10000)
		{
			return Fail($"size {width}x{height}");
		}
		nint dC = NativeMethods.GetDC(IntPtr.Zero);
		nint hdc = NativeMethods.CreateCompatibleDC(dC);
		BITMAPINFO bmi = new BITMAPINFO
		{
			bmiHeader = new BITMAPINFOHEADER
			{
				biSize = Marshal.SizeOf<BITMAPINFOHEADER>(),
				biWidth = width,
				biHeight = -height,
				biPlanes = 1,
				biBitCount = 32
			}
		};
		nint bits;
		nint num = NativeMethods.CreateDIBSection(dC, ref bmi, 0u, out bits, IntPtr.Zero, 0u);
		NativeMethods.ReleaseDC(IntPtr.Zero, dC);
		if (num == IntPtr.Zero)
		{
			NativeMethods.DeleteDC(hdc);
			return Fail("out of memory for the capture");
		}
		nint obj = NativeMethods.SelectObject(hdc, num);
		try
		{
			new Span<byte>((void*)bits, width * height * 4).Clear();
			if (!NativeMethods.PrintWindow(hwnd, hdc, 2u))
			{
				return Fail($"PrintWindow failed with error {Marshal.GetLastWin32Error()}");
			}
			int num2 = Math.Clamp(value.Left - rect.Left, 0, width - 1);
			int num3 = Math.Clamp(value.Top - rect.Top, 0, height - 1);
			int num4 = Math.Min(value.Width, width - num2);
			int num5 = Math.Min(value.Height, height - num3);
			if (num4 < 40 || num5 < 30)
			{
				return Fail($"visible area {num4}x{num5}");
			}
			uint[] array = (buffer = CaptureBuffer.Fit(buffer, num4 * num5));
			uint* ptr = (uint*)bits;
			bool flag = false;
			for (int i = 0; i < num5; i++)
			{
				uint* ptr2 = ptr + (num3 + i) * width + num2;
				for (int j = 0; j < num4; j++)
				{
					uint num6 = ptr2[j] & 0xFFFFFF;
					flag = flag || num6 != 0;
					array[i * num4 + j] = num6 | 0xFF000000u;
				}
			}
			if (!flag)
			{
				return Fail("empty capture (protected or not-yet-painted window)");
			}
			if (!NativeMethods.IsZoomed(hwnd))
			{
				RoundCorners(array, num4, num5, 8.0 * Math.Max(1.0, (double)NativeMethods.GetDpiForWindow(hwnd) / 96.0));
			}
			return new GenieCapture
			{
				Width = num4,
				Height = num5,
				Pixels = array,
				Bounds = new RECT(value.Left, value.Top, value.Left + num4, value.Top + num5)
			};
		}
		finally
		{
			NativeMethods.SelectObject(hdc, obj);
			NativeMethods.DeleteObject(num);
			NativeMethods.DeleteDC(hdc);
		}
	}

	private static GenieCapture? Fail(string why)
	{
		LastFailure = why;
		return null;
	}

	private static void RoundCorners(uint[] px, int w, int h, double radius)
	{
		int num = (int)Math.Ceiling(radius);
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				double num2 = (double)(num - j) - 0.5;
				double num3 = (double)(num - i) - 0.5;
				double num4 = Math.Clamp(radius + 0.5 - Math.Sqrt(num2 * num2 + num3 * num3), 0.0, 1.0);
				if (!(num4 >= 1.0))
				{
					Fade(px, i * w + j, num4);
					Fade(px, i * w + (w - 1 - j), num4);
					Fade(px, (h - 1 - i) * w + j, num4);
					Fade(px, (h - 1 - i) * w + (w - 1 - j), num4);
				}
			}
		}
	}

	private static void Fade(uint[] px, int i, double k)
	{
		uint num = px[i];
		uint num2 = (uint)(255.0 * k);
		uint num3 = (uint)((double)((num >> 16) & 0xFF) * k);
		uint num4 = (uint)((double)((num >> 8) & 0xFF) * k);
		uint num5 = (uint)((double)(num & 0xFF) * k);
		px[i] = (num2 << 24) | (num3 << 16) | (num4 << 8) | num5;
	}
}
