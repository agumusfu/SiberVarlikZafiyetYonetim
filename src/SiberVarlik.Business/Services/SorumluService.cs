using Microsoft.EntityFrameworkCore;
using SiberVarlik.Core.DTOs;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;
using SiberVarlik.Core.Interfaces;
using SiberVarlik.Data.Context;
using SiberVarlik.Data.Repositories;

namespace SiberVarlik.Business.Services;

public class SorumluService : ISorumluService
{
    private readonly IAppDbContextFactory _contextFactory;
    private readonly IDenetimService _denetimService;

    public SorumluService(IAppDbContextFactory contextFactory, IDenetimService denetimService)
    {
        _contextFactory = contextFactory;
        _denetimService = denetimService;
    }

    public List<Sorumlu> TumSorumlulariGetir()
    {
        using var context = _contextFactory.Olustur();
        return context.Sorumlular
            .AsNoTracking()
            .OrderBy(s => s.AdSoyad)
            .ToList();
    }

    public List<SorumluOzetDto> SorumluOzetleriniGetir()
    {
        using var context = _contextFactory.Olustur();
        var sorumlular = context.Sorumlular
            .Include(s => s.AtananZafiyetler)
            .AsNoTracking()
            .OrderBy(s => s.AdSoyad)
            .ToList();

        return sorumlular.Select(s => new SorumluOzetDto
        {
            Id = s.Id,
            AdSoyad = s.AdSoyad,
            Eposta = s.Eposta,
            Departman = s.Departman,
            Unvan = s.Unvan,
            AktifMi = s.AktifMi,
            AcikZafiyetSayisi = s.AtananZafiyetler.Count(z =>
                z.Durum != ZafiyetDurumu.Cozuldu && z.Durum != ZafiyetDurumu.RiskKabulEdildi),
            CozulenZafiyetSayisi = s.AtananZafiyetler.Count(z => z.Durum == ZafiyetDurumu.Cozuldu)
        }).ToList();
    }

    public Sorumlu SorumluGetir(int id)
    {
        using var context = _contextFactory.Olustur();
        return context.Sorumlular.AsNoTracking().FirstOrDefault(s => s.Id == id)
            ?? throw new KayitBulunamadiException("Sorumlu", id);
    }

    public void SorumluEkle(Sorumlu sorumlu)
    {
        using var context = _contextFactory.Olustur();
        if (context.Sorumlular.Any(s => s.Eposta == sorumlu.Eposta))
            throw new DogrulamaException($"'{sorumlu.Eposta}' e-posta adresi zaten başka bir sorumluya kayıtlı.");

        var repo = new GenericRepository<Sorumlu>(context);
        repo.Ekle(sorumlu);
        repo.Kaydet();

        _denetimService.KayitEkle(
            DenetimOlayTipi.Olusturma,
            "Sorumlu",
            sorumlu.Id,
            $"Yeni güvenlik sorumlusu eklendi: {sorumlu.AdSoyad} ({sorumlu.Eposta})");
    }

    public void SorumluGuncelle(Sorumlu sorumlu)
    {
        using var context = _contextFactory.Olustur();
        var mevcut = context.Sorumlular.Find(sorumlu.Id)
            ?? throw new KayitBulunamadiException("Sorumlu", sorumlu.Id);

        if (context.Sorumlular.Any(s => s.Id != sorumlu.Id && s.Eposta == sorumlu.Eposta))
            throw new DogrulamaException($"'{sorumlu.Eposta}' e-posta adresi başka bir sorumluya ait.");

        mevcut.AdSoyad = sorumlu.AdSoyad;
        mevcut.Eposta = sorumlu.Eposta;
        mevcut.Departman = sorumlu.Departman;
        mevcut.Unvan = sorumlu.Unvan;
        mevcut.AktifMi = sorumlu.AktifMi;
        mevcut.GuncellemeTarihi = DateTime.Now;

        context.SaveChanges();

        _denetimService.KayitEkle(
            DenetimOlayTipi.Guncelleme,
            "Sorumlu",
            mevcut.Id,
            $"Güvenlik sorumlusu güncellendi: {mevcut.AdSoyad}");
    }

    public void SorumluSil(int id)
    {
        using var context = _contextFactory.Olustur();
        var mevcut = context.Sorumlular.Find(id)
            ?? throw new KayitBulunamadiException("Sorumlu", id);

        string ad = mevcut.AdSoyad;
        var repo = new GenericRepository<Sorumlu>(context);
        repo.Sil(id);
        repo.Kaydet();

        _denetimService.KayitEkle(
            DenetimOlayTipi.Silme,
            "Sorumlu",
            id,
            $"Güvenlik sorumlusu silindi: {ad}");
    }
}
