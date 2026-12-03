using System;
using System.Globalization;

namespace KutiDock.Core.Buds;

public static class BudsAddress
{
	public static string Format(ulong address)
	{
		if (address >> 48 != 0L)
		{
			throw new ArgumentOutOfRangeException("address", "Bluetooth adresi 48 bit olmalıdır.");
		}
		Span<char> span = stackalloc char[17];
		int num = 0;
		for (int num2 = 40; num2 >= 0; num2 -= 8)
		{
			byte b = (byte)((address >> num2) & 0xFF);
			span[num++] = "0123456789ABCDEF"[b >> 4];
			span[num++] = "0123456789ABCDEF"[b & 0xF];
			if (num2 > 0)
			{
				span[num++] = ':';
			}
		}
		return new string(span);
	}

	public static string FormatCompact(ulong address)
	{
		if (address >> 48 != 0L)
		{
			throw new ArgumentOutOfRangeException("address", "Bluetooth adresi 48 bit olmalıdır.");
		}
		return address.ToString("X12", CultureInfo.InvariantCulture);
	}

	public static bool TryParse(string? text, out ulong address)
	{
		address = 0uL;
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		string text2 = text.Trim();
		if (text2.Length == 17)
		{
			char c = text2[2];
			if (c != ':' && c != '-')
			{
				return false;
			}
			ulong num = 0uL;
			for (int i = 0; i < 6; i++)
			{
				int num2 = i * 3;
				if (i > 0 && text2[num2 - 1] != c)
				{
					return false;
				}
				if (!TryHexByte(text2[num2], text2[num2 + 1], out var value))
				{
					return false;
				}
				num = (num << 8) | value;
			}
			address = num;
			return true;
		}
		if (text2.Length == 12)
		{
			ulong num3 = 0uL;
			for (int j = 0; j < 6; j++)
			{
				if (!TryHexByte(text2[j * 2], text2[j * 2 + 1], out var value2))
				{
					return false;
				}
				num3 = (num3 << 8) | value2;
			}
			address = num3;
			return true;
		}
		return false;
	}

	public static ulong Parse(string text)
	{
		if (!TryParse(text, out var address))
		{
			throw new FormatException("Geçersiz Bluetooth adresi: '" + text + "'");
		}
		return address;
	}

	private static bool TryHexByte(char hi, char lo, out byte value)
	{
		value = 0;
		int num = HexNibble(hi);
		int num2 = HexNibble(lo);
		if (num < 0 || num2 < 0)
		{
			return false;
		}
		value = (byte)((num << 4) | num2);
		return true;
	}

	private static int HexNibble(char c)
	{
		switch (c)
		{
		case '0':
		case '1':
		case '2':
		case '3':
		case '4':
		case '5':
		case '6':
		case '7':
		case '8':
		case '9':
			return c - 48;
		case 'a':
		case 'b':
		case 'c':
		case 'd':
		case 'e':
		case 'f':
			return c - 97 + 10;
		case 'A':
		case 'B':
		case 'C':
		case 'D':
		case 'E':
		case 'F':
			return c - 65 + 10;
		default:
			return -1;
		}
	}
}
