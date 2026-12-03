using System;
using System.Collections.Generic;
using System.IO;

namespace KutiDock.Core;

public static class DataMigration
{
	public static readonly string[] Files = new string[3] { "ayarlar.json", "cursor-oturum.bin", "gorev-cubugu.json" };

	public static List<string> Run(string oldDir, string newDir)
	{
		List<string> list = new List<string>();
		if (!Directory.Exists(oldDir))
		{
			return list;
		}
		Directory.CreateDirectory(newDir);
		string[] files = Files;
		foreach (string text in files)
		{
			string text2 = Path.Combine(oldDir, text);
			string text3 = Path.Combine(newDir, text);
			if (File.Exists(text2) && !File.Exists(text3))
			{
				try
				{
					File.Copy(text2, text3);
					list.Add(text);
				}
				catch (IOException)
				{
				}
				catch (UnauthorizedAccessException)
				{
				}
			}
		}
		return list;
	}
}
