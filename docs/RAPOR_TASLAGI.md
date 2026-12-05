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

Kurumların dijital altyapıları büyüdükçe sunucular, ağ cihazları ve web uygulamaları üzerindeki güvenlik açıklarını (CVE) manuel tablolarla takip etmek zorlaşmaktadır. Bu projenin amacı; Nesne Tabanlı Programlama (OOP) ilkelerini gerçek bir masaüstü uygulamasında birleştirerek siber varlıkların envanterini tutan, zafiyetlerin CVSS skorlarına ve varlık kritikliğine göre polimorfik risk hesabı yapan, aksiyon geçmişini kayıt altına alan ve yapay zeka destekli çözüm önerileri sunan bir **Siber Varlık ve Zafiyet Yönetim Sistemi** geliştirmektir.

---

## 3. Kullanılan Teknolojiler

- **Geliştirme Ortamı ve Dil:** Visual Studio 2026, C# ve .NET 10.0 (`net10.0-windows`)
- **Arayüz Bileşenleri:** DevExpress WinForms 26.1.7 (`XtraForm`, `XtraTabControl`, `GridControl`, `GridView`, `LookUpEdit`, `SpinEdit`, `MemoEdit`, `XtraMessageBox`, Excel/PDF export)
- **Veritabanı ve Veri Erişimi:** SQLite + Entity Framework Core 10 (`Microsoft.EntityFrameworkCore.Sqlite`)
- **Yapay Zeka Entegrasyonu:** Google Gemini REST API (`HttpClient`) ve çevrimdışı durumlar için yerel kural/skorlama tabanlı analiz motoru
- **Sürüm Kontrolü:** Git & GitHub

---

## 4. Veritabanı Tasarımı (Tablolar ve İlişkiler)

Veritabanında **4 ilişkisel tablo** bulunmaktadır: `SiberVarliklar` (TPH kalıtım ile `Sunucu`, `AgCihazi`, `WebUygulama`), `Zafiyetler`, `Sorumlular` ve `AksiyonKayitlari`.

```mermaid
erDiagram
    SiberVarliklar ||--o{ Zafiyetler : "etkiler"
    Sorumlular ||--o{ Zafiyetler : "atanir"
    Zafiyetler ||--o{ AksiyonKayitlari : "loglar"
    Sorumlular ||--o{ AksiyonKayitlari : "uygular"

    SiberVarliklar {
        int Id PK
        string VarlikTipi "Sunucu | AgCihazi | WebUygulama"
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
    }

    Zafiyetler {
        int Id PK
        string CveKodu
        string Baslik
        string Aciklama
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
        string Eposta
        string Departman
        string Unvan
    }

    AksiyonKayitlari {
        int Id PK
        int ZafiyetId FK
        int SorumluId FK
        int AksiyonTipi
        string Notlar
        datetime AksiyonTarihi
    }
```

---

## 5. Sınıf Yapısı, Mimari ve OOP Kavramları

Uygulama 4 katmanlı mimari (`Core`, `Data`, `Business`, `UI`) ile tasarlanmıştır.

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

    BaseEntity <|-- SiberVarlik
    SiberVarlik <|-- SunucuVarlik
    SiberVarlik <|-- AgCihaziVarlik
    SiberVarlik <|-- WebUygulamaVarlik
```

| OOP Kavramı | Uygulamadaki Yeri |
| :--- | :--- |
| **Kapsülleme** | `SiberVarlik.IpAdresi`, `Zafiyet.CvssSkoru`, `SunucuVarlik.AcikPortSayisi`, `Sorumlu.Eposta` property doğrulamaları |
| **Kalıtım & Soyut Sınıflar** | `BaseEntity` ve `SiberVarlik` soyut sınıflarından türeyen 3 farklı varlık alt sınıfı |
| **Çok Biçimlilik** | `RiskCarpaniHesapla()` ve `TeknikOzetGetir()` metotlarının her varlık türünde farklı çalışması |
| **Arayüzler & Generic** | `IRepository<T>`, `IVarlikService`, `IZafiyetService`, `IYapayZekaServisi`, `Dictionary<KritiklikSeviyesi, int>` |
| **İstisna Yönetimi** | `DogrulamaException`, `KayitBulunamadiException` ve UI `try/catch` blokları |

---

## 6. Ekran Görüntüleri ile Uygulamanın Tanıtımı

*(Uygulamayı Visual Studio veya `dotnet run` ile çalıştırdıktan sonra aşağıdaki ekran görüntülerini ekleyiniz:)*
- Şekil 1: Özet Pano (Dashboard) ve Polimorfik Risk Sıralaması
- Şekil 2: Siber Varlıklar Listesi ve Ekleme/Düzenleme Ekranı
- Şekil 3: Zafiyet Yönetimi, Aksiyon Geçmişi ve PDF/Excel Aktarımı
- Şekil 4: Yapay Zeka Güvenlik Asistanı ve Zafiyet Çözüm Önerisi

---

## 7. Karşılaşılan Zorluklar ve Çözümler

1. **Kalıtımlı Sınıfların Veritabanında Saklanması:** `SiberVarlik` soyut sınıfı ve 3 alt sınıfının tek bir ilişkisel yapıda tutulması için Entity Framework Core'un **TPH (Table-Per-Hierarchy)** `HasDiscriminator` özelliği kullanılmıştır.
2. **Ad Alanı (Namespace) ve Sınıf Adı Çakışması:** `SiberVarlik` kök ad alanı ile `SiberVarlik` sınıf adı arasındaki çakışma `Entities.SiberVarlik` / `Core.Entities.SiberVarlik` nitelemeleri ile çözülmüştür.
3. **API Anahtarı Güvenliği ve Çevrimdışı Çalışabilirlik:** Yapay zeka API anahtarı kaynak koda gömülmeden ortam değişkeni ve `.gitignore` içindeki yerel dosyadan okunacak şekilde tasarlanmış; anahtar olmadığında yerel analiz motoruna düşen bir fallback mekanizması eklenmiştir.

---

## 8. Sonuç, GitHub Bağlantısı ve Kaynaklar

Proje prototipi tüm temel OOP gereksinimlerini, EF Core SQLite ilişkisel veritabanı yapısını, DevExpress WinForms arayüzünü ve yapay zeka entegrasyonunu çalışır durumda bir araya getirmektedir.

- **GitHub Deposu:** https://github.com/agumusfu/SiberVarlikZafiyetYonetim
- **Yapay Zeka Kullanım Beyanı:** Uygulama içinde Google Gemini API tabanlı zafiyet çözüm önerisi/asistan özelliği geliştirilmiş; ayrıca prototip mimarisinin oluşturulması ve dokümantasyon sürecinde yapay zeka kod asistanından yararlanılmıştır.
- **Kaynaklar:**
  - Microsoft Entity Framework Core Dokümantasyonu: https://learn.microsoft.com/ef/core
  - DevExpress WinForms Dokümantasyonu: https://docs.devexpress.com/WindowsForms
  - Google Gemini API Dokümantasyonu: https://ai.google.dev
