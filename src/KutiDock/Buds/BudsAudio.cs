using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using KutiDock.Core;
using KutiDock.Core.Buds;

namespace KutiDock.Buds
{
    internal sealed record BudsAudioState(bool Found, bool Connected, int EndpointCount);

    /// <summary>
    /// Bluetooth ses aygıtına yönetici izni olmadan Core Audio + KS özelliği (IKsControl.KsProperty) ile
    /// bağlanıp bağlantıyı keser. CoreAudio.cs'deki özel arayüzlere dokunulmaz; tüm COM arayüzleri burada
    /// bağımsız tanımlanır ve CoCreateInstance doğrudan arayüz olarak çağrılır.
    /// </summary>
    internal sealed class BudsAudio
    {
        static readonly HashSet<string> Reported = new();
        static void Report(string what, Exception ex)
        {
            lock (Reported) if (!Reported.Add(what + ":" + ex.GetType().Name)) return;
            try { RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} BudsSes {what}: {ex.GetType().Name}\n"); }
            catch (Exception) { }
        }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IMMDeviceCollection ppDevices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
            [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);
        }

        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceCollection
        {
            [PreserveSig] int GetCount(out uint pcDevices);
            [PreserveSig] int Item(uint nDevice, out IMMDevice ppDevice);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
            [PreserveSig] int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
            [PreserveSig] int GetState(out int pdwState);
        }

        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore
        {
            [PreserveSig] int GetCount(out uint cProps);
            [PreserveSig] int GetAt(uint iProp, out PROPERTYKEY pkey);
            [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
        }

        [ComImport, Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDeviceTopology
        {
            [PreserveSig] int GetConnectorCount(out uint pCount);
            [PreserveSig] int GetConnector(uint nIndex, out IConnector ppConnector);
        }

        [ComImport, Guid("9c2c4058-23f5-41de-877a-df3af236a09e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IConnector
        {
            [PreserveSig] int GetType(out int pType);
            [PreserveSig] int GetDataFlow(out int pFlow);
            [PreserveSig] int ConnectTo(IConnector pConnectTo);
            [PreserveSig] int Disconnect();
            [PreserveSig] int IsConnected([MarshalAs(UnmanagedType.Bool)] out bool pbConnected);
            [PreserveSig] int GetConnectedTo(out IConnector ppConTo);
        }

        [ComImport, Guid("AE2DE0E4-5BCA-4F2D-AA46-5D13F8FDB3A9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPart
        {
            [PreserveSig] int GetName([MarshalAs(UnmanagedType.LPWStr)] out string ppwstrName);
            [PreserveSig] int GetLocalId(out uint pnId);
            [PreserveSig] int GetGlobalId([MarshalAs(UnmanagedType.LPWStr)] out string ppwstrGlobalId);
            [PreserveSig] int GetPartType(out int pPartType);
            [PreserveSig] int GetSubType(out Guid pSubType);
            [PreserveSig] int GetControlInterfaceCount(out uint pCount);
            [PreserveSig] int GetControlInterface(uint nIndex, out IntPtr ppInterfaceDesc);
            [PreserveSig] int EnumPartsIncoming(out IntPtr ppParts);
            [PreserveSig] int EnumPartsOutgoing(out IntPtr ppParts);
            [PreserveSig] int GetTopologyObject(out IDeviceTopology ppTopology);
            [PreserveSig] int Activate(int dwClsContext, ref Guid refiid, [MarshalAs(UnmanagedType.IUnknown)] out object ppvObject);
        }

        [ComImport, Guid("28F54685-06FD-11D2-B27A-00A0C9223196"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IKsControl
        {
            [PreserveSig] int KsProperty(ref KSPROPERTY Property, uint PropertyLength, IntPtr PropertyData, uint DataLength, out uint BytesReturned);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PROPERTYKEY { public Guid fmtid; public int pid; }

        [StructLayout(LayoutKind.Explicit, Size = 24)]
        struct PROPVARIANT { [FieldOffset(0)] public ushort vt; [FieldOffset(8)] public IntPtr p; }

        [StructLayout(LayoutKind.Sequential)]
        struct KSPROPERTY { public Guid Set; public uint Id; public uint Flags; }

        [DllImport("ole32.dll")]
        static extern int PropVariantClear(ref PROPVARIANT v);

        [DllImport("ole32.dll")]
        static extern int CoCreateInstance(ref Guid clsid, IntPtr outer, int context, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object obj);

        const int EAll = 2;
        const int DeviceStateActive = 1;
        const int DeviceStateUnplugged = 8;
        const int ClsCtxInprocServer = 1;
        const uint KsPropertyTypeGet = 1;
        const uint KsPropertyOneshotReconnect = 0;
        const uint KsPropertyOneshotDisconnect = 1;

        static readonly Guid ClsidEnumerator = new("BCDE0395-E52F-467C-8E3D-C4579291692E");
        static readonly Guid IidDeviceTopology = new("2A07407E-6497-4A18-9787-32F79BD0D98F");
        static readonly Guid IidKsControl = new("28F54685-06FD-11D2-B27A-00A0C9223196");
        static readonly Guid KsPropSetIdBtAudio = new("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D");

        static PROPERTYKEY PkeyContainerId = new() { fmtid = new Guid("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c"), pid = 2 };
        static PROPERTYKEY PkeyFriendlyName = new() { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };

        readonly ComWorker _worker = new("Kuti Dock buds ses", 4000);
        IMMDeviceEnumerator _en;
        ulong _cachedAddr;
        Guid _cachedContainerId;

        T Run<T>(string what, Func<T> f, T fallback) =>
            _worker.Run(f, fallback, ex => { _en = null; Report(what, ex); });

        IMMDeviceEnumerator Enumerator()
        {
            if (_en != null) return _en;
            var clsid = ClsidEnumerator;
            var iid = typeof(IMMDeviceEnumerator).GUID;
            int hr = CoCreateInstance(ref clsid, IntPtr.Zero, ClsCtxInprocServer, ref iid, out var obj);
            if (hr != 0) Marshal.ThrowExceptionForHR(hr);
            _en = (IMMDeviceEnumerator)obj;
            return _en;
        }

        Guid ResolveContainerId(ulong address)
        {
            if (address == 0) return Guid.Empty;
            if (_cachedAddr == address && _cachedContainerId != Guid.Empty) return _cachedContainerId;
            var cid = BudsDevices.FindContainerId(address);
            if (cid != Guid.Empty) { _cachedAddr = address; _cachedContainerId = cid; }
            return cid;
        }

        public BudsAudioState Query(ulong address, string deviceName) => Run("Query", () =>
        {
            if (address == 0 && string.IsNullOrWhiteSpace(deviceName))
                return new BudsAudioState(false, false, 0);

            var endpoints = ReadAllEndpoints(keepComDevices: false);
            try
            {
                var cid = ResolveContainerId(address);
                var target = BudsMatching.FindTargetEndpoints(endpoints.Select(x => x.Info), cid, deviceName);
                return new BudsAudioState(target.Count > 0, target.Any(e => e.Active), target.Count);
            }
            finally
            {
                ReleaseAll(endpoints);
            }
        }, new BudsAudioState(false, false, 0));

        public bool Connect(ulong address, string deviceName) => SendOneShot(address, deviceName, disconnect: false);
        public bool Disconnect(ulong address, string deviceName) => SendOneShot(address, deviceName, disconnect: true);

        bool SendOneShot(ulong address, string deviceName, bool disconnect) => Run(disconnect ? "Disconnect" : "Connect", () =>
        {
            if (address == 0 && string.IsNullOrWhiteSpace(deviceName)) return false;

            var endpoints = ReadAllEndpoints(keepComDevices: true);
            try
            {
                var cid = ResolveContainerId(address);
                var targetInfos = BudsMatching.FindTargetEndpoints(endpoints.Select(x => x.Info), cid, deviceName);
                if (targetInfos.Count == 0) return false;

                var targetIds = new HashSet<string>(targetInfos.Select(t => t.Id), StringComparer.OrdinalIgnoreCase);
                bool anyOk = false;
                foreach (var entry in endpoints)
                {
                    if (!targetIds.Contains(entry.Info.Id) || entry.Device == null) continue;
                    try
                    {
                        if (SendKsProperty(entry.Device, disconnect ? KsPropertyOneshotDisconnect : KsPropertyOneshotReconnect))
                            anyOk = true;
                    }
                    catch (Exception ex)
                    {
                        Report(disconnect ? "DisconnectEp" : "ConnectEp", ex);
                    }
                }
                return anyOk;
            }
            finally
            {
                ReleaseAll(endpoints);
            }
        }, false);

        static bool SendKsProperty(IMMDevice dev, uint propertyId)
        {
            object topoObj = null, ksObj = null;
            IDeviceTopology topo = null;
            IConnector conn = null, connectedTo = null;
            IPart part = null;
            IKsControl ks = null;
            try
            {
                var iidTopo = IidDeviceTopology;
                if (dev.Activate(ref iidTopo, ClsCtxInprocServer, IntPtr.Zero, out topoObj) != 0 || topoObj is not IDeviceTopology t)
                    return false;
                topo = t;
                if (topo.GetConnector(0, out conn) != 0 || conn == null) return false;
                if (conn.GetConnectedTo(out connectedTo) != 0 || connectedTo == null) return false;
                part = connectedTo as IPart;
                if (part == null) return false;

                var iidKs = IidKsControl;
                if (part.Activate(ClsCtxInprocServer, ref iidKs, out ksObj) != 0 || ksObj is not IKsControl k)
                    return false;
                ks = k;

                var prop = new KSPROPERTY
                {
                    Set = KsPropSetIdBtAudio,
                    Id = propertyId,
                    Flags = KsPropertyTypeGet,
                };
                int hr = ks.KsProperty(ref prop, (uint)Marshal.SizeOf<KSPROPERTY>(), IntPtr.Zero, 0, out _);
                return hr == 0;
            }
            finally
            {
                ReleaseCom(ks);
                ReleaseCom(ksObj);
                ReleaseCom(part);
                ReleaseCom(connectedTo);
                ReleaseCom(conn);
                ReleaseCom(topo);
                ReleaseCom(topoObj);
            }
        }

        sealed record EndpointEntry(AudioEndpointInfo Info, IMMDevice Device);

        List<EndpointEntry> ReadAllEndpoints(bool keepComDevices)
        {
            var list = new List<EndpointEntry>();
            IMMDeviceCollection col = null;
            try
            {
                var en = Enumerator();
                int hr = en.EnumAudioEndpoints(EAll, DeviceStateActive | DeviceStateUnplugged, out col);
                if (hr != 0) Marshal.ThrowExceptionForHR(hr);
                col.GetCount(out uint count);
                for (uint i = 0; i < count; i++)
                {
                    if (col.Item(i, out var dev) != 0 || dev == null) continue;
                    bool kept = false;
                    try
                    {
                        if (dev.GetId(out string id) != 0 || string.IsNullOrEmpty(id)) continue;
                        int state = 0;
                        dev.GetState(out state);
                        Guid cid = Guid.Empty;
                        string name = id;
                        IPropertyStore ps = null;
                        try
                        {
                            if (dev.OpenPropertyStore(0 /*STGM_READ*/, out ps) == 0 && ps != null)
                            {
                                cid = ReadGuid(ps, PkeyContainerId);
                                name = ReadString(ps, PkeyFriendlyName) ?? id;
                            }
                        }
                        finally
                        {
                            ReleaseCom(ps);
                        }
                        var info = new AudioEndpointInfo(id, cid, name, state == DeviceStateActive);
                        list.Add(new EndpointEntry(info, keepComDevices ? dev : null));
                        kept = keepComDevices;
                    }
                    finally
                    {
                        if (!kept) ReleaseCom(dev);
                    }
                }
            }
            finally
            {
                ReleaseCom(col);
            }
            return list;
        }

        static Guid ReadGuid(IPropertyStore ps, PROPERTYKEY key)
        {
            if (ps.GetValue(ref key, out var v) != 0) return Guid.Empty;
            try
            {
                if (v.vt == 72 /*VT_CLSID*/ && v.p != IntPtr.Zero)
                    return Marshal.PtrToStructure<Guid>(v.p);
                return Guid.Empty;
            }
            finally
            {
                PropVariantClear(ref v);
            }
        }

        static string ReadString(IPropertyStore ps, PROPERTYKEY key)
        {
            if (ps.GetValue(ref key, out var v) != 0) return null;
            try
            {
                if (v.vt == 31 /*VT_LPWSTR*/ && v.p != IntPtr.Zero)
                    return Marshal.PtrToStringUni(v.p);
                return null;
            }
            finally
            {
                PropVariantClear(ref v);
            }
        }

        static void ReleaseAll(List<EndpointEntry> entries)
        {
            foreach (var e in entries) ReleaseCom(e.Device);
        }

        static void ReleaseCom(object obj)
        {
            if (obj != null && Marshal.IsComObject(obj))
            {
                try { Marshal.ReleaseComObject(obj); } catch (Exception) { }
            }
        }
    }
}
