# Siber Varlık ve Zafiyet Yönetim Sistemi (Prototip)

**Ders:** Nesne Tabanlı Programlama (2. Sınıf) — Dönem Projesi  
**Öğrenci:** Abdullah Gümüş  
**Öğrenci No:** 250542016  

---

## 1. Proje Tanıtımı

**Siber Varlık ve Zafiyet Yönetim Sistemi**, bir kurumun bilgi teknolojileri altyapısındaki siber varlıkları (sunucular, ağ cihazları, web uygulamaları) kayıt altına alan, bu varlıklar üzerinde tespit edilen güvenlik zafiyetlerini (CVE, CVSS skoru, durum ve sorumlu ataması) takip eden, aksiyon geçmişini loglayan ve **Yapay Zeka (Google Gemini API + Yerel Analiz Fallback)** desteğiyle çözüm önerileri üreten bir **C# / DevExpress Windows Forms** masaüstü uygulamasıdır.

## 2. Öne Çıkan Özellikler

- **Özet Pano (Dashboard):** Toplam varlık, açık zafiyet, kritik zafiyet, ortalama CVSS metrikleri ve varlık bazlı polimorfik risk sıralaması.
- **Siber Varlık Yönetimi (CRUD):** `Sunucu`, `Ağ Cihazı` ve `Web Uygulaması` alt türleri için ekleme, düzenleme, silme, filtreleme ve Excel (`.xlsx`) dışa aktarma.
- **Zafiyet & Aksiyon Yönetimi (CRUD):** CVE kodu, CVSS skoru (0.0–10.0), otomatik kritiklik seviyesi, durum takibi, sorumlu ataması, her işlemde otomatik denetim/aksiyon kaydı ve PDF (`.pdf`) raporlama.
- **Yapay Zeka Güvenlik Asistanı:**
  - Seçili zafiyet için önceliklendirilmiş teknik iyileştirme (remediation) rehberi üretme.
  - Canlı veritabanı özetini kullanarak doğal dilde güvenlik sorularını yanıtlama.
  - `GEMINI_API_KEY` veya `appsettings.local.json` ile Google Gemini API'ye bağlanır; anahtar tanımlı değilse yerel analiz motoruyla kesintisiz çalışır.

## 3. Kullanılan Teknolojiler

| Katman / Alan | Teknoloji |
| :--- | :--- |
| Geliştirme Ortamı & Dil | Visual Studio 2026 & C# (.NET 10.0) |
| Masaüstü Arayüz | Windows Forms + **DevExpress WinForms (26.1.7)** (`XtraForm`, `XtraTabControl`, `GridControl`, `LookUpEdit`, `SpinEdit`, `XtraMessageBox`) |
| Veritabanı & ORM | **SQLite** + **Entity Framework Core 10** (Code-First / TPH Kalıtım) |
| Yapay Zeka | **Google Gemini REST API** (`HttpClient`) + Yerel Akıllı Analiz Fallback |
| Sürüm Kontrolü | Git & GitHub |

## 4. Katmanlı Mimari ve OOP İlkeleri

```text
SiberVarlikZafiyetYonetim/
├── src/
│   ├── SiberVarlik.Core/       # Soyut sınıflar, kalıtım, kapsülleme, arayüzler, özel istisnalar, DTO'lar
│   ├── SiberVarlik.Data/       # EF Core AppDbContext (SQLite + TPH), GenericRepository<T>, DatabaseSeeder
│   ├── SiberVarlik.Business/   # İş mantığı servisleri, polimorfik risk hesaplama, YapayZekaAsistanService
│   └── SiberVarlik.UI/         # DevExpress WinForms formları (MainForm, VarlikEditForm, ZafiyetEditForm)
├── docs/
│   └── RAPOR_TASLAGI.md        # Dönem projesi yazılı rapor taslağı
├── appsettings.example.json    # Örnek yapılandırma dosyası (gerçek anahtar içermez)
└── SiberVarlikZafiyetYonetim.sln
```

- **Soyutlama & Kalıtım:** `BaseEntity` ve `abstract class SiberVarlik` temel sınıflarından türeyen `SunucuVarlik`, `AgCihaziVarlik` ve `WebUygulamaVarlik` sınıfları.
- **Çok Biçimlilik (Polymorphism):** Her alt varlık sınıfı `RiskCarpaniHesapla()` ve `TeknikOzetGetir()` metotlarını kendi teknik özelliklerine (açık port sayısı, internete açıklık, kimlik doğrulama tipi) göre ezer (`override`).
- **Kapsülleme (Encapsulation):** IP adresi formatı, CVSS aralığı (0.0–10.0), açık port aralığı (0–65535), e-posta ve zorunlu metin alanları property setter'ları içinde doğrulanır.
- **Arayüzler & Generic Yapılar:** `IRepository<T>`, `IVarlikService`, `IZafiyetService`, `ISorumluService`, `IYapayZekaServisi`, `List<T>`, `Dictionary<KritiklikSeviyesi, int>`.
- **İstisna Yönetimi:** `DogrulamaException` ve `KayitBulunamadiException` özel istisnaları UI katmanında yakalanarak kullanıcıya anlaşılır `XtraMessageBox` uyarıları gösterilir.

## 5. Kurulum ve Çalıştırma Adımları

### Gereksinimler
- Windows 10/11
- .NET 10 SDK (veya Visual Studio 2026)
- DevExpress 30 günlük deneme lisansı (önerilen; ilk derlemede NuGet üzerinden otomatik indirilir)

### Çalıştırma
```powershell
git clone https://github.com/agumusfu/SiberVarlikZafiyetYonetim.git
cd SiberVarlikZafiyetYonetim
dotnet restore
dotnet run --project src/SiberVarlik.UI/SiberVarlik.UI.csproj
```

Uygulama ilk açılışta `%LocalAppData%\SiberVarlikZafiyetYonetim\siber_varlik.db` konumunda SQLite veritabanını otomatik oluşturur ve örnek siber varlık, zafiyet, sorumlu ve aksiyon verilerini yükler.

### Yapay Zeka API Anahtarı Yapılandırması (Güvenli Kullanım)
Güvenlik kuralları gereği hiçbir API anahtarı repoya yüklenmemiştir. Bulut Gemini API'yi etkinleştirmek için aşağıdaki iki yöntemden birini kullanabilirsiniz:

1. **Ortam Değişkeni ile:**
   ```powershell
   $env:GEMINI_API_KEY="YOUR_API_KEY"
   dotnet run --project src/SiberVarlik.UI/SiberVarlik.UI.csproj
   ```
2. **Yerel Ayar Dosyası ile:** `appsettings.example.json` dosyasını `appsettings.local.json` olarak kopyalayıp kendi anahtarınızı girin (`.gitignore` bu dosyayı otomatik hariç tutar).
