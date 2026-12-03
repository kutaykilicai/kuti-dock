using System;
using System.Runtime.InteropServices;
using KutiDock.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class AudioControl
{
	private static Guid _context = Guid.Empty;

	private static T? With<T>(Func<IAudioEndpointVolume, T> action)
	{
		IMMDeviceEnumerator iMMDeviceEnumerator = null;
		IMMDevice device = null;
		object endpoint = null;
		try
		{
			iMMDeviceEnumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
			if (iMMDeviceEnumerator.GetDefaultAudioEndpoint(0, 1, out device) != 0)
			{
				return default(T);
			}
			Guid iid = typeof(IAudioEndpointVolume).GUID;
			if (device.Activate(ref iid, 23, IntPtr.Zero, out endpoint) != 0)
			{
				return default(T);
			}
			return action((IAudioEndpointVolume)endpoint);
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Audio control");
			return default(T);
		}
		finally
		{
			if (endpoint != null)
			{
				Marshal.ReleaseComObject(endpoint);
			}
			if (device != null)
			{
				Marshal.ReleaseComObject(device);
			}
			if (iMMDeviceEnumerator != null)
			{
				Marshal.ReleaseComObject(iMMDeviceEnumerator);
			}
		}
	}

	public static (double Level, bool Muted)? Read()
	{
		return With((Func<IAudioEndpointVolume, (double, bool)?>)delegate(IAudioEndpointVolume v)
		{
			if (v.GetMasterVolumeLevelScalar(out var level) != 0)
			{
				return ((double, bool)?)null;
			}
			v.GetMute(out var mute);
			return (level, mute);
		});
	}

	public static bool SetLevel(double level)
	{
		return With((IAudioEndpointVolume v) => v.SetMasterVolumeLevelScalar((float)Math.Clamp(level, 0.0, 1.0), ref _context) == 0);
	}

	public static double? Nudge(int wheelDelta)
	{
		return With(delegate(IAudioEndpointVolume v)
		{
			if (v.GetMasterVolumeLevelScalar(out var level) != 0)
			{
				return (double?)null;
			}
			double num = VolumeStep.Apply(level, wheelDelta);
			v.SetMasterVolumeLevelScalar((float)num, ref _context);
			if (wheelDelta > 0)
			{
				v.SetMute(mute: false, ref _context);
			}
			return num;
		});
	}

	public static bool? ToggleMute()
	{
		return With(delegate(IAudioEndpointVolume v)
		{
			if (v.GetMute(out var mute) != 0)
			{
				return (bool?)null;
			}
			v.SetMute(!mute, ref _context);
			return !mute;
		});
	}
}
