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
}

public interface IZafiyetService
{
    List<Zafiyet> TumZafiyetleriGetir();
    Zafiyet ZafiyetGetir(int id);
    void ZafiyetEkle(Zafiyet zafiyet, string? ilkNot = null);
    void ZafiyetGuncelle(Zafiyet zafiyet, string? aksiyonNotu = null);
    void ZafiyetDurumGuncelle(int zafiyetId, ZafiyetDurumu yeniDurum, int? sorumluId, string notlar);
    void ZafiyetSil(int id);
    List<AksiyonKaydi> ZafiyetAksiyonlariniGetir(int zafiyetId);
    DashboardOzetDto DashboardOzetiGetir();
}

public interface ISorumluService
{
    List<Sorumlu> TumSorumlulariGetir();
    void SorumluEkle(Sorumlu sorumlu);
    void SorumluSil(int id);
}

public interface IYapayZekaServisi
{
    bool BulutApiAktifMi { get; }
    string AktifModAdi { get; }
    Task<string> ZafiyetCozumOnerisiUretAsync(Zafiyet zafiyet);
    Task<string> GuvenlikAsistaniSorAsync(string kullaniciSorusu, DashboardOzetDto ozet, List<Zafiyet> acikZafiyetler);
}
