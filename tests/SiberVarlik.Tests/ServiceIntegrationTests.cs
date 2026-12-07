using Microsoft.Data.Sqlite;
using SiberVarlik.Business.Services;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;
using SiberVarlik.Data.Context;
using SiberVarlik.Data.Seed;
using Xunit;

namespace SiberVarlik.Tests;

public class ServiceIntegrationTests
{
    [Fact]
    public void TumServisler_UctanUcaCrudArdisikTrackingCakismasiOlmadanCalismali()
    {
        string tempDb = Path.Combine(Path.GetTempPath(), $"crud_test_{Guid.NewGuid():N}.db");
        try
        {
            var factory = new AppDbContextFactory(tempDb);
            DatabaseSeeder.BaslatVeOrnekVeriEkle(factory);

            var denetim = new DenetimService(factory);
            var varlikService = new VarlikService(factory, denetim);
            var zafiyetService = new ZafiyetService(factory, denetim);
            var sorumluService = new SorumluService(factory, denetim);

            // 1. Sorumlu CRUD
            var yeniSorumlu = new Sorumlu
            {
                AdSoyad = "Test Analisti",
                Eposta = "test.analisti@kurum.edu.tr",
                Departman = "SOC",
                Unvan = "Analist"
            };
            sorumluService.SorumluEkle(yeniSorumlu);
            Assert.True(yeniSorumlu.Id > 0);

            yeniSorumlu.Unvan = "Kıdemli Analist";
            sorumluService.SorumluGuncelle(yeniSorumlu);
            Assert.Equal("Kıdemli Analist", sorumluService.SorumluGetir(yeniSorumlu.Id).Unvan);

            // 2. Veritabanı Varlığı CRUD
            var yeniDb = new VeritabaniVarlik
            {
                Ad = "TEST-ORACLE-01",
                IpAdresi = "10.50.1.10",
                Kritiklik = KritiklikSeviyesi.Kritik,
                VeritabaniMotoru = "Oracle 19c",
                Port = 1521,
                SifrelemeAktifMi = false
            };
            varlikService.VarlikEkle(yeniDb);
            Assert.True(yeniDb.Id > 0);

            yeniDb.SifrelemeAktifMi = true;
            varlikService.VarlikGuncelle(yeniDb);
            var guncelDb = Assert.IsType<VeritabaniVarlik>(varlikService.VarlikGetir(yeniDb.Id));
            Assert.True(guncelDb.SifrelemeAktifMi);

            // 3. Zafiyet CRUD + Mükerrer açık CVE koruması
            var yeniZafiyet = new Zafiyet
            {
                CveKodu = "CVE-2026-5555",
                Baslik = "Oracle TNS Dinleyici Zafiyeti",
                Aciklama = "Test açıklaması",
                Kategori = ZafiyetKategorisi.Veritabani,
                CvssSkoru = 8.9,
                Durum = ZafiyetDurumu.Acik,
                SiberVarlikId = yeniDb.Id,
                SorumluId = yeniSorumlu.Id
            };
            zafiyetService.ZafiyetEkle(yeniZafiyet, "İlk tespit kaydı");

            Assert.Throws<IsKuraliException>(() => zafiyetService.ZafiyetEkle(new Zafiyet
            {
                CveKodu = "CVE-2026-5555",
                Baslik = "Mükerrer Kayıt",
                CvssSkoru = 8.9,
                SiberVarlikId = yeniDb.Id
            }));

            // Aksiyon notu ve durum güncelleme
            zafiyetService.ZafiyetAksiyonNotuEkle(yeniZafiyet.Id, AksiyonTipi.NotEkleme, yeniSorumlu.Id, "Yama planlandı.");
            zafiyetService.ZafiyetDurumGuncelle(yeniZafiyet.Id, ZafiyetDurumu.Cozuldu, yeniSorumlu.Id, "Yama tamamlandı.");

            var aksiyonlar = zafiyetService.ZafiyetAksiyonlariniGetir(yeniZafiyet.Id);
            Assert.Equal(3, aksiyonlar.Count);

            // 4. Sorumlu silindiğinde zafiyetin SorumluId alanı null olmalı (SetNull)
            sorumluService.SorumluSil(yeniSorumlu.Id);
            var kalanZafiyet = zafiyetService.ZafiyetGetir(yeniZafiyet.Id);
            Assert.Null(kalanZafiyet.SorumluId);

            // 5. Denetim günlüğü tüm işlemleri kaydetmiş olmalı
            var denetimKayitlari = denetim.SonKayitlariGetir(50);
            Assert.True(denetimKayitlari.Count >= 6);

            // 6. Varlık silindiğinde bağlı zafiyet cascade silinmeli
            varlikService.VarlikSil(yeniDb.Id);
            Assert.Throws<KayitBulunamadiException>(() => zafiyetService.ZafiyetGetir(yeniZafiyet.Id));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(tempDb)) File.Delete(tempDb);
        }
    }

    [Fact]
    public void EskiPrototipVeritabaniSemasi_OtomatikYukseltmeIleHatasizCalismali()
    {
        string tempDb = Path.Combine(Path.GetTempPath(), $"legacy_schema_{Guid.NewGuid():N}.db");
        try
        {
            // Eski v1 prototip şemasını simüle et (Kategori, AktifMi, VeritabaniMotoru, DenetimKayitlari yok)
            using (var conn = new SqliteConnection($"Data Source={tempDb}"))
            {
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = """
                    CREATE TABLE "SiberVarliklar" (
                        "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                        "VarlikTipi" TEXT NOT NULL,
                        "Ad" TEXT NOT NULL,
                        "IpAdresi" TEXT NOT NULL,
                        "Lokasyon" TEXT NOT NULL,
                        "Kritiklik" INTEGER NOT NULL,
                        "Durum" INTEGER NOT NULL,
                        "IsletimSistemi" TEXT NULL,
                        "AcikPortSayisi" INTEGER NULL,
                        "FirmwareSurumu" TEXT NULL,
                        "InternetErisimiVarMi" INTEGER NULL,
                        "Url" TEXT NULL,
                        "KimlikDogrulamaTipi" TEXT NULL,
                        "OlusturmaTarihi" TEXT NOT NULL,
                        "GuncellemeTarihi" TEXT NULL
                    );
                    CREATE TABLE "Sorumlular" (
                        "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                        "AdSoyad" TEXT NOT NULL,
                        "Eposta" TEXT NOT NULL,
                        "Departman" TEXT NOT NULL,
                        "Unvan" TEXT NOT NULL,
                        "OlusturmaTarihi" TEXT NOT NULL,
                        "GuncellemeTarihi" TEXT NULL
                    );
                    CREATE TABLE "Zafiyetler" (
                        "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                        "CveKodu" TEXT NOT NULL,
                        "Baslik" TEXT NOT NULL,
                        "Aciklama" TEXT NOT NULL,
                        "CvssSkoru" REAL NOT NULL,
                        "Durum" INTEGER NOT NULL,
                        "TespitTarihi" TEXT NOT NULL,
                        "CozumTarihi" TEXT NULL,
                        "SiberVarlikId" INTEGER NOT NULL,
                        "SorumluId" INTEGER NULL,
                        "OlusturmaTarihi" TEXT NOT NULL,
                        "GuncellemeTarihi" TEXT NULL
                    );
                    CREATE TABLE "AksiyonKayitlari" (
                        "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                        "ZafiyetId" INTEGER NOT NULL,
                        "SorumluId" INTEGER NULL,
                        "AksiyonTipi" INTEGER NOT NULL,
                        "Notlar" TEXT NOT NULL,
                        "AksiyonTarihi" TEXT NOT NULL,
                        "OlusturmaTarihi" TEXT NOT NULL,
                        "GuncellemeTarihi" TEXT NULL
                    );
                    """;
                cmd.ExecuteNonQuery();
            }

            var factory = new AppDbContextFactory(tempDb);
            DatabaseSeeder.BaslatVeOrnekVeriEkle(factory);

            var denetim = new DenetimService(factory);
            var zafiyetService = new ZafiyetService(factory, denetim);
            var ozet = zafiyetService.DashboardOzetiGetir();

            Assert.True(ozet.ToplamVarlikSayisi >= 6);
            Assert.True(ozet.ToplamZafiyetSayisi >= 6);
            Assert.NotEmpty(denetim.SonKayitlariGetir());

            var sorumluService = new SorumluService(factory, denetim);
            Assert.DoesNotContain(sorumluService.TumSorumlulariGetir(), s => s.AdSoyad.Contains("Abdullah", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(tempDb)) File.Delete(tempDb);
        }
    }

    [Fact]
    public async Task SaglikKontrolu_LoopbackAdresiIcinCalismaliVeDenetimKaydiEklemeli()
    {
        string tempDb = Path.Combine(Path.GetTempPath(), $"health_test_{Guid.NewGuid():N}.db");
        try
        {
            var factory = new AppDbContextFactory(tempDb);
            DatabaseSeeder.BaslatVeOrnekVeriEkle(factory);

            var denetim = new DenetimService(factory);
            var varlikService = new VarlikService(factory, denetim);

            var loopback = new SunucuVarlik
            {
                Ad = "LOCAL-TEST",
                IpAdresi = "127.0.0.1",
                IsletimSistemi = "Ubuntu Linux",
                AcikPortSayisi = 1
            };
            varlikService.VarlikEkle(loopback);

            var sonuc = await varlikService.VarlikSaglikKontroluYapAsync(loopback.Id, 600);

            Assert.Equal("127.0.0.1", sonuc.IpAdresi);
            Assert.Equal(22, sonuc.TestEdilenPort);
            Assert.Contains(denetim.SonKayitlariGetir(), d => d.OlayTipi == DenetimOlayTipi.SaglikKontrolu);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(tempDb)) File.Delete(tempDb);
        }
    }
}
