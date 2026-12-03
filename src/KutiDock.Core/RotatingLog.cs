using System;
using System.IO;

namespace KutiDock.Core;

public static class RotatingLog
{
	public const long MaxBytes = 1048576L;

	public static void Append(string path, string text, long maxBytes = 1048576L)
	{
		try
		{
			FileInfo fileInfo = new FileInfo(path);
			if (fileInfo.Exists && fileInfo.Length >= maxBytes)
			{
				File.Move(path, path + ".1", overwrite: true);
			}
		}
		catch (Exception)
		{
		}
		File.AppendAllText(path, text);
	}
}
