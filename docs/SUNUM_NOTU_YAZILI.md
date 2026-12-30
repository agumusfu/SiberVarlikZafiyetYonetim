# Siber Varlık ve Zafiyet Yönetim Sistemi — Kısa Sunum Konuşma Notu (Sadece Yazılı)

**Öğrenci:** 250542016 Abdullah GÜMÜŞ · **Ders:** YMH219 Nesne Tabanlı Programlama  
**Kullanım Amacı:** Bu not sadece metinden oluşur; sunum öncesi telefondan okumak veya tek/çift sayfa çıktı alıp elinde tutmak için hazırlanmıştır. Görselli rehber için [SUNUM_NOTU_GORSELLI.pdf](SUNUM_NOTU_GORSELLI.pdf) dosyasına bakabilirsin.

---

## 1. Tek Cümlede: Bu Proje Tam Olarak Ne İşe Yarar?

> **Siber Varlık ve Zafiyet Yönetim Sistemi**, bir kurumun tüm sunucu, güvenlik duvarı, web uygulaması ve veritabanlarındaki güvenlik açıklarını tek merkezde toplayan; her varlığın önemine ve gecikme süresine göre risk sırası çıkaran; canlı port/TLS taraması ve yapay zeka (Google Gemini + ML.NET) ile çözüm rehberi üreten bir C# masaüstü uygulamasıdır.

---

## 2. 30 Saniyelik Hızlı Açılış (Hoca "Kısaca ne yaptın?" dediğinde)

"Merhaba hocalarım, ben Abdullah Gümüş. Bir kurumda onlarca sunucu, güvenlik duvarı, web sitesi ve veritabanı bulunuyor ve her gün yeni güvenlik açıkları (CVE) ortaya çıkıyor. Bunları Excel'de takip etmek hem zor hem de hangi açığın önce kapatılacağını söylemiyor; çünkü internete açık bir güvenlik duvarındaki açıkla iç ağdaki şifreli bir veritabanındaki açık aynı riskte değil.

Benim geliştirdiğim masaüstü uygulaması tam olarak bunu çözüyor: Kurumdaki siber varlıkları 4 farklı sınıf halinde yönetiyor, resmi NIST NVD veritabanından canlı CVE bilgisi çekiyor, seçilen hedefin portlarını ve HTTPS sertifikasını canlı tarıyor, risk puanı ve SLA gecikmesi hesaplayıp Google Gemini ve yerleşik ML.NET ile çözüm önerisi sunuyor."

---

## 3. Sistem Nasıl Çalışır? (5 Adımda İş Akışı)

1. **Varlıkları Tanır (Envanter):** Sunucu, Ağ Cihazı, Web Uygulaması ve Veritabanı kayıtlarını tutar. Her türün kendi risk çarpanı vardır (örneğin şifrelemesiz veritabanı veya internete açık ağ cihazı daha yüksek risk alır).
2. **Canlı Yüzey Taraması Yapar:** Seçili varlığın 12 kritik TCP portunu paralel tarar, web sitesi varsa HTTPS/TLS sertifikasının geçerliliğini ve kalan gün sayısını canlı ölçer; bulduğu riskleri tek tıkla zafiyet kaydına dönüştürür.
3. **Zafiyetleri Otomatik Doldurur ve Süre Takibi Yapar (SLA):** Standart bir CVE kodu (ör. `CVE-2024-6387`) girildiğinde resmi **NIST NVD 2.0** API'sinden CVSS skoru, CWE ve açıklamayı otomatik çeker; ayrıca JSON/CSV tarama raporlarını toplu aktarır. Kritik açıklar için 24 saat, yüksek açıklar için 72 saat SLA sayacı tutar ve gecikenleri kırmızı uyarır.
4. **Yapay Zeka ile Analiz ve Çözüm Üretir:** Varsayılan olarak **Google Gemini** ile doğal dilde risk analizi, haftalık yama planı ve 3 adımlı teknik çözüm rehberi oluşturur. İnternet kesilirse veya API tokenı yoksa yerleşik **ML.NET 6.0** modeli devreye girerek çevrimdışı kategori/CVSS tahmini ve analiz üretmeye devam eder.
5. **Raporlar, Yedekler ve Kanıt Tutar:** Yatay PDF, Excel, XSS korumalı yönetici HTML raporu ve formül enjeksiyonu korumalı CSV çıktıları üretir. SQLite Online Backup ile canlı veritabanı yedeği alır, geri yüklerken dosya başlığını doğrular ve yapılan her işlemi **Denetim Günlüğü (Audit Log)** tablosuna kaydeder.

---

## 4. Hangi Ekran Ne İşe Yarar? (7 Modül Tek Satırda)

- **1. Genel Bakış (Dashboard):** Kurumun 0–100 / A–F güvenlik notunu, 2 canlı DevExpress grafiğini, risk tablosunu ve çalışma zamanında değiştirilebilen risk formülünü (Strategy Pattern) gösterir.
- **2. Siber Varlıklar:** 4 alt varlık türünün CRUD ekranıdır; altta polimorfik teknik özet bandı ve üstte **Canlı Port / TLS Yüzey Tarama** aracı vardır.
- **3. Zafiyet Yönetimi:** Tüm açıkların CVSS/SLA durumunu, sorumlu atamasını, alt panelde adım adım **Aksiyon Geçmişini** gösterir; NIST NVD çekme, ML.NET tahmini, JSON/CSV toplu aktarım ve tek tıkla AI çözüm önerisi buradadır.
- **4. Güvenlik Ekibi:** SOC/IT personelinin CRUD işlemleri ve her uzmanın açık/çözülen iş yükü takibi yapılır.
- **5. Yapay Zeka Asistanı:** Canlı envanter verisini okuyarak Gemini (varsayılan), Groq, OpenRouter, Ollama veya çevrimdışı ML.NET üzerinden Türkçe güvenlik sohbeti ve rapor özeti üretir.
- **6. Raporlar ve Yedekleme:** Yönetici HTML raporu, güvenli CSV, DevExpress Baskı Önizleme / PDF / Excel, örnek tarama şablonları ve SQLite canlı yedekleme / geri yükleme merkezidir.
- **7. Ayarlar ve Denetim:** API tokenlarının güvenli yerel kaydı (repoya asla yazılmaz), bağlantı testi, canlı Gemini model taraması ve tüm sistem hareketlerinin kaydedildiği **Audit Log** tablosu buradadır.

---

## 5. Hoca "OOP İlkelerini Nerede Kullandın?" Derse (15 Saniyelik Özet)

- **Kapsülleme:** Geçersiz IP (`999.999.1.1`), geçersiz CVE formatı, 0–10 dışı CVSS ve `javascript:` gibi zararlı URL şemaları doğrudan sınıf setter'larında `DogrulamaException` ile engellenir.
- **Kalıtım & Soyut Sınıflar:** `BaseEntity` ve `abstract SiberVarlik` sınıfından türeyen 4 somut sınıf (`SunucuVarlik`, `AgCihaziVarlik`, `WebUygulamaVarlik`, `VeritabaniVarlik`) vardır.
- **Çok Biçimlilik (Polimorfizm):** `RiskCarpaniHesapla()`, `VarsayilanTaramaPortuGetir()` ve `TeknikOzetGetir()` metotları her alt sınıfta kendi kurallarına göre `override` edilir.
- **Tasarım Desenleri:** Dashboard'da canlı değişen **Strategy Pattern** (`IRiskHesaplamaStratejisi`), güvenli kısa ömürlü bağlam için **Factory Pattern** (`AppDbContextFactory`) ve generic veri erişimi için **Repository Pattern** (`IRepository<T>`).
- **Veritabanı & Kalıtım Eşleme:** SQLite + EF Core 10 ile 5 ilişkisel tablo; 4 alt varlık sınıfı TPH (`VarlikTipi` ayrımcısı) ile tek sorguda okunur. Varlık silinince `Cascade`, sorumlu silinince geçmiş korunması için `SetNull` uygulanır.
- **Güvenlik & Test:** SQLi, XSS, CSV Formula Injection, API anahtarı başlık güvenliği ve yedek doğrulaması **58/58 xUnit** otomatik testiyle kanıtlanmıştır.

---

## 6. 6 Adımlı Hızlı Canlı Demo Sırası (~3 Dakika)

1. **Dashboard:** 0–100 güvenlik notunu göster → **Risk Stratejisini** değiştirip tablonun ve grafiğin anında değiştiğini göster → sağ üstten **Açık / Koyu Tema** geçişini göster.
2. **Siber Varlıklar:** İki farklı varlığa tıklayıp alttaki polimorfik özeti göster → **Yeni Varlık** ekranında geçersiz IP (`999.999.1.1`) yazıp doğrulama uyarısını göster → **Güvenlik Yüzeyi ve TLS Tara** ile canlı port/sertifika taramasını aç.
3. **Zafiyet Yönetimi:** **Yeni Zafiyet** aç → `CVE-2024-6387` yazıp **NIST NVD'den Çek** butonuna bas → hemen ardından **ML.NET Tahmin Et** butonuna basıp yapay zeka tahminini göster.
4. **Yapay Zeka Asistanı:** **"Kritik Risk Özeti"** veya **"Haftalık Yama Planı"** hızlı sorusuna bas; canlı Gemini yanıtını (internet yoksa çevrimdışı ML.NET yanıtını) göster.
5. **Raporlar & Yedekleme:** **HTML Rapor Oluştur** veya **Baskı Önizleme / PDF** çıktısını aç; SQLite canlı yedekleme kartını göster.
6. **Denetim & Testler:** **Ayarlar ve Denetim** ekranında yaptığın işlemlerin `admin` kullanıcısıyla Audit Log'a düştüğünü göster → terminalde `dotnet test SiberVarlikZafiyetYonetim.sln` çalıştırıp **58/58 Başarılı** çıktısıyla bitir.

---

## 7. Kısa Hatırlatmalar (Sunum Öncesi)

- **DevExpress Deneme Penceresi:** 30 günlük deneme süresi dolduğu için açılışta bir kez "Trial Version" bilgi ekranı çıkabilir; sunumdan önce uygulamayı açıp bu pencereyi kapatarak uygulamayı hazır beklet.
- **Temiz Örnek Veri:** Deneme yaparken veritabanını karıştırdıysan `%LocalAppData%\SiberVarlikZafiyetYonetim\siber_varlik.db` dosyasını silip uygulamayı yeniden aç; temiz örnek veriler otomatik oluşur (Gemini tokenın `appsettings.local.json` içinde ayrı durduğu için silinmez).
- **İnternet Kesilirse:** Hiç endişelenme; yerleşik **ML.NET 6.0** modeli internetsiz de anında yanıt ve tahmin üretiyor — bunu sistemin dayanıklılık avantajı olarak vurgula.
