# Değişiklik günlüğü

## 1.8.5

- **Üst menü çubuğu:** 1.8.3'te eklenen GPU Liquid Glass katmanı her açılışta `Vector4` shader sabiti yüzünden düşüyordu; metin renkleri uygulanmadan çubuk gri ve siyah kalıyordu. Üst çubuk 1.7.9–1.8.2 akrilik görünümüne döndü (koyu `#161922`, beyaz yazı). Dock camı değişmedi.

## 1.8.3

- **Liquid Glass (HM-dev3) GPU cam:** Dock plakası ve üst menü çubuğu için GPU bazlı sıvı cam efekti. 8 hazır ayar (Obsidian, iOS Bubble, Crystal, Hydro, Burgundy, Frosted, Daylight, Feather Eco) ve 0–100 yoğunluk kaydırgacı eklendi; merkez alan okunurluk için her zaman sakin buzlu bir yüzey korur.

## 1.8.2

- Denetim Merkezi monitör parlaklığı: geçici DDC/CI hatalarında Get/Set birkaç kez yeniden denenir; ilk başarısızlık artık kalıcı "Desteklenmiyor" olmaz.

## 1.7.9 — 2026-12-03

- **Üst menü çubuğu Liquid Glass yeniden tasarımı (`MenuBarGlass` / `MenuBarWindow` / `MenuBars` / `AcrylicWindow`):**
  - Alt katmandaki yerel DWM akrilik cam penceresi (`MenuBarGlass`, Windows 11 `DWMSBT_TRANSIENTWINDOW` ve Windows 10 için `SetWindowCompositionAttribute` yedeği) üzerine WPF katmanıyla net 1 px parlak üst/alt kenar çizgisi (hairline), hafif üst iç parlama, okunurluk tonu ve altta ince `#0A84FF` yansıma eklendi. Windows saydamlığı kapalıyken (`EnableTransparency = 0`) akrilik kapatılıp opak yedek görünüme geçilir; koyu/açık tema Windows kişiselleştirmesini izler.
  - En kötü duvar kağıtları üzerinde koyu temada birincil metin `≥ 10:1` (`10,36:1`), ikincil metin `≥ 7:1` (`9,09:1`), açık temada `≥ 7:1` (`11,60:1`) WCAG kontrast hedefleri sağlandı.
- **Soldaki işlevsiz menüler hap (pill) kontrollerle değiştirildi (`MenuBarModel` / `GlassFlyoutWindow` / `MenuBarProviders`):**
  - `Dosya / Düzen / Görüntü / Pencere / Yardım` kaldırıldı; yerine soldan sağa **Başlat logosu**, **öndeki uygulama adı** (`SemiBold`, tıklanınca o uygulamanın pencere menüsü: Küçült, Büyüt/Önceki boyut, Sola/Sağa yasla, Pencereyi kapat, Hakkında, Konum), **Uygulamalar** (sabitlenmiş/sık uygulamalar listesi, tıklayınca `Launcher` ile başlatır), **Pencereler** (açık pencereler listesi, tıklayınca `WindowActions` ile öne getirir) ve **CPU · RAM** sistem durumu hapları getirildi.
  - Açılır listeler `12 px` sürekli köşeli (`ContinuousCorner` + `SmoothRectRgn`), gerçek akrilik cam, hairline kenar ve `160 ms` `0.97 → 1` fade+scale animasyonludur; hover hapları `120 ms` yumuşak geçiş kullanır ve `ClientAreaAnimation = false` iken animasyonlar kapatılır. Tüm kontrollerde `AutomationProperties.Name` ve görünür klavye odağı bulunur.
- **Sağ düzen korundu, Denetim Merkezi (`ControlPanelWindow`) Liquid Glass temaya geçirildi:**
  - Menü çubuğu sağ taraf düzeni (tepsi, Görev Görünümü, giriş dili, ağ/ses/pil, Denetim Merkezi, saat) aynen korunup Liquid Glass tipografi ve `#0A84FF` vurguyla uyumlandırıldı.
  - Denetim Merkezi `16 px` sürekli köşe, gerçek akrilik cam, hairline kenar, `#0A84FF` simge madalyonlu hızlı kartlar, hap şeklinde ses kaydırıcısı ve `#0A84FF` hap sessize alma anahtarıyla yenilendi.
- **Performans (`SystemStatus` / `SystemMetricsPolicy`):**
  - Yeni zamanlayıcı eklenmeden mevcut `SystemStatus` zamanlayıcısı üzerinden en az `2000 ms` aralıkla `GetSystemTimes` + `GlobalMemoryStatusEx` örneklenir; çubukların tümü tam ekranda gizliyken veya oturum kilitli/duraklatılmışken CPU/RAM örneklemesi tamamen durur. Dock dosyalarına dokunulmadı.

## 1.7.8 — 2026-12-02

- **Otomatik gizleme sırasında kalan gri akrilik iz düzeltildi (`DockMaterial` / `SlideMath` / `Theme` / `DockWindow` / `Ui`):**
  - **Kök neden:** DWM akrilik/bulanıklık efekti (`ACCENT_ENABLE_ACRYLICBLURBEHIND`) `AllowsTransparency` katmanlı pencerenin bölgesine bağlıdır ve `Window.Opacity`'yi yok sayar. İlk turda pencere bölgesini `SetWindowRgn` ile kare kare kaydırmak da DWM akriliğini anlık olarak kırpmadı (Kasa ölçümünde simgeler kaydıktan sonra tam boy boş gri levha `Hide()` çağrılana dek ~100 ms yerinde kalıyordu).
  - **Düzeltme:** `SlideMath.Backdrop` politikasıyla gizleme kayması başlar başlamaz DWM akrilik aksanı kapatılır (`Native.SetBlur(_hwnd, false)` -> `ACCENT_DISABLED = 0`), gövde (`_body`) ise akrilik tonuyla birleştirilmiş yarı opak `DockMaterial.SlidePlateFillStops` gradyanına (`Theme.SlideDockBg`) geçerek gövdeyle birlikte kayar. Gizliyken ve gösterme kayması sürerken akrilik kapalı kalır; açılış kayması bitince akrilik yeniden açılıp `Theme.DockBg` geri yüklenir. Ek zamanlayıcı veya ekran yakalama eklenmedi (gizli CPU ~%0,04 korunur).
- **"Cam" malzemesi Apple Liquid Glass ("Regular") görünümüne yenilendi (`DockMaterial` / `Theme` / `DockWindow`):**
  - Koyu kipte `rgb(20,24,34)` `%76` (`0xC2`), açık kipte `rgb(246,247,250)` `%80` (`0xCC`) sistem akrilik tonu; üstte speküler beyaz parlama → ortada saydam → altta hafif `#0A84FF` mavi yansıma veren çok duraklı `PlateFillStops` gradyanı; 3 duraklı üstten parlayan `Rim` kenar çizgisi ve döşeme arkasında yüksek okunabilirlik sağlayan `TileFill`/`Fg`/`FgDim` renkleri kullanıldı.
  - Ek iş parçacığı, zamanlayıcı veya ekran yakalama olmadan en parlak/en koyu duvar kağıtları üzerinde WCAG ≥ 4,5:1 (ana metin ≥ 7:1) kontrastı korunur; saydamlık kapalıyken opak yedek (`#FF1C1E24` koyu / `#FFEEF0F4` açık) uygulanır ve durum günlüğe `"Cam: Apple malzeme 1.7.8 (akrilik, koyu|açık)"` olarak yazılır.

## 1.7.7 — 2026-12-02

- Galaxy Buds "Bağlantıyı kes" düzeltmesi: IPart arayüz kimliği resmi IID ile düzeltildi; IKsControl tüm bağlayıcı ve alt birimlerde aranır; HRESULT'lar `hata.log`'a yazılır. KS başarısız olup aygıt hâlâ bağlıysa `IOCTL_BTH_DISCONNECT_DEVICE` ile radyo ACL koparması denenir. Başarısız kalırsa döşemede "Kesilemedi" görünür.

## 1.7.6 — 2026-12-02

- 1.7.5 cam (okunabilir Apple malzemesi) ile Galaxy Buds 3 Pro düğmesi birleştirildi: tek tık bağla/kes, pil ve ses modu paneli, resmi uygulama SPP kanalını tutuyorsa nazik durum.
- Cam: 1.7.5'teki yerel akrilik + tek ton + ince kenar korundu.

## 1.7.5 (2026-12-02)
- **"Cam" stili için okunabilir Apple malzemesi (`DockMaterial` / `Theme` / `SmoothPlate` / `DockWindow`):**
  - **Neden:** 1.7.4'teki CPU tabanlı Liquid Glass kırılma hattı arka planda aşırı saydam kalıp metin okunabilirliğini düşürüyor ve yakalama/işleme karmaşıklığı ekliyordu. Apple HIG doğrultusunda büyük ve metin ağırlıklı yüzeyler için daha kalın, okunabilir Regular malzeme yaklaşımına (yerel DWM akrilik bulanıklık + tek renk tonu + ince kenar parlaması) geçildi.
  - **Sıfır ek CPU:** `GlassBackdrop`, `LiquidGlass` ve `WDA_EXCLUDEFROMCAPTURE` / `DwmFlush` / `BitBlt` yakalama iş parçacığı tamamen kaldırıldı. Arka plan bulanıklığı doğrudan yerel `Native.SetBlur` (ACCENT 4 akrilik; desteklenmiyorsa klasik bulanıklık) ile çizilir; `hata.log`a durum değişiminde tek satır yazılır.
  - **Malzeme ve opak yedek:** Koyu kipte `rgb(30,30,32)` `%68` (`0xAD`) akrilik tonu ve açık metin (`#F5F5F7`), açık kipte `rgb(246,246,248)` `%75` (`0xBF`) akrilik tonu ve koyu metin (`#1C1C1E`), dışta ince çerçeve çizgisi ve içte `1,5 px` içeriden tek `Rim` kenar parlaması kullanılır. Windows "Saydamlık efektleri" kapalıyken (`EnableTransparency = 0`) akrilik kapatılır ve opak koyu (`#FF1E1E20`) / açık (`#FFECECEE`) dolguya geçilir.

## 1.7.4 (2026-12-01)
- **"Cam" stili için gerçek Apple Liquid Glass (`LiquidGlass` / `LensMap` / `GlassBackdrop`):**
  - **Yöntem:** 1.7.3'teki Windows akrilik + düz gri kaplama/gren/çizgi katmanları kaldırıldı. Arka plan iş parçacığı (`CaptureSchedule`: gizliyken uykuda `-1`, kayarken `33 ms`, son 2 sn değişimde `66 ms`, durağan masaüstünde `250 ms`) kendi pencerelerimizi `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` ile geçici olarak gizleyip `DwmFlush` + `BitBlt` (`SRCCOPY`, `CAPTUREBLT` yok) ile plaka arkasını (`2*blur+2` px payla) yakalar ve hemen geri açar. Sağlama toplamı (`Checksum`) değişmediyse işleme ve `WritePixels` atlanır.
  - **Optik ve haplar:** DPI ölçekli hafif kutu bulanıklığı (`BoxBlurBgra`, 100% DPI'de 2 geçiş r=2 px), `ContinuousCorner` sürekli köşe SDF'siyle içe doğru kavisli mercek kırılması (`bezel=0.42*h`, `strength=0.55`), kenar kromatik dağılması (`±%10`), `1.45×` doygunluk artışı, uyarlanabilir sis/karartma (`haze_dark=0.07`, `dim_bright=0.22`) ve üst-sol ışık yönlü ince kenar parlaması uygulanır; çıktı `WriteableBitmap` (`Pbgra32`) olarak `SmoothPlate.Background` üzerine yazılır. Widget kartları plaka sonucunun üzerinden kendi küçük mercek haplarıyla (`bezel=0.30*h`, `strength=0.35`) işlenir; Cam stilinde uygulama simgeleri gri kart olmadan doğrudan cam üstünde durur ve üzerine gelindiğinde `#14FFFFFF` vurgu alır.
  - **Ekran görüntüsü ödünleşimi:** Yakalama sırasındaki ~16 ms'lik hariç tutma aralığında kullanıcının aldığı sistem ekran görüntüleri dock'u geçici olarak içermeyebilir.
  - **Yedek kip:** Sistem saydamlığı kapalıysa (`EnableTransparency = 0`) ya da `SetWindowDisplayAffinity` başarısız olursa kaplamasız `#D91C1C1E` (koyu) / `#D9F2F2F7` (açık) dolguya geçilir (saydamlık kapalıyken accent kapalı, yalnızca yakalama başarısızsa `0x40101012` akrilik yedek) ve sonuç `hata.log`a yazılır.

## 1.7.3 (2026-12-01)
- **"Cam" stili için gerçekçi Apple tarzı akrilik cam malzemesi (`GlassMaterial` / `Theme` / `SmoothPlate` / `Native`):**
  - **Yöntem:** Eski soluk `ACCENT_ENABLE_BLURBEHIND` (3) yerine Windows akrilik bulanıklık (`ACCENT_ENABLE_ACRYLICBLURBEHIND` = 4, `AccentFlags = 2`) ve sistemin açık/koyu kipine (`SystemUsesLightTheme`) göre renk tonlu katmanlar kullanılır; akrilik desteklemeyen eski Windows 10 sürümlerinde klasik bulanıklığa düşülür ve sonuç `hata.log`a tek satır yazılır.
  - **Parametreler:** Koyu kipte renk tonu `(28,28,30)` `#5C` (%36), yansıma `0.10 → 0.02`, üst iç parlaklık `0.38` (`0 → 0.45`), dış çerçeve siyah `0.28`, alt iç gölge siyah `0.10` (`0.70 → 1.0`), widget hapları `0.10 → 0.04` (üzerine gelince `+0.06`) ve üstten aydınlanan kenar `0.22 → 0.04`. Açık kipte renk tonu `(246,246,248)` `#66` (%40), yansıma `0.30 → 0.08`, üst iç parlaklık `0.70`, dış çerçeve `0.12`, alt iç gölge `0.04`, widget hapları `0.35 → 0.15` (kenar `0.60 → 0.15`) ve koyu yazı `#1C1C1E`. Tüm plakaya bantlaşmayı kıran `64×64` gri tonlu `0.035` saydamlıklı dondurulmuş gren dokusu (`Gray8` `ImageBrush`) eklenir; tüm fırçalar ve `SmoothPlate` geometrileri bir kez oluşturulup dondurulur (kare başı ayırma yoktur).
  - **Sınırlar:** Windows Accent API'si macOS vibrancy'deki arka plan doygunluk artışını dışa açmadığı için renk doygunlaştırma uygulanamaz; pencere bölgesinin (`SetWindowRgn`) dışına gölge çizilemediği için dış gölge yerine en alt %30'luk bölgede yumuşak iç derinlik gölgesi kullanılır.

## 1.7.2 (2026-12-01)
- **Komşu yayılması yalnızca simgeyi değil tüm yuvayı taşır (`AppsTile` / `DockSpread`):** 1.7.1'de yayılma ofseti yalnız
  `ZoomLayer` ve `Lift` üzerindeki simge resmine uygulanıyordu; sabitlenmiş kart çerçevesi (`TileBg`, 16 px köşeler),
  üzerine gelme vurgusu, çalışma noktası ve tıklama alanı eski yerinde kalıp simge kartının dışına taşıyordu.
  - Yayılma dönüşümü (`Slot.Spread`) artık `outer.RenderTransform` grubuna (`poof, shift, spread`) uygulanır; böylece
    kart, vurgu, nokta ve tıklama alanı birlikte kayar, `ZoomLayer` ise `PointToScreen` üzerinden bu kaymayı kendiliğinden izler.
  - Büyütme uzaklığı dönüşüm sonrası konum yerine `LayoutInformation.GetLayoutSlot` merkezinden ölçülür (yayılma geri beslemesi yok).
  - Yeni `DockSpread.Offsets(scales, sizes, factor)` aşırı yükü her yuvanın kendi yerleşim boyutunu (sabitlenmiş kart 54,
    çalışan simge 42 DIP) kullanır. Yeni `DockSpread.Reserve` uç yuvaların dışarı taşmasını plaka titremesi olmadan baştan
    `_panel.Margin` ile ayırır; `ZoomLayer` tamponu `46*K + r` olarak güncellendi.
- **Dock'tan ilk açılışta Genie oynamıyordu (`LaunchGenie` / `LaunchGeniePolicy` / `FrameCheck`):** `hata.log`'daki üç
  neden birlikte giderildi:
  - Pencere açılırken dock düğmelerini yenilediğinde (`p.Target()`) yakalanan eski öğe ağaçtan düşüp `simge hedefi yok`
    veriyordu: canlı `IconFor` / `IconForKey` yedeğine düşülür.
  - Soğuk başlayan Chromium/Electron pencereleri ilk karesini 2 sn'den geç ve az renkle (ör. boş yeni sekme) çiziyordu:
    `PaintTimeoutMs` 4000 ms'ye (güvenlik zamanlayıcısı `PaintTimeoutMs + 1500` ms'ye) çıkarıldı ve `FrameCheck.AcceptFrame`
    `LenientAfterMs` (700 ms) sonrasında ≥ 2 renk kovasını kabul eder (tek renk/siyah kare yine reddedilir).
  - Arka planda süreci açık kalan tarayıcının dock'tan açılan ilk penceresi 12 saatlik süreç kilidine takılıyordu:
    `AlreadyPlayed(..., freshLaunch: true)` dock'tan ilk pencerede yalnızca 4 sn'lik uygulama beklemesini uygular.

## 1.7.1 (2026-12-01)
- Klasik dock macOS hareket ve köşe iyileştirmesi:
  - Komşu yayılması (`DockSpread`): büyüyen simge yanındaki simgeleri eksen boyunca iterek yer açar; büyüyen grup
    iki yana eşit açılır, şerit ve plaka yerinde kalır (Nexus Dock `IconShift` / Windhawk `SpacingFactor %50` oranı). Yatay ve dikey kenarlarda otomatik uygulanır.
  - Sürekli köşeler (`ContinuousCorner` / `SmoothPlate` / `SmoothRectRgn`): dock plakası ve DWM bulanıklık pencere
    bölgesi artık düz daire yayı yerine Apple tarzı süperellips sürekli köşe (squircle, `Smoothing = 0.6`, eğri köşeden
    ~1,53 r önce başlar) kullanır; köşelerde teğet kırığı olmaz.
  - Otomatik gizleme saydamlığı (`AppleMotion.SlideOpacity`): tam mesafe ekran dışına kaymada dock saydamlaşmadan
    (saydamlık `progress * 4` ile hemen dolarak) tamamen dışarı kayar; yalnızca kısa kaymalarda (14 DIP) solar.

## 1.7.0 (2026-11-28)
- **Dock araması Başlat'ta çıkan şeyleri bulmuyordu (örnek: "deepseek ajan"):** kök neden, dizin sonuçlarında yol olarak `System.ItemPathDisplay`
  kullanılmasıydı. Türkçe Windows'ta bu yerelleştirilmiş görünüm adıdır (`C:\Kullanıcılar\Kutay\Masaüstü\DeepSeek Ajan.lnk`); diskte
  öyle bir yol yok, "yalnızca kullanıcı klasörleri" süzgeci hepsini eliyordu (dosya araması Türkçe Windows'ta hiç çalışmıyordu) ve açılamazdı.
  Artık gerçek yol `System.ItemUrl`'den (`file:C:/Users/Kutay/Desktop/…`) alınır. Masaüstündeki/başka klasördeki kısayol ve exe Başlat'taki
  gibi **Uygulama** olarak, uygulamaların arasında çıkar ("DeepSeek Ajan.lnk" → DeepSeek Ajan; aynı adlı uygulama yinelenmez).
  Eşleşme Türkçe karaktersiz yazımı da bulur ("gorev" → Görev Yöneticisi, "isik" → Işık), çok sözcüklü sorguda sözcük sırası önemsizdir.
- **Tıklarken simgelerin kaybolması:** büyütme sırasında dock'taki asıl simgeler gizlenir (Opacity 0), ayrı bir şeffaf pencere (ZoomLayer) onları
  çizer. Bu pencere dock'un altında kalırsa (dock gizlenip yeniden gösterilince, Gezgin yeniden başlayınca, başka en üst pencere olunca),
  ya da çizim/kare döngüsü bir yerde patlarsa simgeler hem dock'ta hem katmanda görünmez kalıyordu. Düzeltme: katman her karede gerçekten
  görünür ve dock'un üstünde mi denir (altındaysa öne alınır), asıl simge YALNIZCA katmanda gerçekten çizildiyse gizlenir, yüklenmemiş
  simgeler dock'ta kalır; kare hata verirse ya da döngü durup simge gizli kalırsa saniyelik bekçi hepsini geri getirir ve `hata.log`a "Dock simgeleri:" yazar;
  NaN ölçek (simgeyi görünmez yapar) engellendi; çizim ↔ simge eşlemesindeki kayma düzeltildi.
- **Tam ekran oyun (Marvel Rivals, Alt+Enter):** üst çubuk ve dock yalnızca "ön plandaki pencere tam ekran mı" diye bakıyordu; oyun
  tam ekranken ikinci monitörde bir pencere ön plandaysa ya da Alt+Enter sonrası ön plan bir an değişince çubuk oyunun üstüne
  biniyordu. Artık her saniye (gizliyken 1,5 sn) pencere Z sırası taranır: monitörü kaplayan gerçek tam ekran bir pencere (başlıklı
  büyütülmüş normal pencere sayılmaz) en üstteki anlamlı pencereyse çubuk ve dock o monitörde gizlenir; Alt+Enter ile
  pencereli kipe geçince (başlıklı, küçük) kendiliğinden geri gelir. Oyuna dokunulmaz: yalnızca pencere dikdörtgeni, stil ve Z sırası okunur.
- **Sağ tık menüleri:** "Hakkında…" uygulamanın adı, sürümü, yayıncısı, açıklaması ve konumunu gösteren bir kart açar (12 px köşe, #0A84FF
  vurgu); "Dosya konumunu göster" Gezgin'de dosyayı seçili açar (SHOpenFolderAndSelectItems). Konum okunamıyorsa (yönetici/Mağaza
  uygulaması) neden yazılır. Klasik dock'taki simge menüsüne de "Dosya konumunu göster" ve "… hakkında…" eklendi.
- **Kes / Kopyala / Yapıştır / Geri al / Tümünü seç:** menü tıklanınca hedef pencere önce gerçekten öne alınıp ön plan olması beklenir
  (600 ms'ye kadar), kısayol tuşları modifiye tuşlar önce olacak biçimde aralıklı gönderilir; metin kutularında doğrudan WM_CUT/COPY/PASTE
  iletilir. Büyük pencerelerde menü kapanırken odak başka yerde kalıp tuşlar boşa gidiyordu.
- **Görev çubuğundan taşınan özellikler (çubuğun sağında):** Görev Görünümü düğmesi (sağ tık: açık pencereler, uygulamaya göre);
  giriş dili göstergesi (TR/EN, tıkla: değiştir, yalnızca birden çok dil varsa); ses simgesinde tekerlekle ses ve orta tıkla sessiz;
  yeni "Denetim Merkezi" yan paneli: Görev Görünümü, Masaüstünü göster, Bildirimler, Hızlı ayarlar, Widget'lar, Ara, Ekran alıntısı,
  Windows Ayarları, ses kaydırıcısı ve açık pencereler listesi.
- **Arama Başlat ile aynı kaynaklardan:** dosya/belge/klasör sonuçları artık Windows Search dizininden, Başlat'ın kendi sorgu çeviricisiyle
  (ISearchQueryHelper) ve Rank sırasıyla geliyor (eskiden yalnızca dört kullanıcı klasörü ve ad içinde LIKE vardı); uygulamalar Başlat'ın
  uygulama listesi (shell:AppsFolder); Başlat menüsü kısayolları (Yardım, Kaldır…) artık uygulama diye çıkmıyor; Ayarlar için ~85
  ms-settings sayfası ad ve eş anlamlı sözcükle aranır. Everything açıksa dizinde olmayan dosyalar sonuçların ardına ikincil kaynak olarak eklenir.
- Kendi kendine testler: `--tam-ekran-testi`, `--arama-testi [sorgular]`, `--menu-testi` (çıktı %TEMP%\kutidock-*.txt).

## 1.6.27 (2026-11-27)
- Dock kenarda saklanırken bazen simgeler ekranda takılı kalıyordu. Büyüyen simgeler dock'un üstünde ayrı, en üstte duran
  şeffaf bir pencereye (büyütme katmanı) çiziliyordu; bu katman dock ile birlikte kaymıyor/solmuyordu, dock gizlenince de
  çizim başarısız olduğu hâlde temizlenmiyordu (son büyümüş görüntü ekranda kalıyordu). Artık katman yalnızca dock tam
  görünürken kullanılır, çizilmeyen karede hemen temizlenir; dock saklanmaya başlarken büyütme anında sıfırlanır ve
  simgeler dock'un içinde onunla birlikte saklanır.

## 1.6.26 (2026-11-26)
- WARP: dock'taki bağlan/kes artık yalnızca gizli `warp-cli` çalıştırır. Cloudflare WARP arayüzü (bağlandı sayfası) açılmaz.

## 1.6.25 (2026-11-23)
- İki Gezgin klasörü açıkken dock'tan istenen pencereye ulaşmak zordu: pencerelerden biri öndeyse simgeye tıklamak onu
  küçültüyor, dock'tan küçültülmüş biri varsa onu geri getiriyordu; seçici ancak üzerinde bekleyince açılıyordu, simgenin
  ipucu (ilk pencerenin başlığı) da seçicinin üstüne biniyordu. Artık birden çok görünür penceresi olan uygulamada tıklama
  her zaman pencere seçiciyi açar (üzerinde bekleyince de açılır). Gezgin pencereleri tek explorer.exe sürecinde olsa da
  pencere (HWND) başına ayrı kart. Tek pencerede davranış aynı (öndeyse küçült, değilse getir).
- Seçici: kart başlığında Gezgin'de yalnızca klasör adı (" - Dosya Gezgini" atılır), 12 px köşe, üzerine gelince #0A84FF
  çerçeve, ~140 ms yumuşak açılış (DWM canlı önizlemeleri de saydamlıktan gelir). Birden çok pencerede simge ipucu yok.
- `--pencere-secici-testi <çıktı.txt>`: pencere açmadan açık pencereleri dock gibi gruplar, birden çok penceresi olan her
  uygulamada seçicinin kaç kart listeleyeceğini yazar.
- Testler: tıklama kararı (çok pencere → seçici, tek pencere değişmedi), kart başlığı, ipucu, arayüz bağlantıları.

## 1.6.24 (2026-11-23)
- Dock'a kendin uygulama sabitleyebilirsin. Sabitlenmiş uygulamalar eskisi gibi görev çubuğunun
  `User Pinned\TaskBar` klasöründeki kısayollar, sıra oluşturulma zamanı (`PinFolder`).
  - Açık, sabitlenmemiş uygulamaya sağ tık: "Dock'a sabitle". Başlat menüsünde ya da masaüstünde o uygulamanın kısayolu
    varsa (simge, argüman ve AUMID doğru gelsin diye) onun kopyası, yoksa exe'ye yeni kısayol yazılır. Mağaza
    uygulamaları ve PWA'lar Uygulamalar klasöründeki öğeye (`shell:AppsFolder\AUMID`) giden kısayolla sabitlenir; bu
    kısayolların anahtarı artık `aumid:…`, açık pencereleriyle aynı simgede toplanır.
  - Sabitlenmiş uygulamada sağ tık: "Dock'tan kaldır". Kısayol silinmez, `%APPDATA%\KutiDock\kaldirilan-sabitler`
    klasörüne taşınır. Uygulama açıksa sabitlenmemiş uygulama olarak dock'ta kalır.
  - Gezgin'den, masaüstünden ya da Bölmeler'den sürüklenen .exe, .lnk, .url ve klasörler bırakılan yere sabitlenir.
    Sürüklerken simgeler iki yana açılır, araya ince bir vurgu çizgisi gelir. Zaten sabitli olan bırakılırsa yalnızca yeri
    değişir.
  - Sabitli simge dock içinde sürüklenerek sıralanır (diğerleri yer açar). Dock'tan uzağa çekilince soluklaşır, bırakılınca
    "puf" ile kaldırılır. Sürükleme sürerken dock kenara saklanmaz, büyütme durur, simgeler yeniden kurulmaz.
- `--sabitleme-testi <çıktı.txt>`: pencere açmadan geçici klasörde kısayol yazma, Mağaza uygulaması kısayolu, Başlat menüsü
  kısayolu bulma, sıralama ve kaldırmayı Windows'ta dener. Gerçek sabitlemelere dokunmaz.
- Testler: sabitleme, kaldırma (yedeğe taşıma), sıralama, yeniden açılışta sıranın korunması, bırakma sırası, kısayol arama,
  Mağaza kısayolu anahtarı.

## 1.6.23 (2026-11-20)
- Monitör uykudan uyanınca Lively "Windows Gezgini son 30 saniye içinde iki kez yeniden başlatıldı" uyarısını açıp
  duvar kağıtlarını durduruyordu; Gezgin aslında çökmüyordu. Kök neden Kasa'daki kayıtlarda (14:43:14-17): ana ekran
  (DISPLAY1) uyurken bağlantısı kopuyor, DISPLAY2 iki saniyeliğine birincil oluyor, sonra eski haline dönüyor. Menü
  çubukları her birincil ekran değişiminde yeniden kuruluyor, tepsi hizmeti de her seferinde kapatılıp yenisi
  açılıyordu. ManagedShell hem kapanışta hem açılışta `TaskbarCreated` yayınlar; Lively bu mesajda
  `FindWindow("Shell_TrayWnd")` sahibinin PID'ine bakar ve önce Explorer'ı (dock'un penceresi kapalıyken), sonra dock'u
  görür. Lively log'unda dört "pid mismatch" (10960 ile 14260 arası) ve "multiple times in the last 30s" satırları var.
  Artık tepsi paneli menü çubuklarının ortak tek nesnesi: çubuklar yeniden kurulurken kapatılmaz, yeni birincil
  çubuğa taşınır. Yalnızca menü çubuğu kapatılınca ya da dock kapanınca bırakılır. Tepsi simgeleri ve davranışı aynı.
- Duvar kağıdı bekçisi artık uykudan dönüşte ve ekran yeniden açılınca da 5 sn sonra bakar (önceden yalnızca ekran
  ayarı değişince). Açılıştaki ilk ekran bildirimi sayılmaz.
- Testler: tepsi panelinin yalnızca MenuBars'ta kurulduğu, çubuk kapanınca bırakılmadığı; bekçinin uyanış olayları.

## 1.6.22 (2026-11-19)
- Dock'un belleği zamanla şişiyordu (Kasa'da 1.6.20 süreci ~50 dakikada 550 MB özel bellek). Neden: pencerenin kendi
  küçültme düğmesindeki Genie için öndeki pencere 2,5 sn'de bir tam çözünürlükte yakalanıyor, her yakalamada yeni bir
  piksel dizisi ayrılıyordu (2560x1440 pencerede ~14 MB, büyük nesne yığını); eskiler ancak tam GC'de bırakılıyordu.
  İlk açılış Genie'si de pencere çizilene kadar 70 ms'de bir yeni tam boy dizi ayırıyordu. Artık kullanılmadan eskiyen
  görüntünün dizisi tek yedek olarak tutulur ve sonraki yakalama, boyut aynıysa ona yazar (`CaptureBuffer`). Genie'ye
  ya da geri dönüş önbelleğine giden dizi yedeğe girmez, üstüne yazılmaz. Görüntü kalitesi ve yakalama sıklığı aynı:
  küçültme anında pencere çoktan gizlendiği için yakalama o ana bırakılamaz, ölçek düşürmek de ilk karede bulanıklık
  yapardı. GDI bitmap'leri zaten her yakalamada hemen siliniyordu.
- hata.log sınırsız büyüyordu. Artık ~1 MB'ı geçince hata.log.1 olur (tek yedek) ve yeni dosyaya yazılır (`RotatingLog`).
- Testler: dizi yeniden kullanımı ve tek yedek; log döndürme sınırı ve tek yedek.

## 1.6.21 (2026-11-19)
- Oyun (Marvel Rivals, Zelda) ana ekranda tam ekranken fare sol ekranın altına gidince dock orada açılmıyordu.
  Kök neden Kasa hata.log'unda (17:28:09): dock ikinci ekrana taşınmıştı, ama ön planda ikinci ekranda büyütülmüş Chrome
  vardı ve satır "tamEkranGizli=True quns=2" diyordu. `SHQueryUserNotificationState` (QUNS_BUSY) oyun yüzünden sistem
  genelinde "meşgul" döner; `FullscreenRule.Decide` bu sinyali "ön plan dock'un ekranında" diye öndeki Chrome'a da
  yüklüyordu. Artık sinyal yalnızca başlık çubuğu olmayan (kenarlıksız/özel tam ekran) ön plan penceresinde gizler.
  Oyunun kendi ekranında dock yine çıkmaz; dock odak almadan (WS_EX_NOACTIVATE, ShowActivated=false) açılır, oyuna dokunmaz.
- İlk açılış Genie'sinde dosya/pencere iki kez görünüyordu (altta asıl pencere, üstte efekt). Kök neden: 1.6.19'da
  asıl pencereyi gizlemek için konan `DWMWA_CLOAK`, başka sürecin penceresinde E_ACCESSDENIED (0x80070005) döner
  (Kasa'da ölçüldü) ve sonucu denetlenmiyordu; yani pencere hiç gizlenmiyordu. Artık cloak tutmazsa saydamlık
  (WS_EX_LAYERED + alpha 0) denenir ve tuttuğu doğrulanır; WPF gibi bu stili geri alan pencerelerde (Hızlı İndir)
  Genie oynamaz, pencere normal açılır. hata.log: "pencere başka süreçten gizlenemiyor".
  Dock'tan küçültme ve geri yüklemede sorun yok: küçültmede pencere ilk kareden hemen sonra küçülür, geri yüklemede
  efekt boyunca pencere zaten küçültülmüş durumdadır.
- GPU widget'ı her 2 saniyede bir 176 ayrı GPU sayacını tek tek okuyordu (Kasa'da okuma başına ~156 ms CPU, dock
  gizliyken de; örnek listesi 15 saniyede bir ~4,5 sn). Artık kategori tek seferde okunur (~3 ms), sonuç aynıdır.
- Testler: Kasa'nın 17:28:09 durumu (oyun ana ekranda, başlıklı Chrome ikinci ekranda), gizleme yöntemi kararı
  (cloak/saydamlık/hiçbiri), GPU yüzdesi hesabı.

## 1.6.20 (2026-11-19)
- Zelda (totk, ana ekranda kenarlıksız tam ekran) açıkken fare ikinci ekranın altına gelince dock yine açılmıyordu.
  1.6.19'daki monitör başına QUNS kararı doğruydu ama yetmedi. Kod yolundan ve hata.log'dan çıkan neden (oyun 16:43'te
  kapandığı için canlı ölçüm alınamadı, aşağıdaki tanı satırları bunun için): dock fareyle ikinci ekrana taşınınca tam ekran
  denetimi (`CheckFullscreen`) dock'un mantıksal monitörüne değil pencerenin o anki yerine bakıyordu. İkinci ekran
  1920 piksel, dock'un doğal genişliği 2135 piksel; taşımada yerleşim yeniden ölçüldüğü için `Place` pencereyi
  yerinden oynatmadan dönüyordu ve pencere bir süre ana ekranda (oyunun üstünde) kalıyordu. Denetim oyunu görüp
  `_hiddenForFullscreen` koyuyor, `CheckHover` da bu bayrakla erken dönüp ikinci ekrandaki kenarı yok sayıyordu.
  Artık tam ekran kararı fareyi takip eden dock'ta dock'un mantıksal monitörü için verilir ve `Place` yerleşim
  değişse de pencereyi hemen hedef monitöre alır. Oyunun ekranında dock çıkmaz, ikinci ekranın altında açılır.
- Tanı için hata.log'a iki kısa satır: fare bir dış dock kenarına her geldiğinde "Dock kenar: ..." (fare, ekran,
  pencere yeri, gizleme bayrakları, ön plan süreci/sınıfı/dikdörtgeni, QUNS) ve tam ekran gizleme başlayıp
  bittiğinde "Dock tam ekran gizledi/bitti: ...". Kenarda dururken satır tekrarlanmaz.
- Testler: Kasa'nın gerçek monitör düzeniyle (ikinci ekran solda, -1920,272) dış kenar, oyun ekranında gizleme,
  ikinci ekrana taşıma; geride kalan pencere yerinin artık dock'u gizlememesi.

## 1.6.19 (2026-11-19)
- Ekran kartı kısa süre sıfırlanınca (Kasa, 13:33, DXGI_ERROR_DEVICE_REMOVED) WPF çizim motoru
  UCEERR_RENDERTHREADFAILURE (0x88980406) ile çöküyor, hata.log'a yazılıp Handled sayılıyordu; dock kesik ve
  mor ışıntılı kalıyordu, yalnızca elle yeniden başlatınca düzeliyordu. Artık bu hata ya da Genie tarafında DXGI
  aygıt kaybı görünce dock kendini bir kez yeniden başlatır (`--autostart`): tek kopya mutex'i bırakılır, görev
  çubuğu bekçisi yeni sürece devredilir, çubuk geri getirilmez. En fazla 2 dakikada bir ve saatte üç kez
  (`cizim-yeniden.json`); hata.log: "Çizim motoru çöktü, dock yeniden başlatılıyor". Genie aygıtı da kayıptan
  sonra yeniden kurulur.
- Tam ekran oyun açıkken (Kasa, ana ekran) dock fareyi ikinci monitöre takip etmiyor, yalnızca ana ekranda açılıyordu.
  Kök neden: `SHQueryUserNotificationState` D3D tam ekran ve sunum sinyali sistem genelidir; `FullscreenRule.Decide`
  bunu monitörden bağımsız "her zaman gizle" sayıyordu. Fare ikinci ekranın dış kenarındayken `ForegroundIsFullscreenOn`
  yine true dönüyor, `DockMonitors.Choose` taşımıyordu; dock ana ekranda `_hiddenForFullscreen` ile gizli kalıyordu.
  Menü çubuğu 1.6.18'den beri monitör başına (log: yalnızca DISPLAY25 için "hidden (full-screen app)"). Artık D3D/sunum/
  QUNS_BUSY de yalnızca ön plan o monitördeyse gizler; oyunun olduğu ekranda dock çıkmaz, diğer ekranın kenarında açılır.
- İlk açılış Genie'si Hızlı İndir'de üst üste iki katman gibi duruyordu. Kök neden (hata.log): süreç 13:10'da
  bir kez açılmıştı, Genie o anda bir kez oynadı; aynı süreç 13:41 ve 13:42'de pencere yeniden gösterilince
  (tepsi ya da gizleme) yine "sistem geneli ilk pencere" sanılıp tekrar oynatıldı. Üstüne WPF penceresinde
  WS_EX_LAYERED + alpha 0 DWM yüzeyini kapatmadığı için asıl pencere görünür kalıyor, Genie kopyası üstünde
  oynuyordu. Artık pencere animasyon boyunca DWMWA_CLOAK ile gizlenir, yalnızca sonda açılır; bir süreç
  açılışında ve aynı uygulamada birkaç saniye içinde en fazla bir kez oynar. Aynı yol diğer uygulamalarda da
  kullanılır: hata.log'da steamwebhelper (üç saniye arayla iki oynatma) ve Lively için de ikinci tetik görünür.
- Testler: HResult tanıma (UCE/DXGI, iç istisna), 2 dk ve saatte 3 sınırı, kayıt yuvarlak turu; aynı süreçte
  ve birkaç saniyelik pencerede ikinci oynatmanın reddi.

## 1.6.18 (2026-11-19)
- Üstteki menü çubuğu tam ekran oyunun (Marvel Rivals) üstünde kalmaz. Kök neden: çubuk tam ekranı yalnızca Explorer'ın
  `ABN_FULLSCREENAPP` bildiriminden öğreniyordu. Kasa'da iki monitör olduğu için bildirim, ön plan penceresi çubuğun
  monitöründe değilse yok sayılıyordu. Oyun açılırken bildirim, oyun penceresi henüz öne ya da tam ekrana geçmeden
  geliyor, yok sayılıyor ve Explorer tekrar göndermiyordu; çubuk topmost olduğu için oyunun üstünde kalıyordu.
  Alt+Enter yeni bir bildirim ürettiği için düzeliyordu. Klasik dock 250 ms'lik kendi yoklamasıyla zaten gizleniyordu.
- Çubuk artık tam ekranı kendisi de izler: ön plan değişince, ön plan penceresi boyut/konum değiştirince (yalnızca o
  sürecin `EVENT_OBJECT_LOCATIONCHANGE` olayı), ekran ayarı değişince ve Explorer bildirimi gelince bakar; bunların her
  birinden sonra 10 sn boyunca 500 ms'de bir kısa kontrol yapar, sonra durur. Sürekli yoklama yok.
- Karar monitör başına: ön plan penceresi çubuğun monitörünü tamamen kaplıyorsa (görünür, gizlenmemiş/cloaked değil,
  başlık çubuklu büyütülmüş pencere değil, masaüstü değil) yalnızca o monitörün çubuğu gizlenir ve topmost'tan çekilir;
  diğer monitördeki çubuk görünür kalır. Tek monitörde Explorer bildirimine eskisi gibi güvenilir. Gizlenme/görünme
  `log.txt`'ye yazılır ("Menu bar \\.\DISPLAY1: hidden (full-screen app)").
- Testler: kaçırılan bildirimde geometriyle gizleme, monitör başına karar, eski bildirimin diğer monitörü gizlememesi,
  tek monitör ve masaüstü, başlıklı büyütülmüş pencere, kısa yoklama süresi.

## 1.6.17 (2026-11-18)
- Lively duvar kağıtları kaybolunca kendiliğinden geri gelir. Kök neden (Kasa, Lively günlüğü): Kuti Dock Windows
  görev çubuğunun yerini aldığı için `Shell_TrayWnd` penceresinin sahibi dock'tur. Dock her yeniden başladığında Lively
  "Explorer çöktü (pid uyuşmazlığı)" sanıp duvar kağıtlarını yeniden kurar; 30 sn içinde ikinci kez olunca ("Explorer
  restarted multiple times in the last 30s") vazgeçer, oynatıcıları kapatır ve `WallpaperLayout.json`'u boşaltır.
  18 Kasım 14:01'de 28 sn arayla iki dock yeniden başlatması bunu tetikledi; inFamous 2 değildi.
- Yeni duvar kağıdı bekçisi: dock açılışından 40 sn sonra, her ekran ayarı değişikliğinden (çözünürlük, monitör,
  oyunun mod değiştirmesi) 5 sn sonra ve 2 dakikada bir hafif bir kontrol yapar: Lively çalışıyor mu, düzen boş mu,
  düzendeki kadar Lively oynatıcısı (mpv) var mı. Eksikse `LivelyGeriYukle.ps1 -Mod Kontrol` pencere açmadan çalışır
  (en sık 2 dakikada bir). Ön planda tam ekran oyun/uygulama varsa hiçbir şey yapılmaz; Lively kapalıysa dokunulmaz.
  Kararlar hata.log'a ("Duvar kağıdı bekçisi: ...").
- Testler: düzen sayısı okuma, eksiklik kararı, tam ekranda/Lively kapalıyken/betik yokken çalışmama, en sık 2 dakikada bir, gecikmeler.

## 1.6.16 (2026-11-18)
- Limit panelindeki Gemini satırı artık gemini.google.com/usage sayfasındaki iki kartı gösterir: **Güncel** (yüzde,
  çubuk ve sıfırlanma saati) ve **Haftalık** (yüzde, çubuk ve sıfırlanma günü/saati), altında "güncellendi SS:dd ·
  sayfa/arka plan". Veri 30 dakikadan eskiyse turuncu "son güncelleme", hiç veri yoksa "Veri yok" yazar; uydurma
  değer gösterilmez. Saatler sayfada zaten tarayıcının yerel saatiyle (Kasa: Europe/Istanbul) yazıldığı için çevrilmez.
- Kaynak: Kutay'ın Chrome'una bir kez yüklenen özgün MV3 eklentisi (`extensions/gemini-usage`). Eklentinin izinleri
  yalnızca `https://gemini.google.com/usage*` ve `http://127.0.0.1:47615/*`. Sayfa açıkken içerik betiği iki kartın
  metnini okur (e-posta/ad gibi sayfanın geri kalanı gönderilmez) ve yalnızca dock'a iletir. Çerez, oturum belirteci ya
  da Chrome profili okunmaz; dock Google'a hiç bağlanmaz.
- Arka plan: eklenti 10 dakikada bir sayfayı Chrome'un normal isteğiyle ister ve görünür metinde kartları arar.
  Sayfa kartları JavaScript ile çiziyorsa bu bulunamaz (Gemini `X-Frame-Options: DENY` gönderdiği için gizli iframe
  de mümkün değil); o durumda değerler Kutay sayfayı açtığında güncellenir.
- Gemini satırına tıklamak: eklenti arka planda okuyabiliyorsa yenileme ister (eklenti 1 dk içinde alır), okuyamıyorsa
  Gemini kullanım sayfasını açar. "Sayfayı aç" bağlantısı da duruyor.
- Dock tarafı: yalnızca 127.0.0.1:47615'i dinleyen küçük yerel uç nokta (`POST /gemini`, `GET /gemini/istek`). Her istek
  dock'un ürettiği 64 karakterlik gizli değeri (`X-KutiDock-Gizli`) taşımalı; web sayfası kaynaklı istekler reddedilir.
  Gizli değer `%APPDATA%\KutiDock\gemini-gizli.txt`'de durur, dock onu eklenti klasörüne `dock-gizli.json` olarak yazar
  (repoda yok). Değerler `gemini-kullanim.json`'da saklanır. hata.log'a yalnızca "Gemini: güncellendi (sayfa)" gibi satırlar.
- Testler: ekran görüntüsündeki kartlar, sıfır olmayan değerler ve ertesi gün sıfırlanma, Türkçe arayüz, kart yoksa
  veri yok, satır biçimi, gizli değer karşılaştırma, eskime ve saklama.

## 1.6.15 (2026-11-18)
- Limit kutucuğu kapalıyken yine yalnızca Grok Bot haftalık limitini gösterir. Tıklayınca açılan panelde Cursor ve
  Grok Bot satırının altına Apple tarzı gruplu bir "Diğer yapay zekâ" listesi eklendi: AllModels, OpenRouter,
  Kimi (Moonshot) ve Gemini. Her satırda bakiye, son güncelleme saati ve sağlayıcının kendi sayfasını açan
  "Sayfayı aç" bağlantısı var.
- Veriler yalnızca resmi API'lerden ve Kutay'ın API anahtarlarıyla okunur; tarayıcı çerezi, oturum belirteci ya da
  tarayıcı veritabanı okunmaz, sayfa kazınmaz.
  - Kimi: `GET https://api.moonshot.ai/v1/users/me/balance` → `available_balance` (yalnızca bakiye sorgusu, kota harcamaz).
  - AllModels: `GET https://api.allmodels.io/account/balance` → `paid_balance_usd`.
  - OpenRouter: `GET /api/v1/credits` (total_credits − total_usage, sayfadaki "Total available"; yönetim anahtarı
    ister). Normal anahtarla 403 dönerse `/api/v1/key`'den yalnızca o anahtarın kalan limiti gösterilir ve bu belirtilir.
  - Gemini (Pro uygulama limiti): resmi API yok. Satırda yalnızca plan ve "5 saatte bir yenilenir, haftalık limit var"
    bilgisi ile sayfa bağlantısı var; uydurma yüzde gösterilmez.
- Anahtarlar `%APPDATA%\KutiDock\api-anahtarlari.dat`'ta Windows DPAPI (CurrentUser) ile şifreli saklanır; ekrana,
  log'a ve repoya yazılmaz. Ayarlar > Limitler'e anahtar alanları eklendi (boş = değişmez, "-" = sil). Aynı klasöre
  düz metin `api-anahtarlari.yeni.json` konursa dock açılışta onu şifreli dosyaya katar ve düz metni siler.
- Yenileme: panel açılınca (en çok 30 sn'de bir) ve 10 dakikada bir. Hata olursa satırda sessizce "güncellenemedi"
  yazar, son bilinen değer kalır. hata.log'a yalnızca "AI bakiye: <sağlayıcı>: güncellendi / güncellenemedi (HTTP n)".
- Testler: Kimi/AllModels/OpenRouter yanıt ayrıştırma, sıra ve bağlantılar, anahtar dosyası süzme ve birleştirme, yenileme aralıkları.

## 1.6.14 (2026-11-18)
- "Aramada Everything kullan" anahtarı artık Everything'i kendisi yönetir; Everything'i elle açmak gerekmez.
  Önceki sorunlar: Everything yalnızca arama paneli açılınca başlatılıyordu; veritabanı yüklenmeden yapılan
  aramalar boş dönüyor ve yeniden denenmiyordu; ayarlardaki anahtar Everything'i başlatıp kapatmıyordu; dock'un
  başlattığı Everything yalnızca bellekte tutulduğu için dock yeniden başlayınca anahtar kapatılsa da açık kalıyordu.
- Anahtar açılınca Everything arka planda, pencere açmadan (`-startup`) başlar. Anahtar açıkken dock her açılışta
  (8 sn sonra) Everything'i yine başlatır; kapalıyken başlatmaz. Arama sırası değişmedi: uygulamalar, ayarlar,
  Everything'den dosyalar.
- Everything çalışmıyorsa arama onu başlatıp IPC penceresini (en çok 8 sn) ve veritabanını (en çok 20 sn) bekler.
  Veritabanı hazır değilse "Everything veritabanı yükleniyor…" yazar ve aramayı 0,4 / 0,8 / 1,5 / 3 / 5 sn sonra
  kendiliğinden yeniler.
- Anahtar kapatılınca yalnızca dock'un başlattığı Everything kapatılır (`Everything.exe -exit`). Kimin başlattığı
  `%APPDATA%\KutiDock\everything-dock.txt` dosyasında (süreç no + başlama zamanı) tutulur; dock yeniden başlasa
  da geçerlidir. Elle açılan Everything ya da ana penceresi açık olan Everything kapatılmaz. Everything hizmeti
  (servis) hiç ellenmez.
- Tanı modu: `KutiDock.exe --everything-tani ac|kapat` (pencere açmaz, sonucu `%TEMP%\kutidock-everything-tani.txt`'e
  yazar). İşlemler hata.log'a ("Everything: ...").
- Testler: dock açılışında başlatma kararı, sahiplik dosyası, yalnızca dock'un başlattığı süreci kapatma, yeniden deneme kararı.

## 1.6.13 (2026-11-18)
- Çalışan bir uygulamanın simgesine sağ tıklayınca menünün en altında kırmızı **Görevi sonlandır**. Onay sormaz;
  donmuş uygulamada da çalışır, Görev Yöneticisi'ni açmak gerekmez. Simgenin pencerelerinin sahibi süreçler ve aynı
  exe'den çalışan tüm süreçler alt süreç ağacıyla zorla kapatılır (`Process.Kill(entireProcessTree: true)`). Yönetici
  olarak çalışan bir süreç kapatılamazsa `taskkill /F /T` yönetici izniyle, pencere açmadan denenir.
- Paketli (Mağaza) uygulamalarda paylaşılan `ApplicationFrameHost` değil, penceresinin içindeki asıl süreç kapatılır.
- Chrome/Edge PWA'larında (ör. WhatsApp Web) Chrome'un tamamı kapanmasın diye yalnızca pencereye kapat komutu
  (`WM_CLOSE`) gider. 3 sn içinde kapanmazsa penceresinin süreci yalnızca bu PWA'nın pencerelerini taşıyorsa
  sonlandırılır; tarayıcının başka pencerelerini de taşıyorsa sonlandırılmaz ve bu hata.log'a yazılır.
- Öğe yalnızca uygulama çalışırken görünür. Explorer, Kuti Dock'un kendisi, Windows klasöründeki ve sistem süreçleri
  (csrss, winlogon, svchost...), oyunlar, Steam ve hile önleyiciler (Marvel Rivals, EasyAntiCheat...) için gösterilmez.
  Her işlem hata.log'a ("Görevi sonlandır ...").
- Testler: korumalı ve korumasız süreçler (Kasa'daki gerçek yollar), yalnızca çalışırken gösterim, aynı exe'nin tüm
  süreçleri, Kuti Dock'un kendini hiç hedeflememesi, paketli uygulamada yalnızca pencere sahipleri, PWA kararı, taskkill argümanları.

## 1.6.12 (2026-11-18)
- TV Aç-Kapat simgesi artık TV'nin durumunu gösterir. Dock, sabitlenmiş kısayolun hedefi `TvEkranGecis.exe` olunca
  simgeyi TV düğmesi sayar. TV açıkken simge normal renkte ve sağ üstünde yeşil bir nokta var; kapalıyken simge gri ve
  soluk, altında küçük gri "kapalı" rozeti. Üzerine gelince "TV: Açık" ya da "TV: Kapalı" yazar.
- Durum CCD API'siyle okunur (`QueryDisplayConfig`, tüm yollar): TV'nin etkin bir yolu varsa açık, yalnızca etkin olmayan
  yolu varsa kapalı. TV, TvEkranGecis'in `ayarlar.json`'undaki EDID anahtarı (`GSM0001`) ve adıyla (`LG TV`) tanınır;
  dosya yoksa adında "TV" geçen tek ekran (birden çoksa HDMI olan) alınır. Windows ekran ayarı değişince
  (`DisplaySettingsChanged`) hemen, ayrıca en geç 3 sn'de bir ve tıklamadan 0,7 / 1,8 / 4 sn sonra yeniden okunur.
  Durum değişimleri hata.log'a ("TV durumu: ...").
- TV simgesine tıklamak sıçrama ve Genie başlatmaz (araç pencere açmaz).
- Testler: kısayol hedefinin tanınması, ayarlar.json ipucu, Kasa'daki gerçek üç ekranla açık/kapalı/bilinmiyor, iki TV'de HDMI tercihi, Türkçe metinler.

## 1.6.11 (2026-11-18)
- Arama panelinde, kutunun altında küçük bir **Everything** anahtarı (Apple tarzı). Ayarlar'daki "Aramada Everything
  kullan" ile aynı ayar (`SearchWithEverything`), değişince `ayarlar.json`'a yazılır. Açılınca Everything çalışmıyorsa
  dock onu arka planda başlatır (`Everything.exe -startup`, pencere açılmaz) ve dosyaları Everything ile arar; kapatılınca
  Windows aramasına döner ve yalnızca dock'un kendi başlattığı Everything'i `-exit` ile kapatır. Böylece Everything'in
  Windows açılışında başlaması gerekmez.
- WARP: Cloudflare WARP artık Windows açılışında başlamayabilir. Dock'taki WARP'a bağlanmak için tıklanınca arayüzü
  (tepsi) çalışmıyorsa önce o başlatılır, sonra `warp-cli connect`. Bağlantıyı keserken arayüz açılmaz.
- Testler: Everything.exe'nin yeri (Program Files, sonra x86), başlatma/kapatma argümanları, WARP arayüzü yalnızca bağlanırken.

## 1.6.10 (2026-11-17)
- Sıfırdan açılan uygulamalarda Genie çoğu zaman oynamıyordu. Kök neden: hata.log'da "İlk açılış Genie: bulundu
  (Notepad)" ardından "atlandı (Notepad): simge hedefi yok". Simge hedefi `IsVisible` şartı arıyordu; dock genelde
  kenarda saklı (görünmez pencere) olduğu için hedef hiç bulunamıyordu.
- Hedef artık dock saklıyken de hesaplanır (`LaunchTarget`): dock penceresinin ekrandaki yeri + simgenin pencere içindeki
  yeri × o ekranın DPI'si; kayma animasyonunun ötelemesi çıkarılır (simgenin dock açıldığındaki yeri). Simgesi olmayan
  yeni uygulamada hedef, simgenin dock'ta belireceği yer (son simgenin ardı).
- Mac'teki gibi: ilk açılışta saklı dock Genie süresince yay animasyonuyla kısa süre belirir (1,5 sn tutulur, sonra her
  zamanki 0,6 sn gecikmeyle saklanır). Tam ekranda, oyun öndeyken, kullanıcı gizlediyse ya da animasyonlar kapalıysa
  gösterilmez. hata.log: "İlk açılış Genie: dock kısa süre gösterildi".
- Dock araması ("word" yazınca yalnızca .grok\bundled\skills altındaki xsd/tcl/jdk dosyaları): Everything ayarı doğru okunuyordu
  (kapalı; Everything çağrılmıyordu). Kök neden: Windows Search dizini `SCOPE='file:'` ile tüm dizinde aranıyordu (program
  ve araç klasörleri dahil); Kasa'da Microsoft Word kurulu olmadığından Uygulamalar boş kalıyordu. Düzeltme: sıralama
  her iki kipte Uygulamalar → Ayarlar/Denetim Masası → Dosyalar; uygulamalar Uygulamalar klasörü (UWP/Mağaza/Office) +
  Başlat menüsü kısayolları (kullanıcı ve ortak), kelime tam eşleşmesi (90: "word" → "Microsoft Word") ve baş harf
  eşleşmesi; dosyalar yalnızca Masaüstü/Belgeler/İndirilenler/Resimler, AppData/.grok/Tools/dist/node_modules/sistem
  klasörleri hariç (Everything açıkken de). Uygulama bulunamazsa durum satırı söyler. Enter en üstteki öğeyi açar.
- Testler: gizli dock hedefi (kayma çıkarılır), DPI, yeni simge yeri, gösterim koşulları, tutma ve saklanma süresi.

## 1.6.9 (2026-11-17)
- Dock bulunduğu ekrana sığar (`DockFit`): 1.6.8'de ikinci ekranda (1920 px, 96 dpi) 2015 px'lik şerit taşıyordu.
  Kullanılabilir genişlik = çalışma alanı − 2×8 DIP (o ekranın DPI'siyle). Sığmazsa: orantılı ölçek (≥ %70) → ağ/WARP/
  disk/CPU-RAM kompakt grup (2 satır, %50) → taşma menüsü "»" (ekran görüntüsü, pil, tepsi, kompakt grup, AI, arama
  sırasıyla). Saat, ses, uygulamalar, Başlat hep görünür. Sığan ekranda değişiklik yok. Kararlar hata.log'a ("Dock yerleşim").
- Hover büyütme katmanı şeridin ekranına kırpılır, büyüyen simge kenarda içeri itilir.
- Testler: Kasa'nın gerçek iki ekranı ve 2015 px şerit, DPI'ya göre kullanılabilir genişlik, kompakt grup ve taşma.

## 1.6.8 (2026-11-17)
- Dock fareyi takip eder (çoklu ekran): saklı dock, fare hangi monitörün dış dock kenarına giderse orada belirir
  (MonitorFromPoint, GetDpiForMonitor, Per-Monitor V2 piksel yerleşimi). Ekranlar arası ortak kenar tetiklemez
  (`DockMonitors.AtOuterEdge`). Tam ekran/oyun monitör başına (`ForegroundIsFullscreenOn`). Arama paneli ve
  önizleme dock'un ekranında. Ayarlar: "Dock fareyi takip etsin" (varsayılan açık), "Yalnızca ana ekran".
- Testler: Kasa'nın gerçek ekran düzeni, ortak kenar, monitör seçimi, DPI dönüşümü, varsayılan ayarlar.

## 1.6.7 (2026-11-17)
- WhatsApp Web PWA dock'tan küçültülemiyordu. Kök neden: Chrome pencere AUMID'sinde uygulama kimliğini ortadan kısaltıyor
  (`--app-id=hnpfjngllnobngcgfapefoaidbinmjnm` → `Chrome._crx_hnpfjngllnfapefoaidbinmjnm`); anahtar tutmadığı için pencere
  sabitlenmiş simgeye bağlanmıyor, tıklama yeni başlatma sayılıyordu. `AppGrouping.SameCrx/SameKey/Resolve`: kısaltılmış
  kimlik baş+son olarak eşleşir; olmazsa Chromium penceresinin başlığı PWA kısayolunun adıyla birebir aynıysa o simge.
- İlk açılış Genie'si sistem genelinde (EVENT_OBJECT_SHOW + AUMID/exe): dock dışından açılanlar ve 5 sn'den geç pencere
  açan uygulamalar (Grok Bot/Electron) da simgeden açılır; dock'ta olmayan uygulama yeni simgesinden. Kararlar hata.log'a
  ("İlk açılış Genie: bulundu/oynatıldı/zaman aşımı/atlandı ve nedeni").
- Testler: kısaltılmış Chrome kimliği (Kasa'daki gerçek değerler), başlık yedeği, pencere şekli/UAC elemesi.

## 1.6.6 (2026-11-17)
- Ses bölümü onarıldı. Kök neden: Mac menü çubuğu (Gravitone) aynı CLSID için kendi `[ComImport] MMDeviceEnumerator`
  sınıfını tanımlıyor ve açılışta önce oluşturuyordu; .NET bu COM nesnesini ilk sınıf türüyle eşlediği için dock'un
  `new MMDeviceEnumerator()` çağrısı InvalidCastException veriyor, hata yutulduğu için aygıt listesi boş, kaydırıcı
  etkisiz kalıyordu. Nesneler artık CoCreateInstance ile doğrudan arayüz olarak alınır; çağrılar adanmış MTA iş
  parçacığında (`ComWorker`), hatalar hata.log'a yazılır.
  Çıkış/giriş aygıtları, varsayılan seçimi (IPolicyConfig; olmazsa ayarlar), gerçek ses/sessiz, mikrofon sessiz,
  klavye ses tuşlarının yansıması.
- Finder tarzı menü çubuğu: Win32 menüsü (WM_COMMAND) → UI Automation menü çubuğu → işlevli genel menüler;
  uygulama menüsü (hakkında, gizle, diğerlerini gizle, çık); masaüstünde Gezgin menüleri (Git, Geri Dönüşüm Kutusu).
- Chrome PWA'ları (WhatsApp Web vb.) AppUserModelID ile ayrı gruplanır; Chrome'a tıklamak PWA penceresini etkilemez.
- İlk açılışta Genie: dock'tan başlatılan uygulama/PWA/dosya/klasörün ilk penceresi simgeden büyüyerek açılır.
- Testler: gruplama, menüler, kısayollar, ilk açılış Genie kuralları, boş kare denetimi, ses iş parçacığı.

## 1.6.5 (2026-11-17)
- Apple tarzı hareket (yay/spring, kesilebilir): hover büyütme, kullanım/ses/disk/sistem panelleri, sağ tık menüleri,
  otomatik gizlenip belirme ve Başlat zıplaması. Paneller dock'tan küçük, bulanık ve saydam başlayıp hafif taşmayla
  oturur; kapanış kısa ve taşmasız. Genie'de küçültme yumuşak başlar, geri açılma hızlı başlayıp yumuşak oturur.
- İlkeler ve değerler: docs/APPLE-HAREKET.md.

## 1.6.4 (2026-11-17)
- Pencerenin kendi küçültme düğmesi ya da Win+Aşağı ile küçültmede de Genie oynar; dock'tan geri açılış Genie ile büyür.
  Öndeki pencerenin görüntüsü arka planda alınır; Windows'un küçültme animasyonu yalnızca o pencere için kapatılır.
  Tam ekranda ve oyunlarda devre dışı.
- Kullanım, ses, disk ve sistem panelleri ile sağ tık menüleri masaüstüne, başka pencereye ya da ikinci monitöre
  tıklayınca ve Esc ile kapanır.

## 1.6.3 (2026-11-17)
- Windows görev çubuğunu kaldırma varsayılan olarak açık; Explorer'ın çubuğu ayrı bir iş parçacığında anında gizlenir,
  tam ekrandan çıkışta kısa süreli görünme giderildi.
- Dock otomatik gizlenir; imleç alt kenara gelince kayarak çıkar.
- Genie, basış anındaki ön pencereyi hedefler.

## 1.6.2 (2026-11-17)
- Klasik dock yeniden varsayılan. Uygulama simgelerinde Mac dalga büyütmesi, açılış sıçraması ve Genie.
- Üst menü çubuğu klasik düzende de açık.

## 1.6.1 (2026-11-17)
- Mac dock ile widget şeritleri tek şeritte, üst üste binmez (daralma, çoklu monitör, DPI).

## 1.6 (2026-11-16)
- Ad Kuti Dock oldu; ayarlar ve Cursor oturumu `%APPDATA%\KutayDock`'tan taşınır.
- Gravitone (MIT) tabanlı Mac dock motoru: dalga büyütme, sıçrama, GPU Genie, akrilik plaka, üst menü çubuğu,
  klasör yığınları, Geri Dönüşüm Kutusu, sürükleyerek sıralama, çoklu monitör, bekçi süreci.

## 1.5 (2026-11-16)
- Büyütme ve sıçrama animasyonları, görev çubuğunu kaldırma, klasör boyutları, Windows optimizasyonu paneli,
  ses çıkış aygıtı seçimi, Cloudflare WARP, tam tarih, Windows benzeri arama.

## 1.4 ve 1.4.1 (2026-11-16)
- Tam ekran videoda gizlenme, sol ve sağ kenarda dikey dock, Everything araması.

## 1.3 – 1.3.2 (2026-11-16)
- İsteğe bağlı Cursor girişi (DPAPI), Grok Bot ve Cursor kullanımı, yer ayırmayan yüzen dock.

## 1.0 – 1.2 (2026-11-16)
- İlk sürüm: dock, widget'lar, ayarlar, tepsi; ardından limitler, depolama, ShareX ve canlı pencere önizlemesi.
