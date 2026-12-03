using System;
using System.Collections.Generic;

namespace KutiDock.Core;

public sealed class AlertEngine
{
	private readonly HashSet<string> _fired = new HashSet<string>();

	private readonly List<Alert> _held = new List<Alert>();

	public static bool InQuietHours(Settings s, DateTimeOffset now)
	{
		if (!s.QuietHoursEnabled || s.QuietStartHour == s.QuietEndHour)
		{
			return false;
		}
		int hour = now.ToLocalTime().Hour;
		if (s.QuietStartHour >= s.QuietEndHour)
		{
			if (hour < s.QuietStartHour)
			{
				return hour < s.QuietEndHour;
			}
			return true;
		}
		if (hour >= s.QuietStartHour)
		{
			return hour < s.QuietEndHour;
		}
		return false;
	}

	public List<Alert> Evaluate(Settings s, AlertInput i)
	{
		List<Alert> list = new List<Alert>();
		if (s.AlertAiLimit)
		{
			Limit(list, "Grok Bot", i.GrokBot, s, i.Now);
			Limit(list, "Cursor", i.Cursor, s, i.Now);
		}
		if (s.AlertBattery)
		{
			int? batteryPercent = i.BatteryPercent;
			if (batteryPercent.HasValue)
			{
				int valueOrDefault = batteryPercent.GetValueOrDefault();
				if (!i.Charging && valueOrDefault <= s.BatteryAlertPercent)
				{
					Fire(list, new Alert($"bat:{i.Now.ToLocalTime():yyyyMMdd}:{s.BatteryAlertPercent}", "Pil azaldı", $"%{valueOrDefault} kaldı, şarja tak"));
				}
			}
		}
		if (InQuietHours(s, i.Now))
		{
			_held.AddRange(list);
			return new List<Alert>();
		}
		List<Alert> list2 = new List<Alert>(_held);
		_held.Clear();
		list2.AddRange(list);
		return list2;
	}

	private void Limit(List<Alert> into, string name, ManualLimit? l, Settings s, DateTimeOffset now)
	{
		double? num = l?.Percent;
		if (!num.HasValue)
		{
			return;
		}
		double valueOrDefault = num.GetValueOrDefault();
		if (valueOrDefault < (double)s.AiAlertPercent)
		{
			return;
		}
		DateTimeOffset? resetsAt = l.ResetsAt;
		if (resetsAt.HasValue)
		{
			DateTimeOffset valueOrDefault2 = resetsAt.GetValueOrDefault();
			if (valueOrDefault2 <= now)
			{
				return;
			}
		}
		string key = $"lim:{name}:{l.ResetsAt?.ToUnixTimeSeconds()}:{s.AiAlertPercent}";
		resetsAt = l.ResetsAt;
		object obj;
		if (resetsAt.HasValue)
		{
			DateTimeOffset valueOrDefault3 = resetsAt.GetValueOrDefault();
			obj = Format.Duration(valueOrDefault3 - now) + " sonra sıfırlanıyor";
		}
		else
		{
			obj = "Sıfırlanma zamanı girilmemiş";
		}
		string body = (string)obj;
		Fire(into, new Alert(key, $"{name} limiti %{valueOrDefault:0}", body));
	}

	private void Fire(List<Alert> into, Alert a)
	{
		if (_fired.Add(a.Key))
		{
			into.Add(a);
		}
	}
}
