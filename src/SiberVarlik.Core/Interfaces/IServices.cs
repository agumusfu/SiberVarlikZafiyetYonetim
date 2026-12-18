using SiberVarlik.Core.DTOs;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;

namespace SiberVarlik.Core.Interfaces;

public interface IVarlikService
{
    List<Entities.SiberVarlik> TumVarliklariGetir();
    Entities.SiberVarlik VarlikGetir(int id);
    void VarlikEkle(Entities.SiberVarlik varlik);
    void VarlikGuncelle(Entities.SiberVarlik varlik);
    void VarlikSil(int id);
    double VarlikToplamRiskSkoruHesapla(int varlikId);
    Task<SaglikKontrolSonucDto> VarlikSaglikKontroluYapAsync(int varlikId, int timeoutMs = 1500);
}

public interface IZafiyetService
{
    IRiskHesaplamaStratejisi AktifStrateji { get; }
    void RiskStratejisiDegistir(IRiskHesaplamaStratejisi yeniStrateji);
    List<Zafiyet> TumZafiyetleriGetir();
    Zafiyet ZafiyetGetir(int id);
    void ZafiyetEkle(Zafiyet zafiyet, string? ilkNot = null);
    void ZafiyetGuncelle(Zafiyet zafiyet, string? aksiyonNotu = null);
    void ZafiyetDurumGuncelle(int zafiyetId, ZafiyetDurumu yeniDurum, int? sorumluId, string notlar);
    void ZafiyetAksiyonNotuEkle(int zafiyetId, AksiyonTipi tip, int? sorumluId, string notlar);
    void ZafiyetSil(int id);
    List<AksiyonKaydi> ZafiyetAksiyonlariniGetir(int zafiyetId);
    DashboardOzetDto DashboardOzetiGetir();
}

public interface ISorumluService
{
    List<Sorumlu> TumSorumlulariGetir();
    List<SorumluOzetDto> SorumluOzetleriniGetir();
    Sorumlu SorumluGetir(int id);
    void SorumluEkle(Sorumlu sorumlu);
    void SorumluGuncelle(Sorumlu sorumlu);
    void SorumluSil(int id);
}

public interface IDenetimService
{
    void KayitEkle(DenetimOlayTipi olayTipi, string hedefVarlik, int? hedefId, string aciklama);
    List<DenetimKaydi> SonKayitlariGetir(int adet = 200);
}

public interface IYapayZekaServisi
{
    bool BulutApiAktifMi { get; }
    string AktifSaglayici { get; }
    string AktifModel { get; }
    string AktifModAdi { get; }
    string? SonApiHatasi { get; }
    void YapilandirmayiYenile();
    Task<(bool Basarili, string Mesaj)> BaglantiyiTestEtAsync();
    Task<List<string>> YerelOllamaModelleriniGetirAsync();
    Task<List<string>> CanliGeminiModelleriniGetirAsync(string? testApiKey = null);
    Task<string> ZafiyetCozumOnerisiUretAsync(Zafiyet zafiyet);
    Task<string> GuvenlikAsistaniSorAsync(string kullaniciSorusu, DashboardOzetDto ozet, List<Zafiyet> acikZafiyetler);
    Task<(ZafiyetKategorisi Kategori, double TahminiCvss, string Gerekce)> ZafiyetOtomatikAnalizEtAsync(string baslik, string aciklama);
}

public interface INvdIstihbaratServisi
{
    Task<NvdCveBilgiDto> CveSorgulaAsync(string cveKodu);
}

public interface IZafiyetIceAktarimServisi
{
    IceAktarimSonucDto DosyadanIceAktar(string dosyaYolu, int varsayilanVarlikId);
    void OrnekJsonSablonOlustur(string dosyaYolu);
    void OrnekCsvSablonOlustur(string dosyaYolu);
}

public interface IAgGuvenlikDenetciServisi
{
    Task<YuzeyTaramaSonucDto> GuvenlikYuzeyiTaraAsync(int varlikId, int timeoutMs = 900);
}
