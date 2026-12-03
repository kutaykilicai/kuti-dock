using System;
using System.Runtime.InteropServices;

namespace KutiDock.Mac.Interop;

[ComImport]
[Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IShellItem2
{
	void BindToHandler(nint pbc, ref Guid bhid, ref Guid riid, out nint ppv);

	void GetParent(out IShellItem ppsi);

	void GetDisplayName(uint sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);

	void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);

	void Compare(IShellItem psi, uint hint, out int piOrder);

	[PreserveSig]
	int GetPropertyStore(int flags, ref Guid riid, out nint ppv);

	[PreserveSig]
	int GetPropertyStoreWithCreateObject(int flags, nint punkCreateObject, ref Guid riid, out nint ppv);

	[PreserveSig]
	int GetPropertyStoreForKeys(nint rgKeys, uint cKeys, int flags, ref Guid riid, out nint ppv);

	[PreserveSig]
	int GetPropertyDescriptionList(ref PROPERTYKEY keyType, ref Guid riid, out nint ppv);

	[PreserveSig]
	int Update(nint pbc);

	[PreserveSig]
	int GetProperty(ref PROPERTYKEY key, nint ppropvar);

	[PreserveSig]
	int GetCLSID(ref PROPERTYKEY key, out Guid pclsid);

	[PreserveSig]
	int GetFileTime(ref PROPERTYKEY key, out long pft);

	[PreserveSig]
	int GetInt32(ref PROPERTYKEY key, out int pi);

	[PreserveSig]
	int GetString(ref PROPERTYKEY key, [MarshalAs(UnmanagedType.LPWStr)] out string? ppsz);
}
