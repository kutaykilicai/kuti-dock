using System.Runtime.InteropServices;

namespace KutiDock.Mac.Interop;

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct PHYSICAL_MONITOR
{
	public nint hPhysicalMonitor;

	[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
	public string szPhysicalMonitorDescription;
}
