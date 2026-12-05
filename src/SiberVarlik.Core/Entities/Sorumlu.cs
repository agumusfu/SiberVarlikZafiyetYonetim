using SiberVarlik.Core.Exceptions;

namespace SiberVarlik.Core.Entities;

public class Sorumlu : BaseEntity
{
    private string _adSoyad = string.Empty;
    private string _eposta = string.Empty;

    public string AdSoyad
    {
        get => _adSoyad;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaException("Sorumlu ad soyad bilgisi boş olamaz.");
            _adSoyad = value.Trim();
        }
    }

    public string Eposta
    {
        get => _eposta;
        set
        {
            if (string.IsNullOrWhiteSpace(value) || !value.Contains('@'))
                throw new DogrulamaException("Geçerli bir e-posta adresi giriniz.");
            _eposta = value.Trim();
        }
    }

    public string Departman { get; set; } = "Siber Güvenlik Operasyon Merkezi (SOC)";
    public string Unvan { get; set; } = "Güvenlik Analisti";

    public List<Zafiyet> AtananZafiyetler { get; set; } = new();
    public List<AksiyonKaydi> Aksiyonlar { get; set; } = new();

    public override string ToString() => $"{AdSoyad} ({Unvan})";
}
