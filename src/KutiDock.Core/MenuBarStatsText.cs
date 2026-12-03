using System;

namespace KutiDock.Core;

public static class MenuBarStatsText
{
	public static string FormatPill(int? cpuPercent, int? ramPercent)
	{
		object obj;
		if (cpuPercent.HasValue)
		{
			int valueOrDefault = cpuPercent.GetValueOrDefault();
			obj = $"%{Math.Clamp(valueOrDefault, 0, 100)}";
		}
		else
		{
			obj = "—";
		}
		string text = (string)obj;
		object obj2;
		if (ramPercent.HasValue)
		{
			int valueOrDefault2 = ramPercent.GetValueOrDefault();
			obj2 = $"%{Math.Clamp(valueOrDefault2, 0, 100)}";
		}
		else
		{
			obj2 = "—";
		}
		string text2 = (string)obj2;
		return "CPU " + text + " · RAM " + text2;
	}

	public static string FormatTooltip(int? cpuPercent, int? ramPercent, ulong ramUsedBytes, ulong ramTotalBytes)
	{
		object obj;
		if (cpuPercent.HasValue)
		{
			int valueOrDefault = cpuPercent.GetValueOrDefault();
			obj = $"%{Math.Clamp(valueOrDefault, 0, 100)}";
		}
		else
		{
			obj = "ölçülüyor";
		}
		string value = (string)obj;
		object obj2;
		if (ramPercent.HasValue)
		{
			int valueOrDefault2 = ramPercent.GetValueOrDefault();
			obj2 = $"%{Math.Clamp(valueOrDefault2, 0, 100)}";
		}
		else
		{
			obj2 = "—";
		}
		string value2 = (string)obj2;
		if (ramTotalBytes != 0)
		{
			double num = (double)ramUsedBytes / 1073741824.0;
			double num2 = (double)ramTotalBytes / 1073741824.0;
			return $"CPU: {value}\nRAM: {value2} ({num.ToString("0.0", Format.Tr)} / {num2.ToString("0.0", Format.Tr)} GB)\nGörev Yöneticisi için tıkla";
		}
		return $"CPU: {value}\nRAM: {value2}\nGörev Yöneticisi için tıkla";
	}
}
