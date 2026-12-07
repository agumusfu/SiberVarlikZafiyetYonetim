using System.Text.RegularExpressions;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;

namespace SiberVarlik.Core.Entities;

public class Zafiyet : BaseEntity
{
    private static readonly Regex CveFormatRegex = new(@"^(CVE|ZAF)-\d{4}-\d{3,7}$", RegexOptions.Compiled);

    private string _cveKodu = string.Empty;
    private string _baslik = string.Empty;
    private string _aciklama = string.Empty;
    private double _cvssSkoru;

    public string CveKodu
    {
        get => _cveKodu;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaException("CVE veya iç zafiyet kodu boş bırakılamaz (Örn: CVE-2026-1042 veya ZAF-2026-001).");

            string temiz = value.Trim().ToUpperInvariant();
            if (!CveFormatRegex.IsMatch(temiz))
                throw new DogrulamaException("Kod formatı geçersiz. Örnek formatlar: CVE-2026-1042 veya ZAF-2026-001.");

            _cveKodu = temiz;
        }
    }

    public string Baslik
    {
        get => _baslik;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaException("Zafiyet başlığı boş bırakılamaz.");

            string temiz = value.Trim();
            if (temiz.Length > 200)
                throw new DogrulamaException("Zafiyet başlığı en fazla 200 karakter olabilir.");
            if (temiz.Any(char.IsControl))
                throw new DogrulamaException("Zafiyet başlığı kontrol karakteri içeremez.");

            _baslik = temiz;
        }
    }

    public string Aciklama
    {
        get => _aciklama;
        set
        {
            string temiz = (value ?? string.Empty).Trim();
            if (temiz.Length > 2000)
                throw new DogrulamaException("Zafiyet açıklaması en fazla 2000 karakter olabilir.");
            _aciklama = temiz;
        }
    }

    public double CvssSkoru
    {
        get => _cvssSkoru;
        set
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0.0 || value > 10.0)
                throw new DogrulamaException("CVSS skoru 0.0 ile 10.0 arasında geçerli bir sayı olmalıdır.");
            _cvssSkoru = Math.Round(value, 1);
        }
    }

    public ZafiyetKategorisi Kategori { get; set; } = ZafiyetKategorisi.Diger;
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

    /// <summary>
    /// Kritiklik seviyesine göre hedeflenen kurumsal SLA çözüm son tarihi.
    /// </summary>
    public DateTime HedefCozumTarihi => TespitTarihi.AddDays(HesaplananSeviye switch
    {
        KritiklikSeviyesi.Kritik => 1,
        KritiklikSeviyesi.Yuksek => 3,
        KritiklikSeviyesi.Orta => 14,
        _ => 30
    });

    /// <summary>
    /// Zafiyet açık durumdaysa ve SLA süresi aşıldıysa true döner.
    /// </summary>
    public bool SlaIhlaliVarMi =>
        Durum != ZafiyetDurumu.Cozuldu &&
        Durum != ZafiyetDurumu.RiskKabulEdildi &&
        DateTime.Now > HedefCozumTarihi;

    public int AcikKalmaGunSayisi
    {
        get
        {
            DateTime bitis = CozumTarihi ?? DateTime.Now;
            return Math.Max(0, (int)Math.Floor((bitis - TespitTarihi).TotalDays));
        }
    }
}
