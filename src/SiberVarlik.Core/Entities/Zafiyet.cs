using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;

namespace SiberVarlik.Core.Entities;

public class Zafiyet : BaseEntity
{
    private string _cveKodu = string.Empty;
    private string _baslik = string.Empty;
    private double _cvssSkoru;

    public string CveKodu
    {
        get => _cveKodu;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaException("CVE kodu boş bırakılamaz (Örn: CVE-2026-1042).");
            _cveKodu = value.Trim().ToUpperInvariant();
        }
    }

    public string Baslik
    {
        get => _baslik;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaException("Zafiyet başlığı boş bırakılamaz.");
            _baslik = value.Trim();
        }
    }

    public string Aciklama { get; set; } = string.Empty;

    public double CvssSkoru
    {
        get => _cvssSkoru;
        set
        {
            if (value < 0.0 || value > 10.0)
                throw new DogrulamaException("CVSS skoru 0.0 ile 10.0 arasında olmalıdır.");
            _cvssSkoru = Math.Round(value, 1);
        }
    }

    public ZafiyetDurumu Durum { get; set; } = ZafiyetDurumu.Acik;
    public DateTime TespitTarihi { get; set; } = DateTime.Now;
    public DateTime? CozumTarihi { get; set; }

    public int SiberVarlikId { get; set; }
    public SiberVarlik? SiberVarlik { get; set; }

    public int? SorumluId { get; set; }
    public Sorumlu? Sorumlu { get; set; }

    public List<AksiyonKaydi> Aksiyonlar { get; set; } = new();

    /// <summary>
    /// CVSS skoruna göre otomatik hesaplanan kritiklik seviyesi.
    /// </summary>
    public KritiklikSeviyesi HesaplananSeviye => CvssSkoru switch
    {
        >= 9.0 => KritiklikSeviyesi.Kritik,
        >= 7.0 => KritiklikSeviyesi.Yuksek,
        >= 4.0 => KritiklikSeviyesi.Orta,
        _ => KritiklikSeviyesi.Dusuk
    };
}
