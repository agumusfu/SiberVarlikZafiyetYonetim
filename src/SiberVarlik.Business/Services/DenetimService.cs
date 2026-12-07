using Microsoft.EntityFrameworkCore;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Interfaces;
using SiberVarlik.Data.Context;

namespace SiberVarlik.Business.Services;

public class DenetimService : IDenetimService
{
    private readonly IAppDbContextFactory _contextFactory;

    public DenetimService(IAppDbContextFactory contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public void KayitEkle(DenetimOlayTipi olayTipi, string hedefVarlik, int? hedefId, string aciklama)
    {
        using var context = _contextFactory.Olustur();
        context.DenetimKayitlari.Add(new DenetimKaydi
        {
            OlayTarihi = DateTime.Now,
            OlayTipi = olayTipi,
            HedefVarlik = hedefVarlik,
            HedefId = hedefId,
            Aciklama = aciklama.Length > 1000 ? aciklama[..1000] : aciklama,
            Kullanici = Environment.UserName
        });
        context.SaveChanges();
    }

    public List<DenetimKaydi> SonKayitlariGetir(int adet = 200)
    {
        int sinir = Math.Clamp(adet, 1, 1000);
        using var context = _contextFactory.Olustur();
        return context.DenetimKayitlari
            .AsNoTracking()
            .OrderByDescending(d => d.OlayTarihi)
            .Take(sinir)
            .ToList();
    }
}
