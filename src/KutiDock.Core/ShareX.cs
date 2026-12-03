using System;
using System.Collections.Generic;
using System.Linq;

namespace KutiDock.Core;

public static class ShareX
{
	public static string Args(ShareXCapture c)
	{
		return c switch
		{
			ShareXCapture.Pencere => "-ActiveWindow", 
			ShareXCapture.TamEkran => "-PrintScreen", 
			ShareXCapture.SonBolge => "-LastRegion", 
			ShareXCapture.Monitor => "-ActiveMonitor", 
			_ => "-RectangleRegion", 
		};
	}

	public static string? Find(string? configured, IEnumerable<string> candidates, Func<string, bool> exists)
	{
		if (!string.IsNullOrWhiteSpace(configured) && exists(configured.Trim('"', ' ')))
		{
			return configured.Trim('"', ' ');
		}
		return candidates.FirstOrDefault((string c) => !string.IsNullOrEmpty(c) && exists(c));
	}
}
