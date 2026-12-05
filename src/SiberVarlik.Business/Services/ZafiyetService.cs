using Microsoft.EntityFrameworkCore;
using SiberVarlik.Core.DTOs;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;
using SiberVarlik.Core.Interfaces;
using SiberVarlik.Data.Context;
using SiberVarlik.Data.Repositories;

namespace SiberVarlik.Business.Services;

public class ZafiyetService : IZafiyetService
{
    private readonly AppDbContext _context;
    private readonly IRepository<Zafiyet> _repository;

    public ZafiyetService(AppDbContext context)
    {
        _context = context;
        _repository = new GenericRepository<Zafiyet>(context);
    }

    public List<Zafiyet> TumZafiyetleriGetir()
    {
        return _context.Zafiyetler
            .Include(z => z.SiberVarlik)
            .Include(z => z.Sorumlu)
            .AsNoTracking()
            .OrderByDescending(z => z.CvssSkoru)
            .ThenByDescending(z => z.TespitTarihi)
            .ToList();
    }

    public Zafiyet ZafiyetGetir(int id)
    {
        var zafiyet = _context.Zafiyetler
            .Include(z => z.SiberVarlik)
            .Include(z => z.Sorumlu)
            .Include(z => z.Aksiyonlar)
            .FirstOrDefault(z => z.Id == id);

        return zafiyet ?? throw new KayitBulunamadiException("Zafiyet", id);
    }

    public void ZafiyetEkle(Zafiyet zafiyet, string? ilkNot = null)
    {
        if (!_context.SiberVarliklar.Any(v => v.Id == zafiyet.SiberVarlikId))
            throw new DogrulamaException("Seçilen siber varlık geçerli değil.");

        _repository.Ekle(zafiyet);
        _repository.Kaydet();

        _context.AksiyonKayitlari.Add(new AksiyonKaydi
        {
            ZafiyetId = zafiyet.Id,
            SorumluId = zafiyet.SorumluId,
            AksiyonTipi = AksiyonTipi.Tespit,
            Notlar = string.IsNullOrWhiteSpace(ilkNot)
                ? $"{zafiyet.CveKodu} zafiyeti sisteme kaydedildi."
                : ilkNot.Trim(),
            AksiyonTarihi = DateTime.Now
        });
        _context.SaveChanges();
    }

    public void ZafiyetGuncelle(Zafiyet zafiyet, string? aksiyonNotu = null)
    {
        var mevcut = _context.Zafiyetler.Find(zafiyet.Id)
            ?? throw new KayitBulunamadiException("Zafiyet", zafiyet.Id);

        bool durumDegisti = mevcut.Durum != zafiyet.Durum;

        mevcut.CveKodu = zafiyet.CveKodu;
        mevcut.Baslik = zafiyet.Baslik;
        mevcut.Aciklama = zafiyet.Aciklama;
        mevcut.CvssSkoru = zafiyet.CvssSkoru;
        mevcut.Durum = zafiyet.Durum;
        mevcut.SiberVarlikId = zafiyet.SiberVarlikId;
        mevcut.SorumluId = zafiyet.SorumluId;
        mevcut.GuncellemeTarihi = DateTime.Now;

        if (zafiyet.Durum == ZafiyetDurumu.Cozuldu && mevcut.CozumTarihi == null)
            mevcut.CozumTarihi = DateTime.Now;
        else if (zafiyet.Durum != ZafiyetDurumu.Cozuldu)
            mevcut.CozumTarihi = null;

        if (durumDegisti || !string.IsNullOrWhiteSpace(aksiyonNotu))
        {
            _context.AksiyonKayitlari.Add(new AksiyonKaydi
            {
                ZafiyetId = mevcut.Id,
                SorumluId = mevcut.SorumluId,
                AksiyonTipi = zafiyet.Durum == ZafiyetDurumu.Cozuldu ? AksiyonTipi.Kapatma : AksiyonTipi.YamaUygulama,
                Notlar = string.IsNullOrWhiteSpace(aksiyonNotu)
                    ? $"Zafiyet durumu '{zafiyet.Durum}' olarak güncellendi."
                    : aksiyonNotu.Trim(),
                AksiyonTarihi = DateTime.Now
            });
        }

        _context.SaveChanges();
    }

    public void ZafiyetDurumGuncelle(int zafiyetId, ZafiyetDurumu yeniDurum, int? sorumluId, string notlar)
    {
        var mevcut = _context.Zafiyetler.Find(zafiyetId)
            ?? throw new KayitBulunamadiException("Zafiyet", zafiyetId);

        mevcut.Durum = yeniDurum;
        if (sorumluId.HasValue)
            mevcut.SorumluId = sorumluId;

        if (yeniDurum == ZafiyetDurumu.Cozuldu)
            mevcut.CozumTarihi = DateTime.Now;

        mevcut.GuncellemeTarihi = DateTime.Now;

        _context.AksiyonKayitlari.Add(new AksiyonKaydi
        {
            ZafiyetId = zafiyetId,
            SorumluId = mevcut.SorumluId,
            AksiyonTipi = yeniDurum == ZafiyetDurumu.Cozuldu ? AksiyonTipi.Kapatma : AksiyonTipi.Dogrulama,
            Notlar = string.IsNullOrWhiteSpace(notlar) ? $"Durum '{yeniDurum}' olarak değiştirildi." : notlar.Trim(),
            AksiyonTarihi = DateTime.Now
        });

        _context.SaveChanges();
    }

    public void ZafiyetSil(int id)
    {
        _repository.Sil(id);
        _repository.Kaydet();
    }

    public List<AksiyonKaydi> ZafiyetAksiyonlariniGetir(int zafiyetId)
    {
        return _context.AksiyonKayitlari
            .Include(a => a.Sorumlu)
            .AsNoTracking()
            .Where(a => a.ZafiyetId == zafiyetId)
            .OrderByDescending(a => a.AksiyonTarihi)
            .ToList();
    }

    public DashboardOzetDto DashboardOzetiGetir()
    {
        var varliklar = _context.SiberVarliklar.Include(v => v.Zafiyetler).AsNoTracking().ToList();
        var zafiyetler = varliklar.SelectMany(v => v.Zafiyetler).ToList();
        var acikZafiyetler = zafiyetler
            .Where(z => z.Durum != ZafiyetDurumu.Cozuldu && z.Durum != ZafiyetDurumu.RiskKabulEdildi)
            .ToList();

        var dagilim = new Dictionary<KritiklikSeviyesi, int>
        {
            [KritiklikSeviyesi.Kritik] = acikZafiyetler.Count(z => z.HesaplananSeviye == KritiklikSeviyesi.Kritik),
            [KritiklikSeviyesi.Yuksek] = acikZafiyetler.Count(z => z.HesaplananSeviye == KritiklikSeviyesi.Yuksek),
            [KritiklikSeviyesi.Orta] = acikZafiyetler.Count(z => z.HesaplananSeviye == KritiklikSeviyesi.Orta),
            [KritiklikSeviyesi.Dusuk] = acikZafiyetler.Count(z => z.HesaplananSeviye == KritiklikSeviyesi.Dusuk)
        };

        var riskListesi = varliklar.Select(v =>
        {
            var aciklar = v.Zafiyetler
                .Where(z => z.Durum != ZafiyetDurumu.Cozuldu && z.Durum != ZafiyetDurumu.RiskKabulEdildi)
                .ToList();
            double carpan = v.RiskCarpaniHesapla(); // Polimorfik çağrı
            return new VarlikRiskOzetDto
            {
                VarlikId = v.Id,
                VarlikAdi = v.Ad,
                VarlikTipi = v.VarlikTipiAdi,
                IpAdresi = v.IpAdresi,
                AcikZafiyetSayisi = aciklar.Count,
                RiskCarpani = carpan,
                ToplamRiskSkoru = Math.Round(aciklar.Sum(z => z.CvssSkoru) * carpan, 2)
            };
        })
        .OrderByDescending(x => x.ToplamRiskSkoru)
        .ToList();

        return new DashboardOzetDto
        {
            ToplamVarlikSayisi = varliklar.Count,
            ToplamZafiyetSayisi = zafiyetler.Count,
            AcikZafiyetSayisi = acikZafiyetler.Count,
            KritikAcikZafiyetSayisi = dagilim[KritiklikSeviyesi.Kritik],
            OrtalamaCvss = acikZafiyetler.Count > 0 ? Math.Round(acikZafiyetler.Average(z => z.CvssSkoru), 2) : 0.0,
            SeviyeDagilimi = dagilim,
            EnRiskliVarliklar = riskListesi
        };
    }
}
