using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.EntityFrameworkCore;
using SiberVarlik.Business.Strategies;
using SiberVarlik.Core.DTOs;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;
using SiberVarlik.Core.Interfaces;
using SiberVarlik.Data.Context;
using SiberVarlik.Data.Repositories;

namespace SiberVarlik.Business.Services;

public class VarlikService : IVarlikService
{
    private readonly IAppDbContextFactory _contextFactory;
    private readonly IDenetimService _denetimService;
    private readonly IRiskHesaplamaStratejisi _varsayilanStrateji;

    public VarlikService(
        IAppDbContextFactory contextFactory,
        IDenetimService denetimService,
        IRiskHesaplamaStratejisi? varsayilanStrateji = null)
    {
        _contextFactory = contextFactory;
        _denetimService = denetimService;
        _varsayilanStrateji = varsayilanStrateji ?? new StandartCvssRiskStratejisi();
    }

    public List<Core.Entities.SiberVarlik> TumVarliklariGetir()
    {
        using var context = _contextFactory.Olustur();
        return context.SiberVarliklar
            .Include(v => v.Zafiyetler)
            .AsNoTracking()
            .OrderByDescending(v => v.Kritiklik)
            .ThenBy(v => v.Ad)
            .ToList();
    }

    public Core.Entities.SiberVarlik VarlikGetir(int id)
    {
        using var context = _contextFactory.Olustur();
        var varlik = context.SiberVarliklar
            .Include(v => v.Zafiyetler)
            .AsNoTracking()
            .FirstOrDefault(v => v.Id == id);

        return varlik ?? throw new KayitBulunamadiException("SiberVarlik", id);
    }

    public void VarlikEkle(Core.Entities.SiberVarlik varlik)
    {
        using var context = _contextFactory.Olustur();
        if (context.SiberVarliklar.Any(v => v.IpAdresi == varlik.IpAdresi && v.Ad == varlik.Ad))
            throw new DogrulamaException("Aynı ad ve IP adresine sahip bir varlık zaten kayıtlı.");

        var repo = new GenericRepository<Core.Entities.SiberVarlik>(context);
        repo.Ekle(varlik);
        repo.Kaydet();

        _denetimService.KayitEkle(
            DenetimOlayTipi.Olusturma,
            "SiberVarlik",
            varlik.Id,
            $"Yeni {varlik.VarlikTipiAdi} eklendi: {varlik.Ad} ({varlik.IpAdresi})");
    }

    public void VarlikGuncelle(Core.Entities.SiberVarlik varlik)
    {
        using var context = _contextFactory.Olustur();
        var mevcut = context.SiberVarliklar.Find(varlik.Id)
            ?? throw new KayitBulunamadiException("SiberVarlik", varlik.Id);

        bool mukerrer = context.SiberVarliklar.Any(v =>
            v.Id != varlik.Id && v.IpAdresi == varlik.IpAdresi && v.Ad == varlik.Ad);
        if (mukerrer)
            throw new DogrulamaException("Aynı ad ve IP adresine sahip başka bir varlık mevcut.");

        mevcut.Ad = varlik.Ad;
        mevcut.IpAdresi = varlik.IpAdresi;
        mevcut.Lokasyon = varlik.Lokasyon;
        mevcut.Kritiklik = varlik.Kritiklik;
        mevcut.Durum = varlik.Durum;
        mevcut.GuncellemeTarihi = DateTime.Now;

        if (mevcut is SunucuVarlik sMevcut && varlik is SunucuVarlik sYeni)
        {
            sMevcut.IsletimSistemi = sYeni.IsletimSistemi;
            sMevcut.AcikPortSayisi = sYeni.AcikPortSayisi;
        }
        else if (mevcut is AgCihaziVarlik aMevcut && varlik is AgCihaziVarlik aYeni)
        {
            aMevcut.FirmwareSurumu = aYeni.FirmwareSurumu;
            aMevcut.InternetErisimiVarMi = aYeni.InternetErisimiVarMi;
        }
        else if (mevcut is WebUygulamaVarlik wMevcut && varlik is WebUygulamaVarlik wYeni)
        {
            wMevcut.Url = wYeni.Url;
            wMevcut.KimlikDogrulamaTipi = wYeni.KimlikDogrulamaTipi;
        }
        else if (mevcut is VeritabaniVarlik dbMevcut && varlik is VeritabaniVarlik dbYeni)
        {
            dbMevcut.VeritabaniMotoru = dbYeni.VeritabaniMotoru;
            dbMevcut.Port = dbYeni.Port;
            dbMevcut.SifrelemeAktifMi = dbYeni.SifrelemeAktifMi;
        }

        context.SaveChanges();

        _denetimService.KayitEkle(
            DenetimOlayTipi.Guncelleme,
            "SiberVarlik",
            mevcut.Id,
            $"Varlık güncellendi: {mevcut.Ad} ({mevcut.IpAdresi})");
    }

    public void VarlikSil(int id)
    {
        using var context = _contextFactory.Olustur();
        var mevcut = context.SiberVarliklar.Find(id)
            ?? throw new KayitBulunamadiException("SiberVarlik", id);

        string ad = mevcut.Ad;
        string ip = mevcut.IpAdresi;

        var repo = new GenericRepository<Core.Entities.SiberVarlik>(context);
        repo.Sil(id);
        repo.Kaydet();

        _denetimService.KayitEkle(
            DenetimOlayTipi.Silme,
            "SiberVarlik",
            id,
            $"Varlık silindi: {ad} ({ip})");
    }

    public double VarlikToplamRiskSkoruHesapla(int varlikId)
    {
        var varlik = VarlikGetir(varlikId);
        var acikZafiyetler = varlik.Zafiyetler
            .Where(z => z.Durum != ZafiyetDurumu.Cozuldu && z.Durum != ZafiyetDurumu.RiskKabulEdildi);

        return _varsayilanStrateji.VarlikRiskSkoruHesapla(varlik, acikZafiyetler);
    }

    public async Task<SaglikKontrolSonucDto> VarlikSaglikKontroluYapAsync(int varlikId, int timeoutMs = 1500)
    {
        var varlik = VarlikGetir(varlikId);
        int hedefPort = varlik.VarsayilanTaramaPortuGetir();
        int sinirliTimeout = Math.Clamp(timeoutMs, 300, 5000);

        bool pingBasarili = false;
        long? pingMs = null;
        bool portAcik = false;

        try
        {
            using var ping = new Ping();
            var yanit = await ping.SendPingAsync(varlik.IpAdresi, sinirliTimeout);
            if (yanit.Status == IPStatus.Success)
            {
                pingBasarili = true;
                pingMs = yanit.RoundtripTime;
            }
        }
        catch
        {
            // ICMP engelli veya ulaşılamaz olabilir
        }

        try
        {
            using var tcp = new TcpClient();
            using var cts = new CancellationTokenSource(sinirliTimeout);
            await tcp.ConnectAsync(varlik.IpAdresi, hedefPort, cts.Token);
            portAcik = tcp.Connected;
        }
        catch
        {
            portAcik = false;
        }

        string mesaj = (pingBasarili, portAcik) switch
        {
            (true, true) => $"Varlık çevrimiçi (Ping: {pingMs} ms, TCP/{hedefPort} açık).",
            (true, false) => $"ICMP yanıtı alındı ({pingMs} ms), ancak TCP/{hedefPort} portu kapalı veya filtrelenmiş.",
            (false, true) => $"ICMP engelli, ancak TCP/{hedefPort} servisi erişilebilir.",
            _ => $"Varlığa ulaşılamadı (Ping zaman aşımı, TCP/{hedefPort} kapalı/filtrelenmiş)."
        };

        _denetimService.KayitEkle(
            DenetimOlayTipi.SaglikKontrolu,
            "SiberVarlik",
            varlik.Id,
            $"{varlik.Ad} ({varlik.IpAdresi}:{hedefPort}) -> {mesaj}");

        return new SaglikKontrolSonucDto
        {
            VarlikId = varlik.Id,
            VarlikAdi = varlik.Ad,
            IpAdresi = varlik.IpAdresi,
            TestEdilenPort = hedefPort,
            PingBasariliMi = pingBasarili,
            PingGecikmeMs = pingMs,
            PortAcikMi = portAcik,
            OzetMesaj = mesaj,
            KontrolZamani = DateTime.Now
        };
    }
}
