# Siber Varlık ve Zafiyet Yönetim Sistemi

**Ders:** Nesne Tabanlı Programlama (2. Sınıf) — Dönem Projesi  
**Öğrenci:** Abdullah Gümüş  
**Öğrenci No:** 250542016  

---

## 1. Proje Tanıtımı

**Siber Varlık ve Zafiyet Yönetim Sistemi**, kurumsal BT altyapısındaki siber varlıkları (`Sunucu`, `Ağ Cihazı`, `Web Uygulaması`, `Veritabanı`) envanter altına alan, **resmi NIST NVD 2.0 API** üzerinden canlı CVE istihbaratı çeken, **paralel çoklu TCP port ve canlı TLS/SSL sertifika denetimi** yapan, tarayıcı raporlarını (JSON/CSV) toplu içe aktaran, **Kurumsal Güvenlik Duruş Puanı (0–100 / A–F)** ve değiştirilebilir risk stratejileri (**Strategy Pattern**) ile önceliklendiren, **DevExpress WinForms** arayüzlü ve **Google Gemini (Varsayılan) + Yerleşik ML.NET** destekli bir C# masaüstü uygulamasıdır.

## 2. Öne Çıkan Kurumsal Özellikler

- **Genel Bakış (Dashboard) & Kurumsal Güvenlik Puanı:**
  - **0–100 / A–F Kurumsal Güvenlik Duruş Kartı** (`ProgressBarControl`) + 4 canlı KPI kartı.
  - **DevExpress `ChartControl`**: Açık zafiyet kritiklik dağılımı (Doughnut) ve varlık bazlı risk skoru karşılaştırması (Yatay Çubuk Grafik).
  - Çalışma zamanında değiştirilebilir **Risk Hesaplama Stratejisi** (`SLA Ağırlıklı Kurumsal Risk` / `Standart CVSS × Varlık Çarpanı`) ve alt toplamlı (Footer Summary) risk tablosu.
- **Siber Varlık Envanteri & Canlı Güvenlik Yüzeyi Denetçisi:**
  - 4 somut alt varlık sınıfı (`SunucuVarlik`, `AgCihaziVarlik`, `WebUygulamaVarlik`, `VeritabaniVarlik`) için tam CRUD ve tip filtresi.
  - **Paralel Çoklu TCP Port & Canlı TLS/SSL Sertifika Denetimi (`SslStream`)**: 12 kritik kurumsal portu ve HTTPS sertifika geçerliliğini/süresini canlı tarar; tespit edilen bulguları tek tıkla **Zafiyet kaydına dönüştürür**.
- **Zafiyet Yönetimi (NIST NVD 2.0, CVSS, SLA & Toplu İçe Aktarım):**
  - **NIST NVD 2.0 Canlı CVE Çekme (Anahtarsız):** Standart bir CVE kodu (ör. `CVE-2024-6387`) girildiğinde resmi NIST NVD veritabanından CVSS skoru, vektörü, CWE tabanlı kategori ve açıklamayı otomatik doldurur.
  - **Toplu Tarama Raporu İçe Aktarma (JSON / CSV):** Güvenlik limitli (maks. 5 MB / 1000 satır), mükerrer korumalı toplu zafiyet aktarımı ve hazır örnek şablon üretici.
  - Zafiyet eklerken **ML.NET ile Kategori & CVSS Tahmini**, tek tıkla **AI Çözüm Önerisi** ve her adımda otomatik **Aksiyon Geçmişi**.
- **Yapay Zeka Güvenlik Asistanı (Varsayılan: Google Gemini + ML.NET):**
  - **Google Gemini (`gemini-3.5-flash-lite`)** varsayılan sağlayıcıdır (`GEMINI_API_KEY` / `GOOGLE_API_KEY` veya Ayarlar ekranı; anahtar `x-goog-api-key` HTTP başlığında gönderilir, asla repoya yazılmaz; emekli modellerde otomatik yedek model geçişi ve canlı Google model taraması bulunur).
  - Token girilmemişse yerleşik **ML.NET 6.0 (`SdcaMaximumEntropy` + `Sdca`)** makine öğrenmesi motoru kesintisiz çalışır; ayrıca **Groq**, **OpenRouter** ve anahtarsız **Ollama** (canlı model taramalı) desteklenir.
- **Güvenlik Ekibi, Raporlama, Yedekleme & Denetim Günlüğü:**
  - Sorumlu CRUD & iş yükü takibi, XSS korumalı **Yönetici HTML Raporu**, CSV Formula Injection korumalı **Güvenli CSV**, DevExpress **Excel/PDF/Baskı Önizleme**, **SQLite Online Backup & Doğrulamalı Geri Yükleme**, **Açık/Koyu WXI Tema** ve tüm işlemleri kaydeden **Audit Log**.

## 3. Kullanılan Teknolojiler

| Katman / Alan | Teknoloji |
| :--- | :--- |
| Geliştirme Ortamı & Dil | Visual Studio 2026 & C# (.NET 10.0) |
| Masaüstü Arayüz | Windows Forms + **DevExpress WinForms (26.1.7)** (`AccordionControl`, `NavigationFrame`, `GridControl` + Footer Summary, `ChartControl`, `ProgressBarControl`, `PrintableComponentLink`, `ToggleSwitch`, WXI Açık/Koyu Tema, Vektörel İkonlar) |
| Veritabanı & ORM | **SQLite** + **Entity Framework Core 10** (`AppDbContextFactory`, Code-First / TPH Kalıtım, 5 İlişkisel Tablo, SQLite Online Backup) |
| Yapay Zeka & İstihbarat | **Google Gemini API** (Varsayılan, `x-goog-api-key`) + **ML.NET (`Microsoft.ML` 6.0)** + Groq / OpenRouter / Ollama + **NIST NVD 2.0 API** |
| Test & Güvenlik | **xUnit** (**58 adet** birim, entegrasyon ve güvenlik testi: SQLi, XSS, CSV Injection, URL şema, API header, Gemini 404 fallback, NVD, Bulk Import, Restore, Surface Scan) |
| Sürüm Kontrolü | Git & GitHub |

## 4. Katmanlı Mimari ve OOP İlkeleri

```text
SiberVarlikZafiyetYonetim/
├── src/
│   ├── SiberVarlik.Core/       # Soyut sınıflar, 4 alt varlık sınıfı, kapsülleme, Strategy/Repository arayüzleri, DTO & istisnalar
│   ├── SiberVarlik.Data/       # AppDbContext (SQLite + TPH), AppDbContextFactory, GenericRepository<T>, Seeder, Online Backup
│   ├── SiberVarlik.Business/   # Servisler, Risk Stratejileri, ML.NET, Gemini/LLM, NIST NVD, Bulk Import, Port/TLS Denetçi
│   ├── SiberVarlik.UI/         # Modern DevExpress WinForms arayüzü, vektörel logo/ikonlar, Yüzey Tarama & CRUD formları
│   └── SiberVarlik.Setup/      # 4 adımlı Windows kurulum sihirbazı (Setup.exe) projesi
├── tests/
│   └── SiberVarlik.Tests/      # 58 adet xUnit OOP, entegrasyon ve uygulama güvenliği testi
├── scripts/
│   └── build_setup.ps1         # Release publish + AppPayload.zip + tek dosya SiberVarlik_Setup.exe üretici
├── docs/
│   ├── 250542016_Abdullah_Gumus_Proje_Raporu.docx  # Resmi YMH219 dönem projesi raporu (Word)
│   ├── 250542016_Abdullah_Gumus_Proje_Raporu.pdf   # Resmi YMH219 dönem projesi raporu (PDF)
│   ├── 250542016_Abdullah_Gumus_Sunum.pptx         # 12 slaytlık detaylı 16:9 sunum (konuşmacı notlu PowerPoint)
│   ├── 250542016_Abdullah_Gumus_Sunum.pdf          # 12 slaytlık detaylı 16:9 sunum (PDF yedek)
│   ├── 250542016_Abdullah_Gumus_Kisa_Sunum.pptx    # 8 slaytlık görsel ağırlıklı kısa özellik sunumu (PowerPoint)
│   ├── 250542016_Abdullah_Gumus_Kisa_Sunum.pdf     # 8 slaytlık görsel ağırlıklı kısa özellik sunumu (PDF yedek)
│   ├── SUNUM_NOTU_YAZILI.md                        # Sadece yazılı kısa sunum konuşma notu (Markdown)
│   ├── SUNUM_NOTU_YAZILI.pdf                       # Sadece yazılı 2 sayfalık A4 konuşma kartı (PDF)
│   ├── SUNUM_NOTU_GORSELLI.pdf                     # Ekran görüntülü 4 sayfalık görsel konuşma rehberi (PDF)
│   ├── CANLI_DEMO_VE_SUNUM_REHBERI.md              # Dakika dakika canlı demo senaryosu ve 15 jüri soru-cevabı
│   ├── ornek_zafiyet_raporu.pdf                    # Uygulamanın ürettiği gerçek PDF çıktı örneği
│   ├── images/                                     # 7 UML/Gantt/ER diyagramı, 14 uygulama ve 4 kurulum ekran görüntüsü
│   └── RAPOR_TASLAGI.md                            # Markdown özet rapor
├── appsettings.example.json    # Örnek yapılandırma şablonu (gerçek token içermez)
└── SiberVarlikZafiyetYonetim.sln
```

## 5. Ekran Görüntüleri

![Genel Bakış — Açık Tema](docs/images/ui/01_dashboard_acik.png)
![Genel Bakış — Koyu Tema](docs/images/ui/02_dashboard_koyu.png)

## 6. Kurulum, Çalıştırma ve Test

### Windows Kurulum Paketi (`Setup.exe`) Oluşturma
```powershell
powershell -ExecutionPolicy Bypass -File scripts/build_setup.ps1
# Çıktı: setup/SiberVarlik_Setup.exe
```

### Kaynak Koddan Çalıştırma
```powershell
git clone https://github.com/agumusfu/SiberVarlikZafiyetYonetim.git
cd SiberVarlikZafiyetYonetim
dotnet restore
dotnet run --project src/SiberVarlik.UI/SiberVarlik.UI.csproj
```

### Otomatik Testleri Çalıştırma (58 Test)
```powershell
dotnet test SiberVarlikZafiyetYonetim.sln
```

### Google Gemini Token Yapılandırması (Güvenli Kullanım)
Güvenlik kuralları gereği repoda hiçbir API anahtarı bulunmaz:
1. Uygulama içindeki **Ayarlar ve Denetim** sayfasından **Ücretsiz Google Token Al** (`https://aistudio.google.com/apikey`) ile aldığınız tokenı kaydedebilirsiniz (yalnızca `%LocalAppData%\SiberVarlikZafiyetYonetim\appsettings.local.json` içine yazılır), **veya**
2. Ortam değişkeni tanımlayabilirsiniz: `$env:GEMINI_API_KEY="YOUR_GOOGLE_TOKEN"` (veya `GOOGLE_API_KEY`).
3. Token tanımlı değilse yerleşik **ML.NET** modeli sıfır ayar ile otomatik çalışır.
