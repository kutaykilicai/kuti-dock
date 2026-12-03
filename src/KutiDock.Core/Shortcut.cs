using System.Collections.Generic;

namespace KutiDock.Core;

public static class Shortcut
{
	public static ushort[]? VirtualKeys(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		List<ushort> list = new List<ushort>();
		string[] array = text.Split('+');
		for (int i = 0; i < array.Length; i++)
		{
			string text2 = array[i].Trim().ToUpperInvariant();
			ushort num;
			switch (text2)
			{
			case "CTRL":
			case "CONTROL":
				num = 17;
				break;
			case "SHIFT":
				num = 16;
				break;
			case "ALT":
				num = 18;
				break;
			case "WIN":
				num = 91;
				break;
			case "PLUS":
				num = 187;
				break;
			case "MINUS":
				num = 189;
				break;
			case "LEFT":
				num = 37;
				break;
			case "UP":
				num = 38;
				break;
			case "RIGHT":
				num = 39;
				break;
			case "DOWN":
				num = 40;
				break;
			case "ESC":
				num = 27;
				break;
			case "ENTER":
				num = 13;
				break;
			case "TAB":
				num = 9;
				break;
			case "DEL":
			case "DELETE":
				num = 46;
				break;
			case "SPACE":
				num = 32;
				break;
			default:
			{
				string text3 = text2;
				if (text3.Length == 1 && (char.IsAsciiLetterUpper(text3[0]) || char.IsAsciiDigit(text3[0])))
				{
					num = text3[0];
					break;
				}
				string text4 = text2;
				int length = text4.Length;
				bool flag = (uint)(length - 2) <= 1u;
				if (flag && text4[0] == 'F')
				{
					string text5 = text4;
					if (int.TryParse(text5.Substring(1, text5.Length - 1), out var result) && result >= 1 && result <= 24)
					{
						num = (ushort)(112 + result - 1);
						break;
					}
				}
				num = 0;
				break;
			}
			}
			ushort num2 = num;
			if (num2 == 0)
			{
				return null;
			}
			list.Add(num2);
		}
		if (list.Count != 0)
		{
			return list.ToArray();
		}
		return null;
	}

	public static bool Extended(ushort vk)
	{
		if ((uint)(vk - 37) <= 3u || vk == 46 || vk == 91)
		{
			return true;
		}
		return false;
	}
}
