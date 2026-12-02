# Galaxy Buds 3 Pro desteği (1.7.5)

Kuti Dock içindeki **Buds** kartı, Samsung Galaxy Buds 3 Pro (ve uyumlu Galaxy Buds modelleri) için tek tıkla ses bağlantısı ve açılır denetim paneli sunar.

## Özellikler
- **Dock kartı (`buds`)**: bağlantı noktası + `"Buds"` + durum (`Bağlı`, `Bağlı değil`, `Bağlanıyor…`, `Seçilmedi`, `Bulunamadı`) ve bilindiğinde `L xx · R xx` pil özeti.
  - Bağlı değilken sol tık: Bluetooth ses uç noktalarını bağlar (yönetici izni gerekmez).
  - Bağlıyken sol tık: Apple HIG uyumlu (sistem açık/koyu temasını izleyen) denetim panelini açar.
  - Aygıt seçili değilken sol tık: Ayarlar penceresini açar.
  - Sağ tık menüsü ve panel: **Bağlantıyı kes**.
- **Açılır panel (`BudsPanel`)**:
  - Sol / Sağ / Kutu pil yüzdeleri, renk eşikli ince çubuklar (yeşil `> %20`, turuncu `≤ %20`, kırmızı `≤ %10`, bilinmiyorsa `—`) ve kutuda/takılı bilgisi.
  - iOS tarzı segmentli ses denetimi: **Gürültü engelleme** (ANC), **Ortam sesi**, **Kapalı** ve Ayarlar'dan isteğe bağlı açılan **Uyarlanabilir (deneysel)**.
  - **Kulaklığı çaldır / Durdur** düğmesi (`Kulaktaysa çıkarın — ses yüksek` uyarısı ile).
  - **Bağlantıyı kes** düğmesi (denetim kanalı kapalıyken de çalışır).
- **Ayarlar > Galaxy Buds**: eşleştirilmiş Bluetooth aygıtları listesi (`Yenile` ile arka planda güncellenir) ve `Uyarlanabilir gürültü denetimi (deneysel)` anahtarı.

## Protokol notları
- İletişim Winsock RFCOMM (`AF_BTH = 32`, `BTHPROTO_RFCOMM = 3`, servis UUID `2e73a4ad-332d-41fc-90e2-16bef06523f2`) üzerinden yürütülür; WinRT bağımlılığı eklenmez.
- Çerçeve biçimi: `0xFD | header(2B LE) | msgId(1B) | payload(n) | CRC16-XMODEM(2B LE) | 0xDD` (polinom `0x1021`, başlangıç `0x0000`).
- Ses bağlantısı/kesme: Windows Core Audio (`IMMDeviceEnumerator` → `IDeviceTopology` → `IConnector.GetConnectedTo` → `IPart.Activate(IKsControl)` → `KSPROPSETID_BtAudio` one-shot reconnect/disconnect) kapsayıcı (`ContainerId`) altındaki tüm uç noktalara (A2DP + Hands-Free) gönderilir.

### Gerçek cihazda doğrulanacaklar listesi
Aşağıdaki sabitler ve alan düzenleri `src/KutiDock.Core/Buds/BudsMsg.cs` ve `BudsStatusParser.cs` içinde tek yerde tutulmuştur ve gerçek Galaxy Buds 3 Pro donanımıyla doğrulanmalıdır:
- `STATUS_UPDATED` (`0x60`) ve `EXTENDED_STATUS_UPDATED` (`0x61`) mesaj kimlikleri ve `[0..7]` bayt düzeni (pil L/R/Kutu, yerleşim nibble değerleri).
- `NOISE_CONTROLS_UPDATE` (`0x77`) ve `SET_NOISE_CONTROLS` (`0x78`) kimlikleri.
- Ses denetimi kipleri: `0 = Kapalı`, `1 = Gürültü engelleme`, `2 = Ortam sesi`, `3 = Uyarlanabilir` (özellikle `3` deneysel olarak işaretlidir).
- `FIND_MY_EARBUDS_START` (`0xA0`) ve `FIND_MY_EARBUDS_STOP` (`0xA1`) kimlikleri.
- SPP RFCOMM servis sınıfı UUID (`2e73a4ad-332d-41fc-90e2-16bef06523f2`) ve `EXTENDED_STATUS_UPDATED` sonrasında model/revizyon bağımlı ek baytlar.

## Lisans notu
- **Clean-room (sıfırdan) protokol uygulaması**: Bu özellik, GalaxyBudsClient (GPLv3) kaynak koduna bakılmadan, kod kopyalanmadan veya uyarlanmadan, yalnızca kamuya açık RFCOMM çerçeve notlarındaki temel gerçekler üzerinden bağımsız olarak yazılmıştır.
- **ToothTray yaklaşımı (BSD-2-Clause)**: Bluetooth ses bağlama/kesme için Windows Core Audio + `IKsControl` (`KSPROPSETID_BtAudio`) yaklaşımı kullanılmıştır; kod kopyalanmamış, Kuti Dock için sıfırdan COM interop yazılmıştır (ayrıntılar: `THIRD-PARTY-NOTICES.md`).

## Sorun giderme
- **"Resmi uygulama bağlı" görünüyor**: Samsung Galaxy Buds resmi masaüstü uygulaması arka planda açıkken SPP RFCOMM denetim kanalını tek başına tutar. Pil ve gürültü denetimi için resmi uygulamayı kapatın; Kuti Dock kanalı 30 saniyede bir otomatik olarak yeniden dener. Ses bağla/kes düğmesi bu sırada da çalışır.
- **Ses veya denetim kanalı bağlanmıyor (LE Audio)**: Windows 11 Bluetooth ayarlarında **LE Audio** açıksa kulaklık klasik A2DP/SPP yerine yalnızca LE Audio profiliyle bağlanabilir. Sorun yaşarsanız Windows *Ayarlar > Bluetooth ve cihazlar > Cihazlar* altından LE Audio'yu kapatıp kulaklığı yeniden bağlayın.
- **Aygıt "Bulunamadı" veya listede yok**: Kulaklığın Windows ile eşleştirilmiş olduğundan emin olun; Ayarlar > Galaxy Buds içinde **Yenile** düğmesine basıp doğru aygıtı seçin.

## 1.7.7 — bağlantıyı kesme

Kasa'da 1.7.6'da paneldeki "Bağlantıyı kes" görünür bir etki üretmiyordu. İki neden bulundu:

1. `IPart` COM arayüz kimliği yanlıştı (`…AA46-5D13F8FDB3A9` yerine resmi `AE2DE0E4-5BCA-4F2D-BF7E-8DC1C40AEC17`); `IConnector as IPart` her zaman boş dönüyordu ve KS komutu hiç gönderilmiyordu.
2. Doğru kimlikle bile Kasa'da `IPart.Activate(IKsControl)` A2DP ve Hands-Free uç noktalarında `0x80004002` (E_NOINTERFACE) döndü; ToothTray tarzı `KSPROPERTY_ONESHOT_DISCONNECT` bu makinada uygulanamıyor.

1.7.7 önce topolojideki tüm bağlayıcı ve alt birimlerde `IKsControl` arar, HRESULT'ları `hata.log`'a yazar; aygıt hâlâ bağlıysa `IOCTL_BTH_DISCONNECT_DEVICE` (`0x41000C`) ile Bluetooth radyo ACL bağlantısını koparır (yönetici izni gerekmez). Bu, A2DP + Hands-Free + SPP oturumlarını birlikte keser. Başarısız kalırsa döşemede "Kesilemedi" yazılır.

Radyo koparması "true multipoint" değildir; yalnızca bu PC ile kulaklık arasındaki ACL'yi kapatır. Telefon ayrı bağlı kalabilir.

