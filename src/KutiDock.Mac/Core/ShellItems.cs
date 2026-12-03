using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class ShellItems
{
	public const string AppsFolder = "shell:AppsFolder\\";

	private const int IconPixels = 256;

	private const uint SIGDN_DESKTOPABSOLUTEPARSING = 2147647488u;

	public static bool Exists(string parsingName)
	{
		IShellItem shellItem = Create(parsingName);
		if (shellItem == null)
		{
			return false;
		}
		Marshal.ReleaseComObject(shellItem);
		return true;
	}

	public static string? DisplayName(string parsingName)
	{
		IShellItem shellItem = Create(parsingName);
		if (shellItem == null)
		{
			return null;
		}
		try
		{
			shellItem.GetDisplayName(0u, out string ppszName);
			return ppszName;
		}
		catch (Exception)
		{
			return null;
		}
		finally
		{
			Marshal.ReleaseComObject(shellItem);
		}
	}

	public static string? GetString(string parsingName, PROPERTYKEY key)
	{
		IShellItem shellItem = Create(parsingName);
		if (shellItem == null)
		{
			return null;
		}
		try
		{
			if (!(shellItem is IShellItem2 shellItem2))
			{
				return null;
			}
			string ppsz;
			return (shellItem2.GetString(ref key, out ppsz) >= 0 && !string.IsNullOrWhiteSpace(ppsz)) ? ppsz : null;
		}
		catch (Exception)
		{
			return null;
		}
		finally
		{
			Marshal.ReleaseComObject(shellItem);
		}
	}

	public static BitmapSource? Icon(string parsingName)
	{
		IShellItem shellItem = Create(parsingName);
		if (shellItem == null)
		{
			return null;
		}
		try
		{
			if (!(shellItem is IShellItemImageFactory shellItemImageFactory))
			{
				return null;
			}
			SIZE size = new SIZE
			{
				cx = 256,
				cy = 256
			};
			if ((shellItemImageFactory.GetImage(size, 4, out var phbm) < 0 || phbm == IntPtr.Zero) && (shellItemImageFactory.GetImage(size, 0, out phbm) < 0 || phbm == IntPtr.Zero))
			{
				return null;
			}
			try
			{
				BitmapSource bitmapSource = FromHBitmap(phbm);
				return (bitmapSource == null) ? null : Normalize(bitmapSource, 256);
			}
			finally
			{
				NativeMethods.DeleteObject(phbm);
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Icon of " + parsingName);
			return null;
		}
		finally
		{
			Marshal.ReleaseComObject(shellItem);
		}
	}

	[DllImport("shell32.dll")]
	private static extern nint ILCombine(nint parent, nint child);

	[DllImport("shell32.dll")]
	private static extern void ILFree(nint pidl);

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern int SHGetNameFromIDList(nint pidl, uint sigdn, out nint name);

	public static List<string> FromIdListArray(byte[] cida)
	{
		List<string> list = new List<string>();
		if (cida.Length < 8)
		{
			return list;
		}
		nint num = Marshal.AllocHGlobal(cida.Length);
		try
		{
			Marshal.Copy(cida, 0, num, cida.Length);
			int num2 = Marshal.ReadInt32(num);
			if (num2 <= 0 || 4 + (num2 + 1) * 4 > cida.Length)
			{
				return list;
			}
			nint parent = num + Marshal.ReadInt32(num, 4);
			for (int i = 0; i < num2; i++)
			{
				nint child = num + Marshal.ReadInt32(num, 8 + i * 4);
				nint num3 = ILCombine(parent, child);
				if (num3 == IntPtr.Zero)
				{
					continue;
				}
				try
				{
					if (SHGetNameFromIDList(num3, 2147647488u, out var name) == 0 && name != IntPtr.Zero)
					{
						string text = Marshal.PtrToStringUni(name);
						Marshal.FreeCoTaskMem(name);
						if (!string.IsNullOrEmpty(text))
						{
							list.Add(text);
						}
					}
				}
				finally
				{
					ILFree(num3);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Reading the dropped items");
		}
		finally
		{
			Marshal.FreeHGlobal(num);
		}
		return list;
	}

	public static bool IsVirtual(string target)
	{
		return target.StartsWith("::", StringComparison.Ordinal);
	}

	private static IShellItem? Create(string parsingName)
	{
		try
		{
			NativeMethods.SHCreateItemFromParsingName(Environment.ExpandEnvironmentVariables(parsingName), IntPtr.Zero, typeof(IShellItem).GUID, out object ppv);
			return (IShellItem)ppv;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static BitmapSource? FromHBitmap(nint hbm)
	{
		if (NativeMethods.GetObject(hbm, Marshal.SizeOf<BITMAP>(), out var bitmap) == 0)
		{
			return null;
		}
		int bmWidth = bitmap.bmWidth;
		int bmHeight = bitmap.bmHeight;
		if (bmWidth <= 0 || bmHeight <= 0)
		{
			return null;
		}
		BITMAPINFO bmi = new BITMAPINFO
		{
			bmiHeader = new BITMAPINFOHEADER
			{
				biSize = Marshal.SizeOf<BITMAPINFOHEADER>(),
				biWidth = bmWidth,
				biHeight = -bmHeight,
				biPlanes = 1,
				biBitCount = 32
			}
		};
		byte[] array = new byte[bmWidth * bmHeight * 4];
		nint dC = NativeMethods.GetDC(IntPtr.Zero);
		try
		{
			if (NativeMethods.GetDIBits(dC, hbm, 0u, (uint)bmHeight, array, ref bmi, 0u) == 0)
			{
				return null;
			}
		}
		finally
		{
			NativeMethods.ReleaseDC(IntPtr.Zero, dC);
		}
		bool flag = false;
		bool flag2 = true;
		for (int i = 0; i < array.Length; i += 4)
		{
			byte b = array[i + 3];
			if (b != 0)
			{
				flag = true;
			}
			if (array[i] > b || array[i + 1] > b || array[i + 2] > b)
			{
				flag2 = false;
			}
		}
		if (!flag)
		{
			for (int j = 3; j < array.Length; j += 4)
			{
				array[j] = byte.MaxValue;
			}
			flag2 = true;
		}
		BitmapSource bitmapSource = BitmapSource.Create(bmWidth, bmHeight, 96.0, 96.0, flag2 ? PixelFormats.Pbgra32 : PixelFormats.Bgra32, null, array, bmWidth * 4);
		bitmapSource.Freeze();
		return bitmapSource;
	}

	private static BitmapSource Normalize(BitmapSource src, int size, double fill = 0.88)
	{
		int pixelWidth = src.PixelWidth;
		int pixelHeight = src.PixelHeight;
		BitmapSource obj = ((src.Format == PixelFormats.Pbgra32 || src.Format == PixelFormats.Bgra32) ? src : new FormatConvertedBitmap(src, PixelFormats.Pbgra32, null, 0.0));
		byte[] array = new byte[pixelWidth * pixelHeight * 4];
		obj.CopyPixels(array, pixelWidth * 4, 0);
		int num = pixelWidth;
		int num2 = pixelHeight;
		int num3 = -1;
		int num4 = -1;
		for (int i = 0; i < pixelHeight; i++)
		{
			int num5 = i * pixelWidth * 4;
			for (int j = 0; j < pixelWidth; j++)
			{
				if (array[num5 + j * 4 + 3] > 127)
				{
					if (j < num)
					{
						num = j;
					}
					if (j > num3)
					{
						num3 = j;
					}
					if (i < num2)
					{
						num2 = i;
					}
					if (i > num4)
					{
						num4 = i;
					}
				}
			}
		}
		if (num3 < 0)
		{
			return src;
		}
		double num6 = num3 - num + 1;
		double num7 = num4 - num2 + 1;
		double num8 = (double)size * fill / Math.Max(num6, num7);
		double num9 = ((double)num + num6 / 2.0) * num8;
		double num10 = ((double)num2 + num7 / 2.0) * num8;
		DrawingVisual drawingVisual = new DrawingVisual();
		RenderOptions.SetBitmapScalingMode(drawingVisual, BitmapScalingMode.HighQuality);
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			drawingContext.DrawImage(src, new Rect((double)size / 2.0 - num9, (double)size / 2.0 - num10, (double)pixelWidth * num8, (double)pixelHeight * num8));
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(size, size, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		return renderTargetBitmap;
	}
}
