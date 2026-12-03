using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using KutiDock.Core;
using Microsoft.Win32;

namespace KutiDock;

internal static class TvDisplay
{
	private struct LUID
	{
		public uint LowPart;

		public int HighPart;
	}

	private struct RATIONAL
	{
		public uint Numerator;

		public uint Denominator;
	}

	private struct PATH_SOURCE_INFO
	{
		public LUID adapterId;

		public uint id;

		public uint modeInfoIdx;

		public uint statusFlags;
	}

	private struct PATH_TARGET_INFO
	{
		public LUID adapterId;

		public uint id;

		public uint modeInfoIdx;

		public uint outputTechnology;

		public uint rotation;

		public uint scaling;

		public RATIONAL refreshRate;

		public uint scanLineOrdering;

		public int targetAvailable;

		public uint statusFlags;
	}

	private struct PATH_INFO
	{
		public PATH_SOURCE_INFO sourceInfo;

		public PATH_TARGET_INFO targetInfo;

		public uint flags;
	}

	[StructLayout(LayoutKind.Sequential, Size = 64)]
	private struct MODE_INFO
	{
		public uint infoType;

		public uint id;

		public LUID adapterId;
	}

	private struct DEVICE_INFO_HEADER
	{
		public int type;

		public int size;

		public LUID adapterId;

		public uint id;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct TARGET_DEVICE_NAME
	{
		public DEVICE_INFO_HEADER header;

		public uint flags;

		public uint outputTechnology;

		public ushort edidManufactureId;

		public ushort edidProductCodeId;

		public uint connectorInstance;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
		public string monitorFriendlyDeviceName;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string monitorDevicePath;
	}

	private static bool? _state;

	private static DateTime _readAt = DateTime.MinValue;

	private static bool _hooked;

	private static string _hintDir;

	private static TvHint _hint = TvHint.None;

	private static DateTime _hintAt = DateTime.MinValue;

	private const uint QDC_ALL_PATHS = 1u;

	public static bool? State(string toolPath)
	{
		Hook();
		if ((DateTime.UtcNow - _readAt).TotalSeconds < 3.0)
		{
			return _state;
		}
		return Read(toolPath);
	}

	public static bool? Read(string toolPath = null)
	{
		if (toolPath != null)
		{
			_hintDir = Path.GetDirectoryName(toolPath);
		}
		bool? flag;
		try
		{
			flag = TvStatus.IsOn(QueryPaths(), Hint());
		}
		catch (Exception ex)
		{
			Trace("TV durumu okunamadı: " + ex.Message);
			flag = null;
		}
		_readAt = DateTime.UtcNow;
		if (flag != _state)
		{
			_state = flag;
			Trace("TV durumu: " + TvStatus.Tooltip(flag));
		}
		return flag;
	}

	private static void Trace(string line)
	{
		try
		{
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}

	private static void Hook()
	{
		if (!_hooked)
		{
			_hooked = true;
			SystemEvents.DisplaySettingsChanged += delegate
			{
				_readAt = DateTime.MinValue;
			};
		}
	}

	private static TvHint Hint()
	{
		if (_hintDir == null)
		{
			return TvHint.None;
		}
		if ((DateTime.UtcNow - _hintAt).TotalSeconds < 60.0)
		{
			return _hint;
		}
		_hintAt = DateTime.UtcNow;
		try
		{
			string path = Path.Combine(_hintDir, "ayarlar.json");
			_hint = (File.Exists(path) ? TvHint.Parse(File.ReadAllText(path)) : TvHint.None);
		}
		catch (Exception)
		{
			_hint = TvHint.None;
		}
		return _hint;
	}

	private static List<TvPath> QueryPaths()
	{
		List<TvPath> list = new List<TvPath>();
		if (GetDisplayConfigBufferSizes(1u, out var paths, out var modes) != 0)
		{
			return list;
		}
		PATH_INFO[] array = new PATH_INFO[paths];
		MODE_INFO[] modes2 = new MODE_INFO[modes];
		if (QueryDisplayConfig(1u, ref paths, array, ref modes, modes2, IntPtr.Zero) != 0)
		{
			return list;
		}
		for (int i = 0; i < paths; i++)
		{
			PATH_INFO pATH_INFO = array[i];
			TARGET_DEVICE_NAME packet = new TARGET_DEVICE_NAME
			{
				header = 
				{
					type = 2,
					size = Marshal.SizeOf<TARGET_DEVICE_NAME>(),
					adapterId = pATH_INFO.targetInfo.adapterId,
					id = pATH_INFO.targetInfo.id
				}
			};
			if (DisplayConfigGetDeviceInfo(ref packet) == 0)
			{
				list.Add(new TvPath(packet.monitorFriendlyDeviceName ?? "", packet.monitorDevicePath ?? "", pATH_INFO.targetInfo.outputTechnology == 5, (pATH_INFO.flags & 1) != 0));
			}
		}
		return list;
	}

	[DllImport("user32.dll")]
	private static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);

	[DllImport("user32.dll")]
	private static extern int QueryDisplayConfig(uint flags, ref uint numPaths, [Out] PATH_INFO[] paths, ref uint numModes, [Out] MODE_INFO[] modes, nint topology);

	[DllImport("user32.dll")]
	private static extern int DisplayConfigGetDeviceInfo(ref TARGET_DEVICE_NAME packet);
}
