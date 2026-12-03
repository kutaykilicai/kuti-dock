using System;
using System.Linq;

namespace KutiDock.Core;

public static class OptimizeRules
{
	private static readonly string[] ProtectedPrefixes = new string[38]
	{
		"marvel", "steam", "easyanticheat", "eac", "beservice", "battleye", "vgc", "vgtray", "faceit", "eaanticheat",
		"nvcontainer", "nvdisplay", "nvidia", "nvsphelper", "amdrsserv", "amdow", "radeonsoftware", "atiesrxx", "atieclxx", "igfx",
		"intelgraphics", "epicgameslauncher", "battle.net", "riotclient", "eadesktop", "ubisoftconnect", "gog", "audiodg", "csrss", "lsass",
		"smss", "wininit", "winlogon", "services", "system", "registry", "memcompression", "dwm"
	};

	private static readonly string[] GameFolders = new string[5] { "\\steamapps\\common\\", "\\epic games\\", "\\riot games\\", "\\xboxgames\\", "\\ubisoft game launcher\\games\\" };

	public static bool IsGame(string processName, string? path)
	{
		if (processName.StartsWith("marvel", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (path != null)
		{
			return GameFolders.Any((string f) => path.Contains(f, StringComparison.OrdinalIgnoreCase));
		}
		return false;
	}

	public static bool IsProtected(string processName, string? path)
	{
		if (!IsGame(processName, path))
		{
			return ProtectedPrefixes.Any((string p) => processName.StartsWith(p, StringComparison.OrdinalIgnoreCase));
		}
		return true;
	}
}
