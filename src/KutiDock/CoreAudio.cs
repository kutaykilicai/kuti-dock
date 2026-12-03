using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using KutiDock.Core;

namespace KutiDock;

internal sealed class CoreAudio
{
	[ComImport]
	[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IMMDeviceEnumerator
	{
		[PreserveSig]
		int EnumAudioEndpoints(int flow, int mask, out IMMDeviceCollection devices);

		[PreserveSig]
		int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
	}

	[ComImport]
	[Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IMMDeviceCollection
	{
		[PreserveSig]
		int GetCount(out uint count);

		[PreserveSig]
		int Item(uint i, out IMMDevice device);
	}

	[ComImport]
	[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IMMDevice
	{
		[PreserveSig]
		int Activate(ref Guid iid, int ctx, nint p, [MarshalAs(UnmanagedType.IUnknown)] out object o);

		[PreserveSig]
		int OpenPropertyStore(int access, out IPropertyStore store);

		[PreserveSig]
		int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
	}

	[ComImport]
	[Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IPropertyStore
	{
		[PreserveSig]
		int GetCount(out uint c);

		[PreserveSig]
		int GetAt(uint i, out PROPERTYKEY k);

		[PreserveSig]
		int GetValue(ref PROPERTYKEY k, out PROPVARIANT v);
	}

	private struct PROPERTYKEY
	{
		public Guid fmtid;

		public int pid;
	}

	[StructLayout(LayoutKind.Explicit)]
	private struct PROPVARIANT
	{
		[FieldOffset(0)]
		public ushort vt;

		[FieldOffset(8)]
		public nint p;

		[FieldOffset(16)]
		public nint pad;
	}

	[ComImport]
	[Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IPolicyConfig
	{
		[PreserveSig]
		int GetMixFormat(string id, nint f);

		[PreserveSig]
		int GetDeviceFormat(string id, bool def, nint f);

		[PreserveSig]
		int ResetDeviceFormat(string id);

		[PreserveSig]
		int SetDeviceFormat(string id, nint f, nint m);

		[PreserveSig]
		int GetProcessingPeriod(string id, bool def, nint a, nint b);

		[PreserveSig]
		int SetProcessingPeriod(string id, nint p);

		[PreserveSig]
		int GetShareMode(string id, nint m);

		[PreserveSig]
		int SetShareMode(string id, nint m);

		[PreserveSig]
		int GetPropertyValue(string id, bool fx, nint k, nint v);

		[PreserveSig]
		int SetPropertyValue(string id, bool fx, nint k, nint v);

		[PreserveSig]
		int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);

		[PreserveSig]
		int SetEndpointVisibility(string id, bool visible);
	}

	public sealed record Device(string Id, string Name, bool IsDefault);

	[ComImport]
	[Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IAudioEndpointVolume
	{
		[PreserveSig]
		int RegisterControlChangeNotify(nint n);

		[PreserveSig]
		int UnregisterControlChangeNotify(nint n);

		[PreserveSig]
		int GetChannelCount(out uint c);

		[PreserveSig]
		int SetMasterVolumeLevel(float db, ref Guid ctx);

		[PreserveSig]
		int SetMasterVolumeLevelScalar(float level, ref Guid ctx);

		[PreserveSig]
		int GetMasterVolumeLevel(out float db);

		[PreserveSig]
		int GetMasterVolumeLevelScalar(out float level);

		[PreserveSig]
		int SetChannelVolumeLevel(uint ch, float db, ref Guid ctx);

		[PreserveSig]
		int SetChannelVolumeLevelScalar(uint ch, float l, ref Guid ctx);

		[PreserveSig]
		int GetChannelVolumeLevel(uint ch, out float db);

		[PreserveSig]
		int GetChannelVolumeLevelScalar(uint ch, out float l);

		[PreserveSig]
		int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);

		[PreserveSig]
		int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
	}

	public static Action<string, Exception> Error = delegate
	{
	};

	private static readonly HashSet<string> Reported = new HashSet<string>();

	private static PROPERTYKEY FriendlyName = new PROPERTYKEY
	{
		fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),
		pid = 14
	};

	private static readonly ComWorker Worker = new ComWorker("Kuti Dock ses");

	private static IMMDeviceEnumerator _en;

	private static readonly Guid ClsidEnumerator = new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E");

	private static readonly Guid ClsidPolicyConfig = new Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9");

	private static DateTime _probed;

	private static void Report(string what, Exception ex)
	{
		lock (Reported)
		{
			if (!Reported.Add(what + ex.GetType().Name))
			{
				return;
			}
		}
		Error(what, ex);
	}

	[DllImport("ole32.dll")]
	private static extern int PropVariantClear(ref PROPVARIANT v);

	private static T Run<T>(string what, Func<T> f, T fallback)
	{
		return Worker.Run(f, fallback, delegate(Exception ex)
		{
			_en = null;
			Report(what, ex);
		});
	}

	[DllImport("ole32.dll")]
	private static extern int CoCreateInstance(ref Guid clsid, nint outer, int context, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object obj);

	private static T Create<T>(Guid clsid)
	{
		Guid iid = typeof(T).GUID;
		Check(CoCreateInstance(ref clsid, IntPtr.Zero, 1, ref iid, out var obj), "create");
		return (T)obj;
	}

	private static IMMDeviceEnumerator En()
	{
		return _en ?? (_en = Create<IMMDeviceEnumerator>(ClsidEnumerator));
	}

	private static void Check(int hr, string what)
	{
		if (hr != 0)
		{
			Marshal.ThrowExceptionForHR(hr);
		}
	}

	public List<Device> Outputs()
	{
		return List(0);
	}

	public List<Device> Inputs()
	{
		return List(1);
	}

	private static void ProbeCaller()
	{
		if (DateTime.UtcNow - _probed < TimeSpan.FromMinutes(10.0))
		{
			return;
		}
		_probed = DateTime.UtcNow;
		try
		{
			Marshal.ReleaseComObject(Create<IMMDeviceEnumerator>(ClsidEnumerator));
		}
		catch (Exception ex)
		{
			Report("UI thread (" + Thread.CurrentThread.GetApartmentState().ToString() + ")", ex);
		}
	}

	private List<Device> List(int flow)
	{
		ProbeCaller();
		return ListOnWorker(flow);
	}

	private List<Device> ListOnWorker(int flow)
	{
		return Run((flow == 0) ? "Outputs" : "Inputs", delegate
		{
			List<Device> list = new List<Device>();
			IMMDeviceEnumerator iMMDeviceEnumerator = En();
			string id = null;
			if (iMMDeviceEnumerator.GetDefaultAudioEndpoint(flow, 1, out var device) == 0)
			{
				device.GetId(out id);
			}
			Check(iMMDeviceEnumerator.EnumAudioEndpoints(flow, 1, out var devices), "enum");
			devices.GetCount(out var count);
			for (uint num = 0u; num < count; num++)
			{
				if (devices.Item(num, out var device2) == 0)
				{
					device2.GetId(out var id2);
					string name = id2;
					if (device2.OpenPropertyStore(0, out var store) == 0 && store.GetValue(ref FriendlyName, out var v) == 0)
					{
						if (v.vt == 31)
						{
							name = Marshal.PtrToStringUni(v.p) ?? id2;
						}
						PropVariantClear(ref v);
					}
					list.Add(new Device(id2, name, id2 == id));
				}
			}
			return list;
		}, new List<Device>());
	}

	public bool SetDefault(string id)
	{
		return Run("SetDefault", delegate
		{
			IPolicyConfig policyConfig = Create<IPolicyConfig>(ClsidPolicyConfig);
			bool flag = true;
			for (int i = 0; i < 3; i++)
			{
				flag &= policyConfig.SetDefaultEndpoint(id, i) == 0;
			}
			return flag;
		}, fallback: false);
	}

	private static IAudioEndpointVolume Endpoint(int flow)
	{
		if (En().GetDefaultAudioEndpoint(flow, 1, out var device) != 0)
		{
			return null;
		}
		Guid iid = typeof(IAudioEndpointVolume).GUID;
		if (device.Activate(ref iid, 23, IntPtr.Zero, out var o) != 0)
		{
			return null;
		}
		return (IAudioEndpointVolume)o;
	}

	public (float level, bool muted)? Read(bool input = false)
	{
		return Run("Read", delegate
		{
			IAudioEndpointVolume audioEndpointVolume = Endpoint(input ? 1 : 0);
			if (audioEndpointVolume == null)
			{
				return ((float, bool)?)null;
			}
			Check(audioEndpointVolume.GetMasterVolumeLevelScalar(out var level), "level");
			Check(audioEndpointVolume.GetMute(out var mute), "mute");
			return (level, mute);
		}, null);
	}

	public bool SetLevel(float level, bool input = false)
	{
		return Run("SetLevel", delegate
		{
			IAudioEndpointVolume audioEndpointVolume = Endpoint(input ? 1 : 0);
			if (audioEndpointVolume == null)
			{
				return false;
			}
			Guid ctx = Guid.Empty;
			Check(audioEndpointVolume.SetMasterVolumeLevelScalar(Math.Clamp(level, 0f, 1f), ref ctx), "set");
			return true;
		}, fallback: false);
	}

	public bool SetMute(bool mute, bool input = false)
	{
		return Run("SetMute", delegate
		{
			IAudioEndpointVolume audioEndpointVolume = Endpoint(input ? 1 : 0);
			if (audioEndpointVolume == null)
			{
				return false;
			}
			Guid ctx = Guid.Empty;
			Check(audioEndpointVolume.SetMute(mute, ref ctx), "mute");
			return true;
		}, fallback: false);
	}

	public void ToggleMute(bool input = false)
	{
		(float, bool)? tuple = Read(input);
		if (tuple.HasValue)
		{
			SetMute(!tuple.GetValueOrDefault().Item2, input);
		}
	}
}
