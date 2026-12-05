using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Data.Context;

namespace SiberVarlik.Data.Seed;

/// <summary>
/// İlk çalıştırmada veritabanını oluşturur ve prototipin hemen denenebilmesi için örnek veriler ekler.
/// </summary>
public static class DatabaseSeeder
{
    public static void BaslatVeOrnekVeriEkle(AppDbContext context)
    {
        context.Database.EnsureCreated();

        if (context.SiberVarliklar.Any())
            return;

        var sorumlular = new List<Sorumlu>
        {
            new()
            {
                AdSoyad = "Abdullah Gümüş",
                Eposta = "abdullah.gumus@kurum.edu.tr",
                Departman = "Siber Güvenlik Operasyon Merkezi (SOC)",
                Unvan = "Kıdemli Güvenlik Mühendisi"
            },
            new()
            {
                AdSoyad = "Zeynep Kaya",
                Eposta = "zeynep.kaya@kurum.edu.tr",
                Departman = "Sistem ve Altyapı",
                Unvan = "Sistem Yöneticisi"
            },
            new()
            {
                AdSoyad = "Mehmet Demir",
                Eposta = "mehmet.demir@kurum.edu.tr",
                Departman = "Ağ Güvenliği",
                Unvan = "Ağ Güvenliği Uzmanı"
            }
        };

        context.Sorumlular.AddRange(sorumlular);
        context.SaveChanges();

        var sunucu1 = new SunucuVarlik
        {
            Ad = "PRD-DB-01 (Ana Veritabanı Sunucusu)",
            IpAdresi = "10.20.1.15",
            Lokasyon = "Merkez Veri Merkezi - Kabin A3",
            Kritiklik = KritiklikSeviyesi.Kritik,
            Durum = VarlikDurumu.Aktif,
            IsletimSistemi = "Ubuntu Server 24.04 LTS",
            AcikPortSayisi = 6
        };

        var sunucu2 = new SunucuVarlik
        {
            Ad = "PRD-AD-01 (Active Directory)",
            IpAdresi = "10.20.1.10",
            Lokasyon = "Merkez Veri Merkezi - Kabin A1",
            Kritiklik = KritiklikSeviyesi.Kritik,
            Durum = VarlikDurumu.Aktif,
            IsletimSistemi = "Windows Server 2022",
            AcikPortSayisi = 12
        };

        var agCihazi = new AgCihaziVarlik
        {
            Ad = "FW-EDGE-01 (Dış Kenar Güvenlik Duvarı)",
            IpAdresi = "192.168.100.1",
            Lokasyon = "DMZ - Dış Hat",
            Kritiklik = KritiklikSeviyesi.Kritik,
            Durum = VarlikDurumu.Aktif,
            FirmwareSurumu = "FortiOS 7.4.3",
            InternetErisimiVarMi = true
        };

        var webApp = new WebUygulamaVarlik
        {
            Ad = "Öğrenci Bilgi Sistemi Portalı",
            IpAdresi = "10.20.5.42",
            Lokasyon = "DMZ - Web Çiftliği",
            Kritiklik = KritiklikSeviyesi.Yuksek,
            Durum = VarlikDurumu.Aktif,
            Url = "https://obs.kurum.edu.tr",
            KimlikDogrulamaTipi = "OAuth2 / MFA"
        };

        context.SiberVarliklar.AddRange(sunucu1, sunucu2, agCihazi, webApp);
        context.SaveChanges();

        var zafiyetler = new List<Zafiyet>
        {
            new()
            {
                CveKodu = "CVE-2026-2194",
                Baslik = "OpenSSH Uzaktan Kod Çalıştırma Zafiyeti",
                Aciklama = "Sunucudaki eski OpenSSH sürümünde kimlik doğrulama öncesi bellek taşması riski tespit edildi.",
                CvssSkoru = 9.8,
                Durum = ZafiyetDurumu.Acik,
                TespitTarihi = DateTime.Now.AddDays(-5),
                SiberVarlikId = sunucu1.Id,
                SorumluId = sorumlular[0].Id
            },
            new()
            {
                CveKodu = "CVE-2025-48102",
                Baslik = "SSL VPN Web Portal Yetki Yükseltme",
                Aciklama = "Dış kenar güvenlik duvarındaki SSL VPN bileşeninde oturum doğrulama atlatma açığı bulundu.",
                CvssSkoru = 9.1,
                Durum = ZafiyetDurumu.Inceleniyor,
                TespitTarihi = DateTime.Now.AddDays(-3),
                SiberVarlikId = agCihazi.Id,
                SorumluId = sorumlular[2].Id
            },
            new()
            {
                CveKodu = "CVE-2026-1105",
                Baslik = "Raporlama Modülünde SQL Enjeksiyonu",
                Aciklama = "Tarih filtresi parametresinde parametrik sorgu kullanılmaması nedeniyle SQL Injection riski mevcut.",
                CvssSkoru = 8.2,
                Durum = ZafiyetDurumu.Cozuluyor,
                TespitTarihi = DateTime.Now.AddDays(-8),
                SiberVarlikId = webApp.Id,
                SorumluId = sorumlular[0].Id
            },
            new()
            {
                CveKodu = "CVE-2025-33210",
                Baslik = "Zayıf TLS 1.1 Şifreleme Paketi Etkin",
                Aciklama = "Active Directory LDAPS servisinde eski TLS 1.1 protokolünün devre dışı bırakılmadığı görüldü.",
                CvssSkoru = 5.9,
                Durum = ZafiyetDurumu.Cozuldu,
                TespitTarihi = DateTime.Now.AddDays(-14),
                CozumTarihi = DateTime.Now.AddDays(-2),
                SiberVarlikId = sunucu2.Id,
                SorumluId = sorumlular[1].Id
            }
        };

        context.Zafiyetler.AddRange(zafiyetler);
        context.SaveChanges();

        var aksiyonlar = new List<AksiyonKaydi>
        {
            new()
            {
                ZafiyetId = zafiyetler[0].Id,
                SorumluId = sorumlular[0].Id,
                AksiyonTipi = AksiyonTipi.Tespit,
                Notlar = "Otomatik haftalık zafiyet taramasında tespit edildi. Acil bakım penceresi talep edildi.",
                AksiyonTarihi = DateTime.Now.AddDays(-5)
            },
            new()
            {
                ZafiyetId = zafiyetler[1].Id,
                SorumluId = sorumlular[2].Id,
                AksiyonTipi = AksiyonTipi.Atama,
                Notlar = "Ağ güvenliği ekibine atandı; firmware güncellemesi test ortamında deneniyor.",
                AksiyonTarihi = DateTime.Now.AddDays(-2)
            },
            new()
            {
                ZafiyetId = zafiyetler[3].Id,
                SorumluId = sorumlular[1].Id,
                AksiyonTipi = AksiyonTipi.Kapatma,
                Notlar = "TLS 1.0 ve 1.1 kapatıldı, yalnızca TLS 1.2/1.3 etkinleştirildi ve doğrulandı.",
                AksiyonTarihi = DateTime.Now.AddDays(-2)
            }
        };

        context.AksiyonKayitlari.AddRange(aksiyonlar);
        context.SaveChanges();
    }
}
