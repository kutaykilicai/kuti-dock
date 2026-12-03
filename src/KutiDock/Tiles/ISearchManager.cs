using System.Runtime.InteropServices;

namespace KutiDock.Tiles;

[ComImport]
[Guid("AB310581-AC80-11D1-8DF3-00C04FB6EF69")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISearchManager
{
	[PreserveSig]
	int GetIndexerVersionStr([MarshalAs(UnmanagedType.LPWStr)] out string s);

	[PreserveSig]
	int GetIndexerVersion(out uint a, out uint b);

	[PreserveSig]
	int GetParameter(string n, out nint v);

	[PreserveSig]
	int SetParameter(string n, nint v);

	[PreserveSig]
	int get_ProxyName([MarshalAs(UnmanagedType.LPWStr)] out string s);

	[PreserveSig]
	int get_BypassList([MarshalAs(UnmanagedType.LPWStr)] out string s);

	[PreserveSig]
	int SetProxy(int a, int b, string c, string d);

	[PreserveSig]
	int GetCatalog(string name, out ISearchCatalogManager c);
}
