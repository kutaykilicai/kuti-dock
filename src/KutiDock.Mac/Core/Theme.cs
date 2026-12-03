using System;
using KutiDock.Core;
using Microsoft.Win32;

namespace KutiDock.Mac.Core;

internal static class Theme
{
	public static bool IsDark { get; private set; } = true;

	public static bool TransparencyEnabled { get; private set; } = true;

	public static void Refresh()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
			IsDark = MenuBarGlass.DarkFromPersonalize(registryKey?.GetValue("SystemUsesLightTheme"), registryKey?.GetValue("AppsUseLightTheme"));
			TransparencyEnabled = MenuBarGlass.TransparencyFromPersonalize(registryKey?.GetValue("EnableTransparency"));
		}
		catch (Exception)
		{
			IsDark = true;
			TransparencyEnabled = true;
		}
	}
}
