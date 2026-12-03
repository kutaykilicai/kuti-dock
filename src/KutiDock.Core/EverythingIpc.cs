using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace KutiDock.Core;

public static class EverythingIpc
{
	public const string WindowClass = "EVERYTHING_TASKBAR_NOTIFICATION";

	public const string StartArgs = "-startup";

	public const string ExitArgs = "-exit";

	public const int CopyDataQueryW = 2;

	private const int ItemFolder = 1;

	private const int ItemDrive = 2;

	public const int CopyDataQuery2W = 18;

	public const uint RequestName = 1u;

	public const uint RequestPath = 2u;

	public const uint RequestSize = 16u;

	public const uint MatchCase = 1u;

	public const uint MatchWholeWord = 2u;

	public const uint MatchPath = 4u;

	public const uint Regex = 8u;

	public const uint MatchAccents = 16u;

	public const uint SortNameAscending = 1u;

	public const uint SortNameDescending = 2u;

	public const uint SortPathAscending = 3u;

	public const uint SortPathDescending = 4u;

	public const uint SortSizeAscending = 5u;

	public const uint SortSizeDescending = 6u;

	public const uint SortExtensionAscending = 7u;

	public const uint SortExtensionDescending = 8u;

	public const uint SortTypeNameAscending = 9u;

	public const uint SortTypeNameDescending = 10u;

	public const uint SortDateCreatedAscending = 11u;

	public const uint SortDateCreatedDescending = 12u;

	public const uint SortDateModifiedAscending = 13u;

	public const uint SortDateModifiedDescending = 14u;

	public const uint SortAttributesAscending = 15u;

	public const uint SortAttributesDescending = 16u;

	public const uint SortFileListFilenameAscending = 17u;

	public const uint SortFileListFilenameDescending = 18u;

	public const uint SortRunCountAscending = 19u;

	public const uint SortRunCountDescending = 20u;

	public const uint SortDateRecentlyChangedAscending = 21u;

	public const uint SortDateRecentlyChangedDescending = 22u;

	public const uint SortDateAccessedAscending = 23u;

	public const uint SortDateAccessedDescending = 24u;

	public const uint SortDateRunAscending = 25u;

	public const uint SortDateRunDescending = 26u;

	public static string? FindExe(Func<string, bool> exists, params string?[] programFilesDirs)
	{
		foreach (string text in programFilesDirs)
		{
			if (!string.IsNullOrEmpty(text))
			{
				string text2 = Path.Combine(text, "Everything", "Everything.exe");
				if (exists(text2))
				{
					return text2;
				}
			}
		}
		return null;
	}

	public static byte[] BuildQuery(uint replyHwnd, uint replyId, string search, int maxResults, uint flags = 0u)
	{
		byte[] bytes = Encoding.Unicode.GetBytes(search + "\0");
		byte[] array = new byte[20 + bytes.Length];
		BitConverter.GetBytes(replyHwnd).CopyTo(array, 0);
		BitConverter.GetBytes(replyId).CopyTo(array, 4);
		BitConverter.GetBytes(flags).CopyTo(array, 8);
		BitConverter.GetBytes(0u).CopyTo(array, 12);
		BitConverter.GetBytes((uint)maxResults).CopyTo(array, 16);
		bytes.CopyTo(array, 20);
		return array;
	}

	public static List<SearchHit> ParseList(byte[] data)
	{
		List<SearchHit> list = new List<SearchHit>();
		if (data.Length < 28)
		{
			return list;
		}
		uint num = BitConverter.ToUInt32(data, 20);
		for (uint num2 = 0u; num2 < num; num2++)
		{
			int num3 = (int)(28 + num2 * 12);
			if (num3 + 12 > data.Length)
			{
				break;
			}
			uint num4 = BitConverter.ToUInt32(data, num3);
			string text = Str(data, BitConverter.ToUInt32(data, num3 + 4));
			string text2 = Str(data, BitConverter.ToUInt32(data, num3 + 8));
			if (text != null && text2 != null)
			{
				list.Add(new SearchHit(text, text2, (num4 & 3) != 0));
			}
		}
		return list;
	}

	public static byte[] BuildQuery2(uint replyHwnd, uint replyId, string search, int maxResults, uint request, uint sort)
	{
		return BuildQuery2(replyHwnd, replyId, search, maxResults, request, sort, 0u);
	}

	public static byte[] BuildQuery2(uint replyHwnd, uint replyId, string search, int maxResults, uint request, uint sort, uint flags)
	{
		byte[] bytes = Encoding.Unicode.GetBytes(search + "\0");
		byte[] array = new byte[28 + bytes.Length];
		BitConverter.GetBytes(replyHwnd).CopyTo(array, 0);
		BitConverter.GetBytes(replyId).CopyTo(array, 4);
		BitConverter.GetBytes(flags).CopyTo(array, 8);
		BitConverter.GetBytes((uint)maxResults).CopyTo(array, 16);
		BitConverter.GetBytes(request).CopyTo(array, 20);
		BitConverter.GetBytes(sort).CopyTo(array, 24);
		bytes.CopyTo(array, 28);
		return array;
	}

	public static List<(string Name, string Folder, long Size, bool IsFolder)> ParseList2(byte[] d)
	{
		List<(string, string, long, bool)> list = new List<(string, string, long, bool)>();
		if (d.Length < 20)
		{
			return list;
		}
		uint num = BitConverter.ToUInt32(d, 4);
		uint num2 = BitConverter.ToUInt32(d, 12);
		for (uint num3 = 0u; num3 < num; num3++)
		{
			int num4 = (int)(20 + num3 * 8);
			if (num4 + 8 > d.Length)
			{
				break;
			}
			uint num5 = BitConverter.ToUInt32(d, num4);
			int p = (int)BitConverter.ToUInt32(d, num4 + 4);
			string item = "";
			string item2 = "";
			long item3 = -1L;
			try
			{
				if ((num2 & 1) != 0)
				{
					item = Text(d, ref p);
				}
				if ((num2 & 2) != 0)
				{
					item2 = Text(d, ref p);
				}
				if ((num2 & 0x10) != 0)
				{
					item3 = BitConverter.ToInt64(d, p);
					p += 8;
				}
			}
			catch (ArgumentException)
			{
				continue;
			}
			list.Add((item, item2, item3, (num5 & 3) != 0));
		}
		return list;
	}

	private static string Text(byte[] d, ref int p)
	{
		if (p < 0 || p + 4 > d.Length)
		{
			throw new ArgumentException("ofset");
		}
		int num = (int)BitConverter.ToUInt32(d, p);
		if (num < 0 || p + 4 + num * 2 > d.Length)
		{
			throw new ArgumentException("uzunluk");
		}
		string result = Encoding.Unicode.GetString(d, p + 4, num * 2);
		p += 4 + (num + 1) * 2;
		return result;
	}

	private static string? Str(byte[] d, uint offset)
	{
		if (offset >= d.Length)
		{
			return null;
		}
		int i;
		for (i = (int)offset; i + 1 < d.Length && (d[i] != 0 || d[i + 1] != 0); i += 2)
		{
		}
		return Encoding.Unicode.GetString(d, (int)offset, i - (int)offset);
	}
}
