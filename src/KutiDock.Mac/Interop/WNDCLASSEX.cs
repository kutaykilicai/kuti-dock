using System.Runtime.InteropServices;

namespace KutiDock.Mac.Interop;

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct WNDCLASSEX
{
	public int cbSize;

	public uint style;

	public nint lpfnWndProc;

	public int cbClsExtra;

	public int cbWndExtra;

	public nint hInstance;

	public nint hIcon;

	public nint hCursor;

	public nint hbrBackground;

	public string? lpszMenuName;

	public string lpszClassName;

	public nint hIconSm;
}
