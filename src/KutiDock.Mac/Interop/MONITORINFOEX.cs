using System.Runtime.InteropServices;

namespace KutiDock.Mac.Interop;

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct MONITORINFOEX
{
	public int cbSize;

	public RECT rcMonitor;

	public RECT rcWork;

	public uint dwFlags;

	[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
	public string szDevice;
}
