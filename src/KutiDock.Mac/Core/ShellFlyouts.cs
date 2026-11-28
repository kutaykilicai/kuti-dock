// Gravitone kaynak kodu (https://github.com/lupanostefano/Gravitone), Copyright (c) 2026 Stefano Lupano, MIT Lisansı.
// Kuti Dock için uyarlandı (ad, veri klasörü, Türkçe arayüz, Kuti widget entegrasyonu). Lisans: LICENSE-Gravitone.txt
using static KutiDock.Mac.Interop.NativeMethods;

namespace KutiDock.Mac.Core;

/// <summary>The Windows 11 flyouts the menu bar opens, through their own keyboard shortcuts.</summary>
internal static class ShellFlyouts
{
    const byte VK_A = 0x41, VK_N = 0x4E;

    /// <summary>Quick Settings: Wi-Fi, volume, battery (Win+A).</summary>
    public static void QuickSettings() => PressKeys(VK_LWIN, VK_A);

    /// <summary>Notifications and calendar (Win+N).</summary>
    public static void NotificationCenter() => PressKeys(VK_LWIN, VK_N);

    static void PressKeys(params byte[] keys)
    {
        foreach (var key in keys) keybd_event(key, 0, 0, UIntPtr.Zero);
        for (int i = keys.Length - 1; i >= 0; i--) keybd_event(keys[i], 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }
}

/// <summary>
/// 1.7.0: Windows görev çubuğunda olup dock'ta olmayan özellikler, Windows'un kendi kısayollarıyla açılır
/// (kendi kopyamızı yazmak yerine aynı akış: Görev Görünümü, Masaüstünü göster, Pencere/Widget/Arama paneli, ekran alıntısı).
/// </summary>
internal static class TaskbarFeatures
{
    const byte VK_TAB = 0x09, VK_D = 0x44, VK_W = 0x57, VK_S = 0x53, VK_I = 0x49, VK_SPACE = 0x20, VK_SHIFT = 0x10;

    /// <summary>Görev Görünümü: açık pencereler ve sanal masaüstleri (Win+Tab).</summary>
    public static void TaskView() => Press(VK_LWIN, VK_TAB);

    /// <summary>Masaüstünü göster / geri getir (Win+D).</summary>
    public static void ShowDesktop() => Press(VK_LWIN, VK_D);

    /// <summary>Widget'lar paneli (Win+W).</summary>
    public static void Widgets() => Press(VK_LWIN, VK_W);

    /// <summary>Windows araması (Win+S).</summary>
    public static void Search() => Press(VK_LWIN, VK_S);

    /// <summary>Ekran alıntısı aracı (Win+Shift+S).</summary>
    public static void Snip() => Press(VK_LWIN, VK_SHIFT, VK_S);

    /// <summary>Windows Ayarları (Win+I).</summary>
    public static void Settings() => Press(VK_LWIN, VK_I);

    /// <summary>Giriş dilini/klavye düzenini değiştir (Win+Boşluk), görev çubuğundaki dil düğmesi gibi.</summary>
    public static void NextInputLanguage() => Press(VK_LWIN, VK_SPACE);

    static void Press(params byte[] keys)
    {
        foreach (var key in keys) keybd_event(key, 0, 0, UIntPtr.Zero);
        for (int i = keys.Length - 1; i >= 0; i--) keybd_event(keys[i], 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }
}
