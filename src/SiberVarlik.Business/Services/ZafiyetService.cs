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

public class ZafiyetService : IZafiyetService
{
    private readonly IAppDbContextFactory _contextFactory;
    private readonly IDenetimService _denetimService;
    private IRiskHesaplamaStratejisi _riskStratejisi;

    public ZafiyetService(
        IAppDbContextFactory contextFactory,
        IDenetimService denetimService,
        IRiskHesaplamaStratejisi? baslangicStratejisi = null)
    {
        _contextFactory = contextFactory;
        _denetimService = denetimService;
        _riskStratejisi = baslangicStratejisi ?? new SlaAgirlikliKurumsalRiskStratejisi();
    }

    public IRiskHesaplamaStratejisi AktifStrateji => _riskStratejisi;

    public void RiskStratejisiDegistir(IRiskHesaplamaStratejisi yeniStrateji)
    {
        _riskStratejisi = yeniStrateji ?? throw new ArgumentNullException(nameof(yeniStrateji));
    }

    public List<Zafiyet> TumZafiyetleriGetir()
    {
        using var context = _contextFactory.Olustur();
        return context.Zafiyetler
            .Include(z => z.SiberVarlik)
            .Include(z => z.Sorumlu)
            .AsNoTracking()
            .OrderByDescending(z => z.CvssSkoru)
            .ThenByDescending(z => z.TespitTarihi)
            .ToList();
    }

    public Zafiyet ZafiyetGetir(int id)
    {
        using var context = _contextFactory.Olustur();
        var zafiyet = context.Zafiyetler
            .Include(z => z.SiberVarlik)
            .Include(z => z.Sorumlu)
            .Include(z => z.Aksiyonlar)
            .AsNoTracking()
            .FirstOrDefault(z => z.Id == id);

        return zafiyet ?? throw new KayitBulunamadiException("Zafiyet", id);
    }

    public void ZafiyetEkle(Zafiyet zafiyet, string? ilkNot = null)
    {
        using var context = _contextFactory.Olustur();

        if (!context.SiberVarliklar.Any(v => v.Id == zafiyet.SiberVarlikId))
            throw new DogrulamaException("Seçilen siber varlık geçerli değil.");

        if (zafiyet.SorumluId.HasValue && !context.Sorumlular.Any(s => s.Id == zafiyet.SorumluId.Value))
            throw new DogrulamaException("Seçilen sorumlu sistemde bulunamadı.");

        bool mukerrerAcik = context.Zafiyetler.Any(z =>
            z.SiberVarlikId == zafiyet.SiberVarlikId &&
            z.CveKodu == zafiyet.CveKodu &&
            z.Durum != ZafiyetDurumu.Cozuldu);
        if (mukerrerAcik)
            throw new IsKuraliException($"Bu varlık üzerinde '{zafiyet.CveKodu}' kodlu açık bir zafiyet kaydı zaten bulunuyor.");

        if (zafiyet.Durum == ZafiyetDurumu.Cozuldu && zafiyet.CozumTarihi == null)
            zafiyet.CozumTarihi = DateTime.Now;

        var repo = new GenericRepository<Zafiyet>(context);
        repo.Ekle(zafiyet);
        repo.Kaydet();

        context.AksiyonKayitlari.Add(new AksiyonKaydi
        {
            ZafiyetId = zafiyet.Id,
            SorumluId = zafiyet.SorumluId,
            AksiyonTipi = AksiyonTipi.Tespit,
            Notlar = string.IsNullOrWhiteSpace(ilkNot)
                ? $"{zafiyet.CveKodu} zafiyeti sisteme kaydedildi (CVSS: {zafiyet.CvssSkoru:0.0})."
                : ilkNot.Trim(),
            AksiyonTarihi = DateTime.Now
        });
        context.SaveChanges();

        _denetimService.KayitEkle(
            DenetimOlayTipi.Olusturma,
            "Zafiyet",
            zafiyet.Id,
            $"Yeni zafiyet eklendi: {zafiyet.CveKodu} - {zafiyet.Baslik} (CVSS {zafiyet.CvssSkoru:0.0})");
    }

    public void ZafiyetGuncelle(Zafiyet zafiyet, string? aksiyonNotu = null)
    {
        using var context = _contextFactory.Olustur();
        var mevcut = context.Zafiyetler.Find(zafiyet.Id)
            ?? throw new KayitBulunamadiException("Zafiyet", zafiyet.Id);

        if (!context.SiberVarliklar.Any(v => v.Id == zafiyet.SiberVarlikId))
            throw new DogrulamaException("Seçilen siber varlık geçerli değil.");

        bool durumDegisti = mevcut.Durum != zafiyet.Durum;
        ZafiyetDurumu eskiDurum = mevcut.Durum;

        mevcut.CveKodu = zafiyet.CveKodu;
        mevcut.Baslik = zafiyet.Baslik;
        mevcut.Aciklama = zafiyet.Aciklama;
        mevcut.CvssSkoru = zafiyet.CvssSkoru;
        mevcut.Kategori = zafiyet.Kategori;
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
            context.AksiyonKayitlari.Add(new AksiyonKaydi
            {
                ZafiyetId = mevcut.Id,
                SorumluId = mevcut.SorumluId,
                AksiyonTipi = zafiyet.Durum == ZafiyetDurumu.Cozuldu ? AksiyonTipi.Kapatma : AksiyonTipi.YamaUygulama,
                Notlar = string.IsNullOrWhiteSpace(aksiyonNotu)
                    ? $"Zafiyet durumu '{eskiDurum}' -> '{zafiyet.Durum}' olarak güncellendi."
                    : aksiyonNotu.Trim(),
                AksiyonTarihi = DateTime.Now
            });
        }

        context.SaveChanges();

        _denetimService.KayitEkle(
            durumDegisti ? DenetimOlayTipi.DurumDegisikligi : DenetimOlayTipi.Guncelleme,
            "Zafiyet",
            mevcut.Id,
            $"Zafiyet güncellendi: {mevcut.CveKodu} (Durum: {mevcut.Durum}, CVSS: {mevcut.CvssSkoru:0.0})");
    }

    public void ZafiyetDurumGuncelle(int zafiyetId, ZafiyetDurumu yeniDurum, int? sorumluId, string notlar)
    {
        using var context = _contextFactory.Olustur();
        var mevcut = context.Zafiyetler.Find(zafiyetId)
            ?? throw new KayitBulunamadiException("Zafiyet", zafiyetId);

        ZafiyetDurumu eskiDurum = mevcut.Durum;
        mevcut.Durum = yeniDurum;
        if (sorumluId.HasValue)
            mevcut.SorumluId = sorumluId;

        if (yeniDurum == ZafiyetDurumu.Cozuldu)
            mevcut.CozumTarihi = DateTime.Now;
        else
            mevcut.CozumTarihi = null;

        mevcut.GuncellemeTarihi = DateTime.Now;

        context.AksiyonKayitlari.Add(new AksiyonKaydi
        {
            ZafiyetId = zafiyetId,
            SorumluId = mevcut.SorumluId,
            AksiyonTipi = yeniDurum == ZafiyetDurumu.Cozuldu ? AksiyonTipi.Kapatma : AksiyonTipi.Dogrulama,
            Notlar = string.IsNullOrWhiteSpace(notlar)
                ? $"Durum '{eskiDurum}' -> '{yeniDurum}' olarak değiştirildi."
                : notlar.Trim(),
            AksiyonTarihi = DateTime.Now
        });

        context.SaveChanges();

        _denetimService.KayitEkle(
            DenetimOlayTipi.DurumDegisikligi,
            "Zafiyet",
            zafiyetId,
            $"{mevcut.CveKodu} durumu '{eskiDurum}' -> '{yeniDurum}' olarak güncellendi.");
    }

    public void ZafiyetAksiyonNotuEkle(int zafiyetId, AksiyonTipi tip, int? sorumluId, string notlar)
    {
        if (string.IsNullOrWhiteSpace(notlar))
            throw new DogrulamaException("Aksiyon notu boş bırakılamaz.");

        using var context = _contextFactory.Olustur();
        var mevcut = context.Zafiyetler.Find(zafiyetId)
            ?? throw new KayitBulunamadiException("Zafiyet", zafiyetId);

        context.AksiyonKayitlari.Add(new AksiyonKaydi
        {
            ZafiyetId = zafiyetId,
            SorumluId = sorumluId ?? mevcut.SorumluId,
            AksiyonTipi = tip,
            Notlar = notlar.Trim(),
            AksiyonTarihi = DateTime.Now
        });

        context.SaveChanges();
    }

    public void ZafiyetSil(int id)
    {
        using var context = _contextFactory.Olustur();
        var mevcut = context.Zafiyetler.Find(id)
            ?? throw new KayitBulunamadiException("Zafiyet", id);

        string cve = mevcut.CveKodu;
        var repo = new GenericRepository<Zafiyet>(context);
        repo.Sil(id);
        repo.Kaydet();

        _denetimService.KayitEkle(
            DenetimOlayTipi.Silme,
            "Zafiyet",
            id,
            $"Zafiyet kaydı silindi: {cve}");
    }

    public List<AksiyonKaydi> ZafiyetAksiyonlariniGetir(int zafiyetId)
    {
        using var context = _contextFactory.Olustur();
        return context.AksiyonKayitlari
            .Include(a => a.Sorumlu)
            .AsNoTracking()
            .Where(a => a.ZafiyetId == zafiyetId)
            .OrderByDescending(a => a.AksiyonTarihi)
            .ToList();
    }

    public DashboardOzetDto DashboardOzetiGetir()
    {
        using var context = _contextFactory.Olustur();
        var varliklar = context.SiberVarliklar.Include(v => v.Zafiyetler).AsNoTracking().ToList();
        var zafiyetler = varliklar.SelectMany(v => v.Zafiyetler).ToList();
        var acikZafiyetler = zafiyetler
            .Where(z => z.Durum != ZafiyetDurumu.Cozuldu && z.Durum != ZafiyetDurumu.RiskKabulEdildi)
            .ToList();
        int cozulmusSayisi = zafiyetler.Count(z => z.Durum == ZafiyetDurumu.Cozuldu);

        var seviyeDagilimi = new Dictionary<KritiklikSeviyesi, int>
        {
            [KritiklikSeviyesi.Kritik] = acikZafiyetler.Count(z => z.HesaplananSeviye == KritiklikSeviyesi.Kritik),
            [KritiklikSeviyesi.Yuksek] = acikZafiyetler.Count(z => z.HesaplananSeviye == KritiklikSeviyesi.Yuksek),
            [KritiklikSeviyesi.Orta] = acikZafiyetler.Count(z => z.HesaplananSeviye == KritiklikSeviyesi.Orta),
            [KritiklikSeviyesi.Dusuk] = acikZafiyetler.Count(z => z.HesaplananSeviye == KritiklikSeviyesi.Dusuk)
        };

        var durumDagilimi = Enum.GetValues<ZafiyetDurumu>()
            .ToDictionary(d => d, d => zafiyetler.Count(z => z.Durum == d));

        var kategoriDagilimi = Enum.GetValues<ZafiyetKategorisi>()
            .ToDictionary(k => k, k => acikZafiyetler.Count(z => z.Kategori == k));

        var riskListesi = varliklar.Select(v =>
        {
            var aciklar = v.Zafiyetler
                .Where(z => z.Durum != ZafiyetDurumu.Cozuldu && z.Durum != ZafiyetDurumu.RiskKabulEdildi)
                .ToList();
            double carpan = v.RiskCarpaniHesapla(); // Polimorfik çağrı
            double skor = _riskStratejisi.VarlikRiskSkoruHesapla(v, aciklar); // Strategy Pattern çağrısı

            return new VarlikRiskOzetDto
            {
                VarlikId = v.Id,
                VarlikAdi = v.Ad,
                VarlikTipi = v.VarlikTipiAdi,
                IpAdresi = v.IpAdresi,
                AcikZafiyetSayisi = aciklar.Count,
                SlaIhlalSayisi = aciklar.Count(z => z.SlaIhlaliVarMi),
                RiskCarpani = carpan,
                ToplamRiskSkoru = skor
            };
        })
        .OrderByDescending(x => x.ToplamRiskSkoru)
        .ToList();

        double cozumOrani = zafiyetler.Count > 0
            ? Math.Round(cozulmusSayisi * 100.0 / zafiyetler.Count, 1)
            : 100.0;

        return new DashboardOzetDto
        {
            ToplamVarlikSayisi = varliklar.Count,
            ToplamZafiyetSayisi = zafiyetler.Count,
            AcikZafiyetSayisi = acikZafiyetler.Count,
            CozulmusZafiyetSayisi = cozulmusSayisi,
            KritikAcikZafiyetSayisi = seviyeDagilimi[KritiklikSeviyesi.Kritik],
            SlaIhlalSayisi = acikZafiyetler.Count(z => z.SlaIhlaliVarMi),
            OrtalamaCvss = acikZafiyetler.Count > 0 ? Math.Round(acikZafiyetler.Average(z => z.CvssSkoru), 2) : 0.0,
            CozumOraniYuzde = cozumOrani,
            AktifRiskStratejisi = _riskStratejisi.StratejiAdi,
            SeviyeDagilimi = seviyeDagilimi,
            DurumDagilimi = durumDagilimi,
            KategoriDagilimi = kategoriDagilimi,
            EnRiskliVarliklar = riskListesi
        };
    }
}
