// Gravitone kaynak kodu (https://github.com/lupanostefano/Gravitone), Copyright (c) 2026 Stefano Lupano, MIT Lisansı.
// Kuti Dock için uyarlandı (ad, veri klasörü, Türkçe arayüz, Kuti widget entegrasyonu). Lisans: LICENSE-Gravitone.txt
using KutiDock.Core;
using Microsoft.Win32;

namespace KutiDock.Mac.Core;

internal static class Theme
{
    /// <summary>Follows the Windows colour mode (SystemUsesLightTheme, fallback AppsUseLightTheme).</summary>
    public static bool IsDark { get; private set; } = true;

    /// <summary>Windows Personalize\EnableTransparency ayarı (kapalıysa opak yedek).</summary>
    public static bool TransparencyEnabled { get; private set; } = true;

    public static void Refresh()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            IsDark = MenuBarGlass.DarkFromPersonalize(key?.GetValue("SystemUsesLightTheme"), key?.GetValue("AppsUseLightTheme"));
            TransparencyEnabled = MenuBarGlass.TransparencyFromPersonalize(key?.GetValue("EnableTransparency"));
        }
        catch (Exception)
        {
            IsDark = true;
            TransparencyEnabled = true;
        }
    }
}
