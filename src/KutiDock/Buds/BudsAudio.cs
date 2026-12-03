using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using KutiDock.Core;
using KutiDock.Core.Buds;

namespace KutiDock.Buds;

internal sealed class BudsAudio
{
	[ComImport]
	[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IMMDeviceEnumerator
	{
		[PreserveSig]
		int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IMMDeviceCollection ppDevices);

		[PreserveSig]
		int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);

		[PreserveSig]
		int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);
	}

	[ComImport]
	[Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IMMDeviceCollection
	{
		[PreserveSig]
		int GetCount(out uint pcDevices);

		[PreserveSig]
		int Item(uint nDevice, out IMMDevice ppDevice);
	}

	[ComImport]
	[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IMMDevice
	{
		[PreserveSig]
		int Activate(ref Guid iid, int dwClsCtx, nint pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);

		[PreserveSig]
		int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);

		[PreserveSig]
		int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);

		[PreserveSig]
		int GetState(out int pdwState);
	}

	[ComImport]
	[Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IPropertyStore
	{
		[PreserveSig]
		int GetCount(out uint cProps);

		[PreserveSig]
		int GetAt(uint iProp, out PROPERTYKEY pkey);

		[PreserveSig]
		int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
	}

	[ComImport]
	[Guid("2A07407E-6497-4A18-9787-32F79BD0D98F")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IDeviceTopology
	{
		[PreserveSig]
		int GetConnectorCount(out uint pCount);

		[PreserveSig]
		int GetConnector(uint nIndex, out IConnector ppConnector);

		[PreserveSig]
		int GetSubunitCount(out uint pCount);

		[PreserveSig]
		int GetSubunit(uint nIndex, out IPart ppPart);
	}

	[ComImport]
	[Guid("9c2c4058-23f5-41de-877a-df3af236a09e")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IConnector
	{
		[PreserveSig]
		int GetType(out int pType);

		[PreserveSig]
		int GetDataFlow(out int pFlow);

		[PreserveSig]
		int ConnectTo(IConnector pConnectTo);

		[PreserveSig]
		int Disconnect();

		[PreserveSig]
		int IsConnected([MarshalAs(UnmanagedType.Bool)] out bool pbConnected);

		[PreserveSig]
		int GetConnectedTo(out IConnector ppConTo);
	}

	[ComImport]
	[Guid("AE2DE0E4-5BCA-4F2D-BF7E-8DC1C40AEC17")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IPart
	{
		[PreserveSig]
		int GetName([MarshalAs(UnmanagedType.LPWStr)] out string ppwstrName);

		[PreserveSig]
		int GetLocalId(out uint pnId);

		[PreserveSig]
		int GetGlobalId([MarshalAs(UnmanagedType.LPWStr)] out string ppwstrGlobalId);

		[PreserveSig]
		int GetPartType(out int pPartType);

		[PreserveSig]
		int GetSubType(out Guid pSubType);

		[PreserveSig]
		int GetControlInterfaceCount(out uint pCount);

		[PreserveSig]
		int GetControlInterface(uint nIndex, out nint ppInterfaceDesc);

		[PreserveSig]
		int EnumPartsIncoming(out nint ppParts);

		[PreserveSig]
		int EnumPartsOutgoing(out nint ppParts);

		[PreserveSig]
		int GetTopologyObject(out IDeviceTopology ppTopology);

		[PreserveSig]
		int Activate(int dwClsContext, ref Guid refiid, [MarshalAs(UnmanagedType.IUnknown)] out object ppvObject);
	}

	[ComImport]
	[Guid("28F54685-06FD-11D2-B27A-00A0C9223196")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IKsControl
	{
		[PreserveSig]
		int KsProperty(ref KSPROPERTY Property, uint PropertyLength, nint PropertyData, uint DataLength, out uint BytesReturned);
	}

	private struct PROPERTYKEY
	{
		public Guid fmtid;

		public int pid;
	}

	[StructLayout(LayoutKind.Explicit, Size = 24)]
	private struct PROPVARIANT
	{
		[FieldOffset(0)]
		public ushort vt;

		[FieldOffset(8)]
		public nint p;
	}

	private struct KSPROPERTY
	{
		public Guid Set;

		public uint Id;

		public uint Flags;
	}

	private sealed record EndpointEntry(AudioEndpointInfo Info, IMMDevice Device);

	private struct BluetoothFindRadioParams
	{
		public uint dwSize;
	}

	private static readonly HashSet<string> Reported = new HashSet<string>();

	private const int EAll = 2;

	private const int DeviceStateActive = 1;

	private const int DeviceStateUnplugged = 8;

	private const int ClsCtxInprocServer = 1;

	private const uint KsPropertyTypeGet = 1u;

	private const uint KsPropertyOneshotReconnect = 0u;

	private const uint KsPropertyOneshotDisconnect = 1u;

	private static readonly Guid ClsidEnumerator = new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E");

	private static readonly Guid IidDeviceTopology = new Guid("2A07407E-6497-4A18-9787-32F79BD0D98F");

	private static readonly Guid IidKsControl = new Guid("28F54685-06FD-11D2-B27A-00A0C9223196");

	private static readonly Guid KsPropSetIdBtAudio = new Guid("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D");

	private static PROPERTYKEY PkeyContainerId = new PROPERTYKEY
	{
		fmtid = new Guid("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c"),
		pid = 2
	};

	private static PROPERTYKEY PkeyFriendlyName = new PROPERTYKEY
	{
		fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),
		pid = 14
	};

	private readonly ComWorker _worker = new ComWorker("Kuti Dock buds ses", 8000);

	private IMMDeviceEnumerator _en;

	private ulong _cachedAddr;

	private Guid _cachedContainerId;

	private int _ksFailLogs;

	private const uint IoctlBthDisconnectDevice = 4259852u;

	private static void Report(string what, Exception ex)
	{
		lock (Reported)
		{
			if (!Reported.Add(what + ":" + ex.GetType().Name))
			{
				return;
			}
		}
		try
		{
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} BudsSes {what}: {ex.GetType().Name}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}

	private static void Log(string msg)
	{
		try
		{
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {msg}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}

	[DllImport("ole32.dll")]
	private static extern int PropVariantClear(ref PROPVARIANT v);

	[DllImport("ole32.dll")]
	private static extern int CoCreateInstance(ref Guid clsid, nint outer, int context, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object obj);

	private T Run<T>(string what, Func<T> f, T fallback)
	{
		return _worker.Run(f, fallback, delegate(Exception ex)
		{
			_en = null;
			Report(what, ex);
		});
	}

	private IMMDeviceEnumerator Enumerator()
	{
		if (_en != null)
		{
			return _en;
		}
		Guid clsid = ClsidEnumerator;
		Guid iid = typeof(IMMDeviceEnumerator).GUID;
		object obj;
		int num = CoCreateInstance(ref clsid, IntPtr.Zero, 1, ref iid, out obj);
		if (num != 0)
		{
			Marshal.ThrowExceptionForHR(num);
		}
		_en = (IMMDeviceEnumerator)obj;
		return _en;
	}

	private Guid ResolveContainerId(ulong address)
	{
		if (address == 0L)
		{
			return Guid.Empty;
		}
		if (_cachedAddr == address && _cachedContainerId != Guid.Empty)
		{
			return _cachedContainerId;
		}
		Guid guid = BudsDevices.FindContainerId(address);
		if (guid != Guid.Empty)
		{
			_cachedAddr = address;
			_cachedContainerId = guid;
		}
		return guid;
	}

	public BudsAudioState Query(ulong address, string deviceName)
	{
		return Run("Query", () => QueryCore(address, deviceName), new BudsAudioState(Found: false, Connected: false, 0));
	}

	public bool Connect(ulong address, string deviceName)
	{
		return Run("Connect", () => SendOneShotCore(address, deviceName, disconnect: false), fallback: false);
	}

	public bool Disconnect(ulong address, string deviceName)
	{
		return Run("Disconnect", delegate
		{
			bool flag = SendOneShotCore(address, deviceName, disconnect: true);
			Thread.Sleep(300);
			BudsAudioState budsAudioState = QueryCore(address, deviceName);
			Log($"Buds kes KS={(flag ? "ok" : "yok")} hâlâBağlı={budsAudioState.Connected} uç={budsAudioState.EndpointCount}");
			if (BudsAudioPolicy.ShouldRadioDisconnect(flag, budsAudioState.Connected))
			{
				bool flag2 = RadioDisconnect(address);
				Log("Buds radyo kes " + (flag2 ? "ok" : "başarısız") + " addr=" + BudsAddress.Format(address));
				Thread.Sleep(450);
				budsAudioState = QueryCore(address, deviceName);
				Log($"Buds kes sonrası bağlı={budsAudioState.Connected}");
			}
			if (budsAudioState.Connected)
			{
				Log("Buds bağlantı kesilemedi addr=" + BudsAddress.Format(address));
			}
			return !budsAudioState.Connected;
		}, fallback: false);
	}

	private BudsAudioState QueryCore(ulong address, string deviceName)
	{
		if (address == 0L && string.IsNullOrWhiteSpace(deviceName))
		{
			return new BudsAudioState(Found: false, Connected: false, 0);
		}
		List<EndpointEntry> list = ReadAllEndpoints(keepComDevices: false);
		try
		{
			Guid value = ResolveContainerId(address);
			IReadOnlyList<AudioEndpointInfo> readOnlyList = BudsMatching.FindTargetEndpoints(list.Select((EndpointEntry x) => x.Info), value, deviceName);
			return new BudsAudioState(readOnlyList.Count > 0, readOnlyList.Any((AudioEndpointInfo e) => e.Active), readOnlyList.Count);
		}
		finally
		{
			ReleaseAll(list);
		}
	}

	private bool SendOneShotCore(ulong address, string deviceName, bool disconnect)
	{
		if (address == 0L && string.IsNullOrWhiteSpace(deviceName))
		{
			return false;
		}
		_ksFailLogs = 0;
		List<EndpointEntry> list = ReadAllEndpoints(keepComDevices: true);
		try
		{
			Guid value = ResolveContainerId(address);
			IReadOnlyList<AudioEndpointInfo> readOnlyList = BudsMatching.FindTargetEndpoints(list.Select((EndpointEntry x) => x.Info), value, deviceName);
			if (readOnlyList.Count == 0)
			{
				Log("Buds " + (disconnect ? "kes" : "bağla") + ": uç nokta bulunamadı name=" + deviceName);
				return false;
			}
			HashSet<string> hashSet = new HashSet<string>(readOnlyList.Select((AudioEndpointInfo t) => t.Id), StringComparer.OrdinalIgnoreCase);
			bool result = false;
			string verb = (disconnect ? "kes" : "bağla");
			foreach (EndpointEntry item in list)
			{
				if (!hashSet.Contains(item.Info.Id) || item.Device == null)
				{
					continue;
				}
				try
				{
					if (SendKsProperty(item.Device, disconnect ? 1u : 0u, verb))
					{
						result = true;
					}
				}
				catch (Exception ex)
				{
					Report(disconnect ? "DisconnectEp" : "ConnectEp", ex);
				}
			}
			return result;
		}
		finally
		{
			ReleaseAll(list);
		}
	}

	private bool SendKsProperty(IMMDevice dev, uint propertyId, string verb)
	{
		object ppInterface = null;
		IDeviceTopology deviceTopology = null;
		try
		{
			Guid iid = IidDeviceTopology;
			int num = dev.Activate(ref iid, 1, IntPtr.Zero, out ppInterface);
			if (num != 0 || !(ppInterface is IDeviceTopology deviceTopology2))
			{
				Log($"Buds {verb}: Activate(IDeviceTopology) hr=0x{num:X8}");
				return false;
			}
			deviceTopology = deviceTopology2;
			return TrySendOnTopology(deviceTopology, propertyId, verb, new HashSet<string>(StringComparer.OrdinalIgnoreCase), 0);
		}
		finally
		{
			ReleaseCom(deviceTopology);
			ReleaseCom(ppInterface);
		}
	}

	private bool TrySendOnTopology(IDeviceTopology topo, uint propertyId, string verb, HashSet<string> visited, int depth)
	{
		if (topo == null || depth > 4)
		{
			return false;
		}
		bool result = false;
		if (topo.GetConnectorCount(out var pCount) == 0)
		{
			for (uint num = 0u; num < pCount; num++)
			{
				IConnector ppConnector = null;
				IConnector ppConTo = null;
				IDeviceTopology ppTopology = null;
				try
				{
					if (topo.GetConnector(num, out ppConnector) != 0 || ppConnector == null)
					{
						continue;
					}
					if (TrySendOnPart(ppConnector as IPart, propertyId, verb, "connector"))
					{
						result = true;
					}
					ppConnector.IsConnected(out var pbConnected);
					if (!pbConnected || ppConnector.GetConnectedTo(out ppConTo) != 0 || ppConTo == null)
					{
						continue;
					}
					IPart part = ppConTo as IPart;
					if (TrySendOnPart(part, propertyId, verb, "connected"))
					{
						result = true;
					}
					if (part != null && part.GetTopologyObject(out ppTopology) == 0 && ppTopology != null)
					{
						string ppwstrGlobalId = "d" + depth + "c" + num;
						try
						{
							part.GetGlobalId(out ppwstrGlobalId);
						}
						catch (Exception)
						{
						}
						if (!string.IsNullOrEmpty(ppwstrGlobalId) && visited.Add(ppwstrGlobalId) && TrySendOnTopology(ppTopology, propertyId, verb, visited, depth + 1))
						{
							result = true;
						}
					}
				}
				finally
				{
					ReleaseCom(ppTopology);
					ReleaseCom(ppConTo);
					ReleaseCom(ppConnector);
				}
			}
		}
		try
		{
			if (topo.GetSubunitCount(out var pCount2) == 0)
			{
				for (uint num2 = 0u; num2 < pCount2; num2++)
				{
					IPart ppPart = null;
					try
					{
						if (topo.GetSubunit(num2, out ppPart) == 0 && ppPart != null && TrySendOnPart(ppPart, propertyId, verb, "subunit"))
						{
							result = true;
						}
					}
					finally
					{
						ReleaseCom(ppPart);
					}
				}
			}
		}
		catch (Exception ex2)
		{
			Report("GetSubunit", ex2);
		}
		return result;
	}

	private bool TrySendOnPart(IPart part, uint propertyId, string verb, string where)
	{
		if (part == null)
		{
			return false;
		}
		object ppvObject = null;
		IKsControl ksControl = null;
		try
		{
			Guid refiid = IidKsControl;
			int num = part.Activate(1, ref refiid, out ppvObject);
			if (num != 0 || !(ppvObject is IKsControl ksControl2))
			{
				if (_ksFailLogs < 8)
				{
					_ksFailLogs++;
					Log($"Buds {verb}: Activate(IKsControl) hr=0x{num:X8} where={where}");
				}
				return false;
			}
			ksControl = ksControl2;
			KSPROPERTY Property = new KSPROPERTY
			{
				Set = KsPropSetIdBtAudio,
				Id = propertyId,
				Flags = 1u
			};
			uint BytesReturned;
			int num2 = ksControl.KsProperty(ref Property, (uint)Marshal.SizeOf<KSPROPERTY>(), IntPtr.Zero, 0u, out BytesReturned);
			Log($"Buds {verb}: KsProperty hr=0x{num2:X8} where={where}");
			return num2 == 0;
		}
		finally
		{
			ReleaseCom(ksControl);
			ReleaseCom(ppvObject);
		}
	}

	private bool RadioDisconnect(ulong address)
	{
		BluetoothFindRadioParams pbtfrp = new BluetoothFindRadioParams
		{
			dwSize = (uint)Marshal.SizeOf<BluetoothFindRadioParams>()
		};
		nint phRadio;
		nint num = BluetoothFindFirstRadio(ref pbtfrp, out phRadio);
		if (num == IntPtr.Zero)
		{
			Log($"Buds radyo: BluetoothFindFirstRadio err={Marshal.GetLastWin32Error()}");
			return false;
		}
		try
		{
			byte[] array = BudsAudioPolicy.AddressToRadioBuffer(address);
			do
			{
				if (phRadio == IntPtr.Zero || phRadio == new IntPtr(-1))
				{
					continue;
				}
				try
				{
					uint bytesReturned;
					bool flag = DeviceIoControl(phRadio, 4259852u, array, (uint)array.Length, IntPtr.Zero, 0u, out bytesReturned, IntPtr.Zero);
					int num2 = ((!flag) ? Marshal.GetLastWin32Error() : 0);
					Log("Buds radyo: IOCTL_BTH_DISCONNECT_DEVICE " + (flag ? "ok" : ("err=" + num2)) + " addr=" + BudsAddress.Format(address));
					if (flag)
					{
						return true;
					}
				}
				finally
				{
					CloseHandle(phRadio);
					phRadio = IntPtr.Zero;
				}
			}
			while (BluetoothFindNextRadio(num, out phRadio));
		}
		finally
		{
			BluetoothFindRadioClose(num);
		}
		return false;
	}

	private List<EndpointEntry> ReadAllEndpoints(bool keepComDevices)
	{
		List<EndpointEntry> list = new List<EndpointEntry>();
		IMMDeviceCollection ppDevices = null;
		try
		{
			int num = Enumerator().EnumAudioEndpoints(2, 9, out ppDevices);
			if (num != 0)
			{
				Marshal.ThrowExceptionForHR(num);
			}
			ppDevices.GetCount(out var pcDevices);
			for (uint num2 = 0u; num2 < pcDevices; num2++)
			{
				if (ppDevices.Item(num2, out var ppDevice) != 0 || ppDevice == null)
				{
					continue;
				}
				bool flag = false;
				try
				{
					if (ppDevice.GetId(out var ppstrId) != 0 || string.IsNullOrEmpty(ppstrId))
					{
						continue;
					}
					int pdwState = 0;
					ppDevice.GetState(out pdwState);
					Guid containerId = Guid.Empty;
					string friendlyName = ppstrId;
					IPropertyStore ppProperties = null;
					try
					{
						if (ppDevice.OpenPropertyStore(0, out ppProperties) == 0 && ppProperties != null)
						{
							containerId = ReadGuid(ppProperties, PkeyContainerId);
							friendlyName = ReadString(ppProperties, PkeyFriendlyName) ?? ppstrId;
						}
					}
					finally
					{
						ReleaseCom(ppProperties);
					}
					AudioEndpointInfo info = new AudioEndpointInfo(ppstrId, containerId, friendlyName, pdwState == 1);
					list.Add(new EndpointEntry(info, keepComDevices ? ppDevice : null));
					flag = keepComDevices;
				}
				finally
				{
					if (!flag)
					{
						ReleaseCom(ppDevice);
					}
				}
			}
			return list;
		}
		finally
		{
			ReleaseCom(ppDevices);
		}
	}

	private static Guid ReadGuid(IPropertyStore ps, PROPERTYKEY key)
	{
		if (ps.GetValue(ref key, out var pv) != 0)
		{
			return Guid.Empty;
		}
		try
		{
			if (pv.vt == 72 && pv.p != IntPtr.Zero)
			{
				return Marshal.PtrToStructure<Guid>(pv.p);
			}
			return Guid.Empty;
		}
		finally
		{
			PropVariantClear(ref pv);
		}
	}

	private static string ReadString(IPropertyStore ps, PROPERTYKEY key)
	{
		if (ps.GetValue(ref key, out var pv) != 0)
		{
			return null;
		}
		try
		{
			if (pv.vt == 31 && pv.p != IntPtr.Zero)
			{
				return Marshal.PtrToStringUni(pv.p);
			}
			return null;
		}
		finally
		{
			PropVariantClear(ref pv);
		}
	}

	[DllImport("bthprops.cpl", SetLastError = true)]
	private static extern nint BluetoothFindFirstRadio(ref BluetoothFindRadioParams pbtfrp, out nint phRadio);

	[DllImport("bthprops.cpl", SetLastError = true)]
	private static extern bool BluetoothFindNextRadio(nint hFind, out nint phRadio);

	[DllImport("bthprops.cpl", SetLastError = true)]
	private static extern bool BluetoothFindRadioClose(nint hFind);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool DeviceIoControl(nint hDevice, uint dwIoControlCode, byte[] inBuffer, uint inSize, nint outBuffer, uint outSize, out uint bytesReturned, nint overlapped);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool CloseHandle(nint hObject);

	private static void ReleaseAll(List<EndpointEntry> entries)
	{
		foreach (EndpointEntry entry in entries)
		{
			ReleaseCom(entry.Device);
		}
	}

	private static void ReleaseCom(object obj)
	{
		if (obj != null && Marshal.IsComObject(obj))
		{
			try
			{
				Marshal.ReleaseComObject(obj);
			}
			catch (Exception)
			{
			}
		}
	}
}
