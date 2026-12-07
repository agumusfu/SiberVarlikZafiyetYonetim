using SiberVarlik.Business.Strategies;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;
using Xunit;

namespace SiberVarlik.Tests;

public class DomainValidationAndOopTests
{
    [Fact]
    public void PolimorfikRiskCarpani_HerAltSinifKendiKurallariylaHesaplamali()
    {
        Core.Entities.SiberVarlik sunucu = new SunucuVarlik
        {
            Ad = "SRV-01",
            IpAdresi = "10.0.0.10",
            Kritiklik = KritiklikSeviyesi.Yuksek, // 1.3
            AcikPortSayisi = 10 // +0.30 => 1.60
        };

        Core.Entities.SiberVarlik ag = new AgCihaziVarlik
        {
            Ad = "FW-01",
            IpAdresi = "10.0.0.1",
            Kritiklik = KritiklikSeviyesi.Yuksek, // 1.3
            InternetErisimiVarMi = true // +0.50 => 1.80
        };

        Core.Entities.SiberVarlik web = new WebUygulamaVarlik
        {
            Ad = "WEB-01",
            IpAdresi = "10.0.0.20",
            Kritiklik = KritiklikSeviyesi.Yuksek, // 1.3
            Url = "http://eski.kurum.local", // +0.20
            KimlikDogrulamaTipi = "Yok" // +0.70 => 2.20
        };

        Core.Entities.SiberVarlik db = new VeritabaniVarlik
        {
            Ad = "DB-01",
            IpAdresi = "10.0.0.30",
            Kritiklik = KritiklikSeviyesi.Yuksek, // 1.3
            SifrelemeAktifMi = false, // +0.55 => 1.85
            Port = 5432
        };

        Assert.Equal(1.60, sunucu.RiskCarpaniHesapla());
        Assert.Equal(1.80, ag.RiskCarpaniHesapla());
        Assert.Equal(2.20, web.RiskCarpaniHesapla());
        Assert.Equal(1.85, db.RiskCarpaniHesapla());
        Assert.Equal(5432, db.VarsayilanTaramaPortuGetir());
    }

    [Fact]
    public void StrategyPattern_SlaAgirlikliStratejiStandartStratejidenYuksekSkorUretmeli()
    {
        var sunucu = new SunucuVarlik
        {
            Ad = "SRV-KRITIK",
            IpAdresi = "10.10.1.5",
            Kritiklik = KritiklikSeviyesi.Kritik,
            AcikPortSayisi = 5
        };

        var zafiyetler = new List<Zafiyet>
        {
            new()
            {
                CveKodu = "CVE-2026-9999",
                Baslik = "Kritik RCE",
                CvssSkoru = 9.5,
                Durum = ZafiyetDurumu.Acik,
                TespitTarihi = DateTime.Now.AddDays(-5) // SLA 1 gün -> ihlal var!
            }
        };

        var standart = new StandartCvssRiskStratejisi();
        var kurumsal = new SlaAgirlikliKurumsalRiskStratejisi();

        double standartSkor = standart.VarlikRiskSkoruHesapla(sunucu, zafiyetler);
        double kurumsalSkor = kurumsal.VarlikRiskSkoruHesapla(sunucu, zafiyetler);

        Assert.True(zafiyetler[0].SlaIhlaliVarMi);
        Assert.True(kurumsalSkor > standartSkor);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345")]
    [InlineData("999.1.1.1")]
    [InlineData("10.0.0.1; DROP TABLE")]
    [InlineData("10.0.1")]
    public void IpAdresi_GecersizDegerlerdeDogrulamaHatasiFirlatmali(string gecersizIp)
    {
        var sunucu = new SunucuVarlik();
        Assert.Throws<DogrulamaException>(() => sunucu.IpAdresi = gecersizIp);
    }

    [Theory]
    [InlineData("10.20.1.15")]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("2001:db8::1")]
    public void IpAdresi_GecerliIpv4VeIpv6KabulEdilmeli(string gecerliIp)
    {
        var sunucu = new SunucuVarlik { IpAdresi = gecerliIp };
        Assert.Equal(gecerliIp, sunucu.IpAdresi);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(10.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void CvssSkoru_AralikDisiDegerleriReddetmeli(double gecersizCvss)
    {
        var z = new Zafiyet();
        Assert.Throws<DogrulamaException>(() => z.CvssSkoru = gecersizCvss);
    }

    [Theory]
    [InlineData("")]
    [InlineData("INVALID")]
    [InlineData("CVE-26-123")]
    [InlineData("CVE-2026-12")]
    public void CveKodu_GecersizFormatlariReddetmeli(string gecersizCve)
    {
        var z = new Zafiyet();
        Assert.Throws<DogrulamaException>(() => z.CveKodu = gecersizCve);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("test@")]
    [InlineData("test@localhost")]
    [InlineData("")]
    public void SorumluEposta_GecersizAdresleriReddetmeli(string gecersizEposta)
    {
        var s = new Sorumlu();
        Assert.Throws<DogrulamaException>(() => s.Eposta = gecersizEposta);
    }
}
