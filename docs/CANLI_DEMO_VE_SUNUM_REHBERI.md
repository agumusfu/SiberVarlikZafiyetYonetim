# YMH219 Canlı Demo, Sunum Konuşma Akışı ve Jüri Soru-Cevap Rehberi

**Proje:** Siber Varlık ve Zafiyet Yönetim Sistemi  
**Öğrenci:** 250542016 Abdullah GÜMÜŞ  
**Sunum Dosyaları:** `docs/250542016_Abdullah_Gumus_Sunum.pptx` (PowerPoint) ve `docs/250542016_Abdullah_Gumus_Sunum.pdf` (16:9 PDF yedek)  
**Toplam Hedef Süre:** **7 – 8 dakika** *(~3,5 dk slayt + ~3,5 dk canlı uygulama demosu + soru-cevap)*

---

## 1. Sunuma Çıkmadan 5 Dakika Önce Kontrol Listesi

1. **Uygulamayı bir kez önceden başlatıp hazır tut:** İlk açılışta varsa DevExpress 30 günlük deneme penceresini kapatmış ol; sunum sırasında bekleme yaşanmasın.
2. **Temiz örnek veritabanı kontrolü:** Daha önce deneme amaçlı bozuk/garip test kayıtları eklediysen `%LocalAppData%\SiberVarlikZafiyetYonetim\siber_varlik.db` dosyasını silip uygulamayı bir kez aç; temiz örnek envanter otomatik oluşur.
3. **Google Gemini Tokenı (varsa):** `Ayarlar ve Denetim` ekranından kendi Gemini tokenını girip **Bağlantıyı Test Et** ile yeşil onayı gör. *(İnternet kesikse veya kota doluysa hiç panik yapma — yerleşik **ML.NET 6.0** otomatik çalışıyor, bunu da özellikle güçlü özellik olarak anlat!)*
4. **Örnek toplu aktarım dosyası hazır olsun:** Raporlar sayfasından bir kez **Örnek Tarama Şablonu (JSON)** dosyasını Masaüstüne kaydet; canlı demoda 10 saniyede toplu aktarım gösterebilirsin.
5. **Terminal sekmesi açık dursun:** Proje klasöründe bir PowerShell sekmesi hazır olsun (`dotnet test SiberVarlikZafiyetYonetim.sln` komutunu tek Enter ile çalıştırmak için).
6. **Sunum PDF yedeği:** Tahta bilgisayarında PowerPoint yoksa veya font kayması olursa `docs/250542016_Abdullah_Gumus_Sunum.pdf` dosyasını tarayıcıda `F11` tam ekran aç.

---

## 2. Slayt Bazlı Kısa Konuşma Akışı (~3,5 Dakika)

*Her slaytın altında PowerPoint'in "Sunucu Görünümü"nde (Presenter View) görebileceğin konuşmacı notları da gömülüdür. Slaytları tek tek okumak yerine şu öz cümlelerle hızlı geç:*

- **Slayt 1 — Kapak (15 sn):** "Merhaba hocalarım, 250542016 Abdullah Gümüş. Bugün Nesne Tabanlı Programlama dönem projem olan Siber Varlık ve Zafiyet Yönetim Sistemini kısaca mimari ve OOP yönüyle tanıtıp ardından canlı demo yapacağım."
- **Slayt 2 — Problem ve Amaç (30 sn):** "Kurumlarda sunucu, güvenlik duvarı, web ve veritabanı açıklarını Excel'de takip etmek sürdürülebilir değil. Ayrıca sadece CVSS skoru yetmiyor; internete açık bir firewall ile iç ağdaki bir veritabanının riski aynı değil. Bu yüzden polimorfik risk çarpanı ve SLA gecikmesiyle 0–100 arası güvenlik duruş puanı üreten bir masaüstü uygulaması geliştirdim."
- **Slayt 3 — Mimari ve Teknolojiler (30 sn):** "Uygulamayı arayüz, iş mantığı ve veritabanı karışmasın diye 4 ana katman (Core, Data, Business, UI), ayrı bir test projesi ve ayrı bir Windows Setup projesi olmak üzere 6 proje halinde kurguladım."
- **Slayt 4 — OOP ve Tasarım Desenleri (45 sn — EN ÖNEMLİ 20 PUANLIK KISIM):** "Ders kapsamında işlediğimiz neredeyse tüm kavramlar doğrudan iş mantığında çalışıyor: Property setter içinde kapsülleme (IP, URL şeması, CVE regex, CVSS 0–10), `BaseEntity` ve `abstract SiberVarlik` sınıfından türeyen 4 alt varlık, her alt sınıfta override edilen `RiskCarpaniHesapla()` ile çok biçimlilik, Dashboard'da çalışma zamanında değiştirilebilen **Strategy Pattern**, kısa ömürlü bağlam üreten `AppDbContextFactory` ve `IRepository<T>`."
- **Slayt 5 — Veritabanı (25 sn):** "SQLite ve EF Core 10 ile 5 ilişkisel tablo kurdum. 4 varlık alt sınıfı gereksiz JOIN olmaması için TPH kalıtımla `SiberVarliklar` tablosunda `VarlikTipi` ayrımcısıyla tutuluyor. Varlık silinirse zafiyetler Cascade, sorumlu silinirse geçmiş kaybolmasın diye SetNull oluyor."
- **Slayt 6–8 — Arayüz, Yüzey Tarama ve NVD (40 sn — hızlı geç, demoda göstereceksin):** "DevExpress 26.1 ile Açık/Koyu WXI temalı 7 ekran ve 4 modal form hazırladım. Canlı 12 port + TLS sertifika taraması, anahtarsız NIST NVD 2.0 CVE çekme ve JSON/CSV toplu aktarım özellikleri bulunuyor; bunları birazdan canlı göstereceğim."
- **Slayt 9 — Yapay Zeka (+10 puan zorunlu kriter, 30 sn):** "Yapay zeka tarafında tek API'ye bağımlı olmayan hibrit bir yapı kurdum: Varsayılan olarak Google Gemini (`x-goog-api-key` başlığı, 404 yedek model geçişi ve canlı model taraması) çalışıyor; token yoksa veya internet koparsa yerleşik **ML.NET 6.0** modeli çevrimdışı olarak kategori ve CVSS tahmini üretmeye devam ediyor."
- **Slayt 10 — Raporlar, 58 Test & Setup (25 sn):** "Güvenlik uygulamasının kendisinin de güvenli olması için 58 xUnit testiyle SQL Injection, HTML XSS, CSV Formula Injection ve bozuk yedek geri yükleme senaryolarını doğruladım. Ayrıca tek tıkla kurulan `SiberVarlik_Setup.exe` paketini hazırladım."
- **Slayt 11 — Canlı Demo Geçişi:** "Şimdi slaytı küçültüp uygulamayı canlı olarak göstereyim."

---

## 3. Adım Adım Canlı Demo Senaryosu (~3,5 Dakika)

Uygulamayı açtıktan sonra sırayla şu 6 adımı yap (her adım 25–40 saniye):

### Adım 1 — Genel Bakış (Dashboard), Strategy Deseni ve Tema (35 sn)
1. Dashboard açıldığında **Kurumsal Güvenlik Puanını (`53 / 100 · D`)**, 2 DevExpress `ChartControl` grafiğini ve alt toplamlı risk tablosunu göster.
2. Üstteki **Risk Hesaplama Stratejisi** kutusunu **`SLA Ağırlıklı Kurumsal Risk`** → **`Standart CVSS × Varlık Çarpanı`** olarak değiştir.
   - *Söyle:* "Gördüğünüz gibi Strategy Pattern sayesinde çalışma zamanında formülü değiştirdiğimde tablodaki risk skorları ve bar grafiği anında yeniden hesaplanıyor."
3. Sağ üstteki **Açık Tema / Koyu Tema** anahtarını bir kez açıp kapat (`WXI Darkness` ↔ `WXI Default`).

### Adım 2 — Siber Varlıklar ve Canlı Yüzey / TLS Denetimi (40 sn)
1. Sol menüden **Siber Varlıklar** sayfasına geç.
2. Farklı varlık satırlarına (Ağ Cihazı, Sunucu, Web Uygulaması, Veritabanı) tıklayarak alttaki **Polimorfik Teknik Özet** bandının her sınıfta farklı detay ve çarpan gösterdiğini vurgula.
3. **Yeni Varlık** butonuna bas → Varlık Tipini değiştirerek form alanlarının dinamik değiştiğini göster → **IP adresine `999.999.1.1`** yazıp Kaydet'e basarak **kapsülleme doğrulama uyarısını (`DogrulamaException`)** canlı kanıtla, sonra İptal ile kapat.
4. Bir web varlığı (veya `Öğrenci Bilgi Sistemi Portalı` / geçerli bir hedef) seçip **Güvenlik Yüzeyi ve TLS Tara** butonuna bas → açılan `YuzeyTaramaForm` üzerinde port sonuçlarını, TLS özetini ve **Bulguları Zafiyete Dönüştür** butonunu göster.

### Adım 3 — Zafiyet Yönetimi, NIST NVD 2.0 ve ML.NET Tahmini (45 sn)
1. Sol menüden **Zafiyet Yönetimi** sayfasına geç; tablodaki kırmızı SLA ihlali vurgularını, alt toplam ortalamasını (`Ort: 7,57`) ve alttaki **Aksiyon Geçmişi** tablosunu göster.
2. **Yeni Zafiyet** butonuna bas:
   - *İnternet varsa:* CVE kutusuna **`CVE-2024-6387`** yazıp **NIST NVD'den Çek** butonuna tıkla → 1-2 saniyede gerçek OpenSSH *regreSSHion* zafiyetinin CVSS skoru, CWE kodu ve açıklamasının otomatik dolduğunu göster!
   - *Hemen ardından:* **ML.NET ile Kategori ve CVSS Tahmin Et** butonuna bas → altta yerel makine öğrenmesi modelinin güven yüzdesiyle tahmin ürettiğini göster.
   - İstersen kaydet (veya iptal et) ve mevcut bir zafiyette **Aksiyon Notu** eklemenin alt tabloya hemen düştüğünü göster.

### Adım 4 — Yapay Zeka Asistanı ve Çözüm Önerisi (40 sn)
1. Sol menüden **Yapay Zeka Asistanı** sayfasına geç.
2. Üstten sağlayıcı (`Gemini`), model (`gemini-3.5-flash-lite`) ve **Canlı Modelleri Tara** kontrollerini göster.
3. Hızlı soru butonlarından **"Kritik Risk Özeti"** veya **"Haftalık Yama Planı"** butonuna bas.
   - *Gemini tokenı aktifse:* Canlı Türkçe AI yanıtı envanterdeki gerçek CVE ve varlık adlarıyla döner.
   - *Token yoksa / internet kesikse:* Yerleşik ML.NET motoru anında yanıt döner; *"Gördüğünüz gibi internet veya API kotası olmasa bile sistem çökmüyor, yerleşik ML.NET motoru otomatik devralıyor"* diye vurgula.
4. *(Vaktin kalırsa)* Zafiyet Yönetimi'nde bir satır seçip **AI Çözüm Önerisi** ile 3 başlıklı teknik rehberi göster.

### Adım 5 — Raporlama (.pdf / HTML) ve SQLite Yedekleme (25 sn)
1. **Raporlar ve Yedekleme** sayfasına geç.
2. **Baskı Önizlemeyi Aç** butonuna basıp DevExpress `PrintingSystem` yatay rapor penceresini ve PDF aktarım menüsünü göster (veya **HTML Rapor Oluştur** ile tarayıcıda şık yönetici raporunu aç).
3. **Veritabanı Yedeği Al (.db)** ve **Yedekten Geri Yükle** kartlarını kısaca belirt (SQLite Online Backup + başlık doğrulaması).

### Adım 6 — Denetim Günlüğü ve 58/58 Otomatik Test (25 sn)
1. **Ayarlar ve Denetim** sayfasına geç → az önce yaptığın tüm işlemlerin **Audit Log** tablosuna `admin` kullanıcısıyla saat-dakika kaydedildiğini göster.
2. Hazır bekleyen PowerShell terminaline geçip `dotnet test SiberVarlikZafiyetYonetim.sln` çalıştır → **2 saniyede `Başarılı: 58, Başarısız: 0`** çıktısını göster.
3. **Slayt 12 (Teşekkürler)** ekranına dön ve soruları al.

---

## 4. Canlı Demo B Planı (Terslik Olursa)

| Olası Aksaklık | Ne Yapmalısın? |
|---|---|
| **Sınıfta internet yok / yavaş** | NIST NVD yerine doğrudan **ML.NET ile Kategori ve CVSS Tahmin Et** butonunu göster; Yapay Zeka Asistanında da **yerleşik ML.NET** çevrimdışı modunun kusursuz çalıştığını özellikle artı puan olarak anlat. |
| **Gemini API 429 / kota uyarısı** | Kod zaten otomatik olarak yedek modele geçip başarısız olursa yerleşik ML.NET yanıtına düşüyor; *"Dayanıklılık gereği fallback mekanizması yazdım, canlı gördüğünüz gibi sistem kesintiye uğramıyor"* de. |
| **Okul ağı port taramasını engelliyor** | `127.0.0.1` (localhost) veya demo varlığı üzerinden tarama formunu göster; *"Güvenlik duvarı engeli olan ağlarda bile uygulama donmadan asenkron zaman aşımıyla rapor üretiyor"* de. |
| **PowerPoint açılmıyor / bozuk** | `docs/250542016_Abdullah_Gumus_Sunum.pdf` dosyasını Edge'de tam ekran (`F11`) aç — tasarım birebir aynıdır. |

---

## 5. Hocanın Sorabileceği 15 Teknik Soru ve Net Cevaplar

1. **"Kalıtım ve çok biçimliliği tam olarak nerede kullandın?"**  
   → `SiberVarlik.Core` içinde soyut `BaseEntity` ve soyut `SiberVarlik` sınıfları var. Ondan `SunucuVarlik`, `AgCihaziVarlik`, `WebUygulamaVarlik` ve `VeritabaniVarlik` türüyor. Her biri `RiskCarpaniHesapla()`, `VarsayilanTaramaPortuGetir()` ve `TeknikOzetGetir()` metotlarını kendi alanlarına göre `override` ediyor. Örneğin `VeritabaniVarlik` şifreleme kapalıysa ek çarpan ekliyor, `AgCihaziVarlik` internete açıksa risk çarpanını yükseltiyor.

2. **"Strategy Pattern'i neden kullandın, `if/else` yapsan olmaz mıydı?"**  
   → `IRiskHesaplamaStratejisi` arayüzünü `StandartCvssRiskStratejisi` ve `SlaAgirlikliKurumsalRiskStratejisi` sınıfları uyguluyor. Open/Closed prensibi gereği yarın üçüncü bir risk modeli (ör. EPSS ağırlıklı risk) eklemek istediğimde `ZafiyetService` kodunu değiştirmeden yeni sınıf ekleyip enjekte edebiliyorum.

3. **"Veritabanında 4 farklı varlık sınıfını EF Core'a nasıl eşledin?"**  
   → `AppDbContext.OnModelCreating` içinde `HasDiscriminator<string>("VarlikTipi")` kullanarak **Table-Per-Hierarchy (TPH)** kalıtım eşlemesi yaptım. Böylece 4 alt tür tek `SiberVarliklar` tablosunda tutuluyor ve tüm varlıkları tek sorguda, JOIN maliyeti olmadan polimorfik liste olarak çekebiliyorum.

4. **"Neden doğrudan `AppDbContext` değil de `AppDbContextFactory` kullandın?"**  
   → İlk prototipte tek bir uzun ömürlü `AppDbContext` kullandığımda art arda güncelleme/silme işlemlerinde EF Core entity tracking çakışması yaşadım. İşlem başına kısa ömürlü bağlam üreten `IAppDbContextFactory` desenine geçince hem tracking çakışmaları bitti hem de bellek yönetimi temizlendi.

5. **"Bir sorumlu veya bir varlık silindiğinde bağlı zafiyetlere ne oluyor?"**  
   → İkisinin iş kuralı farklı: Bir `SiberVarlik` silindiğinde ona bağlı `Zafiyetler` anlamsız kalacağı için `DeleteBehavior.Cascade` tanımladım. Ama bir `Sorumlu` işten ayrılıp silindiğinde geçmiş zafiyet ve aksiyon kayıtları silinmemeli; bu yüzden orada `DeleteBehavior.SetNull` kullandım.

6. **"Kapsülleme (Encapsulation) için somut örnek gösterir misin?"**  
   → `SiberVarlik.IpAdresi` setter'ında `IPAddress.TryParse` kontrolü var, geçersiz IP gelirse `DogrulamaException` fırlatıyor. `WebUygulamaVarlik.Url` yalnızca `http`/`https` şemalarını kabul ediyor (`javascript:` veya `file:` engelleniyor). `Zafiyet.CvssSkoru` 0–10 aralığını, `CveKodu` ise regex formatını zorunlu tutuyor.

7. **"Yapay zeka kısmında API anahtarını nerede saklıyorsun, GitHub'a attın mı?"**  
   → Kesinlikle repoya koymadım; `.gitignore` içinde `appsettings.local.json` hariç tutulu. Anahtar yalnızca kullanıcının yerel `%LocalAppData%\SiberVarlikZafiyetYonetim\appsettings.local.json` dosyasında veya `GEMINI_API_KEY` ortam değişkeninde duruyor ve Google API'ye URL içinde değil `x-goog-api-key` HTTP başlığıyla gönderiliyor.

8. **"ML.NET tam olarak ne yapıyor, hazır kural tabanlı `if` değil mi?"**  
   → Hayır, gerçek `Microsoft.ML` 6.0 kütüphanesiyle uygulama başlangıcında eğitim verisi üzerinde `FeaturizeText` + `SdcaMaximumEntropy` (çok sınıflı kategori sınıflandırma) ve `Sdca` (CVSS skoru regresyonu) pipeline'ları eğitiliyor ve olasılık/güven yüzdesiyle gerçek tahmin üretiyor.

9. **"CSV Formula Injection ve HTML XSS testlerin neyi kontrol ediyor?"**  
   → Zararlı bir zafiyet başlığı `=CMD|' /C calc'!A0` veya başında boşlukla `   =1+1` girilip CSV'ye aktarılırsa Excel bunu formül olarak çalıştırabilir. `GuvenliDisaAktarimYardimcisi` baştaki boşlukları da kontrol edip tek tırnakla nötralize ediyor. HTML raporda da tüm metinler `WebUtility.HtmlEncode` ile kaçırılıyor; bunların tamamı `SecurityVulnerabilityTests.cs` içinde otomatik test ediliyor.

10. **"SQLite yedeğini neden `File.Copy` ile değil de Online Backup API ile aldın?"**  
    → Uygulama açıkken SQLite dosyası aktif bağlantıya ve WAL günlüğüne sahip olabilir; düz `File.Copy` bozuk yedek üretebilir. `SqliteConnection.BackupDatabase` kullanarak canlı bağlantıyı bozmadan tutarlı yedek alıyorum; geri yüklerken de dosyanın ilk 16 baytının `"SQLite format 3\0"` başlığına sahip olduğunu doğrulayıp `Pooling=False` ile kilit hatasını önlüyorum.

11. **"NIST NVD 2.0 API'si ücretli mi, anahtar istiyor mu?"**  
    → Hayır, ABD Ulusal Standartlar ve Teknoloji Enstitüsü'nün (NIST) resmi açık REST API'sidir; anahtarsız çalışır ve gerçek CVSS v3.1/v4.0 puanını, vektörünü, CWE kodunu ve açıklamasını döndürür.

12. **"Canlı port taraması arayüzü dondurmuyor mu?"**  
    → Hayır, `AgGuvenlikDenetciService` 12 TCP portunu `async/await` ve `Task.WhenAll` ile paralel, kısa zaman aşımıyla tarıyor; UI iş parçacığı hiçbir zaman bloklanmıyor.

13. **"Setup (.exe) dosyasını nasıl ürettin?"**  
    → Çözümde `SiberVarlik.Setup` adında 4 adımlı bir kurulum sihirbazı projesi yazdım. `scripts/build_setup.ps1` önce uygulamayı Release yayınlayıp `AppPayload.zip` olarak sıkıştırıyor, ardından bu arşivi `PublishSingleFile` ile tek `SiberVarlik_Setup.exe` içine gömüyor. Kurulum sırasında Zip Slip yol kontrolü de yapıyor.

14. **"Projeyi geliştirirken en çok hangi teknik sorunda zorlandın?"**  
    → Üç somut örnek verebilirim: (1) Uzun ömürlü `AppDbContext` tracking çakışmalarını `AppDbContextFactory` ile çözdüm. (2) Windows %150 High-DPI ölçeklemesinde DevExpress etiket/buton kesilmelerini `PerMonitorV2` ve `TableLayoutPanel` düzeniyle giderdim. (3) Google'ın `gemini-2.5-flash` modelini emekli edip 404 döndürmesini yakalayınca `gemini-3.5-flash-lite` varsayılanına geçip 404/503'te otomatik yedek model zinciri ekledim.

15. **"Bu projeyi bir şirkette gerçek ortamda kullanmak isteseydin ilk ne eklerdin?"**  
    → Raporun 4. bölümünde de belirttiğim gibi ilk olarak parola özetlemeli çok kullanıcılı oturum ve rol bazlı yetkilendirme (RBAC), ardından ağ üzerindeki birden fazla analistin eşzamanlı çalışabilmesi için EF Core bağlantı ayarını SQLite'tan PostgreSQL'e çevirme ve gece çalışan zamanlanmış tarayıcı servisi eklerdim.
