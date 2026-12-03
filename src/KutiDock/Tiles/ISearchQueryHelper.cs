using System.Runtime.InteropServices;

namespace KutiDock.Tiles;

[ComImport]
[Guid("AB310581-AC80-11D1-8DF3-00C04FB6EF63")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISearchQueryHelper
{
	[PreserveSig]
	int get_ConnectionString([MarshalAs(UnmanagedType.LPWStr)] out string s);

	[PreserveSig]
	int put_QueryContentLocale(uint l);

	[PreserveSig]
	int get_QueryContentLocale(out uint l);

	[PreserveSig]
	int put_QueryKeywordLocale(uint l);

	[PreserveSig]
	int get_QueryKeywordLocale(out uint l);

	[PreserveSig]
	int put_QueryTermExpansion(int e);

	[PreserveSig]
	int get_QueryTermExpansion(out int e);

	[PreserveSig]
	int put_QuerySyntax(int s);

	[PreserveSig]
	int get_QuerySyntax(out int s);

	[PreserveSig]
	int put_QueryContentProperties([MarshalAs(UnmanagedType.LPWStr)] string s);

	[PreserveSig]
	int get_QueryContentProperties([MarshalAs(UnmanagedType.LPWStr)] out string s);

	[PreserveSig]
	int put_QuerySelectColumns([MarshalAs(UnmanagedType.LPWStr)] string s);

	[PreserveSig]
	int get_QuerySelectColumns([MarshalAs(UnmanagedType.LPWStr)] out string s);

	[PreserveSig]
	int put_QueryWhereRestrictions([MarshalAs(UnmanagedType.LPWStr)] string s);

	[PreserveSig]
	int get_QueryWhereRestrictions([MarshalAs(UnmanagedType.LPWStr)] out string s);

	[PreserveSig]
	int put_QuerySorting([MarshalAs(UnmanagedType.LPWStr)] string s);

	[PreserveSig]
	int get_QuerySorting([MarshalAs(UnmanagedType.LPWStr)] out string s);

	[PreserveSig]
	int GenerateSQLFromUserQuery([MarshalAs(UnmanagedType.LPWStr)] string q, [MarshalAs(UnmanagedType.LPWStr)] out string sql);

	[PreserveSig]
	int WriteProperties(int itemID, uint n, nint keys, nint values, nint stats);

	[PreserveSig]
	int put_QueryMaxResults(int m);

	[PreserveSig]
	int get_QueryMaxResults(out int m);
}
