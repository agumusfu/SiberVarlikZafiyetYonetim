using System.Net;
using System.Text;
using Microsoft.Data.Sqlite;
using SiberVarlik.Business.Security;
using SiberVarlik.Business.Services;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;
using SiberVarlik.Data.Context;
using SiberVarlik.Data.Seed;
using Xunit;

namespace SiberVarlik.Tests;

public class EnterpriseFeaturesTests
{
    [Fact]
    public void VarsayilanYapayZekaSaglayicisi_GoogleGeminiOlmali()
    {
        Assert.Equal("Gemini", YerelAyarYoneticisi.VarsayilanSaglayici);
        Assert.Equal("gemini-3.5-flash-lite", YerelAyarYoneticisi.VarsayilanModelGetir("Gemini"));
        Assert.Contains("gemini-3.5-flash-lite", YerelAyarYoneticisi.HazirModelleriGetir("Gemini"));
    }

    [Fact]
    public void GeminiYanitAyristirici_DusunceParcasiniAtlayipAsilYanitiAlmalı()
    {
        string thinkingJson = """
            {
              "candidates": [
                {
                  "content": {
                    "parts": [
                      { "thought": true, "text": "internal reasoning..." },
                      { "text": "Merhaba! Sistemde 2 açık kritik zafiyet var." }
                    ]
                  }
                }
              ]
            }
            """;

        string? sonuc = YapayZekaAsistanService.GeminiYanitMetniCikar(thinkingJson);
        Assert.Equal("Merhaba! Sistemde 2 açık kritik zafiyet var.", sonuc);
    }

    [Fact]
    public async Task GeminiServisi_EmekliModel404DonerseYedekGuncelModeleOtomatikGecmeli()
    {
        int cagriSayisi = 0;
        var handler = new DinamikYanitHandler(req =>
        {
            cagriSayisi++;
            if (req.RequestUri!.ToString().Contains("gemini-2.5-flash"))
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent("""{"error":{"message":"model no longer available"}}""", Encoding.UTF8, "application/json")
                };
            }
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"candidates":[{"content":{"parts":[{"text":"Bağlantı başarılı."}]}}]}""", Encoding.UTF8, "application/json")
            };
        });

        using var client = new HttpClient(handler);
        var ai = new YapayZekaAsistanService(
            httpClient: client,
            explicitProvider: "Gemini",
            explicitApiKey: "AQ.TEST-KEY-12345",
            explicitModel: "gemini-2.5-flash");

        var (basarili, mesaj) = await ai.BaglantiyiTestEtAsync();

        Assert.True(basarili);
        Assert.Equal(2, cagriSayisi);
        Assert.Equal("gemini-3.5-flash-lite", ai.AktifModel);
        Assert.Contains("Bağlantı başarılı", mesaj);
    }

    [Fact]
    public void VeritabaniGeriYukleme_SahteDosyayiReddetmeliVeGecerliYedegiYuklemeli()
    {
        string kaynakDb = Path.Combine(Path.GetTempPath(), $"restore_src_{Guid.NewGuid():N}.db");
        string yedekDb = Path.Combine(Path.GetTempPath(), $"restore_bak_{Guid.NewGuid():N}.db");
        string sahteDb = Path.Combine(Path.GetTempPath(), $"restore_fake_{Guid.NewGuid():N}.db");

        try
        {
            var factory = new AppDbContextFactory(kaynakDb);
            DatabaseSeeder.BaslatVeOrnekVeriEkle(factory);
            SiberVarlik.Data.Backup.VeritabaniYedeklemeYardimcisi.YedekAl(kaynakDb, yedekDb);
            File.WriteAllText(sahteDb, "Bu bir SQLite dosyasi degildir!");

            Assert.Throws<DogrulamaException>(() =>
                SiberVarlik.Data.Backup.VeritabaniYedeklemeYardimcisi.YedektenGeriYukle(sahteDb, kaynakDb));

            SiberVarlik.Data.Backup.VeritabaniYedeklemeYardimcisi.YedektenGeriYukle(yedekDb, kaynakDb);
            Assert.True(new VarlikService(factory, new DenetimService(factory)).TumVarliklariGetir().Count > 0);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (string f in new[] { kaynakDb, yedekDb, sahteDb })
                if (File.Exists(f)) File.Delete(f);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("ZAF-2026-001")]
    [InlineData("CVE-2024-1234&extra=1")]
    [InlineData("../../etc/passwd")]
    public async Task NvdServisi_GecersizVeyaEnjeksiyonluCveFormatiniReddetmeli(string gecersizCve)
    {
        var nvd = new NvdCveIstihbaratService();
        await Assert.ThrowsAsync<DogrulamaException>(() => nvd.CveSorgulaAsync(gecersizCve));
    }

    [Fact]
    public async Task NvdServisi_StandartNvd2JsonYanitiniCvssVeCweIleAyristirmali()
    {
        string ornekNvdJson = """
            {
              "vulnerabilities": [
                {
                  "cve": {
                    "id": "CVE-2026-8888",
                    "published": "2026-03-15T10:00:00.000",
                    "descriptions": [
                      { "lang": "en", "value": "SQL injection vulnerability in reporting endpoint allows remote attackers to execute arbitrary SQL commands." }
                    ],
                    "metrics": {
                      "cvssMetricV31": [
                        {
                          "cvssData": {
                            "baseScore": 9.1,
                            "vectorString": "CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:H/I:H/A:N"
                          }
                        }
                      ]
                    },
                    "weaknesses": [
                      {
                        "description": [
                          { "lang": "en", "value": "CWE-89" }
                        ]
                      }
                    ]
                  }
                }
              ]
            }
            """;

        using var client = new HttpClient(new SabitYanitHandler(ornekNvdJson));
        var nvd = new NvdCveIstihbaratService(client);

        var sonuc = await nvd.CveSorgulaAsync("cve-2026-8888");

        Assert.Equal("CVE-2026-8888", sonuc.CveKodu);
        Assert.Equal(9.1, sonuc.CvssSkoru);
        Assert.Equal("CWE-89", sonuc.CweKodu);
        Assert.Equal(ZafiyetKategorisi.WebUygulama, sonuc.OnerilenKategori);
        Assert.Contains("CVSS:3.1", sonuc.CvssVektoru);
    }

    [Fact]
    public void KurumsalGuvenlikDurusSkoru_TemizSistemdeAYogunRiskteDusukNotVermeli()
    {
        var temiz = ZafiyetService.GuvenlikDurusSkoruHesapla(
            varlikSayisi: 6,
            seviyeDagilimi: new Dictionary<KritiklikSeviyesi, int>(),
            slaIhlalSayisi: 0,
            cozumOraniYuzde: 100.0);

        var riskli = ZafiyetService.GuvenlikDurusSkoruHesapla(
            varlikSayisi: 4,
            seviyeDagilimi: new Dictionary<KritiklikSeviyesi, int>
            {
                [KritiklikSeviyesi.Kritik] = 4,
                [KritiklikSeviyesi.Yuksek] = 3
            },
            slaIhlalSayisi: 4,
            cozumOraniYuzde: 0.0);

        Assert.Equal(100, temiz.Skor);
        Assert.Equal("A", temiz.Not);
        Assert.True(riskli.Skor < 40);
        Assert.Equal("F", riskli.Not);
    }

    [Fact]
    public void TopluIceAktarim_JsonVeCsvSablonlariniDogrulayarakEklemeliVeMukerreriAtlamali()
    {
        string tempDb = Path.Combine(Path.GetTempPath(), $"import_test_{Guid.NewGuid():N}.db");
        string tempJson = Path.Combine(Path.GetTempPath(), $"scan_{Guid.NewGuid():N}.json");
        string tempCsv = Path.Combine(Path.GetTempPath(), $"scan_{Guid.NewGuid():N}.csv");
        string tempExe = Path.Combine(Path.GetTempPath(), $"bad_{Guid.NewGuid():N}.exe");

        try
        {
            var factory = new AppDbContextFactory(tempDb);
            DatabaseSeeder.BaslatVeOrnekVeriEkle(factory);
            var denetim = new DenetimService(factory);
            var varlikService = new VarlikService(factory, denetim);
            var zafiyetService = new ZafiyetService(factory, denetim);
            var importService = new ZafiyetIceAktarimServisi(varlikService, zafiyetService, denetim);

            int ilkVarlikId = varlikService.TumVarliklariGetir()[0].Id;

            importService.OrnekJsonSablonOlustur(tempJson);
            importService.OrnekCsvSablonOlustur(tempCsv);
            File.WriteAllText(tempExe, "dummy");

            Assert.Throws<DogrulamaException>(() => importService.DosyadanIceAktar(tempExe, ilkVarlikId));

            var ilkJson = importService.DosyadanIceAktar(tempJson, ilkVarlikId);
            Assert.Equal(2, ilkJson.EklenenSayisi);
            Assert.Equal(0, ilkJson.HataliSayisi);

            // Aynı JSON tekrar içe aktarıldığında mükerrer açık CVE'ler atlanmalı
            var ikinciJson = importService.DosyadanIceAktar(tempJson, ilkVarlikId);
            Assert.Equal(0, ikinciJson.EklenenSayisi);
            Assert.Equal(2, ikinciJson.AtlananSayisi);

            // CSV şablonunda 1 kayıt zaten eklendi (CVE-2024-6387), 1 kayıt yeni (ZAF-2026-205)
            var csvSonuc = importService.DosyadanIceAktar(tempCsv, ilkVarlikId);
            Assert.Equal(1, csvSonuc.EklenenSayisi);
            Assert.Equal(1, csvSonuc.AtlananSayisi);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (string f in new[] { tempDb, tempJson, tempCsv, tempExe })
                if (File.Exists(f)) File.Delete(f);
        }
    }

    [Fact]
    public async Task GuvenlikYuzeyiDenetcisi_LoopbackIcinCokluPortTaramasiVeDenetimKaydiYapmali()
    {
        string tempDb = Path.Combine(Path.GetTempPath(), $"surface_test_{Guid.NewGuid():N}.db");
        try
        {
            var factory = new AppDbContextFactory(tempDb);
            DatabaseSeeder.BaslatVeOrnekVeriEkle(factory);
            var denetim = new DenetimService(factory);
            var varlikService = new VarlikService(factory, denetim);
            var denetci = new AgGuvenlikDenetciService(varlikService, denetim);

            var loopback = new SunucuVarlik
            {
                Ad = "LOCAL-SURFACE",
                IpAdresi = "127.0.0.1",
                IsletimSistemi = "Ubuntu Linux",
                AcikPortSayisi = 2
            };
            varlikService.VarlikEkle(loopback);

            var sonuc = await denetci.GuvenlikYuzeyiTaraAsync(loopback.Id, 350);

            Assert.Equal("127.0.0.1", sonuc.IpAdresi);
            Assert.True(sonuc.PortSonuclari.Count >= 12);
            Assert.Contains(denetim.SonKayitlariGetir(), d => d.HedefVarlik == "GuvenlikYuzeyi");
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(tempDb)) File.Delete(tempDb);
        }
    }

    private sealed class SabitYanitHandler : HttpMessageHandler
    {
        private readonly string _json;
        public SabitYanitHandler(string json) => _json = json;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_json, Encoding.UTF8, "application/json")
            });
    }

    private sealed class DinamikYanitHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _fn;
        public DinamikYanitHandler(Func<HttpRequestMessage, HttpResponseMessage> fn) => _fn = fn;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(_fn(request));
    }
}
