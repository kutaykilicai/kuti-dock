using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using KutiDock.Core;
using KutiDock.Core.Buds;

namespace KutiDock.Buds
{
    /// <summary>
    /// Eşleştirilmiş Bluetooth aygıtlarını (yönetici izni olmadan) listeler ve Bluetooth adresinden
    /// Windows PnP ContainerId bilgisini okur.
    /// </summary>
    internal static class BudsDevices
    {
        [StructLayout(LayoutKind.Sequential)]
        struct BLUETOOTH_DEVICE_SEARCH_PARAMS
        {
            public uint dwSize;
            [MarshalAs(UnmanagedType.Bool)] public bool fReturnAuthenticated;
            [MarshalAs(UnmanagedType.Bool)] public bool fReturnRemembered;
            [MarshalAs(UnmanagedType.Bool)] public bool fReturnUnknown;
            [MarshalAs(UnmanagedType.Bool)] public bool fReturnConnected;
            [MarshalAs(UnmanagedType.Bool)] public bool fIssueInquiry;
            public byte cTimeoutMultiplier;
            public IntPtr hRadio;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct SYSTEMTIME
        {
            public ushort wYear, wMonth, wDayOfWeek, wDay, wHour, wMinute, wSecond, wMilliseconds;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct BLUETOOTH_DEVICE_INFO
        {
            public uint dwSize;
            public ulong Address;
            public uint ulClassofDevice;
            [MarshalAs(UnmanagedType.Bool)] public bool fConnected;
            [MarshalAs(UnmanagedType.Bool)] public bool fRemembered;
            [MarshalAs(UnmanagedType.Bool)] public bool fAuthenticated;
            public SYSTEMTIME stLastSeen;
            public SYSTEMTIME stLastUsed;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)]
            public string szName;
        }

        [DllImport("BluetoothAPIs.dll", SetLastError = true)]
        static extern IntPtr BluetoothFindFirstDevice(ref BLUETOOTH_DEVICE_SEARCH_PARAMS pbtsp, ref BLUETOOTH_DEVICE_INFO pbtdi);

        [DllImport("BluetoothAPIs.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool BluetoothFindNextDevice(IntPtr hFind, ref BLUETOOTH_DEVICE_INFO pbtdi);

        [DllImport("BluetoothAPIs.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool BluetoothFindDeviceClose(IntPtr hFind);

        /// <summary>Eşleştirilmiş/hatırlanan Bluetooth aygıtlarını listeler ("Buds" içerenler üstte).</summary>
        public static List<BudsPairedDevice> ListPaired()
        {
            var raw = new List<BudsPairedDevice>();
            try
            {
                var sp = new BLUETOOTH_DEVICE_SEARCH_PARAMS
                {
                    dwSize = (uint)Marshal.SizeOf<BLUETOOTH_DEVICE_SEARCH_PARAMS>(),
                    fReturnAuthenticated = true,
                    fReturnRemembered = true,
                    fReturnConnected = true,
                    fReturnUnknown = false,
                    fIssueInquiry = false,
                };
                var info = new BLUETOOTH_DEVICE_INFO
                {
                    dwSize = (uint)Marshal.SizeOf<BLUETOOTH_DEVICE_INFO>(),
                };
                IntPtr h = BluetoothFindFirstDevice(ref sp, ref info);
                if (h == IntPtr.Zero) return raw;
                try
                {
                    do
                    {
                        if (info.Address != 0)
                        {
                            string name = string.IsNullOrWhiteSpace(info.szName)
                                ? BudsAddress.Format(info.Address)
                                : info.szName.Trim();
                            raw.Add(new BudsPairedDevice(info.Address, name, info.fConnected));
                        }
                        info.dwSize = (uint)Marshal.SizeOf<BLUETOOTH_DEVICE_INFO>();
                    }
                    while (BluetoothFindNextDevice(h, ref info));
                }
                finally
                {
                    BluetoothFindDeviceClose(h);
                }
            }
            catch (Exception ex)
            {
                Log("BudsDevices.ListPaired: " + ex.GetType().Name);
            }
            return BudsMatching.SortPairedDevices(raw);
        }

        // ---- SetupAPI: BTHENUM aygıtından DEVPKEY_Device_ContainerId okuma ----
        const uint DIGCF_ALLCLASSES = 0x00000004;
        const uint DEVPROP_TYPE_GUID = 13;

        [StructLayout(LayoutKind.Sequential)]
        struct SP_DEVINFO_DATA
        {
            public uint cbSize;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct DEVPROPKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        static readonly DEVPROPKEY DevPkeyContainerId = new()
        {
            fmtid = new Guid("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c"),
            pid = 2,
        };

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr SetupDiGetClassDevs(IntPtr ClassGuid, string Enumerator, IntPtr hwndParent, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool SetupDiEnumDeviceInfo(IntPtr DeviceInfoSet, uint MemberIndex, ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool SetupDiGetDeviceInstanceId(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, StringBuilder DeviceInstanceId, int DeviceInstanceIdSize, out int RequiredSize);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool SetupDiGetDeviceProperty(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, ref DEVPROPKEY PropertyKey, out uint PropertyType, byte[] PropertyBuffer, int PropertyBufferSize, out int RequiredSize, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

        /// <summary>Verilen Bluetooth adresi için Windows PnP ContainerId değerini arar; bulunamazsa Guid.Empty.</summary>
        public static Guid FindContainerId(ulong address)
        {
            if (address == 0) return Guid.Empty;
            foreach (var enumerator in new[] { "BTHENUM", "BTH" })
            {
                var cid = FindContainerIdInEnumerator(enumerator, address);
                if (cid != Guid.Empty) return cid;
            }
            return Guid.Empty;
        }

        static Guid FindContainerIdInEnumerator(string enumerator, ulong address)
        {
            try
            {
                IntPtr set = SetupDiGetClassDevs(IntPtr.Zero, enumerator, IntPtr.Zero, DIGCF_ALLCLASSES);
                if (set == IntPtr.Zero || set == new IntPtr(-1)) return Guid.Empty;
                try
                {
                    var dev = new SP_DEVINFO_DATA { cbSize = (uint)Marshal.SizeOf<SP_DEVINFO_DATA>() };
                    var idBuf = new StringBuilder(512);
                    var propBuf = new byte[16];
                    for (uint i = 0; SetupDiEnumDeviceInfo(set, i, ref dev); i++)
                    {
                        idBuf.Clear();
                        if (!SetupDiGetDeviceInstanceId(set, ref dev, idBuf, idBuf.Capacity, out _)) continue;
                        if (!BudsMatching.InstanceIdHasAddress(idBuf.ToString(), address)) continue;

                        var key = DevPkeyContainerId;
                        if (SetupDiGetDeviceProperty(set, ref dev, ref key, out uint propType, propBuf, propBuf.Length, out int req, 0)
                            && propType == DEVPROP_TYPE_GUID
                            && req >= 16)
                        {
                            var guid = new Guid(propBuf);
                            if (guid != Guid.Empty) return guid;
                        }
                    }
                }
                finally
                {
                    SetupDiDestroyDeviceInfoList(set);
                }
            }
            catch (Exception ex)
            {
                Log("BudsDevices.FindContainerId: " + ex.GetType().Name);
            }
            return Guid.Empty;
        }

        static void Log(string msg)
        {
            try { RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} Buds {msg}\n"); }
            catch (Exception) { }
        }
    }
}
