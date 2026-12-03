using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal static class WindowsIndex
{
	private const string SearchManagerClsid = "7D096C5F-AC08-4F1F-BEB7-5C22C517CE39";

	public static string Sql(string userQuery, int max, out string connection)
	{
		return DocumentSql(userQuery, max, out connection);
	}

	public static string DocumentSql(string userQuery, int max, out string connection, bool filterKind = true)
	{
		ISearchManager searchManager = null;
		ISearchCatalogManager c = null;
		ISearchQueryHelper h = null;
		try
		{
			searchManager = (ISearchManager)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("7D096C5F-AC08-4F1F-BEB7-5C22C517CE39")));
			int catalog = searchManager.GetCatalog("SystemIndex", out c);
			if (catalog != 0)
			{
				throw new COMException("GetCatalog", catalog);
			}
			catalog = c.GetQueryHelper(out h);
			if (catalog != 0)
			{
				throw new COMException("GetQueryHelper", catalog);
			}
			h.put_QueryMaxResults(max);
			h.put_QuerySelectColumns("System.ItemUrl, System.ItemNameDisplay, System.Kind, System.Search.Rank, System.DateModified");
			string text = "AND System.ItemUrl LIKE 'file:%'";
			if (filterKind)
			{
				text += " AND (System.Kind = 'document' OR System.Kind = 'picture' OR System.Kind = 'music' OR System.Kind = 'video' OR System.Kind = 'folder')";
			}
			h.put_QueryWhereRestrictions(text);
			h.put_QuerySorting("System.Search.Rank DESC, System.DateModified DESC");
			if (h.get_ConnectionString(out connection) != 0 || string.IsNullOrEmpty(connection))
			{
				connection = "Provider=Search.CollatorDSO;Extended Properties='Application=Windows';";
			}
			catalog = h.GenerateSQLFromUserQuery(userQuery, out var sql);
			if (catalog != 0 || string.IsNullOrEmpty(sql))
			{
				throw new COMException("GenerateSQLFromUserQuery", catalog);
			}
			return sql;
		}
		finally
		{
			if (h != null)
			{
				Marshal.ReleaseComObject(h);
			}
			if (c != null)
			{
				Marshal.ReleaseComObject(c);
			}
			if (searchManager != null)
			{
				Marshal.ReleaseComObject(searchManager);
			}
		}
	}

	public static List<IndexedDocument> Documents(string userQuery, int max)
	{
		try
		{
			string connection;
			return QueryDocuments(DocumentSql(userQuery, max, out connection), connection);
		}
		catch (Exception)
		{
			string connection2;
			return QueryDocuments(DocumentSql(userQuery, max, out connection2, filterKind: false), connection2);
		}
	}

	private static List<IndexedDocument> QueryDocuments(string sql, string connection)
	{
		List<IndexedDocument> list = new List<IndexedDocument>();
		using OleDbConnection oleDbConnection = new OleDbConnection(connection);
		oleDbConnection.Open();
		using OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDbConnection);
		using OleDbDataReader oleDbDataReader = oleDbCommand.ExecuteReader();
		while (oleDbDataReader.Read())
		{
			string urlOrPath = (oleDbDataReader.IsDBNull(0) ? null : (oleDbDataReader.GetValue(0) as string));
			string text = (oleDbDataReader.IsDBNull(1) ? null : (oleDbDataReader.GetValue(1) as string));
			string kind = ((oleDbDataReader.FieldCount > 2 && !oleDbDataReader.IsDBNull(2)) ? FormatKind(oleDbDataReader.GetValue(2)) : null);
			int rank = 0;
			if (oleDbDataReader.FieldCount > 3 && !oleDbDataReader.IsDBNull(3))
			{
				try
				{
					rank = Convert.ToInt32(oleDbDataReader.GetValue(3));
				}
				catch (Exception)
				{
				}
			}
			DateTime dateModifiedUtc = DateTime.MinValue;
			if (oleDbDataReader.FieldCount > 4 && !oleDbDataReader.IsDBNull(4))
			{
				try
				{
					DateTime dateTime = Convert.ToDateTime(oleDbDataReader.GetValue(4));
					dateModifiedUtc = ((dateTime.Kind == DateTimeKind.Utc) ? dateTime : dateTime.ToUniversalTime());
				}
				catch (Exception)
				{
				}
			}
			string text2 = StartSearch.ToFilePath(urlOrPath);
			if (!string.IsNullOrEmpty(text2))
			{
				string name = (string.IsNullOrEmpty(text) ? Path.GetFileName(text2) : text);
				list.Add(new IndexedDocument(text2, name, kind, rank, dateModifiedUtc));
			}
		}
		return list;
	}

	internal static string FormatKind(object raw)
	{
		if ((raw == null || raw is DBNull) ? true : false)
		{
			return null;
		}
		if (raw is string result)
		{
			return result;
		}
		if (raw is Array array)
		{
			List<string> list = new List<string>(array.Length);
			foreach (object item in array)
			{
				if (item != null)
				{
					list.Add(item.ToString());
				}
			}
			return string.Join(";", list);
		}
		return raw.ToString();
	}

	public static List<(string Path, string Name)> Files(string userQuery, int max)
	{
		return (from d in Documents(userQuery, max)
			select (Path: d.Path, Name: d.Name)).ToList();
	}
}
