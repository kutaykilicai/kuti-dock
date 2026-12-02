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
    /// IKsControl alınamazsa (Kasa'da görülen E_NOINTERFACE 0x80004002) süzgeç topolojisindeki
    /// tüm bağlayıcı ve alt birimler taranır; kesme hâlâ başarısızsa IOCTL_BTH_DISCONNECT_DEVICE
    /// ile radyo ACL koparması denenir.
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

        static void Log(string msg)
        {
            try { RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {msg}\n"); }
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
            [PreserveSig] int GetSubunitCount(out uint pCount);
            [PreserveSig] int GetSubunit(uint nIndex, out IPart ppPart);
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

        [ComImport, Guid("AE2DE0E4-5BCA-4F2D-BF7E-8DC1C40AEC17"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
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

        readonly ComWorker _worker = new("Kuti Dock buds ses", 8000);
        IMMDeviceEnumerator _en;
        ulong _cachedAddr;
        Guid _cachedContainerId;
        int _ksFailLogs;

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

        public BudsAudioState Query(ulong address, string deviceName) =>
            Run("Query", () => QueryCore(address, deviceName), new BudsAudioState(false, false, 0));

        public bool Connect(ulong address, string deviceName) =>
            Run("Connect", () => SendOneShotCore(address, deviceName, disconnect: false), false);

        /// <summary>
        /// Önce KS ONESHOT_DISCONNECT (tüm bağlayıcı/alt birim), gerekirse (hâlâ bağlıysa)
        /// IOCTL_BTH_DISCONNECT_DEVICE. Dönen değer: aygıt artık bağlı değil.
        /// </summary>
        public bool Disconnect(ulong address, string deviceName) => Run("Disconnect", () =>
        {
            bool ks = SendOneShotCore(address, deviceName, disconnect: true);
            System.Threading.Thread.Sleep(300);
            var st = QueryCore(address, deviceName);
            Log($"Buds kes KS={(ks ? "ok" : "yok")} hâlâBağlı={st.Connected} uç={st.EndpointCount}");
            if (BudsAudioPolicy.ShouldRadioDisconnect(ks, st.Connected))
            {
                bool radio = RadioDisconnect(address);
                Log($"Buds radyo kes {(radio ? "ok" : "başarısız")} addr={BudsAddress.Format(address)}");
                System.Threading.Thread.Sleep(450);
                st = QueryCore(address, deviceName);
                Log($"Buds kes sonrası bağlı={st.Connected}");
            }
            if (st.Connected)
                Log($"Buds bağlantı kesilemedi addr={BudsAddress.Format(address)}");
            return !st.Connected;
        }, false);

        BudsAudioState QueryCore(ulong address, string deviceName)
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
        }

        bool SendOneShotCore(ulong address, string deviceName, bool disconnect)
        {
            if (address == 0 && string.IsNullOrWhiteSpace(deviceName)) return false;
            _ksFailLogs = 0;

            var endpoints = ReadAllEndpoints(keepComDevices: true);
            try
            {
                var cid = ResolveContainerId(address);
                var targetInfos = BudsMatching.FindTargetEndpoints(endpoints.Select(x => x.Info), cid, deviceName);
                if (targetInfos.Count == 0)
                {
                    Log($"Buds {(disconnect ? "kes" : "bağla")}: uç nokta bulunamadı name={deviceName}");
                    return false;
                }

                var targetIds = new HashSet<string>(targetInfos.Select(t => t.Id), StringComparer.OrdinalIgnoreCase);
                bool anyOk = false;
                string verb = disconnect ? "kes" : "bağla";
                foreach (var entry in endpoints)
                {
                    if (!targetIds.Contains(entry.Info.Id) || entry.Device == null) continue;
                    try
                    {
                        if (SendKsProperty(entry.Device, disconnect ? KsPropertyOneshotDisconnect : KsPropertyOneshotReconnect, verb))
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
        }

        bool SendKsProperty(IMMDevice dev, uint propertyId, string verb)
        {
            object topoObj = null;
            IDeviceTopology topo = null;
            try
            {
                var iidTopo = IidDeviceTopology;
                int hrTopo = dev.Activate(ref iidTopo, ClsCtxInprocServer, IntPtr.Zero, out topoObj);
                if (hrTopo != 0 || topoObj is not IDeviceTopology t)
                {
                    Log($"Buds {verb}: Activate(IDeviceTopology) hr=0x{hrTopo:X8}");
                    return false;
                }
                topo = t;
                return TrySendOnTopology(topo, propertyId, verb, new HashSet<string>(StringComparer.OrdinalIgnoreCase), 0);
            }
            finally
            {
                ReleaseCom(topo);
                ReleaseCom(topoObj);
            }
        }

        bool TrySendOnTopology(IDeviceTopology topo, uint propertyId, string verb, HashSet<string> visited, int depth)
        {
            if (topo == null || depth > 4) return false;
            bool any = false;

            if (topo.GetConnectorCount(out uint nConn) == 0)
            {
                for (uint i = 0; i < nConn; i++)
                {
                    IConnector conn = null, other = null;
                    IDeviceTopology otherTopo = null;
                    try
                    {
                        if (topo.GetConnector(i, out conn) != 0 || conn == null) continue;
                        if (TrySendOnPart(conn as IPart, propertyId, verb, "connector"))
                            any = true;

                        conn.IsConnected(out bool connected);
                        if (!connected) continue;
                        if (conn.GetConnectedTo(out other) != 0 || other == null) continue;

                        var part = other as IPart;
                        if (TrySendOnPart(part, propertyId, verb, "connected"))
                            any = true;

                        if (part != null && part.GetTopologyObject(out otherTopo) == 0 && otherTopo != null)
                        {
                            string key = "d" + depth + "c" + i;
                            try { part.GetGlobalId(out key); } catch (Exception) { }
                            if (!string.IsNullOrEmpty(key) && visited.Add(key))
                            {
                                if (TrySendOnTopology(otherTopo, propertyId, verb, visited, depth + 1))
                                    any = true;
                            }
                        }
                    }
                    finally
                    {
                        ReleaseCom(otherTopo);
                        ReleaseCom(other);
                        ReleaseCom(conn);
                    }
                }
            }

            try
            {
                if (topo.GetSubunitCount(out uint nSub) == 0)
                {
                    for (uint i = 0; i < nSub; i++)
                    {
                        IPart sub = null;
                        try
                        {
                            if (topo.GetSubunit(i, out sub) != 0 || sub == null) continue;
                            if (TrySendOnPart(sub, propertyId, verb, "subunit"))
                                any = true;
                        }
                        finally { ReleaseCom(sub); }
                    }
                }
            }
            catch (Exception ex) { Report("GetSubunit", ex); }

            return any;
        }

        bool TrySendOnPart(IPart part, uint propertyId, string verb, string where)
        {
            if (part == null) return false;
            object ksObj = null;
            IKsControl ks = null;
            try
            {
                var iidKs = IidKsControl;
                int hr = part.Activate(ClsCtxInprocServer, ref iidKs, out ksObj);
                if (hr != 0 || ksObj is not IKsControl k)
                {
                    if (_ksFailLogs < 8)
                    {
                        _ksFailLogs++;
                        Log($"Buds {verb}: Activate(IKsControl) hr=0x{hr:X8} where={where}");
                    }
                    return false;
                }
                ks = k;
                var prop = new KSPROPERTY
                {
                    Set = KsPropSetIdBtAudio,
                    Id = propertyId,
                    Flags = KsPropertyTypeGet,
                };
                int ksHr = ks.KsProperty(ref prop, (uint)Marshal.SizeOf<KSPROPERTY>(), IntPtr.Zero, 0, out _);
                Log($"Buds {verb}: KsProperty hr=0x{ksHr:X8} where={where}");
                return ksHr == 0;
            }
            finally
            {
                ReleaseCom(ks);
                ReleaseCom(ksObj);
            }
        }

        bool RadioDisconnect(ulong address)
        {
            var parms = new BluetoothFindRadioParams { dwSize = (uint)Marshal.SizeOf<BluetoothFindRadioParams>() };
            IntPtr find = BluetoothFindFirstRadio(ref parms, out IntPtr radio);
            if (find == IntPtr.Zero)
            {
                Log($"Buds radyo: BluetoothFindFirstRadio err={Marshal.GetLastWin32Error()}");
                return false;
            }
            try
            {
                byte[] buf = BudsAudioPolicy.AddressToRadioBuffer(address);
                do
                {
                    if (radio == IntPtr.Zero || radio == new IntPtr(-1)) continue;
                    try
                    {
                        bool ok = DeviceIoControl(radio, IoctlBthDisconnectDevice, buf, (uint)buf.Length,
                            IntPtr.Zero, 0, out _, IntPtr.Zero);
                        int err = ok ? 0 : Marshal.GetLastWin32Error();
                        Log($"Buds radyo: IOCTL_BTH_DISCONNECT_DEVICE {(ok ? "ok" : "err=" + err)} addr={BudsAddress.Format(address)}");
                        if (ok) return true;
                    }
                    finally
                    {
                        CloseHandle(radio);
                        radio = IntPtr.Zero;
                    }
                } while (BluetoothFindNextRadio(find, out radio));
            }
            finally { BluetoothFindRadioClose(find); }
            return false;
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

        const uint IoctlBthDisconnectDevice = 0x41000C;

        [StructLayout(LayoutKind.Sequential)]
        struct BluetoothFindRadioParams { public uint dwSize; }

        [DllImport("bthprops.cpl", SetLastError = true)]
        static extern IntPtr BluetoothFindFirstRadio(ref BluetoothFindRadioParams pbtfrp, out IntPtr phRadio);

        [DllImport("bthprops.cpl", SetLastError = true)]
        static extern bool BluetoothFindNextRadio(IntPtr hFind, out IntPtr phRadio);

        [DllImport("bthprops.cpl", SetLastError = true)]
        static extern bool BluetoothFindRadioClose(IntPtr hFind);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool DeviceIoControl(IntPtr hDevice, uint dwIoControlCode,
            byte[] inBuffer, uint inSize, IntPtr outBuffer, uint outSize, out uint bytesReturned, IntPtr overlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr hObject);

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
