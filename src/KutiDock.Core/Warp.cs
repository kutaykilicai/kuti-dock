using System;

namespace KutiDock.Core;

public static class Warp
{
	public static bool ShouldLaunchGui(bool connect, bool guiRunning)
	{
		return false;
	}

	public static WarpState Parse(string? output)
	{
		if (string.IsNullOrWhiteSpace(output))
		{
			return WarpState.Unknown;
		}
		string[] array = output.Split('\n');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.StartsWith("Status update:", StringComparison.OrdinalIgnoreCase))
			{
				string text2 = text;
				int length = "Status update:".Length;
				string text3 = text2.Substring(length, text2.Length - length).Trim();
				if (text3.StartsWith("Connected", StringComparison.OrdinalIgnoreCase))
				{
					return WarpState.Connected;
				}
				if (text3.StartsWith("Connecting", StringComparison.OrdinalIgnoreCase))
				{
					return WarpState.Connecting;
				}
				if (text3.StartsWith("Disconnected", StringComparison.OrdinalIgnoreCase))
				{
					return WarpState.Disconnected;
				}
			}
		}
		return WarpState.Unknown;
	}

	public static string Label(WarpState s)
	{
		return s switch
		{
			WarpState.Connected => "Bağlı", 
			WarpState.Connecting => "Bağlanıyor…", 
			WarpState.Disconnected => "Bağlı değil", 
			WarpState.NotInstalled => "Kurulu değil", 
			_ => "Bilinmiyor", 
		};
	}
}
