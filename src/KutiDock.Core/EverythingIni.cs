using System;
using System.Globalization;
using System.IO;

namespace KutiDock.Core;

public static class EverythingIni
{
	public const int DefaultMaxResults = 50;

	public static string DefaultIniPath(string? appDataDir = null)
	{
		return Path.Combine(string.IsNullOrWhiteSpace(appDataDir) ? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) : appDataDir, "Everything", "Everything.ini");
	}

	public static EverythingIniSettings Parse(string? iniContent)
	{
		if (string.IsNullOrWhiteSpace(iniContent))
		{
			return EverythingIniSettings.Default;
		}
		string text = "Name";
		bool flag = true;
		bool matchPath = false;
		bool matchCase = false;
		bool matchWholeWord = false;
		bool matchDiacritics = false;
		string[] array = iniContent.Split(new string[2] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text2 = array[i].Trim();
			bool flag2 = text2.Length == 0;
			if (!flag2)
			{
				char c = text2[0];
				bool flag3 = ((c == '#' || c == ';' || c == '[') ? true : false);
				flag2 = flag3;
			}
			if (flag2)
			{
				continue;
			}
			int num = text2.IndexOf('=');
			if (num <= 0)
			{
				continue;
			}
			string text3 = text2.Substring(0, num).Trim();
			string text4 = text2;
			int num2 = num + 1;
			string text5 = text4.Substring(num2, text4.Length - num2).Trim();
			switch (text3.ToLowerInvariant())
			{
			case "sort":
				if (text5.Length > 0)
				{
					text = text5;
				}
				break;
			case "sort_ascending":
				flag = ParseBool(text5, defaultVal: true);
				break;
			case "match_path":
				matchPath = ParseBool(text5, defaultVal: false);
				break;
			case "match_case":
				matchCase = ParseBool(text5, defaultVal: false);
				break;
			case "match_whole_word":
				matchWholeWord = ParseBool(text5, defaultVal: false);
				break;
			case "match_diacritics":
				matchDiacritics = ParseBool(text5, defaultVal: false);
				break;
			}
		}
		uint sortIpcCode = MapSort(text, flag);
		return new EverythingIniSettings(text, flag, matchPath, matchCase, matchWholeWord, matchDiacritics, sortIpcCode);
	}

	public static uint MapSort(string? sort, bool ascending)
	{
		uint num = 1u;
		if (!string.IsNullOrWhiteSpace(sort))
		{
			string text = sort.Trim();
			if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				num = result switch
				{
					0 => 1u, 
					1 => 3u, 
					2 => 5u, 
					3 => 7u, 
					4 => 9u, 
					5 => 13u, 
					6 => 11u, 
					7 => 23u, 
					8 => 15u, 
					9 => 17u, 
					10 => 19u, 
					11 => 21u, 
					12 => 25u, 
					_ => 1u, 
				};
			}
			else
			{
				uint num2;
				switch (text.ToLowerInvariant().Replace(" ", "").Replace("_", "")
					.Replace("-", ""))
				{
				case "name":
					num2 = 1u;
					break;
				case "path":
					num2 = 3u;
					break;
				case "size":
					num2 = 5u;
					break;
				case "extension":
				case "ext":
					num2 = 7u;
					break;
				case "type":
				case "typename":
					num2 = 9u;
					break;
				case "created":
				case "datecreated":
					num2 = 11u;
					break;
				case "modified":
				case "datemodified":
					num2 = 13u;
					break;
				case "attributes":
					num2 = 15u;
					break;
				case "filelistfilename":
					num2 = 17u;
					break;
				case "runcount":
					num2 = 19u;
					break;
				case "daterecentlychanged":
					num2 = 21u;
					break;
				case "accessed":
				case "dateaccessed":
					num2 = 23u;
					break;
				case "daterun":
					num2 = 25u;
					break;
				default:
					num2 = 1u;
					break;
				}
				num = num2;
			}
		}
		if (!ascending)
		{
			return num + 1;
		}
		return num;
	}

	private static bool ParseBool(string val, bool defaultVal)
	{
		switch (val.ToLowerInvariant())
		{
		case "1":
		case "true":
		case "yes":
			return true;
		case "0":
		case "false":
		case "no":
			return false;
		default:
			return defaultVal;
		}
	}
}
