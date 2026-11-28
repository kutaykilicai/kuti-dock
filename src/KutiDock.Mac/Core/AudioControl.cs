// Kuti Dock 1.7.0 (özgün kod, MIT © 2026 Kutay Kılıç): varsayılan çıkış aygıtının ses düzeyini ve sessiz durumunu ayarlar.
using System.Runtime.InteropServices;
using KutiDock.Mac.Interop;
using static KutiDock.Mac.Interop.NativeMethods;

namespace KutiDock.Mac.Core;

/// <summary>Çubuktaki ses simgesi: tekerlekle ses, orta tıkla sessize al; panelde kaydırıcı. Core Audio (belgelenmiş COM).</summary>
internal static class AudioControl
{
    static Guid _context = Guid.Empty;

    static T? With<T>(Func<IAudioEndpointVolume, T> action)
    {
        IMMDeviceEnumerator? enumerator = null; IMMDevice? device = null; object? endpoint = null;
        try
        {
            enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            if (enumerator.GetDefaultAudioEndpoint(eRender, eMultimedia, out device) != 0) return default;
            var iid = typeof(IAudioEndpointVolume).GUID;
            if (device.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out endpoint) != 0) return default;
            return action((IAudioEndpointVolume)endpoint);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Audio control");
            return default;
        }
        finally
        {
            if (endpoint is not null) Marshal.ReleaseComObject(endpoint);
            if (device is not null) Marshal.ReleaseComObject(device);
            if (enumerator is not null) Marshal.ReleaseComObject(enumerator);
        }
    }

    /// <summary>(düzey 0..1, sessiz) ya da çıkış aygıtı yoksa null.</summary>
    public static (double Level, bool Muted)? Read() => With(v =>
    {
        if (v.GetMasterVolumeLevelScalar(out float level) != 0) return ((double, bool)?)null;
        v.GetMute(out bool muted);
        return (level, muted);
    });

    public static bool SetLevel(double level) => With(v => v.SetMasterVolumeLevelScalar((float)Math.Clamp(level, 0, 1), ref _context) == 0);

    /// <summary>Fare tekerleği: bir çentik %2 (<see cref="KutiDock.Core.VolumeStep"/>); ses açılırken sessiz kalkar.</summary>
    public static double? Nudge(int wheelDelta) => With(v =>
    {
        if (v.GetMasterVolumeLevelScalar(out float level) != 0) return (double?)null;
        double next = KutiDock.Core.VolumeStep.Apply(level, wheelDelta);
        v.SetMasterVolumeLevelScalar((float)next, ref _context);
        if (wheelDelta > 0) v.SetMute(false, ref _context);
        return next;
    });

    public static bool? ToggleMute() => With(v =>
    {
        if (v.GetMute(out bool muted) != 0) return (bool?)null;
        v.SetMute(!muted, ref _context);
        return !muted;
    });
}
