using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class JumpList
{
	[ComImport]
	[Guid("3c594f9f-9f30-47a1-979a-c9e83d3d0a06")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IApplicationDocumentLists
	{
		void SetAppID([MarshalAs(UnmanagedType.LPWStr)] string appId);

		[return: MarshalAs(UnmanagedType.Interface)]
		object GetList(int listType, uint itemsDesired, ref Guid riid);
	}

	[ComImport]
	[Guid("92ca9dcd-5622-4bba-a805-5e9f541bd8c9")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IObjectArray
	{
		void GetCount(out uint count);

		void GetAt(uint index, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object item);
	}

	private const uint SIGDN_FILESYSPATH = 2147844096u;

	private const int ADLT_RECENT = 0;

	private static readonly Guid ClsidApplicationDocumentLists = new Guid("86bec222-30f2-47e0-9f25-60d11cd75c28");

	public static List<RecentItem> Recent(string? aumid, int max = 5)
	{
		List<RecentItem> list = new List<RecentItem>();
		if (string.IsNullOrEmpty(aumid))
		{
			return list;
		}
		object obj = null;
		object obj2 = null;
		try
		{
			obj = Activator.CreateInstance(Type.GetTypeFromCLSID(ClsidApplicationDocumentLists));
			IApplicationDocumentLists obj3 = (IApplicationDocumentLists)obj;
			obj3.SetAppID(aumid);
			Guid riid = typeof(IObjectArray).GUID;
			obj2 = obj3.GetList(0, (uint)(max * 2), ref riid);
			IObjectArray objectArray = (IObjectArray)obj2;
			objectArray.GetCount(out var count);
			Guid riid2 = typeof(IShellItem).GUID;
			for (uint num = 0u; num < count; num++)
			{
				if (list.Count >= max)
				{
					break;
				}
				objectArray.GetAt(num, ref riid2, out object item);
				try
				{
					if (item is IShellItem shellItem)
					{
						shellItem.GetDisplayName(2147844096u, out string ppszName);
						if (!string.IsNullOrEmpty(ppszName) && (File.Exists(ppszName) || Directory.Exists(ppszName)))
						{
							shellItem.GetDisplayName(0u, out string ppszName2);
							list.Add(new RecentItem(string.IsNullOrEmpty(ppszName2) ? Path.GetFileName(ppszName) : ppszName2, ppszName));
						}
					}
				}
				catch (Exception)
				{
				}
				finally
				{
					Marshal.ReleaseComObject(item);
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Error(ex2, "Recent items of " + aumid);
		}
		finally
		{
			if (obj2 != null)
			{
				Marshal.ReleaseComObject(obj2);
			}
			if (obj != null)
			{
				Marshal.ReleaseComObject(obj);
			}
		}
		return list;
	}

	public static void Open(string path)
	{
		try
		{
			Process.Start(new ProcessStartInfo(path)
			{
				UseShellExecute = true
			})?.Dispose();
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Opening " + path);
		}
	}
}
