# NESNE TABANLI PROGRAMLAMA — DÖNEM PROJESİ YAZILI RAPORU (TASLAK)

---

## 1. Kapak

- **Ders:** Nesne Tabanlı Programlama (2. Sınıf)
- **Proje Adı:** Siber Varlık ve Zafiyet Yönetim Sistemi
- **Öğrenci Adı Soyadı:** Abdullah Gümüş
- **Öğrenci Numarası:** 250542016
- **GitHub Deposu:** https://github.com/agumusfu/SiberVarlikZafiyetYonetim

---

## 2. Özet ve Projenin Amacı

Kurumların dijital altyapıları genişledikçe sunucular, ağ cihazları, web uygulamaları ve veritabanları üzerindeki güvenlik açıklarını (CVE) manuel tablolarla takip etmek sürdürülemez hale gelmektedir. Bu projenin amacı; Nesne Tabanlı Programlama (OOP) ilkelerini ve tasarım desenlerini gerçek bir masaüstü uygulamasında bir araya getirerek siber varlık envanterini yöneten, CVSS ve SLA kurallarına göre polimorfik risk hesabı yapan, aksiyon ve sistem denetim geçmişini kayıt altına alan, uygulama güvenliği testlerinden geçmiş ve yapay zeka destekli çözüm önerileri sunan kurumsal seviyede bir **Siber Varlık ve Zafiyet Yönetim Sistemi** geliştirmektir.

---

## 3. Kullanılan Teknolojiler

- **Geliştirme Ortamı ve Dil:** Visual Studio 2026, C# ve .NET 10.0 (`net10.0-windows`)
- **Arayüz Bileşenleri:** DevExpress WinForms 26.1.7 (`AccordionControl`, `NavigationFrame`, `GridControl` + Footer Summary, `ChartControl`, `ProgressBarControl`, `PrintableComponentLink`, `ToggleSwitch`, WXI Açık/Koyu tema, vektörel menü ikonları ve özel uygulama logosu)
- **Veritabanı ve Veri Erişimi:** SQLite + Entity Framework Core 10 (`AppDbContextFactory`, Code-First TPH Kalıtım, 5 ilişkisel tablo, SQLite Online Backup API)
- **Yapay Zeka ve Siber İstihbarat:** Varsayılan **Google Gemini API** (`gemini-3.5-flash-lite`, `x-goog-api-key` güvenli başlığı, otomatik yedek model geçişi ve canlı model taraması) + yerleşik **ML.NET (`Microsoft.ML` 6.0)** sınıflandırma/CVSS tahmin modeli + Groq/OpenRouter/Ollama desteği + **Resmi NIST NVD 2.0 Canlı CVE API** + **Paralel TCP Port & Canlı TLS/SSL Sertifika Denetçisi**
- **Test ve Güvenlik Doğrulaması:** xUnit (58 adet birim, entegrasyon ve güvenlik testi)
- **Sürüm Kontrolü:** Git & GitHub

---

## 4. Veritabanı Tasarımı (5 İlişkisel Tablo ve ER Şeması)

Veritabanında **5 ilişkisel tablo** yer almaktadır: `SiberVarliklar` (TPH kalıtım: `Sunucu`, `AgCihazi`, `WebUygulama`, `Veritabani`), `Zafiyetler`, `Sorumlular`, `AksiyonKayitlari` ve `DenetimKayitlari`.

```mermaid
erDiagram
    SiberVarliklar ||--o{ Zafiyetler : "etkiler"
    Sorumlular ||--o{ Zafiyetler : "atanir"
    Zafiyetler ||--o{ AksiyonKayitlari : "loglar"
    Sorumlular ||--o{ AksiyonKayitlari : "uygular"

    SiberVarliklar {
        int Id PK
        string VarlikTipi "Sunucu | AgCihazi | WebUygulama | Veritabani"
        string Ad
        string IpAdresi
        string Lokasyon
        int Kritiklik
        int Durum
        string IsletimSistemi
        int AcikPortSayisi
        string FirmwareSurumu
        bool InternetErisimiVarMi
        string Url
        string KimlikDogrulamaTipi
        string VeritabaniMotoru
        int Port
        bool SifrelemeAktifMi
    }

    Zafiyetler {
        int Id PK
        string CveKodu
        string Baslik
        string Aciklama
        int Kategori
        double CvssSkoru
        int Durum
        datetime TespitTarihi
        datetime CozumTarihi
        int SiberVarlikId FK
        int SorumluId FK
    }

    Sorumlular {
        int Id PK
        string AdSoyad
        string Eposta UK
        string Departman
        string Unvan
        bool AktifMi
    }

    AksiyonKayitlari {
        int Id PK
        int ZafiyetId FK
        int SorumluId FK
        int AksiyonTipi
        string Notlar
        datetime AksiyonTarihi
    }

    DenetimKayitlari {
        int Id PK
        datetime OlayTarihi
        int OlayTipi
        string HedefVarlik
        int HedefId
        string Aciklama
        string Kullanici
    }
```

---

## 5. Sınıf Yapısı, Mimari ve OOP Kavramları

Uygulama 4 katmanlı mimari (`Core`, `Data`, `Business`, `UI`) ve ayrı bir test katmanı (`Tests`) ile geliştirilmiştir.

```mermaid
classDiagram
    class BaseEntity {
        <<abstract>>
        +int Id
        +DateTime OlusturmaTarihi
        +DateTime? GuncellemeTarihi
    }
    class SiberVarlik {
        <<abstract>>
        +string Ad
        +string IpAdresi
        +KritiklikSeviyesi Kritiklik
        +VarlikDurumu Durum
        +abstract string VarlikTipiAdi
        +abstract double RiskCarpaniHesapla()
        +abstract int VarsayilanTaramaPortuGetir()
        +virtual string TeknikOzetGetir()
    }
    class SunucuVarlik {
        +string IsletimSistemi
        +int AcikPortSayisi
        +override double RiskCarpaniHesapla()
    }
    class AgCihaziVarlik {
        +string FirmwareSurumu
        +bool InternetErisimiVarMi
        +override double RiskCarpaniHesapla()
    }
    class WebUygulamaVarlik {
        +string Url
        +string KimlikDogrulamaTipi
        +override double RiskCarpaniHesapla()
    }
    class VeritabaniVarlik {
        +string VeritabaniMotoru
        +int Port
        +bool SifrelemeAktifMi
        +override double RiskCarpaniHesapla()
    }
    class IRiskHesaplamaStratejisi {
        <<interface>>
        +string StratejiAdi
        +double VarlikRiskSkoruHesapla(SiberVarlik, IEnumerable~Zafiyet~)
    }

    BaseEntity <|-- SiberVarlik
    SiberVarlik <|-- SunucuVarlik
    SiberVarlik <|-- AgCihaziVarlik
    SiberVarlik <|-- WebUygulamaVarlik
    SiberVarlik <|-- VeritabaniVarlik
    IRiskHesaplamaStratejisi <|.. StandartCvssRiskStratejisi
    IRiskHesaplamaStratejisi <|.. SlaAgirlikliKurumsalRiskStratejisi
```

| OOP Kavramı / Desen | Uygulamadaki Yeri |
| :--- | :--- |
| **Kapsülleme** | `SiberVarlik.IpAdresi`, `WebUygulamaVarlik.Url` (`http/https` şema kontrolü), `Zafiyet.CveKodu`, `Zafiyet.CvssSkoru`, `Sorumlu.Eposta` |
| **Kalıtım & Soyut Sınıflar** | `BaseEntity` ve `SiberVarlik` soyut sınıflarından türeyen 4 somut varlık sınıfı |
| **Çok Biçimlilik** | `RiskCarpaniHesapla()`, `VarsayilanTaramaPortuGetir()` ve `TeknikOzetGetir()` |
| **Strategy Tasarım Deseni** | `IRiskHesaplamaStratejisi` (`StandartCvssRiskStratejisi` & `SlaAgirlikliKurumsalRiskStratejisi`) |
| **Factory & Repository Desenleri** | `IAppDbContextFactory`, `IRepository<T>` / `GenericRepository<T>` |
| **İstisna Yönetimi** | `DogrulamaException`, `KayitBulunamadiException`, `IsKuraliException` ve global UI yakalayıcıları |

---

## 6. Ekran Görüntüleri ile Uygulamanın Tanıtımı

Resmi ve tam dönem projesi raporu (`docs/250542016_Abdullah_Gumus_Proje_Raporu.docx` ve `.pdf`) içinde tüm 14 uygulama ekranı ile 4 kurulum sihirbazı adımı yer almaktadır. Başlıca ekran görüntüleri:

- **Genel Bakış (Açık / Koyu Tema):** `docs/images/ui/01_dashboard_acik.png`, `docs/images/ui/02_dashboard_koyu.png`
- **Siber Varlıklar & Canlı Yüzey/TLS Tarama:** `docs/images/ui/03_siber_varliklar.png`, `docs/images/ui/12_form_yuzey_tarama.png`
- **Zafiyet Yönetimi & NIST NVD 2.0 / ML.NET Formu:** `docs/images/ui/04_zafiyet_yonetimi.png`, `docs/images/ui/10_form_zafiyet_duzenle.png`
- **Güvenlik Ekibi, Yapay Zeka Asistanı, Raporlar & Denetim:** `docs/images/ui/05_guvenlik_ekibi.png`, `docs/images/ui/06_yapay_zeka.png`, `docs/images/ui/07_raporlar_yedekleme.png`, `docs/images/ui/08_ayarlar_denetim.png`
- **Gerçek PDF ve HTML Çıktıları:** `docs/ornek_zafiyet_raporu.pdf`, `docs/ornek_yonetici_raporu.html`

---

## 7. Karşılaşılan Zorluklar, Güvenlik Testleri ve Çözümler

1. **EF Core Uzun Ömürlü DbContext Tracking Çakışması:** Tek paylaşımlı `AppDbContext` yerine işlem bazlı kısa ömürlü bağlam üreten `AppDbContextFactory` mimarisine geçilerek çakışmalar giderildi.
2. **Önceki Sürüm SQLite Şemasıyla Uyumluluk:** `DatabaseSeeder` içine `PRAGMA table_info` tabanlı otomatik şema yükseltici eklendi ve entegrasyon testiyle doğrulandı.
3. **Uygulama Güvenliği Denetimi (58 xUnit Testi ile Doğrulandı):**
   - **API Anahtarı Sızıntısı Riski:** Gemini API anahtarı URL query string'den kaldırılıp `x-goog-api-key` HTTP başlığına taşındı; model adı path traversal'a karşı regex ile sınırlandırıldı.
   - **CSV Formula Injection (DDE):** Boşlukla başlayanlar dahil `=`, `+`, `-`, `@` karakterli hücreler güvenli CSV aktarımında etkisizleştirildi.
   - **HTML Rapor XSS ve URL Şema Enjeksiyonu:** HTML çıktılarının tamamı `HtmlEncode` edildi; `WebUygulamaVarlik.Url` alanında `javascript:` ve `file:` şemaları engellendi.
   - **SQL Injection & Yedekleme Güvenliği:** EF Core parametrik sorguları ve SQLite Online Backup yol/uzantı kontrolleri test edildi.

---

## 8. Sonuç, GitHub Bağlantısı ve Kaynaklar

Proje; tüm OOP gereksinimlerini, 5 ilişkisel tablolu EF Core SQLite veritabanını, modern DevExpress WinForms arayüzünü, varsayılan Google Gemini + yerleşik ML.NET yapay zeka entegrasyonunu, canlı NIST NVD 2.0 CVE sorgulamasını, paralel TCP port / TLS sertifika denetçisini, toplu JSON/CSV içe aktarımını, Windows kurulum sihirbazını (`SiberVarlik_Setup.exe`) ve **58 otomatik fonksiyonel/güvenlik testini** eksiksiz karşılayacak şekilde tamamlanmıştır. Tam resimli resmi proje raporu `docs/250542016_Abdullah_Gumus_Proje_Raporu.docx` ve `docs/250542016_Abdullah_Gumus_Proje_Raporu.pdf` dosyalarında yer almaktadır.

- **GitHub Deposu:** https://github.com/agumusfu/SiberVarlikZafiyetYonetim
- **Yapay Zeka Kullanım Beyanı:** Uygulama içinde Google Gemini API destekli güvenlik asistanı ve zafiyet çözüm önerisi modülü geliştirilmiş; ayrıca yazılım geliştirme, güvenlik testi ve dokümantasyon süreçlerinde yapay zeka kod asistanından yararlanılmıştır.
- **Kaynaklar:**
  - Microsoft Entity Framework Core Belgeleri: https://learn.microsoft.com/ef/core
  - DevExpress WinForms Belgeleri: https://docs.devexpress.com/WindowsForms
  - OWASP CSV Injection & XSS Prevention Cheat Sheets: https://cheatsheetseries.owasp.org
  - Google Gemini API Belgeleri: https://ai.google.dev
