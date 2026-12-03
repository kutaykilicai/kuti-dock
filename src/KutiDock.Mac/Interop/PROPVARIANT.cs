using System.Runtime.InteropServices;

namespace KutiDock.Mac.Interop;

[StructLayout(LayoutKind.Explicit, Size = 24)]
internal struct PROPVARIANT
{
	[FieldOffset(0)]
	public ushort vt;

	[FieldOffset(8)]
	public nint p;
}
