using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KutiDock;

internal static class ShellIcons
{
	[ComImport]
	[Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IShellItemImageFactory
	{
		[PreserveSig]
		int GetImage(SIZE size, int flags, out nint phbm);
	}

	private struct SIZE
	{
		public int cx;

		public int cy;
	}

	private struct BITMAPINFOHEADER
	{
		public int biSize;

		public int biWidth;

		public int biHeight;

		public short biPlanes;

		public short biBitCount;

		public int biCompression;

		public int biSizeImage;

		public int biXPelsPerMeter;

		public int biYPelsPerMeter;

		public int biClrUsed;

		public int biClrImportant;
	}

	private struct BITMAP
	{
		public int bmType;

		public int bmWidth;

		public int bmHeight;

		public int bmWidthBytes;

		public ushort bmPlanes;

		public ushort bmBitsPixel;

		public nint bmBits;
	}

	[ComImport]
	[Guid("00021401-0000-0000-C000-000000000046")]
	private class CShellLink
	{
	}

	[ComImport]
	[Guid("000214F9-0000-0000-C000-000000000046")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IShellLinkW
	{
		void GetPath([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int cch, nint fd, uint flags);

		void GetIDList(out nint ppidl);

		void SetIDList(nint pidl);

		void GetDescription([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int cch);

		void SetDescription(string name);

		void GetWorkingDirectory([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int cch);

		void SetWorkingDirectory(string dir);

		void GetArguments([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int cch);

		void SetArguments(string args);

		void GetHotkey(out short hk);

		void SetHotkey(short hk);

		void GetShowCmd(out int cmd);

		void SetShowCmd(int cmd);

		void GetIconLocation([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int cch, out int idx);

		void SetIconLocation(string path, int idx);

		void SetRelativePath(string path, uint res);

		void Resolve(nint hwnd, uint flags);

		void SetPath(string file);
	}

	[ComImport]
	[Guid("0000010b-0000-0000-C000-000000000046")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IPersistFile
	{
		void GetClassID(out Guid id);

		[PreserveSig]
		int IsDirty();

		void Load([MarshalAs(UnmanagedType.LPWStr)] string file, uint mode);

		void Save(string file, bool remember);

		void SaveCompleted(string file);

		void GetCurFile(out nint file);
	}

	private static readonly Dictionary<string, ImageSource> Cache = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);

	private static ImageSource _generic;

	private const uint SIGDN_DESKTOPABSOLUTEPARSING = 2147647488u;

	private const string AppsFolderPrefix = "shell:AppsFolder\\";

	private const string AppsFolderGuid = "::{4234D49B-0245-4DF3-B780-3893943456E1}";

	public static ImageSource Generic
	{
		get
		{
			if (_generic != null)
			{
				return _generic;
			}
			try
			{
				_generic = Imaging.CreateBitmapSourceFromHIcon(SystemIcons.Application.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
				_generic.Freeze();
			}
			catch (Exception)
			{
			}
			return _generic;
		}
	}

	[DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
	private static extern void SHCreateItemFromParsingName(string path, nint pbc, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory item);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteObject(nint h);

	[DllImport("gdi32.dll")]
	private static extern int GetObject(nint h, int size, ref BITMAP bmp);

	[DllImport("gdi32.dll")]
	private static extern int GetDIBits(nint hdc, nint hbm, uint start, uint lines, byte[] bits, ref BITMAPINFOHEADER bi, uint usage);

	[DllImport("user32.dll")]
	private static extern nint GetDC(nint h);

	[DllImport("user32.dll")]
	private static extern int ReleaseDC(nint h, nint dc);

	public static ImageSource Get(string path, int px = 64)
	{
		if (string.IsNullOrEmpty(path))
		{
			return null;
		}
		if (Cache.TryGetValue(path, out var value))
		{
			return value;
		}
		ImageSource imageSource = null;
		try
		{
			SHCreateItemFromParsingName(path, IntPtr.Zero, typeof(IShellItemImageFactory).GUID, out var item);
			if (item.GetImage(new SIZE
			{
				cx = px,
				cy = px
			}, 5, out var phbm) == 0 && phbm != IntPtr.Zero)
			{
				try
				{
					imageSource = FromHBitmap(phbm);
				}
				finally
				{
					DeleteObject(phbm);
				}
			}
			Marshal.ReleaseComObject(item);
		}
		catch (Exception)
		{
		}
		if (imageSource == null)
		{
			try
			{
				using Icon icon = Icon.ExtractAssociatedIcon(path);
				imageSource = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
			}
			catch (Exception)
			{
			}
		}
		imageSource?.Freeze();
		Cache[path] = imageSource;
		return imageSource;
	}

	private static BitmapSource FromHBitmap(nint hbm)
	{
		BITMAP bmp = default(BITMAP);
		GetObject(hbm, Marshal.SizeOf<BITMAP>(), ref bmp);
		if (bmp.bmBitsPixel != 32)
		{
			return Imaging.CreateBitmapSourceFromHBitmap(hbm, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
		}
		int bmWidth = bmp.bmWidth;
		int bmHeight = bmp.bmHeight;
		int num = bmWidth * 4;
		byte[] array = new byte[num * bmHeight];
		BITMAPINFOHEADER bi = new BITMAPINFOHEADER
		{
			biSize = Marshal.SizeOf<BITMAPINFOHEADER>(),
			biWidth = bmWidth,
			biHeight = -bmHeight,
			biPlanes = 1,
			biBitCount = 32
		};
		nint dC = GetDC(IntPtr.Zero);
		try
		{
			GetDIBits(dC, hbm, 0u, (uint)bmHeight, array, ref bi, 0u);
		}
		finally
		{
			ReleaseDC(IntPtr.Zero, dC);
		}
		return BitmapSource.Create(bmWidth, bmHeight, 96.0, 96.0, PixelFormats.Pbgra32, null, array, num);
	}

	public static (string Args, string Aumid) LinkIdentity(string lnk)
	{
		try
		{
			IShellLinkW obj = (IShellLinkW)new CShellLink();
			((IPersistFile)obj).Load(lnk, 0u);
			StringBuilder stringBuilder = new StringBuilder(2048);
			obj.GetArguments(stringBuilder, stringBuilder.Capacity);
			string item = Native.PropertyStoreAumid(obj);
			Marshal.ReleaseComObject(obj);
			return (Args: stringBuilder.ToString(), Aumid: item);
		}
		catch (Exception)
		{
			return (Args: null, Aumid: null);
		}
	}

	public static string LinkTarget(string lnk)
	{
		try
		{
			IShellLinkW obj = (IShellLinkW)new CShellLink();
			((IPersistFile)obj).Load(lnk, 0u);
			StringBuilder stringBuilder = new StringBuilder(1024);
			obj.GetPath(stringBuilder, stringBuilder.Capacity, IntPtr.Zero, 4u);
			Marshal.ReleaseComObject(obj);
			string text = Environment.ExpandEnvironmentVariables(stringBuilder.ToString());
			return File.Exists(text) ? text : null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern int SHParseDisplayName(string name, nint bc, out nint pidl, uint sfgao, out uint psfgao);

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern int SHGetNameFromIDList(nint pidl, uint sigdn, out nint name);

	[DllImport("shell32.dll")]
	private static extern nint ILClone(nint pidl);

	[DllImport("shell32.dll")]
	private static extern bool ILRemoveLastID(nint pidl);

	public static string LinkAppsFolderAumid(string lnk)
	{
		nint ppidl = IntPtr.Zero;
		nint num = IntPtr.Zero;
		try
		{
			IShellLinkW obj = (IShellLinkW)new CShellLink();
			((IPersistFile)obj).Load(lnk, 0u);
			obj.GetIDList(out ppidl);
			Marshal.ReleaseComObject(obj);
			if (ppidl == IntPtr.Zero)
			{
				return null;
			}
			num = ILClone(ppidl);
			if (num == IntPtr.Zero || !ILRemoveLastID(num) || !string.Equals(ParsingName(num), "::{4234D49B-0245-4DF3-B780-3893943456E1}", StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			string text = ParsingName(ppidl);
			return string.IsNullOrEmpty(text) ? null : text;
		}
		catch (Exception)
		{
			return null;
		}
		finally
		{
			if (ppidl != IntPtr.Zero)
			{
				Marshal.FreeCoTaskMem(ppidl);
			}
			if (num != IntPtr.Zero)
			{
				Marshal.FreeCoTaskMem(num);
			}
		}
	}

	private static string ParsingName(nint pidl)
	{
		if (SHGetNameFromIDList(pidl, 2147647488u, out var name) != 0 || name == IntPtr.Zero)
		{
			return null;
		}
		try
		{
			return Marshal.PtrToStringUni(name);
		}
		finally
		{
			Marshal.FreeCoTaskMem(name);
		}
	}

	public static bool CreateLink(string path, string target)
	{
		nint pidl = IntPtr.Zero;
		try
		{
			IShellLinkW shellLinkW = (IShellLinkW)new CShellLink();
			if (target.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase))
			{
				if (SHParseDisplayName(target, IntPtr.Zero, out pidl, 0u, out var _) != 0 || pidl == IntPtr.Zero)
				{
					return false;
				}
				shellLinkW.SetIDList(pidl);
			}
			else
			{
				shellLinkW.SetPath(target);
				string text = (Directory.Exists(target) ? target : Path.GetDirectoryName(target));
				if (!string.IsNullOrEmpty(text))
				{
					shellLinkW.SetWorkingDirectory(text);
				}
			}
			((IPersistFile)shellLinkW).Save(path, remember: true);
			Marshal.ReleaseComObject(shellLinkW);
			return File.Exists(path);
		}
		catch (Exception)
		{
			return false;
		}
		finally
		{
			if (pidl != IntPtr.Zero)
			{
				Marshal.FreeCoTaskMem(pidl);
			}
		}
	}
}
