using System;
using System.Collections.Generic;
using System.Linq;

namespace KutiDock.Core;

public static class SettingsCatalog
{
	public sealed record Entry(string Name, string Uri, string Keywords = "");

	public static readonly Entry[] All = new Entry[87]
	{
		new Entry("Ekran", "ms-settings:display", "çözünürlük parlaklık ölçek yönlendirme monitör ekranlar hdr gece ışığı"),
		new Entry("Gece ışığı", "ms-settings:nightlight", "mavi ışık renk sıcaklığı"),
		new Entry("HDR ayarları", "ms-settings:display-hdr", "hdr yüksek dinamik aralık otomatik hdr renk ekran"),
		new Entry("Gelişmiş ekran", "ms-settings:display-advanced", "yenileme hızı hz hdr renk derinliği ekran monitör"),
		new Entry("Grafik ayarları", "ms-settings:display-advancedgraphics", "ekran kartı gpu oyun donanım hızlandırmalı hdr"),
		new Entry("Ses", "ms-settings:sound", "hoparlör mikrofon ses düzeyi cihaz çıkış giriş"),
		new Entry("Ses karıştırıcı", "ms-settings:apps-volume", "uygulama ses düzeyi"),
		new Entry("Bildirimler", "ms-settings:notifications", "uyarı rahatsız etmeyin odak"),
		new Entry("Odak", "ms-settings:quiethours", "rahatsız etmeyin sessiz saatler odak oturumu"),
		new Entry("Güç ve pil", "ms-settings:powersleep", "uyku ekran zaman aşımı pil tasarrufu güç modu"),
		new Entry("Pil", "ms-settings:batterysaver", "pil tasarrufu şarj"),
		new Entry("Depolama", "ms-settings:storagesense", "disk alan temizlik depolama algısı"),
		new Entry("Depolama alanları", "ms-settings:storagespaces", "disk havuz"),
		new Entry("Yakındaki paylaşım", "ms-settings:crossdevice", "paylaş airdrop"),
		new Entry("Çoklu görev", "ms-settings:multitasking", "pencere sığdırma masaüstleri alt+tab ekle"),
		new Entry("Pano", "ms-settings:clipboard", "kopyala yapıştır geçmiş"),
		new Entry("Uzak Masaüstü", "ms-settings:remotedesktop", "rdp uzaktan bağlantı"),
		new Entry("Sistem hakkında", "ms-settings:about", "bilgisayar adı işlemci ram sürüm windows sürümü özellikler cihaz belirtimleri"),
		new Entry("Geliştiriciler için", "ms-settings:developers", "geliştirici modu"),
		new Entry("Bluetooth ve cihazlar", "ms-settings:bluetooth", "cihaz ekle bluetooth eşleştir"),
		new Entry("Yazıcılar ve tarayıcılar", "ms-settings:printers", "yazıcı tarayıcı yazdır"),
		new Entry("Fare", "ms-settings:mousetouchpad", "imleç tıklama hızı kaydırma dokunmatik yüzey"),
		new Entry("Dokunmatik yüzey", "ms-settings:devices-touchpad", "touchpad"),
		new Entry("Yazma", "ms-settings:typing", "otomatik düzelt yazım denetimi"),
		new Entry("Kalem ve Windows Ink", "ms-settings:pen", "kalem"),
		new Entry("Otomatik Oynat", "ms-settings:autoplay", "usb disk"),
		new Entry("USB", "ms-settings:usb", "usb bağlantı"),
		new Entry("Kameralar", "ms-settings:camera", "web kamerası"),
		new Entry("Telefon Bağlantısı", "ms-settings:mobile-devices", "telefon android iphone"),
		new Entry("Ağ ve İnternet", "ms-settings:network", "bağlantı internet durum"),
		new Entry("Wi-Fi", "ms-settings:network-wifi", "wifi wi fi kablosuz ağ bağlan şifre internet"),
		new Entry("Ethernet", "ms-settings:network-ethernet", "kablolu ağ"),
		new Entry("VPN", "ms-settings:network-vpn", "sanal özel ağ"),
		new Entry("Mobil etkin nokta", "ms-settings:network-mobilehotspot", "hotspot internet paylaş"),
		new Entry("Uçak modu", "ms-settings:network-airplanemode", "radyo"),
		new Entry("Ara sunucu", "ms-settings:network-proxy", "proxy"),
		new Entry("Çevirmeli", "ms-settings:network-dialup", "dial-up"),
		new Entry("Gelişmiş ağ ayarları", "ms-settings:network-advancedsettings", "adaptör dns ağ sıfırlama"),
		new Entry("Veri kullanımı", "ms-settings:datausage", "ağ kullanım"),
		new Entry("Kişiselleştirme", "ms-settings:personalization", "tema"),
		new Entry("Arka plan", "ms-settings:personalization-background", "duvar kağıdı masaüstü resmi"),
		new Entry("Renkler", "ms-settings:colors", "koyu mod açık mod vurgu rengi saydamlık"),
		new Entry("Temalar", "ms-settings:themes", "tema masaüstü simgeleri imleç"),
		new Entry("Kilit ekranı", "ms-settings:lockscreen", "kilit"),
		new Entry("Başlat", "ms-settings:personalization-start", "başlat menüsü sabitlenmiş öneriler"),
		new Entry("Görev çubuğu", "ms-settings:taskbar", "görev çubuğu davranışları simgeler ortalama"),
		new Entry("Yazı tipleri", "ms-settings:fonts", "font"),
		new Entry("Cihaz kullanımı", "ms-settings:deviceusage", "ipuçları"),
		new Entry("Yüklü uygulamalar", "ms-settings:appsfeatures", "uygulamalar ve özellikler kaldır programlar"),
		new Entry("Varsayılan uygulamalar", "ms-settings:defaultapps", "varsayılan tarayıcı dosya türü"),
		new Entry("Başlangıç uygulamaları", "ms-settings:startupapps", "açılışta çalıştır otomatik başlat"),
		new Entry("Çevrimdışı haritalar", "ms-settings:maps", "harita"),
		new Entry("Web siteleri için uygulamalar", "ms-settings:appsforwebsites", "bağlantı"),
		new Entry("Gelişmiş uygulama ayarları", "ms-settings:advanced-apps", "uygulama kaynağı"),
		new Entry("İsteğe bağlı özellikler", "ms-settings:optionalfeatures", "özellik ekle"),
		new Entry("Hesaplar", "ms-settings:yourinfo", "bilgileriniz profil fotoğrafı microsoft hesabı"),
		new Entry("Oturum açma seçenekleri", "ms-settings:signinoptions", "pin parola windows hello parmak izi güvenlik anahtarı"),
		new Entry("E-posta ve hesaplar", "ms-settings:emailandaccounts", "hesap ekle"),
		new Entry("Aile", "ms-settings:otherusers", "diğer kullanıcılar kullanıcı ekle"),
		new Entry("Windows yedekleme", "ms-settings:backup", "yedek onedrive"),
		new Entry("İş veya okul erişimi", "ms-settings:workplace", "kurumsal hesap"),
		new Entry("Tarih ve saat", "ms-settings:dateandtime", "saat dilimi otomatik saat senkron"),
		new Entry("Dil ve bölge", "ms-settings:regionlanguage", "klavye dili bölge biçim görüntü dili"),
		new Entry("Klavye", "ms-settings:keyboard", "kısayol yazma düzeni giriş yöntemi"),
		new Entry("Konuşma", "ms-settings:speech", "ses tanıma"),
		new Entry("Oyun modu", "ms-settings:gaming-gamemode", "oyun performansı hdr"),
		new Entry("Xbox Game Bar", "ms-settings:gaming-gamebar", "oyun çubuğu kayıt"),
		new Entry("Yakalamalar", "ms-settings:gaming-gamedvr", "ekran kaydı oyun klibi"),
		new Entry("Erişilebilirlik", "ms-settings:easeofaccess", "kolay erişim"),
		new Entry("Metin boyutu", "ms-settings:easeofaccess-display", "yazı büyüt okunaklı"),
		new Entry("Büyüteç", "ms-settings:easeofaccess-magnifier", "yakınlaştır"),
		new Entry("Renk filtreleri", "ms-settings:easeofaccess-colorfilter", "renk körlüğü gri tonlama"),
		new Entry("Yüksek karşıtlık", "ms-settings:easeofaccess-highcontrast", "kontrast"),
		new Entry("Seslendirici", "ms-settings:easeofaccess-narrator", "ekran okuyucu"),
		new Entry("Altyazılar", "ms-settings:easeofaccess-closedcaptioning", "alt yazı"),
		new Entry("Gizlilik ve güvenlik", "ms-settings:privacy", "izinler"),
		new Entry("Konum", "ms-settings:privacy-location", "gizlilik gps"),
		new Entry("Mikrofon izni", "ms-settings:privacy-microphone", "gizlilik ses kayıt"),
		new Entry("Kamera izni", "ms-settings:privacy-webcam", "gizlilik kamera"),
		new Entry("Windows Güvenliği", "windowsdefender:", "virüs koruması güvenlik duvarı defender antivirüs"),
		new Entry("Cihaz şifrelemesi", "ms-settings:deviceencryption", "bitlocker"),
		new Entry("Windows Update", "ms-settings:windowsupdate", "güncelleştirme yükle denetle"),
		new Entry("Güncelleştirme geçmişi", "ms-settings:windowsupdate-history", "yüklenen güncelleştirmeler"),
		new Entry("Teslim iyileştirme", "ms-settings:delivery-optimization", "güncelleştirme bant genişliği"),
		new Entry("Kurtarma", "ms-settings:recovery", "bu bilgisayarı sıfırla geri yükle"),
		new Entry("Etkinleştirme", "ms-settings:activation", "lisans ürün anahtarı"),
		new Entry("Sorun giderme", "ms-settings:troubleshoot", "sorun gider onar")
	};

	public static List<Entry> Find(string query, int take)
	{
		if (string.IsNullOrWhiteSpace(query))
		{
			return new List<Entry>();
		}
		return (from x in (from e in All
				select (e: e, s: ScoreEntry(e, query)) into x
				where x.s > 0
				orderby x.s descending, x.e.Name.Length
				group x by x.e.Uri into g
				select g.First()).Take(take)
			select x.e).ToList();
	}

	public static int ScoreEntry(Entry e, string query)
	{
		if (string.IsNullOrWhiteSpace(query))
		{
			return 0;
		}
		int num = WinSearch.Score(e.Name, query);
		int num2 = num * 10;
		if (num > 0)
		{
			string text = WinSearch.Fold(e.Name.Trim());
			string text2 = WinSearch.Fold(query.Trim());
			if (text == text2)
			{
				num2 += 50;
			}
			else if (text.StartsWith(text2 + " ", StringComparison.Ordinal))
			{
				num2 += 50;
			}
		}
		return Math.Max(num2, KeywordScore(e, query));
	}

	private static int KeywordScore(Entry e, string q)
	{
		if (e.Keywords.Length == 0)
		{
			return 0;
		}
		string text = e.Keywords.ToLower(Format.Tr);
		string t = q.Trim().ToLower(Format.Tr);
		if (t.Length < 2)
		{
			return 0;
		}
		string[] source = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (source.Contains(t))
		{
			return 300;
		}
		if (source.Any((string w) => w.StartsWith(t)))
		{
			return 200;
		}
		return 0;
	}
}
