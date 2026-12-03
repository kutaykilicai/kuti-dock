using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using KutiDock.Core;
using KutiDock.Core.Buds;

namespace KutiDock.Buds;

internal static class BudsDevices
{
	private struct BLUETOOTH_DEVICE_SEARCH_PARAMS
	{
		public uint dwSize;

		[MarshalAs(UnmanagedType.Bool)]
		public bool fReturnAuthenticated;

		[MarshalAs(UnmanagedType.Bool)]
		public bool fReturnRemembered;

		[MarshalAs(UnmanagedType.Bool)]
		public bool fReturnUnknown;

		[MarshalAs(UnmanagedType.Bool)]
		public bool fReturnConnected;

		[MarshalAs(UnmanagedType.Bool)]
		public bool fIssueInquiry;

		public byte cTimeoutMultiplier;

		public nint hRadio;
	}

	private struct SYSTEMTIME
	{
		public ushort wYear;

		public ushort wMonth;

		public ushort wDayOfWeek;

		public ushort wDay;

		public ushort wHour;

		public ushort wMinute;

		public ushort wSecond;

		public ushort wMilliseconds;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct BLUETOOTH_DEVICE_INFO
	{
		public uint dwSize;

		public ulong Address;

		public uint ulClassofDevice;

		[MarshalAs(UnmanagedType.Bool)]
		public bool fConnected;

		[MarshalAs(UnmanagedType.Bool)]
		public bool fRemembered;

		[MarshalAs(UnmanagedType.Bool)]
		public bool fAuthenticated;

		public SYSTEMTIME stLastSeen;

		public SYSTEMTIME stLastUsed;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)]
		public string szName;
	}

	private struct SP_DEVINFO_DATA
	{
		public uint cbSize;

		public Guid ClassGuid;

		public uint DevInst;

		public nint Reserved;
	}

	private struct DEVPROPKEY
	{
		public Guid fmtid;

		public uint pid;
	}

	private const uint DIGCF_ALLCLASSES = 4u;

	private const uint DEVPROP_TYPE_GUID = 13u;

	private static readonly DEVPROPKEY DevPkeyContainerId = new DEVPROPKEY
	{
		fmtid = new Guid("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c"),
		pid = 2u
	};

	[DllImport("BluetoothAPIs.dll", SetLastError = true)]
	private static extern nint BluetoothFindFirstDevice(ref BLUETOOTH_DEVICE_SEARCH_PARAMS pbtsp, ref BLUETOOTH_DEVICE_INFO pbtdi);

	[DllImport("BluetoothAPIs.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool BluetoothFindNextDevice(nint hFind, ref BLUETOOTH_DEVICE_INFO pbtdi);

	[DllImport("BluetoothAPIs.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool BluetoothFindDeviceClose(nint hFind);

	public static List<BudsPairedDevice> ListPaired()
	{
		List<BudsPairedDevice> list = new List<BudsPairedDevice>();
		try
		{
			BLUETOOTH_DEVICE_SEARCH_PARAMS pbtsp = new BLUETOOTH_DEVICE_SEARCH_PARAMS
			{
				dwSize = (uint)Marshal.SizeOf<BLUETOOTH_DEVICE_SEARCH_PARAMS>(),
				fReturnAuthenticated = true,
				fReturnRemembered = true,
				fReturnConnected = true,
				fReturnUnknown = false,
				fIssueInquiry = false
			};
			BLUETOOTH_DEVICE_INFO pbtdi = new BLUETOOTH_DEVICE_INFO
			{
				dwSize = (uint)Marshal.SizeOf<BLUETOOTH_DEVICE_INFO>()
			};
			nint num = BluetoothFindFirstDevice(ref pbtsp, ref pbtdi);
			if (num == IntPtr.Zero)
			{
				return list;
			}
			try
			{
				do
				{
					if (pbtdi.Address != 0L)
					{
						string name = (string.IsNullOrWhiteSpace(pbtdi.szName) ? BudsAddress.Format(pbtdi.Address) : pbtdi.szName.Trim());
						list.Add(new BudsPairedDevice(pbtdi.Address, name, pbtdi.fConnected));
					}
					pbtdi.dwSize = (uint)Marshal.SizeOf<BLUETOOTH_DEVICE_INFO>();
				}
				while (BluetoothFindNextDevice(num, ref pbtdi));
			}
			finally
			{
				BluetoothFindDeviceClose(num);
			}
		}
		catch (Exception ex)
		{
			Log("BudsDevices.ListPaired: " + ex.GetType().Name);
		}
		return BudsMatching.SortPairedDevices(list);
	}

	[DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern nint SetupDiGetClassDevs(nint ClassGuid, string Enumerator, nint hwndParent, uint Flags);

	[DllImport("setupapi.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool SetupDiEnumDeviceInfo(nint DeviceInfoSet, uint MemberIndex, ref SP_DEVINFO_DATA DeviceInfoData);

	[DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool SetupDiGetDeviceInstanceId(nint DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, StringBuilder DeviceInstanceId, int DeviceInstanceIdSize, out int RequiredSize);

	[DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool SetupDiGetDeviceProperty(nint DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, ref DEVPROPKEY PropertyKey, out uint PropertyType, byte[] PropertyBuffer, int PropertyBufferSize, out int RequiredSize, uint Flags);

	[DllImport("setupapi.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool SetupDiDestroyDeviceInfoList(nint DeviceInfoSet);

	public static Guid FindContainerId(ulong address)
	{
		if (address == 0L)
		{
			return Guid.Empty;
		}
		string[] array = new string[2] { "BTHENUM", "BTH" };
		for (int i = 0; i < array.Length; i++)
		{
			Guid guid = FindContainerIdInEnumerator(array[i], address);
			if (guid != Guid.Empty)
			{
				return guid;
			}
		}
		return Guid.Empty;
	}

	private static Guid FindContainerIdInEnumerator(string enumerator, ulong address)
	{
		try
		{
			nint num = SetupDiGetClassDevs(IntPtr.Zero, enumerator, IntPtr.Zero, 4u);
			if (num == IntPtr.Zero || num == new IntPtr(-1))
			{
				return Guid.Empty;
			}
			try
			{
				SP_DEVINFO_DATA DeviceInfoData = new SP_DEVINFO_DATA
				{
					cbSize = (uint)Marshal.SizeOf<SP_DEVINFO_DATA>()
				};
				StringBuilder stringBuilder = new StringBuilder(512);
				byte[] array = new byte[16];
				for (uint num2 = 0u; SetupDiEnumDeviceInfo(num, num2, ref DeviceInfoData); num2++)
				{
					stringBuilder.Clear();
					if (!SetupDiGetDeviceInstanceId(num, ref DeviceInfoData, stringBuilder, stringBuilder.Capacity, out var _) || !BudsMatching.InstanceIdHasAddress(stringBuilder.ToString(), address))
					{
						continue;
					}
					DEVPROPKEY PropertyKey = DevPkeyContainerId;
					if (SetupDiGetDeviceProperty(num, ref DeviceInfoData, ref PropertyKey, out var PropertyType, array, array.Length, out var RequiredSize2, 0u) && PropertyType == 13 && RequiredSize2 >= 16)
					{
						Guid guid = new Guid(array);
						if (guid != Guid.Empty)
						{
							return guid;
						}
					}
				}
			}
			finally
			{
				SetupDiDestroyDeviceInfoList(num);
			}
		}
		catch (Exception ex)
		{
			Log("BudsDevices.FindContainerId: " + ex.GetType().Name);
		}
		return Guid.Empty;
	}

	private static void Log(string msg)
	{
		try
		{
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} Buds {msg}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}
}
