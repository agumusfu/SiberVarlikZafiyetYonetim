# Siber Varlık ve Zafiyet Yönetim Sistemi

**Ders:** Nesne Tabanlı Programlama (2. Sınıf) — Dönem Projesi  
**Öğrenci:** Abdullah Gümüş  
**Öğrenci No:** 250542016  

---

## 1. Proje Tanıtımı

**Siber Varlık ve Zafiyet Yönetim Sistemi**, kurumsal bilgi teknolojileri altyapısındaki siber varlıkları (`Sunucu`, `Ağ Cihazı`, `Web Uygulaması`, `Veritabanı`) envanter altına alan, tespit edilen güvenlik zafiyetlerini (CVE/CVSS/Kategori/SLA) takip eden, polimorfik risk çarpanı ve değiştirilebilir risk stratejileri (**Strategy Pattern**) ile önceliklendiren, **DevExpress WinForms** ile tasarlanmış ve **Yapay Zeka (Google Gemini API + Yerel Analiz Motoru)** ile desteklenmiş bir C# masaüstü uygulamasıdır.

## 2. Özellikler

- **Genel Bakış (Dashboard) & Grafikler:**
  - 5 canlı KPI kartı (Toplam Varlık, Açık Zafiyet, Kritik Açık, SLA İhlali, Çözüm Oranı).
  - **DevExpress `ChartControl`**: Açık zafiyetlerin kritiklik dağılımı (Doughnut) ve varlık bazlı risk skoru karşılaştırması (Yatay Çubuk Grafik).
  - Çalışma zamanında değiştirilebilir **Risk Hesaplama Stratejisi** (`SLA Ağırlıklı Kurumsal Risk` / `Standart CVSS × Varlık Çarpanı`).
- **Siber Varlık Envanteri (CRUD + Sağlık Kontrolü):**
  - 4 alt varlık tipi için tam CRUD ve tip bazlı filtreleme.
  - Kayıtlı varlıklar için canlı **Ping + Varsayılan TCP Port Erişilebilirlik Kontrolü**.
  - Polimorfik teknik özet paneli, Excel (`.xlsx`) dışa aktarma ve DevExpress Baskı Önizleme.
- **Zafiyet Yönetimi (CVE, CVSS, SLA & Aksiyon Geçmişi):**
  - Otomatik kritiklik seviyesi, kurumsal SLA hedef tarihi ve SLA ihlal göstergesi.
  - Her tespit, güncelleme, not ekleme ve kapatma adımında otomatik aksiyon kaydı.
  - Zafiyet ekleme formunda **Akıllı Kategori & CVSS Önerisi** ve tek tıkla **AI Çözüm Önerisi**.
- **Güvenlik Ekibi (Sorumlular) Yönetimi:**
  - Sorumlu personel için tam CRUD ve açık/çözülen zafiyet iş yükü takibi.
- **Yapay Zeka Güvenlik Asistanı:**
  - Canlı veritabanı özetini bağlam olarak kullanan doğal dil güvenlik asistanı ve 4 hızlı analiz şablonu.
  - API anahtarı URL yerine `x-goog-api-key` HTTP başlığında gönderilir; anahtar yoksa yerel analiz motoru devrede kalır.
- **Raporlama, Yedekleme & Denetim Günlüğü (Audit Log):**
  - XSS korumalı **Yönetici HTML Raporu**, CSV Formula Injection korumalı **Güvenli CSV**, DevExpress **PDF / Baskı Önizleme**.
  - SQLite Online Backup API ile canlı veritabanı yedekleme (`.db`).
  - **Açık / Koyu Tema (WXI / WXI Darkness)** geçişi ve tüm sistem olaylarını kaydeden **Denetim Günlüğü**.

## 3. Kullanılan Teknolojiler

| Katman / Alan | Teknoloji |
| :--- | :--- |
| Geliştirme Ortamı & Dil | Visual Studio 2026 & C# (.NET 10.0) |
| Masaüstü Arayüz | Windows Forms + **DevExpress WinForms (26.1.7)** (`AccordionControl`, `NavigationFrame`, `GridControl`, `ChartControl`, `PrintableComponentLink`, `ToggleSwitch`, `XtraMessageBox`) |
| Veritabanı & ORM | **SQLite** + **Entity Framework Core 10** (`AppDbContextFactory`, Code-First / TPH Kalıtım, Otomatik Şema Yükseltme) |
| Yapay Zeka | **ML.NET (`Microsoft.ML` 6.0)** yerleşik sınıflandırma & CVSS tahmini + **Groq / OpenRouter / Google Gemini / Ollama** çoklu sağlayıcı |
| Test & Güvenlik | **xUnit** (46 birim, entegrasyon ve güvenlik testi: SQLi, XSS, CSV Injection, URL şema, API header, ML.NET) |
| Sürüm Kontrolü | Git & GitHub |

## 4. Katmanlı Mimari ve OOP İlkeleri

```text
SiberVarlikZafiyetYonetim/
├── src/
│   ├── SiberVarlik.Core/       # Soyut sınıflar, 4 alt varlık sınıfı, kapsülleme, Strategy/Repository arayüzleri, istisnalar
│   ├── SiberVarlik.Data/       # AppDbContext (SQLite + TPH), AppDbContextFactory, GenericRepository<T>, Seeder, Online Backup
│   ├── SiberVarlik.Business/   # Servisler, Risk Stratejileri, Güvenli CSV/HTML Aktarım, Yerel Ayarlar, Sertleştirilmiş AI Servisi
│   └── SiberVarlik.UI/         # Modern DevExpress WinForms arayüzü (MainForm, VarlikEditForm, ZafiyetEditForm, SorumluEditForm)
├── tests/
│   └── SiberVarlik.Tests/      # 44 adet xUnit OOP, CRUD entegrasyon ve uygulama güvenliği testi
├── docs/
│   └── RAPOR_TASLAGI.md        # Dönem projesi yazılı rapor taslağı
├── appsettings.example.json    # Örnek yapılandırma şablonu (gerçek anahtar içermez)
└── SiberVarlikZafiyetYonetim.sln
```

- **Soyutlama & Kalıtım:** `BaseEntity` ve `abstract class SiberVarlik` temel sınıflarından türeyen `SunucuVarlik`, `AgCihaziVarlik`, `WebUygulamaVarlik` ve `VeritabaniVarlik`.
- **Çok Biçimlilik (Polymorphism):** `RiskCarpaniHesapla()`, `VarsayilanTaramaPortuGetir()` ve `TeknikOzetGetir()` metotları her varlık türünde kendi teknik özelliklerine göre farklı davranır.
- **Tasarım Deseni (Strategy Pattern):** `IRiskHesaplamaStratejisi` arayüzü ile `StandartCvssRiskStratejisi` ve `SlaAgirlikliKurumsalRiskStratejisi` çalışma zamanında değiştirilebilir.
- **Kapsülleme (Encapsulation):** Sıkı IPv4/IPv6 doğrulaması, `http/https` URL şema zorunluluğu, CVE/ZAF biçim kontrolü, CVSS (0.0–10.0), port (1–65535) ve e-posta doğrulamaları.
- **Arayüzler & Generic Yapılar:** `IRepository<T>`, `IAppDbContextFactory`, `IRiskHesaplamaStratejisi`, `IVarlikService`, `IZafiyetService`, `ISorumluService`, `IDenetimService`, `IYapayZekaServisi`, `Dictionary<KritiklikSeviyesi, int>`.

## 5. Kurulum, Çalıştırma ve Test

### Çalıştırma
```powershell
git clone https://github.com/agumusfu/SiberVarlikZafiyetYonetim.git
cd SiberVarlikZafiyetYonetim
dotnet restore
dotnet run --project src/SiberVarlik.UI/SiberVarlik.UI.csproj
```

### Otomatik Testleri Çalıştırma (46 Test)
```powershell
dotnet test SiberVarlikZafiyetYonetim.sln
```

### Yapay Zeka Yapılandırması (Sıfır Kurulum + Ücretsiz Bulut/Yerel Seçenekler)
- **İlk Açılış (Sıfır Ayar):** Yerleşik **ML.NET** modeli (`SdcaMaximumEntropy` + `Sdca`) hiçbir API anahtarı gerektirmeden hemen çalışır.
- **Ücretsiz Bulut / Yerel LLM Eklemek İçin:** Uygulama içindeki **Ayarlar ve Denetim** sayfasından **Groq**, **OpenRouter**, **Google Gemini** veya anahtarsız **Ollama** seçip kaydedebilir ve **Bağlantıyı Test Et** ile doğrulayabilirsiniz (anahtarlar yalnızca `%LocalAppData%\SiberVarlikZafiyetYonetim\appsettings.local.json` içine yazılır, repoya asla yüklenmez).
