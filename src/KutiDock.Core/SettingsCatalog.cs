namespace KutiDock.Core;

/// <summary>
/// 1.7.0: Ayarlar sonuçları. Başlat araması Ayarlar sayfalarını Windows'un iç "tüm ayarlar" kataloğundan (SystemSettings'in
/// AllSystemSettings_*.xml'i ve eş anlamlılar dizini) alır; bu katalogun herkese açık bir arama API'si yoktur ve sayfa
/// kimliklerini ms-settings adreslerine eşleyen bir tablo vermez. Bu yüzden belgelenmiş ms-settings: adreslerinin tamamı
/// (Windows 11) Türkçe adları ve eş anlamlı anahtar sözcükleriyle burada tutulur; ad ya da anahtar sözcükle eşleşir.
/// </summary>
public static class SettingsCatalog
{
    public sealed record Entry(string Name, string Uri, string Keywords = "");

    public static readonly Entry[] All =
    {
        // Sistem
        new("Ekran", "ms-settings:display", "çözünürlük parlaklık ölçek yönlendirme monitör ekranlar hdr gece ışığı"),
        new("Gece ışığı", "ms-settings:nightlight", "mavi ışık renk sıcaklığı"),
        new("HDR", "ms-settings:display-advancedcolor", "otomatik hdr renk"),
        new("Grafik", "ms-settings:display-advancedgraphics", "ekran kartı gpu oyun donanım hızlandırmalı"),
        new("Ses", "ms-settings:sound", "hoparlör mikrofon ses düzeyi cihaz çıkış giriş"),
        new("Ses karıştırıcı", "ms-settings:apps-volume", "uygulama ses düzeyi"),
        new("Bildirimler", "ms-settings:notifications", "uyarı rahatsız etmeyin odak"),
        new("Odak", "ms-settings:quiethours", "rahatsız etmeyin sessiz saatler odak oturumu"),
        new("Güç ve pil", "ms-settings:powersleep", "uyku ekran zaman aşımı pil tasarrufu güç modu"),
        new("Pil", "ms-settings:batterysaver", "pil tasarrufu şarj"),
        new("Depolama", "ms-settings:storagesense", "disk alan temizlik depolama algısı"),
        new("Depolama alanları", "ms-settings:storagespaces", "disk havuz"),
        new("Yakındaki paylaşım", "ms-settings:crossdevice", "paylaş airdrop"),
        new("Çoklu görev", "ms-settings:multitasking", "pencere sığdırma masaüstleri alt+tab ekle"),
        new("Pano", "ms-settings:clipboard", "kopyala yapıştır geçmiş"),
        new("Uzak Masaüstü", "ms-settings:remotedesktop", "rdp uzaktan bağlantı"),
        new("Sistem hakkında", "ms-settings:about", "bilgisayar adı işlemci ram sürüm windows sürümü özellikler cihaz belirtimleri"),
        new("Geliştiriciler için", "ms-settings:developers", "geliştirici modu"),
        // Bluetooth ve cihazlar
        new("Bluetooth ve cihazlar", "ms-settings:bluetooth", "cihaz ekle bluetooth eşleştir"),
        new("Yazıcılar ve tarayıcılar", "ms-settings:printers", "yazıcı tarayıcı yazdır"),
        new("Fare", "ms-settings:mousetouchpad", "imleç tıklama hızı kaydırma dokunmatik yüzey"),
        new("Dokunmatik yüzey", "ms-settings:devices-touchpad", "touchpad"),
        new("Yazma", "ms-settings:typing", "otomatik düzelt yazım denetimi"),
        new("Kalem ve Windows Ink", "ms-settings:pen", "kalem"),
        new("Otomatik Oynat", "ms-settings:autoplay", "usb disk"),
        new("USB", "ms-settings:usb", "usb bağlantı"),
        new("Kameralar", "ms-settings:camera", "web kamerası"),
        new("Telefon Bağlantısı", "ms-settings:mobile-devices", "telefon android iphone"),
        // Ağ ve İnternet
        new("Ağ ve İnternet", "ms-settings:network", "bağlantı internet durum"),
        new("Wi-Fi", "ms-settings:network-wifi", "wifi wi fi kablosuz ağ bağlan şifre internet"),
        new("Ethernet", "ms-settings:network-ethernet", "kablolu ağ"),
        new("VPN", "ms-settings:network-vpn", "sanal özel ağ"),
        new("Mobil etkin nokta", "ms-settings:network-mobilehotspot", "hotspot internet paylaş"),
        new("Uçak modu", "ms-settings:network-airplanemode", "radyo"),
        new("Ara sunucu", "ms-settings:network-proxy", "proxy"),
        new("Çevirmeli", "ms-settings:network-dialup", "dial-up"),
        new("Gelişmiş ağ ayarları", "ms-settings:network-advancedsettings", "adaptör dns ağ sıfırlama"),
        new("Veri kullanımı", "ms-settings:datausage", "ağ kullanım"),
        // Kişiselleştirme
        new("Kişiselleştirme", "ms-settings:personalization", "tema"),
        new("Arka plan", "ms-settings:personalization-background", "duvar kağıdı masaüstü resmi"),
        new("Renkler", "ms-settings:colors", "koyu mod açık mod vurgu rengi saydamlık"),
        new("Temalar", "ms-settings:themes", "tema masaüstü simgeleri imleç"),
        new("Kilit ekranı", "ms-settings:lockscreen", "kilit"),
        new("Başlat", "ms-settings:personalization-start", "başlat menüsü sabitlenmiş öneriler"),
        new("Görev çubuğu", "ms-settings:taskbar", "görev çubuğu davranışları simgeler ortalama"),
        new("Yazı tipleri", "ms-settings:fonts", "font"),
        new("Cihaz kullanımı", "ms-settings:deviceusage", "ipuçları"),
        // Uygulamalar
        new("Yüklü uygulamalar", "ms-settings:appsfeatures", "uygulamalar ve özellikler kaldır programlar"),
        new("Varsayılan uygulamalar", "ms-settings:defaultapps", "varsayılan tarayıcı dosya türü"),
        new("Başlangıç uygulamaları", "ms-settings:startupapps", "açılışta çalıştır otomatik başlat"),
        new("Çevrimdışı haritalar", "ms-settings:maps", "harita"),
        new("Web siteleri için uygulamalar", "ms-settings:appsforwebsites", "bağlantı"),
        new("Gelişmiş uygulama ayarları", "ms-settings:advanced-apps", "uygulama kaynağı"),
        new("İsteğe bağlı özellikler", "ms-settings:optionalfeatures", "özellik ekle"),
        // Hesaplar
        new("Hesaplar", "ms-settings:yourinfo", "bilgileriniz profil fotoğrafı microsoft hesabı"),
        new("Oturum açma seçenekleri", "ms-settings:signinoptions", "pin parola windows hello parmak izi güvenlik anahtarı"),
        new("E-posta ve hesaplar", "ms-settings:emailandaccounts", "hesap ekle"),
        new("Aile", "ms-settings:otherusers", "diğer kullanıcılar kullanıcı ekle"),
        new("Windows yedekleme", "ms-settings:backup", "yedek onedrive"),
        new("İş veya okul erişimi", "ms-settings:workplace", "kurumsal hesap"),
        // Zaman ve dil
        new("Tarih ve saat", "ms-settings:dateandtime", "saat dilimi otomatik saat senkron"),
        new("Dil ve bölge", "ms-settings:regionlanguage", "klavye dili bölge biçim görüntü dili"),
        new("Klavye", "ms-settings:keyboard", "kısayol yazma düzeni giriş yöntemi"),
        new("Konuşma", "ms-settings:speech", "ses tanıma"),
        // Oyun
        new("Oyun modu", "ms-settings:gaming-gamemode", "oyun performansı"),
        new("Xbox Game Bar", "ms-settings:gaming-gamebar", "oyun çubuğu kayıt"),
        new("Yakalamalar", "ms-settings:gaming-gamedvr", "ekran kaydı oyun klibi"),
        // Erişilebilirlik
        new("Erişilebilirlik", "ms-settings:easeofaccess", "kolay erişim"),
        new("Metin boyutu", "ms-settings:easeofaccess-display", "yazı büyüt okunaklı"),
        new("Büyüteç", "ms-settings:easeofaccess-magnifier", "yakınlaştır"),
        new("Renk filtreleri", "ms-settings:easeofaccess-colorfilter", "renk körlüğü gri tonlama"),
        new("Yüksek karşıtlık", "ms-settings:easeofaccess-highcontrast", "kontrast"),
        new("Seslendirici", "ms-settings:easeofaccess-narrator", "ekran okuyucu"),
        new("Altyazılar", "ms-settings:easeofaccess-closedcaptioning", "alt yazı"),
        // Gizlilik ve güvenlik
        new("Gizlilik ve güvenlik", "ms-settings:privacy", "izinler"),
        new("Konum", "ms-settings:privacy-location", "gizlilik gps"),
        new("Mikrofon izni", "ms-settings:privacy-microphone", "gizlilik ses kayıt"),
        new("Kamera izni", "ms-settings:privacy-webcam", "gizlilik kamera"),
        new("Windows Güvenliği", "windowsdefender:", "virüs koruması güvenlik duvarı defender antivirüs"),
        new("Cihaz şifrelemesi", "ms-settings:deviceencryption", "bitlocker"),
        // Windows Update
        new("Windows Update", "ms-settings:windowsupdate", "güncelleştirme yükle denetle"),
        new("Güncelleştirme geçmişi", "ms-settings:windowsupdate-history", "yüklenen güncelleştirmeler"),
        new("Teslim iyileştirme", "ms-settings:delivery-optimization", "güncelleştirme bant genişliği"),
        new("Kurtarma", "ms-settings:recovery", "bu bilgisayarı sıfırla geri yükle"),
        new("Etkinleştirme", "ms-settings:activation", "lisans ürün anahtarı"),
        new("Sorun giderme", "ms-settings:troubleshoot", "sorun gider onar"),
    };

    /// <summary>Ad ya da anahtar sözcüklerle eşleşen sayfalar: adda eşleşme anahtar sözcükten üstün tutulur.</summary>
    public static List<Entry> Find(string query, int take)
    {
        if (string.IsNullOrWhiteSpace(query)) return new List<Entry>();
        return All.Select(e => (e, s: Math.Max(WinSearch.Score(e.Name, query) * 10, KeywordScore(e, query))))
            .Where(x => x.s > 0)
            .OrderByDescending(x => x.s).ThenBy(x => x.e.Name.Length)
            .GroupBy(x => x.e.Uri).Select(g => g.First())   // aynı adresli yinelenenler tek
            .Take(take).Select(x => x.e).ToList();
    }

    static int KeywordScore(Entry e, string q)
    {
        if (e.Keywords.Length == 0) return 0;
        var k = e.Keywords.ToLower(Format.Tr); var t = q.Trim().ToLower(Format.Tr);
        if (t.Length < 2) return 0;
        var words = k.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Contains(t)) return 300;               // tam anahtar sözcük
        if (words.Any(w => w.StartsWith(t))) return 200;  // anahtar sözcük başı
        return 0;
    }
}
