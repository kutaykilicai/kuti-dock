namespace KutiDock.Mac.Interop;

internal struct APPBARDATA
{
	public int cbSize;

	public nint hWnd;

	public uint uCallbackMessage;

	public uint uEdge;

	public RECT rc;

	public nint lParam;
}
