using System;
using System.Globalization;

namespace KutiDock.Core;

public static class Format
{
	public static readonly CultureInfo Tr = new CultureInfo("tr-TR");

	public static string Duration(TimeSpan t)
	{
		if (t < TimeSpan.Zero)
		{
			t = TimeSpan.Zero;
		}
		if (t.TotalMinutes < 1.0)
		{
			return "<1dk";
		}
		if (!(t.TotalHours < 1.0))
		{
			if (t.TotalDays < 1.0)
			{
				if (t.Minutes == 0)
				{
					return $"{(int)t.TotalHours}s";
				}
				return $"{(int)t.TotalHours}s {t.Minutes}dk";
			}
			if (t.Hours == 0)
			{
				return $"{(int)t.TotalDays}g";
			}
			return $"{(int)t.TotalDays}g {t.Hours}s";
		}
		return $"{(int)t.TotalMinutes}dk";
	}

	public static string Rate(double bytesPerSec)
	{
		if (bytesPerSec < 0.0)
		{
			bytesPerSec = 0.0;
		}
		if (bytesPerSec < 1024.0)
		{
			return $"{bytesPerSec:0} B/s";
		}
		if (bytesPerSec < 1048576.0)
		{
			return (bytesPerSec / 1024.0).ToString("0", Tr) + " KB/s";
		}
		if (bytesPerSec < 1073741824.0)
		{
			return (bytesPerSec / 1024.0 / 1024.0).ToString("0.0", Tr) + " MB/s";
		}
		return (bytesPerSec / 1024.0 / 1024.0 / 1024.0).ToString("0.00", Tr) + " GB/s";
	}

	public static string Bytes(long b)
	{
		double num = b;
		string[] array = new string[5] { "B", "KB", "MB", "GB", "TB" };
		int num2 = 0;
		while (num >= 1024.0 && num2 < array.Length - 1)
		{
			num /= 1024.0;
			num2++;
		}
		return ((num2 >= 3 && num < 10.0) ? num.ToString("0.0", Tr) : num.ToString("0", Tr)) + " " + array[num2];
	}

	public static double Clamp01(double v)
	{
		if (!(v < 0.0))
		{
			if (!(v > 1.0))
			{
				return v;
			}
			return 1.0;
		}
		return 0.0;
	}

	public static double CpuPercent(ulong idle0, ulong kernel0, ulong user0, ulong idle1, ulong kernel1, ulong user1)
	{
		ulong val = idle1 - idle0;
		ulong num = kernel1 - kernel0 + (user1 - user0);
		if (num == 0L)
		{
			return 0.0;
		}
		return Math.Round(100.0 * (double)(num - Math.Min(val, num)) / (double)num, 1);
	}
}
