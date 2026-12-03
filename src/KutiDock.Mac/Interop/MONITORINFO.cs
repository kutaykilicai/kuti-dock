namespace KutiDock.Mac.Interop;

internal struct MONITORINFO
{
	public int cbSize;

	public RECT rcMonitor;

	public RECT rcWork;

	public uint dwFlags;
}
