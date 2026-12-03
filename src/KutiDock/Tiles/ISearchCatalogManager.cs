using System;
using System.Runtime.InteropServices;

namespace KutiDock.Tiles;

[ComImport]
[Guid("AB310581-AC80-11D1-8DF3-00C04FB6EF50")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISearchCatalogManager
{
	[PreserveSig]
	int get_Name([MarshalAs(UnmanagedType.LPWStr)] out string s);

	[PreserveSig]
	int GetParameter(string n, out nint v);

	[PreserveSig]
	int SetParameter(string n, nint v);

	[PreserveSig]
	int GetCatalogStatus(out int a, out int b);

	[PreserveSig]
	int Reset();

	[PreserveSig]
	int Reindex();

	[PreserveSig]
	int ReindexMatchingURLs(string p, uint f);

	[PreserveSig]
	int ReindexSearchRoot(string p);

	[PreserveSig]
	int put_ConnectTimeout(uint t);

	[PreserveSig]
	int get_ConnectTimeout(out uint t);

	[PreserveSig]
	int put_DataTimeout(uint t);

	[PreserveSig]
	int get_DataTimeout(out uint t);

	[PreserveSig]
	int NumberOfItems(out int n);

	[PreserveSig]
	int NumberOfItemsToIndex(out int a, out int b, out int c);

	[PreserveSig]
	int URLBeingIndexed([MarshalAs(UnmanagedType.LPWStr)] out string s);

	[PreserveSig]
	int GetURLIndexingState(string u, out uint st);

	[PreserveSig]
	int GetPersistentItemsChangedSink(out nint p);

	[PreserveSig]
	int RegisterViewForNotification(string v, nint s, out uint c);

	[PreserveSig]
	int GetItemsChangedSink(nint site, ref Guid riid, out nint sink, out Guid g1, out Guid g2);

	[PreserveSig]
	int UnregisterViewForNotification(uint c);

	[PreserveSig]
	int SetExtensionClusion(string e, bool ex);

	[PreserveSig]
	int EnumerateExcludedExtensions(out nint e);

	[PreserveSig]
	int GetQueryHelper(out ISearchQueryHelper h);
}
