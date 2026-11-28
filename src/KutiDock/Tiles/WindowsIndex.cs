using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace KutiDock.Tiles
{
    // 1.7.0: Windows Search dizini, Başlat'ın kullandığı kaynağın aynısı. ISearchQueryHelper.GenerateSQLFromUserQuery,
    // Gezgin ve Başlat'ın kullanıcı yazdığını SQL'e çevirme yoludur (ad/anahtar sözcük tam eşleşme, kelime başı, içerik; Rank sıralı).
    // Arayüz tanımları belgelenmiş searchapi.h'dandır (Kasa'da doğrulandı).

    [ComImport, Guid("AB310581-AC80-11D1-8DF3-00C04FB6EF63"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ISearchQueryHelper
    {
        [PreserveSig] int get_ConnectionString([MarshalAs(UnmanagedType.LPWStr)] out string s);
        [PreserveSig] int put_QueryContentLocale(uint l); [PreserveSig] int get_QueryContentLocale(out uint l);
        [PreserveSig] int put_QueryKeywordLocale(uint l); [PreserveSig] int get_QueryKeywordLocale(out uint l);
        [PreserveSig] int put_QueryTermExpansion(int e); [PreserveSig] int get_QueryTermExpansion(out int e);
        [PreserveSig] int put_QuerySyntax(int s); [PreserveSig] int get_QuerySyntax(out int s);
        [PreserveSig] int put_QueryContentProperties([MarshalAs(UnmanagedType.LPWStr)] string s); [PreserveSig] int get_QueryContentProperties([MarshalAs(UnmanagedType.LPWStr)] out string s);
        [PreserveSig] int put_QuerySelectColumns([MarshalAs(UnmanagedType.LPWStr)] string s); [PreserveSig] int get_QuerySelectColumns([MarshalAs(UnmanagedType.LPWStr)] out string s);
        [PreserveSig] int put_QueryWhereRestrictions([MarshalAs(UnmanagedType.LPWStr)] string s); [PreserveSig] int get_QueryWhereRestrictions([MarshalAs(UnmanagedType.LPWStr)] out string s);
        [PreserveSig] int put_QuerySorting([MarshalAs(UnmanagedType.LPWStr)] string s); [PreserveSig] int get_QuerySorting([MarshalAs(UnmanagedType.LPWStr)] out string s);
        [PreserveSig] int GenerateSQLFromUserQuery([MarshalAs(UnmanagedType.LPWStr)] string q, [MarshalAs(UnmanagedType.LPWStr)] out string sql);
        [PreserveSig] int WriteProperties(int itemID, uint n, IntPtr keys, IntPtr values, IntPtr stats);
        [PreserveSig] int put_QueryMaxResults(int m); [PreserveSig] int get_QueryMaxResults(out int m);
    }

    [ComImport, Guid("AB310581-AC80-11D1-8DF3-00C04FB6EF50"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ISearchCatalogManager
    {
        [PreserveSig] int get_Name([MarshalAs(UnmanagedType.LPWStr)] out string s);
        [PreserveSig] int GetParameter(string n, out IntPtr v); [PreserveSig] int SetParameter(string n, IntPtr v);
        [PreserveSig] int GetCatalogStatus(out int a, out int b); [PreserveSig] int Reset(); [PreserveSig] int Reindex();
        [PreserveSig] int ReindexMatchingURLs(string p, uint f); [PreserveSig] int ReindexSearchRoot(string p);
        [PreserveSig] int put_ConnectTimeout(uint t); [PreserveSig] int get_ConnectTimeout(out uint t);
        [PreserveSig] int put_DataTimeout(uint t); [PreserveSig] int get_DataTimeout(out uint t);
        [PreserveSig] int NumberOfItems(out int n); [PreserveSig] int NumberOfItemsToIndex(out int a, out int b, out int c);
        [PreserveSig] int URLBeingIndexed([MarshalAs(UnmanagedType.LPWStr)] out string s); [PreserveSig] int GetURLIndexingState(string u, out uint st);
        [PreserveSig] int GetPersistentItemsChangedSink(out IntPtr p); [PreserveSig] int RegisterViewForNotification(string v, IntPtr s, out uint c);
        [PreserveSig] int GetItemsChangedSink(IntPtr site, ref Guid riid, out IntPtr sink, out Guid g1, out Guid g2); [PreserveSig] int UnregisterViewForNotification(uint c);
        [PreserveSig] int SetExtensionClusion(string e, bool ex); [PreserveSig] int EnumerateExcludedExtensions(out IntPtr e);
        [PreserveSig] int GetQueryHelper(out ISearchQueryHelper h);
    }

    [ComImport, Guid("AB310581-AC80-11D1-8DF3-00C04FB6EF69"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ISearchManager
    {
        [PreserveSig] int GetIndexerVersionStr([MarshalAs(UnmanagedType.LPWStr)] out string s);
        [PreserveSig] int GetIndexerVersion(out uint a, out uint b);
        [PreserveSig] int GetParameter(string n, out IntPtr v); [PreserveSig] int SetParameter(string n, IntPtr v);
        [PreserveSig] int get_ProxyName([MarshalAs(UnmanagedType.LPWStr)] out string s); [PreserveSig] int get_BypassList([MarshalAs(UnmanagedType.LPWStr)] out string s);
        [PreserveSig] int SetProxy(int a, int b, string c, string d);
        [PreserveSig] int GetCatalog(string name, out ISearchCatalogManager c);
    }

    /// <summary>Windows Search dizinine Başlat'ın kullanıcı sorgusuyla soru sorar. Hata olursa (dizin kapalı) istisna atar; çağıran eskiye döner.</summary>
    internal static class WindowsIndex
    {
        const string SearchManagerClsid = "7D096C5F-AC08-4F1F-BEB7-5C22C517CE39";

        /// <summary>Kullanıcının yazdığı için üretilen SQL (tanı çıktısı ve testler için).</summary>
        public static string Sql(string userQuery, int max, out string connection)
        {
            ISearchManager manager = null; ISearchCatalogManager catalog = null; ISearchQueryHelper helper = null;
            try
            {
                manager = (ISearchManager)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(SearchManagerClsid)));
                int hr = manager.GetCatalog("SystemIndex", out catalog);
                if (hr != 0) throw new COMException("GetCatalog", hr);
                hr = catalog.GetQueryHelper(out helper);
                if (hr != 0) throw new COMException("GetQueryHelper", hr);
                helper.put_QueryMaxResults(max);
                // 1.6.28: yol için System.ItemUrl (gerçek dosya yolu). System.ItemPathDisplay Türkçe Windows'ta yerelleştirilmiş görünüm adıdır
                // ("C:\Kullanıcılar\Kutay\Masaüstü\…"): öyle bir yol diskte yok, kullanıcı-klasörü süzgeci hepsini eler ve açılmazdı.
                helper.put_QuerySelectColumns("System.ItemUrl, System.ItemNameDisplay, System.ItemType, System.Search.Rank");
                // yalnızca dosya sistemi öğeleri (e-posta, kişi vb. değil): dock'ta açılabilen sonuçlar
                helper.put_QueryWhereRestrictions("AND System.ItemUrl LIKE 'file:%'");
                helper.put_QuerySorting("System.Search.Rank DESC");
                hr = helper.get_ConnectionString(out connection);
                if (hr != 0 || string.IsNullOrEmpty(connection)) connection = "Provider=Search.CollatorDSO;Extended Properties='Application=Windows';";
                hr = helper.GenerateSQLFromUserQuery(userQuery, out var sql);
                if (hr != 0 || string.IsNullOrEmpty(sql)) throw new COMException("GenerateSQLFromUserQuery", hr);
                return sql;
            }
            finally
            {
                if (helper != null) Marshal.ReleaseComObject(helper);
                if (catalog != null) Marshal.ReleaseComObject(catalog);
                if (manager != null) Marshal.ReleaseComObject(manager);
            }
        }

        /// <summary>(tam yol, ad) çiftleri, Başlat'ın sıralamasında (Rank azalan).</summary>
        public static List<(string Path, string Name)> Files(string userQuery, int max)
        {
            var sql = Sql(userQuery, max, out var connection);
            var list = new List<(string, string)>();
            using var c = new System.Data.OleDb.OleDbConnection(connection);
            c.Open();
            using var cmd = new System.Data.OleDb.OleDbCommand(sql, c);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var url = r.IsDBNull(0) ? null : r.GetValue(0) as string;
                var name = r.IsDBNull(1) ? null : r.GetValue(1) as string;
                var path = KutiDock.Core.StartSearch.ToFilePath(url);
                if (!string.IsNullOrEmpty(path)) list.Add((path, string.IsNullOrEmpty(name) ? System.IO.Path.GetFileName(path) : name));
            }
            return list;
        }
    }
}
