using System;
using System.IO;

namespace KutiDock.Mac.Core;

internal static class Log
{
	private const long MaxBytes = 1048576L;

	private static readonly object Gate = new object();

	public static void Error(Exception ex, string? context = null)
	{
		Write($"ERROR {context}: {ex}");
	}

	public static void Info(string message)
	{
		Write("INFO  " + message);
	}

	private static void Write(string line)
	{
		try
		{
			lock (Gate)
			{
				Directory.CreateDirectory(DockConfig.Folder);
				string text = Path.Combine(DockConfig.Folder, "log.txt");
				FileInfo fileInfo = new FileInfo(text);
				if (fileInfo.Exists && fileInfo.Length > 1048576)
				{
					File.Move(text, Path.Combine(DockConfig.Folder, "log.old.txt"), overwrite: true);
				}
				File.AppendAllText(text, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {line}{Environment.NewLine}");
			}
		}
		catch
		{
		}
	}
}
