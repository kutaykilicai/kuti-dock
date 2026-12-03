using System;

namespace KutiDock.Core.Buds;

public static class BudsAudioPolicy
{
	public const int ENoInterface = -2147467262;

	public const int ENotImpl = -2147467263;

	public const int EFail = -2147467259;

	public static bool IsNoInterface(int hr)
	{
		return hr == -2147467262;
	}

	public static bool ShouldTryFilterTopology(int activateHr)
	{
		if (activateHr != -2147467262 && activateHr != -2147467263 && activateHr != -2147467259)
		{
			return activateHr != 0;
		}
		return true;
	}

	public static bool ShouldRadioDisconnect(bool anyKsSuccess, bool stillConnectedAfterWait)
	{
		return stillConnectedAfterWait;
	}

	public static byte[] AddressToRadioBuffer(ulong address)
	{
		byte[] array = new byte[8];
		for (int i = 0; i < 8; i++)
		{
			array[i] = (byte)((address >> 8 * i) & 0xFF);
		}
		return array;
	}

	public static ulong AddressFromRadioBuffer(byte[] buf)
	{
		if (buf == null || buf.Length < 6)
		{
			return 0uL;
		}
		ulong num = 0uL;
		int num2 = Math.Min(8, buf.Length);
		for (int i = 0; i < num2; i++)
		{
			num |= (ulong)buf[i] << 8 * i;
		}
		return num & 0xFFFFFFFFFFFFL;
	}

	public static string? FilterPathFromGlobalId(string? globalId)
	{
		if (string.IsNullOrWhiteSpace(globalId))
		{
			return null;
		}
		string text = globalId.Trim();
		int num = text.IndexOf("\\\\?\\", StringComparison.Ordinal);
		if (num < 0)
		{
			num = text.IndexOf("\\\\.\\", StringComparison.Ordinal);
		}
		if (num < 0)
		{
			return null;
		}
		string text2 = text;
		int num2 = num;
		text = text2.Substring(num2, text2.Length - num2);
		int num3 = IndexOfPinSuffix(text);
		if (num3 > 0)
		{
			text = text.Substring(0, num3);
		}
		text = text.TrimEnd('\\', '/');
		if (text.Length < 8)
		{
			return null;
		}
		return text;
	}

	private static int IndexOfPinSuffix(string s)
	{
		int num = -1;
		string[] array = new string[8] { "\\src\\", "/src/", "\\src/", "/src\\", "\\wave\\", "/wave/", "\\wave/", "/wave\\" };
		foreach (string value in array)
		{
			int num2 = s.IndexOf(value, StringComparison.OrdinalIgnoreCase);
			if (num2 >= 0 && (num < 0 || num2 < num))
			{
				num = num2;
			}
		}
		return num;
	}
}
