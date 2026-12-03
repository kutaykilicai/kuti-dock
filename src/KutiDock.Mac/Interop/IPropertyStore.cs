using System.Runtime.InteropServices;

namespace KutiDock.Mac.Interop;

[ComImport]
[Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPropertyStore
{
	[PreserveSig]
	int GetCount(out uint count);

	[PreserveSig]
	int GetAt(uint index, out PROPERTYKEY key);

	[PreserveSig]
	int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);

	[PreserveSig]
	int SetValue(ref PROPERTYKEY key, ref PROPVARIANT value);

	[PreserveSig]
	int Commit();
}
