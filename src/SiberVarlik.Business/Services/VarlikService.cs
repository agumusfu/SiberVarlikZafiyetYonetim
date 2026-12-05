using Microsoft.EntityFrameworkCore;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;
using SiberVarlik.Core.Interfaces;
using SiberVarlik.Data.Context;
using SiberVarlik.Data.Repositories;

namespace SiberVarlik.Business.Services;

public class VarlikService : IVarlikService
{
    private readonly AppDbContext _context;
    private readonly IRepository<Core.Entities.SiberVarlik> _repository;

    public VarlikService(AppDbContext context)
    {
        _context = context;
        _repository = new GenericRepository<Core.Entities.SiberVarlik>(context);
    }

    public List<Core.Entities.SiberVarlik> TumVarliklariGetir()
    {
        return _context.SiberVarliklar
            .Include(v => v.Zafiyetler)
            .AsNoTracking()
            .OrderByDescending(v => v.Kritiklik)
            .ThenBy(v => v.Ad)
            .ToList();
    }

    public Core.Entities.SiberVarlik VarlikGetir(int id)
    {
        var varlik = _context.SiberVarliklar
            .Include(v => v.Zafiyetler)
            .FirstOrDefault(v => v.Id == id);

        return varlik ?? throw new KayitBulunamadiException("SiberVarlik", id);
    }

    public void VarlikEkle(Core.Entities.SiberVarlik varlik)
    {
        if (_context.SiberVarliklar.Any(v => v.IpAdresi == varlik.IpAdresi && v.Ad == varlik.Ad))
            throw new DogrulamaException("Aynı ad ve IP adresine sahip bir varlık zaten kayıtlı.");

        _repository.Ekle(varlik);
        _repository.Kaydet();
    }

    public void VarlikGuncelle(Core.Entities.SiberVarlik varlik)
    {
        var mevcut = _context.SiberVarliklar.Find(varlik.Id)
            ?? throw new KayitBulunamadiException("SiberVarlik", varlik.Id);

        mevcut.Ad = varlik.Ad;
        mevcut.IpAdresi = varlik.IpAdresi;
        mevcut.Lokasyon = varlik.Lokasyon;
        mevcut.Kritiklik = varlik.Kritiklik;
        mevcut.Durum = varlik.Durum;
        mevcut.GuncellemeTarihi = DateTime.Now;

        if (mevcut is Core.Entities.SunucuVarlik sMevcut && varlik is Core.Entities.SunucuVarlik sYeni)
        {
            sMevcut.IsletimSistemi = sYeni.IsletimSistemi;
            sMevcut.AcikPortSayisi = sYeni.AcikPortSayisi;
        }
        else if (mevcut is Core.Entities.AgCihaziVarlik aMevcut && varlik is Core.Entities.AgCihaziVarlik aYeni)
        {
            aMevcut.FirmwareSurumu = aYeni.FirmwareSurumu;
            aMevcut.InternetErisimiVarMi = aYeni.InternetErisimiVarMi;
        }
        else if (mevcut is Core.Entities.WebUygulamaVarlik wMevcut && varlik is Core.Entities.WebUygulamaVarlik wYeni)
        {
            wMevcut.Url = wYeni.Url;
            wMevcut.KimlikDogrulamaTipi = wYeni.KimlikDogrulamaTipi;
        }

        _context.SaveChanges();
    }

    public void VarlikSil(int id)
    {
        _repository.Sil(id);
        _repository.Kaydet();
    }

    /// <summary>
    /// Polimorfik RiskCarpaniHesapla() metodunu kullanarak varlığın toplam risk skorunu hesaplar.
    /// </summary>
    public double VarlikToplamRiskSkoruHesapla(int varlikId)
    {
        var varlik = VarlikGetir(varlikId);
        double acikCvssToplam = varlik.Zafiyetler
            .Where(z => z.Durum != ZafiyetDurumu.Cozuldu && z.Durum != ZafiyetDurumu.RiskKabulEdildi)
            .Sum(z => z.CvssSkoru);

        return Math.Round(acikCvssToplam * varlik.RiskCarpaniHesapla(), 2);
    }
}
