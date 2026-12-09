using Microsoft.EntityFrameworkCore;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Data.Context;

namespace SiberVarlik.Data.Seed;

/// <summary>
/// Veritabanını oluşturur, önceki prototip sürümlerinden kalan SQLite şemalarını güvenle yükseltir
/// ve ilk çalıştırmada kapsamlı örnek veriler ekler.
/// </summary>
public static class DatabaseSeeder
{
    public static void BaslatVeOrnekVeriEkle(IAppDbContextFactory factory)
    {
        using var context = factory.Olustur();
        BaslatVeOrnekVeriEkle(context);
    }

    public static void BaslatVeOrnekVeriEkle(AppDbContext context)
    {
        context.Database.EnsureCreated();
        SemaYukseltmesiUygula(context);

        if (context.SiberVarliklar.Any())
            return;

        var sorumlular = new List<Sorumlu>
        {
            new()
            {
                AdSoyad = "Emre Yılmaz",
                Eposta = "emre.yilmaz@kurum.edu.tr",
                Departman = "Siber Güvenlik Operasyon Merkezi (SOC)",
                Unvan = "Kıdemli Güvenlik Mühendisi",
                AktifMi = true
            },
            new()
            {
                AdSoyad = "Zeynep Kaya",
                Eposta = "zeynep.kaya@kurum.edu.tr",
                Departman = "Sistem ve Altyapı",
                Unvan = "Sistem Yöneticisi",
                AktifMi = true
            },
            new()
            {
                AdSoyad = "Mehmet Demir",
                Eposta = "mehmet.demir@kurum.edu.tr",
                Departman = "Ağ Güvenliği",
                Unvan = "Ağ Güvenliği Uzmanı",
                AktifMi = true
            },
            new()
            {
                AdSoyad = "Elif Şahin",
                Eposta = "elif.sahin@kurum.edu.tr",
                Departman = "Uygulama Güvenliği (AppSec)",
                Unvan = "Uygulama Güvenliği Uzmanı",
                AktifMi = true
            }
        };

        context.Sorumlular.AddRange(sorumlular);
        context.SaveChanges();

        var sunucu1 = new SunucuVarlik
        {
            Ad = "PRD-APP-01 (Ana Uygulama Sunucusu)",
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

        var veritabani1 = new VeritabaniVarlik
        {
            Ad = "PRD-PGSQL-01 (Kurumsal Ana Veritabanı)",
            IpAdresi = "10.20.2.30",
            Lokasyon = "Merkez Veri Merkezi - İzole VLAN 20",
            Kritiklik = KritiklikSeviyesi.Kritik,
            Durum = VarlikDurumu.Aktif,
            VeritabaniMotoru = "PostgreSQL 16.4",
            Port = 5432,
            SifrelemeAktifMi = true
        };

        var veritabani2 = new VeritabaniVarlik
        {
            Ad = "RPT-MSSQL-02 (Arşiv ve Raporlama DB)",
            IpAdresi = "10.20.2.35",
            Lokasyon = "Merkez Veri Merkezi - VLAN 22",
            Kritiklik = KritiklikSeviyesi.Yuksek,
            Durum = VarlikDurumu.Bakimda,
            VeritabaniMotoru = "SQL Server 2022",
            Port = 1433,
            SifrelemeAktifMi = false
        };

        context.SiberVarliklar.AddRange(sunucu1, sunucu2, agCihazi, webApp, veritabani1, veritabani2);
        context.SaveChanges();

        var zafiyetler = new List<Zafiyet>
        {
            new()
            {
                CveKodu = "CVE-2026-2194",
                Baslik = "OpenSSH Uzaktan Kod Çalıştırma Zafiyeti",
                Aciklama = "Sunucudaki eski OpenSSH sürümünde kimlik doğrulama öncesi bellek taşması riski tespit edildi.",
                CvssSkoru = 9.8,
                Kategori = ZafiyetKategorisi.IsletimSistemi,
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
                Kategori = ZafiyetKategorisi.Ag,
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
                Kategori = ZafiyetKategorisi.WebUygulama,
                Durum = ZafiyetDurumu.Cozuluyor,
                TespitTarihi = DateTime.Now.AddDays(-8),
                SiberVarlikId = webApp.Id,
                SorumluId = sorumlular[3].Id
            },
            new()
            {
                CveKodu = "CVE-2026-3044",
                Baslik = "Veritabanı Şifrelemesiz Disk Depolama ve Zayıf Yetkilendirme",
                Aciklama = "Arşiv veritabanında TDE şifrelemesinin kapalı olduğu ve aşırı yetkili servis hesabı kullanıldığı görüldü.",
                CvssSkoru = 7.6,
                Kategori = ZafiyetKategorisi.Veritabani,
                Durum = ZafiyetDurumu.Acik,
                TespitTarihi = DateTime.Now.AddDays(-2),
                SiberVarlikId = veritabani2.Id,
                SorumluId = sorumlular[1].Id
            },
            new()
            {
                CveKodu = "CVE-2025-33210",
                Baslik = "Zayıf TLS 1.1 Şifreleme Paketi Etkin",
                Aciklama = "Active Directory LDAPS servisinde eski TLS 1.1 protokolünün devre dışı bırakılmadığı görüldü.",
                CvssSkoru = 5.9,
                Kategori = ZafiyetKategorisi.Kriptografi,
                Durum = ZafiyetDurumu.Cozuldu,
                TespitTarihi = DateTime.Now.AddDays(-14),
                CozumTarihi = DateTime.Now.AddDays(-2),
                SiberVarlikId = sunucu2.Id,
                SorumluId = sorumlular[1].Id
            },
            new()
            {
                CveKodu = "ZAF-2026-014",
                Baslik = "PostgreSQL İstemci Bağlantılarında Zorunlu SSL Eksikliği",
                Aciklama = "İç VLAN üzerindeki bazı uygulama bağlantılarının sslmode=require parametresi olmadan bağlandığı tespit edildi.",
                CvssSkoru = 4.8,
                Kategori = ZafiyetKategorisi.Yapilandirma,
                Durum = ZafiyetDurumu.Inceleniyor,
                TespitTarihi = DateTime.Now.AddDays(-4),
                SiberVarlikId = veritabani1.Id,
                SorumluId = sorumlular[0].Id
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
                Notlar = "Ağ güvenliği ekibine atandı; FortiOS firmware güncellemesi test ortamında doğrulanıyor.",
                AksiyonTarihi = DateTime.Now.AddDays(-2)
            },
            new()
            {
                ZafiyetId = zafiyetler[2].Id,
                SorumluId = sorumlular[3].Id,
                AksiyonTipi = AksiyonTipi.YamaUygulama,
                Notlar = "Parametrik LINQ sorgularına geçiş PR'ı açıldı, güvenlik testi sürüyor.",
                AksiyonTarihi = DateTime.Now.AddDays(-1)
            },
            new()
            {
                ZafiyetId = zafiyetler[4].Id,
                SorumluId = sorumlular[1].Id,
                AksiyonTipi = AksiyonTipi.Kapatma,
                Notlar = "TLS 1.0 ve 1.1 kapatıldı, yalnızca TLS 1.2/1.3 etkinleştirildi ve doğrulandı.",
                AksiyonTarihi = DateTime.Now.AddDays(-2)
            }
        };

        context.AksiyonKayitlari.AddRange(aksiyonlar);

        context.DenetimKayitlari.Add(new DenetimKaydi
        {
            OlayTarihi = DateTime.Now,
            OlayTipi = DenetimOlayTipi.Olusturma,
            HedefVarlik = "Sistem",
            Aciklama = "Başlangıç veritabanı oluşturuldu ve örnek siber güvenlik envanteri yüklendi.",
            Kullanici = "admin"
        });

        context.SaveChanges();
    }

    private static void SemaYukseltmesiUygula(AppDbContext context)
    {
        var conn = context.Database.GetDbConnection();
        bool kapaliydi = conn.State != System.Data.ConnectionState.Open;
        if (kapaliydi)
            conn.Open();

        try
        {
            KolonYoksaEkle(conn, "SiberVarliklar", "VeritabaniMotoru", "TEXT NULL");
            KolonYoksaEkle(conn, "SiberVarliklar", "Port", "INTEGER NULL");
            KolonYoksaEkle(conn, "SiberVarliklar", "SifrelemeAktifMi", "INTEGER NULL");
            KolonYoksaEkle(conn, "Zafiyetler", "Kategori", "INTEGER NOT NULL DEFAULT 8");
            KolonYoksaEkle(conn, "Sorumlular", "AktifMi", "INTEGER NOT NULL DEFAULT 1");

            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS "DenetimKayitlari" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_DenetimKayitlari" PRIMARY KEY AUTOINCREMENT,
                    "OlayTarihi" TEXT NOT NULL,
                    "OlayTipi" INTEGER NOT NULL,
                    "HedefVarlik" TEXT NOT NULL,
                    "HedefId" INTEGER NULL,
                    "Aciklama" TEXT NOT NULL,
                    "Kullanici" TEXT NOT NULL,
                    "OlusturmaTarihi" TEXT NOT NULL,
                    "GuncellemeTarihi" TEXT NULL
                );
                UPDATE "Sorumlular"
                SET "AdSoyad" = 'Emre Yılmaz', "Eposta" = 'emre.yilmaz@kurum.edu.tr'
                WHERE lower("Eposta") = 'abdullah.gumus@kurum.edu.tr';
                UPDATE "DenetimKayitlari"
                SET "Kullanici" = 'admin'
                WHERE "Kullanici" <> 'admin';
                """;
            cmd.ExecuteNonQuery();
        }
        finally
        {
            if (kapaliydi)
                conn.Close();
        }
    }

    private static void KolonYoksaEkle(System.Data.Common.DbConnection conn, string tablo, string kolon, string tanim)
    {
        using var checkCmd = conn.CreateCommand();
        checkCmd.CommandText = $"PRAGMA table_info(\"{tablo}\");";
        using var reader = checkCmd.ExecuteReader();

        bool varMi = false;
        while (reader.Read())
        {
            if (string.Equals(reader.GetString(1), kolon, StringComparison.OrdinalIgnoreCase))
            {
                varMi = true;
                break;
            }
        }
        reader.Close();

        if (!varMi)
        {
            using var alterCmd = conn.CreateCommand();
            alterCmd.CommandText = $"ALTER TABLE \"{tablo}\" ADD COLUMN \"{kolon}\" {tanim};";
            alterCmd.ExecuteNonQuery();
        }
    }
}
