using System.Net.Mail;
using SiberVarlik.Core.Exceptions;

namespace SiberVarlik.Core.Entities;

public class Sorumlu : BaseEntity
{
    private string _adSoyad = string.Empty;
    private string _eposta = string.Empty;
    private string _departman = "Siber Güvenlik Operasyon Merkezi (SOC)";
    private string _unvan = "Güvenlik Analisti";

    public string AdSoyad
    {
        get => _adSoyad;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaException("Sorumlu ad soyad bilgisi boş olamaz.");

            string temiz = value.Trim();
            if (temiz.Length > 120)
                throw new DogrulamaException("Ad soyad en fazla 120 karakter olabilir.");
            if (temiz.Any(char.IsControl))
                throw new DogrulamaException("Ad soyad kontrol karakteri içeremez.");

            _adSoyad = temiz;
        }
    }

    public string Eposta
    {
        get => _eposta;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaException("E-posta adresi boş bırakılamaz.");

            string temiz = value.Trim();
            if (temiz.Length > 150)
                throw new DogrulamaException("E-posta adresi en fazla 150 karakter olabilir.");

            try
            {
                var mail = new MailAddress(temiz);
                if (!string.Equals(mail.Address, temiz, StringComparison.OrdinalIgnoreCase) || !temiz.Contains('.'))
                    throw new DogrulamaException("Geçerli bir e-posta adresi giriniz.");
            }
            catch (FormatException)
            {
                throw new DogrulamaException("Geçerli bir e-posta adresi giriniz.");
            }

            _eposta = temiz.ToLowerInvariant();
        }
    }

    public string Departman
    {
        get => _departman;
        set
        {
            string temiz = (value ?? string.Empty).Trim();
            _departman = string.IsNullOrEmpty(temiz) ? "Siber Güvenlik" : temiz[..Math.Min(temiz.Length, 120)];
        }
    }

    public string Unvan
    {
        get => _unvan;
        set
        {
            string temiz = (value ?? string.Empty).Trim();
            _unvan = string.IsNullOrEmpty(temiz) ? "Güvenlik Analisti" : temiz[..Math.Min(temiz.Length, 100)];
        }
    }

    public bool AktifMi { get; set; } = true;

    public List<Zafiyet> AtananZafiyetler { get; set; } = new();
    public List<AksiyonKaydi> Aksiyonlar { get; set; } = new();

    public override string ToString() => $"{AdSoyad} ({Unvan})";
}
