using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace KutiDock.Core;

public sealed record AboutInfo(string Name, string? Version, string? Publisher, string? Description, string? ExePath, string? Aumid, int? Pid, bool Elevated)
{
	public IReadOnlyList<(string Label, string Value)> Lines()
	{
		List<(string, string)> l = new List<(string, string)>();
		Add("Sürüm", Version);
		Add("Yayıncı", Publisher);
		Add("Açıklama", Description);
		Add("Konum", ExePath);
		Add("Uygulama kimliği", Aumid);
		int? pid = Pid;
		if (pid.HasValue)
		{
			int valueOrDefault = pid.GetValueOrDefault();
			if (valueOrDefault > 0)
			{
				Add("Süreç", valueOrDefault.ToString(CultureInfo.InvariantCulture) + (Elevated ? " (yönetici)" : ""));
			}
		}
		return l;
		void Add(string label, string? v)
		{
			if (!string.IsNullOrWhiteSpace(v))
			{
				l.Add((label, v.Trim()));
			}
		}
	}

	public bool CanReveal(Func<string, bool> exists)
	{
		if (!string.IsNullOrWhiteSpace(ExePath))
		{
			return exists(ExePath);
		}
		return false;
	}

	public string? WhyNoLocation(Func<string, bool> exists)
	{
		if (!CanReveal(exists))
		{
			if (!Elevated)
			{
				if (!string.IsNullOrWhiteSpace(ExePath))
				{
					return "Dosya artık yerinde değil.";
				}
				return "Bu uygulamanın konumu Windows tarafından verilmiyor (korumalı ya da Mağaza uygulaması).";
			}
			return "Bu uygulama yönetici olarak çalışıyor; konumu okunamadı.";
		}
		return null;
	}

	public static string DisplayName(string? appName, string? exePath, string? windowTitle)
	{
		if (!string.IsNullOrWhiteSpace(appName))
		{
			return appName.Trim();
		}
		if (!string.IsNullOrWhiteSpace(exePath))
		{
			return Path.GetFileNameWithoutExtension(exePath);
		}
		if (!string.IsNullOrWhiteSpace(windowTitle))
		{
			return windowTitle.Trim();
		}
		return "Uygulama";
	}
}
