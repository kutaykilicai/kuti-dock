using System;
using System.Collections.Generic;
using System.Globalization;

namespace KutiDock.Mac.Core;

internal static class Loc
{
	private static bool _turkish = true;

	public static readonly string[] Languages = new string[3] { "", "en", "tr" };

	private static readonly Dictionary<string, string> Tr = new Dictionary<string, string>
	{
		["Open"] = "Aç",
		["Empty Recycle Bin"] = "Geri Dönüşüm Kutusunu Boşalt",
		["Recycle Bin"] = "Geri Dönüşüm Kutusu",
		["Show in File Explorer"] = "Dosya Gezgini'nde göster",
		["File Explorer"] = "Dosya Gezgini",
		["Remove from Dock"] = "Dock'tan kaldır",
		["Remove"] = "Kaldır",
		["Options"] = "Seçenekler",
		["Keep in Dock"] = "Dock'ta tut",
		["Open at Login"] = "Oturum açılınca aç",
		["Recent"] = "Son kullanılanlar",
		["New Window"] = "Yeni pencere",
		["New Window as Administrator"] = "Yönetici olarak yeni pencere",
		["Open as Administrator"] = "Yönetici olarak aç",
		["Show All Windows"] = "Tüm pencereleri göster",
		["Hide"] = "Gizle",
		["Quit"] = "Çık",
		["{0} Settings…"] = "{0} ayarları…",
		["Replace the Windows Taskbar"] = "Windows görev çubuğunun yerine geç",
		["Hide the Windows Taskbar"] = "Windows görev çubuğunu gizle",
		["Show the Windows Taskbar"] = "Windows görev çubuğunu göster",
		["Menu Bar"] = "Üst menü çubuğu",
		["Start with Windows"] = "Windows ile başlat",
		["Quit {0}"] = "{0}'tan çık",
		["Wi-Fi: signal {0}%"] = "Wi-Fi: sinyal %{0}",
		["Ethernet: connected"] = "Ethernet: bağlı",
		["No Internet connection"] = "İnternet bağlantısı yok",
		["No audio device"] = "Ses aygıtı yok",
		["Volume: muted"] = "Ses: kapalı",
		["Volume: {0}%"] = "Ses: %{0}",
		["Battery: {0}%"] = "Pil: %{0}",
		["Battery: {0}% (charging)"] = "Pil: %{0} (şarj oluyor)",
		["Battery"] = "Pil",
		["This folder is empty"] = "Bu klasör boş",
		["Open \"{0}\" in File Explorer"] = "\"{0}\" klasörünü Dosya Gezgini'nde aç",
		["Display {0} ({1} × {2})"] = "Ekran {0} ({1} × {2})",
		["Display {0} ({1} × {2}), primary"] = "Ekran {0} ({1} × {2}), birincil",
		["{0} Settings"] = "{0} ayarları",
		["Appearance"] = "Görünüm",
		["Icon size"] = "Simge boyutu",
		["Magnify icons under the pointer"] = "İmlecin altındaki simgeleri büyüt",
		["Magnified size"] = "Büyütülmüş boyut",
		["Genie effect when minimizing and restoring"] = "Küçültürken ve geri açarken Genie efekti",
		["Position"] = "Konum",
		["Position on screen"] = "Ekrandaki konum",
		["Bottom"] = "Alt",
		["Left"] = "Sol",
		["Right"] = "Sağ",
		["Hide automatically"] = "Otomatik gizle",
		["Dock display"] = "Dock'un ekranı",
		["Primary"] = "Birincil",
		["{0} (disconnected)"] = "{0} (bağlı değil)",
		["Follow the pointer to the bottom edge of another display"] = "İmleç başka bir ekranın alt kenarına itilince oraya geç",
		["System"] = "Sistem",
		["Replace the Windows taskbar"] = "Windows görev çubuğunun yerine geç",
		["Menu bar on top"] = "Üstte menü çubuğu",
		["Menu bar on every display"] = "Her ekranda menü çubuğu",
		["Win+1 … Win+9 open the Dock's apps"] = "Win+1 … Win+9 Dock'taki uygulamaları açar",
		["Show or hide the Windows taskbar: {0}"] = "Windows görev çubuğunu göster/gizle: {0}",
		["Language"] = "Dil",
		["Same as Windows"] = "Windows ile aynı",
		["English"] = "English",
		["Türkçe"] = "Türkçe",
		["Folder stack"] = "Klasör yığını",
		["Grid"] = "Izgara",
		["Fan"] = "Yelpaze",
		["List"] = "Liste"
	};

	public static void Init(string? setting)
	{
		_turkish = !(string.IsNullOrEmpty(setting) ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName : setting).Equals("en", StringComparison.OrdinalIgnoreCase);
	}

	public static string T(string english)
	{
		if (!_turkish || !Tr.TryGetValue(english, out string value))
		{
			return english;
		}
		return value;
	}

	public static string T(string english, params object[] args)
	{
		return string.Format(CultureInfo.CurrentCulture, T(english), args);
	}
}
