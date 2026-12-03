using System;
using System.Text;

namespace KutiDock.Core;

public static class MonitorBrightnessPolicy
{
	public const int ThrottleIntervalMs = 150;

	public static int ToPercent(uint current, uint min, uint max)
	{
		if (max <= min)
		{
			return Math.Clamp((int)current, 0, 100);
		}
		return Math.Clamp((int)Math.Round((double)(Math.Clamp(current, min, max) - min) / (double)(max - min) * 100.0), 0, 100);
	}

	public static uint FromPercent(int percent, uint min, uint max)
	{
		int num = Math.Clamp(percent, 0, 100);
		if (max <= min)
		{
			return min;
		}
		return min + (uint)Math.Round((double)(max - min) * ((double)num / 100.0));
	}

	public static int ClampPercent(int percent)
	{
		return Math.Clamp(percent, 0, 100);
	}

	public static bool ShouldSend(long nowMs, long lastSentMs, bool isFinal)
	{
		if (isFinal)
		{
			return true;
		}
		if (lastSentMs == long.MinValue)
		{
			return true;
		}
		if (nowMs < lastSentMs)
		{
			return false;
		}
		return nowMs - lastSentMs >= 150;
	}

	public static string DecodeWmiUserFriendlyName(ushort[]? codes)
	{
		if (codes == null || codes.Length == 0)
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder(codes.Length);
		foreach (ushort num in codes)
		{
			if (num == 0)
			{
				break;
			}
			stringBuilder.Append((char)num);
		}
		return stringBuilder.ToString().Trim();
	}

	public static bool IsGenericMonitorName(string? name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return true;
		}
		string text = name.Trim();
		if (!text.Equals("Generic PnP Monitor", StringComparison.OrdinalIgnoreCase) && !text.Equals("Genel PnP Monitör", StringComparison.OrdinalIgnoreCase) && !text.Equals("Generic Non-PnP Monitor", StringComparison.OrdinalIgnoreCase) && !text.Equals("Genel PnP Olmayan Monitör", StringComparison.OrdinalIgnoreCase) && !text.Equals("Default Monitor", StringComparison.OrdinalIgnoreCase))
		{
			return text.Equals("Varsayılan Monitör", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static string ChooseDisplayName(string? physicalDesc, string? wmiFriendly, string fallbackDevice, int index)
	{
		if (!IsGenericMonitorName(wmiFriendly))
		{
			return wmiFriendly.Trim();
		}
		if (!IsGenericMonitorName(physicalDesc))
		{
			return physicalDesc.Trim();
		}
		if (!string.IsNullOrWhiteSpace(fallbackDevice))
		{
			string text = fallbackDevice.Replace("\\\\.\\", "", StringComparison.Ordinal).Trim();
			if (text.Length > 0)
			{
				return $"Monitör {index + 1} ({text})";
			}
		}
		return $"Monitör {index + 1}";
	}

	public static string ExtractPnpInstanceKey(string? id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return "";
		}
		string text = id.Trim();
		if (text.StartsWith("\\\\?\\", StringComparison.Ordinal))
		{
			string text2 = text;
			text = text2.Substring(4, text2.Length - 4);
		}
		text = text.Replace('#', '\\');
		int num = text.IndexOf('{');
		if (num > 0)
		{
			text = text.Substring(0, num);
		}
		text = text.TrimEnd('\\');
		if (text.EndsWith("_0", StringComparison.Ordinal) || text.EndsWith("_1", StringComparison.Ordinal))
		{
			string text2 = text;
			text = text2.Substring(0, text2.Length - 2);
		}
		string[] array = text.Split('\\', StringSplitOptions.RemoveEmptyEntries);
		if (array.Length >= 3 && array[0].Equals("DISPLAY", StringComparison.OrdinalIgnoreCase))
		{
			return ("DISPLAY\\" + array[1] + "\\" + array[2]).ToUpperInvariant();
		}
		if (array.Length >= 2 && array[0].Equals("DISPLAY", StringComparison.OrdinalIgnoreCase))
		{
			return ("DISPLAY\\" + array[1]).ToUpperInvariant();
		}
		return text.ToUpperInvariant();
	}

	public static bool MatchWmiInstance(string? deviceInterfaceId, string? wmiInstanceName)
	{
		string text = ExtractPnpInstanceKey(deviceInterfaceId);
		string text2 = ExtractPnpInstanceKey(wmiInstanceName);
		if (text.Length == 0 || text2.Length == 0)
		{
			return false;
		}
		if (!string.Equals(text, text2, StringComparison.OrdinalIgnoreCase) && !text.StartsWith(text2, StringComparison.OrdinalIgnoreCase))
		{
			return text2.StartsWith(text, StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}
}
