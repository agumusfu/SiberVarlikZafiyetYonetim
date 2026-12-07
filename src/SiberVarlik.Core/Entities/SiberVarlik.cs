using System.Net;
using System.Net.Sockets;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;

namespace SiberVarlik.Core.Entities;

/// <summary>
/// Sistemdeki tüm siber varlıkların soyut temel sınıfı.
/// Kalıtım (Inheritance), Kapsülleme (Encapsulation) ve Çok Biçimlilik (Polymorphism) içerir.
/// </summary>
public abstract class SiberVarlik : BaseEntity
{
    private string _ad = string.Empty;
    private string _ipAdresi = string.Empty;
    private string _lokasyon = "Merkez Veri Merkezi";

    public string Ad
    {
        get => _ad;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaException("Varlık adı boş bırakılamaz.");

            string temiz = value.Trim();
            if (temiz.Length > 150)
                throw new DogrulamaException("Varlık adı en fazla 150 karakter olabilir.");
            if (temiz.Any(char.IsControl))
                throw new DogrulamaException("Varlık adı kontrol karakteri içeremez.");

            _ad = temiz;
        }
    }

    public string IpAdresi
    {
        get => _ipAdresi;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaException("IP adresi boş bırakılamaz.");

            string temiz = value.Trim();
            // IPAddress.TryParse tek tamsayıyı ("12345") IPv4 kabul edebildiği için noktalı IPv4 veya IPv6 zorunlu tutulur.
            bool gecerliFormat = IPAddress.TryParse(temiz, out var parsed) &&
                ((parsed.AddressFamily == AddressFamily.InterNetwork && temiz.Count(c => c == '.') == 3 && parsed.ToString() == temiz)
                 || parsed.AddressFamily == AddressFamily.InterNetworkV6);

            if (!gecerliFormat)
                throw new DogrulamaException($"Geçerli bir IPv4 veya IPv6 adresi giriniz (Girilen: '{value}').");

            _ipAdresi = temiz;
        }
    }

    public string Lokasyon
    {
        get => _lokasyon;
        set
        {
            string temiz = (value ?? string.Empty).Trim();
            if (temiz.Length > 150)
                throw new DogrulamaException("Lokasyon bilgisi en fazla 150 karakter olabilir.");
            _lokasyon = string.IsNullOrEmpty(temiz) ? "Belirtilmedi" : temiz;
        }
    }

    public KritiklikSeviyesi Kritiklik { get; set; } = KritiklikSeviyesi.Orta;
    public VarlikDurumu Durum { get; set; } = VarlikDurumu.Aktif;

    public List<Zafiyet> Zafiyetler { get; set; } = new();

    /// <summary>
    /// Alt sınıfların kendi tür adını döndürmesi için soyut özellik.
    /// </summary>
    public abstract string VarlikTipiAdi { get; }

    /// <summary>
    /// Polimorfik risk çarpanı hesaplama metodu. Her varlık tipi kendi teknik özelliklerine göre risk çarpanını hesaplar.
    /// </summary>
    public abstract double RiskCarpaniHesapla();

    /// <summary>
    /// Erişilebilirlik kontrolünde kullanılacak varsayılan TCP port numarasını döndürür.
    /// </summary>
    public abstract int VarsayilanTaramaPortuGetir();

    /// <summary>
    /// Varlığın teknik özet bilgisini döndürür; alt sınıflar tarafından ezilebilir (override).
    /// </summary>
    public virtual string TeknikOzetGetir()
    {
        return $"{VarlikTipiAdi} | {Ad} ({IpAdresi}) - Kritiklik: {Kritiklik}";
    }

    protected double KritiklikBazCarpani() => Kritiklik switch
    {
        KritiklikSeviyesi.Dusuk => 0.8,
        KritiklikSeviyesi.Orta => 1.0,
        KritiklikSeviyesi.Yuksek => 1.3,
        KritiklikSeviyesi.Kritik => 1.6,
        _ => 1.0
    };
}

public class SunucuVarlik : SiberVarlik
{
    private int _acikPortSayisi;
    private string _isletimSistemi = "Ubuntu Server 24.04 LTS";

    public string IsletimSistemi
    {
        get => _isletimSistemi;
        set
        {
            string temiz = (value ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(temiz))
                throw new DogrulamaException("İşletim sistemi bilgisi boş bırakılamaz.");
            if (temiz.Length > 120)
                throw new DogrulamaException("İşletim sistemi adı en fazla 120 karakter olabilir.");
            _isletimSistemi = temiz;
        }
    }

    public int AcikPortSayisi
    {
        get => _acikPortSayisi;
        set
        {
            if (value < 0 || value > 65535)
                throw new DogrulamaException("Açık port sayısı 0 ile 65535 arasında olmalıdır.");
            _acikPortSayisi = value;
        }
    }

    public override string VarlikTipiAdi => "Sunucu";

    public override double RiskCarpaniHesapla()
    {
        double portEtkisi = Math.Min(AcikPortSayisi * 0.03, 0.6);
        return Math.Round(KritiklikBazCarpani() + portEtkisi, 2);
    }

    public override int VarsayilanTaramaPortuGetir() =>
        IsletimSistemi.Contains("Windows", StringComparison.OrdinalIgnoreCase) ? 3389 : 22;

    public override string TeknikOzetGetir()
    {
        return $"{base.TeknikOzetGetir()} | OS: {IsletimSistemi}, Açık Port: {AcikPortSayisi}";
    }
}

public class AgCihaziVarlik : SiberVarlik
{
    private string _firmwareSurumu = "v1.0.0";

    public string FirmwareSurumu
    {
        get => _firmwareSurumu;
        set
        {
            string temiz = (value ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(temiz))
                throw new DogrulamaException("Firmware sürümü boş bırakılamaz.");
            if (temiz.Length > 80)
                throw new DogrulamaException("Firmware sürümü en fazla 80 karakter olabilir.");
            _firmwareSurumu = temiz;
        }
    }

    public bool InternetErisimiVarMi { get; set; }

    public override string VarlikTipiAdi => "Ağ Cihazı";

    public override double RiskCarpaniHesapla()
    {
        double internetEtkisi = InternetErisimiVarMi ? 0.5 : 0.1;
        return Math.Round(KritiklikBazCarpani() + internetEtkisi, 2);
    }

    public override int VarsayilanTaramaPortuGetir() => 443;

    public override string TeknikOzetGetir()
    {
        string erisim = InternetErisimiVarMi ? "İnternete Açık" : "İç Ağ";
        return $"{base.TeknikOzetGetir()} | Firmware: {FirmwareSurumu}, {erisim}";
    }
}

public class WebUygulamaVarlik : SiberVarlik
{
    private string _url = "https://uygulama.kurum.local";
    private string _kimlikDogrulamaTipi = "OAuth2 / JWT";

    public string Url
    {
        get => _url;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaException("Web uygulaması URL adresi boş bırakılamaz.");

            string temiz = value.Trim();
            if (!Uri.TryCreate(temiz, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new DogrulamaException("URL yalnızca geçerli 'http://' veya 'https://' şeması ile başlamalıdır.");
            }

            if (temiz.Length > 300)
                throw new DogrulamaException("URL en fazla 300 karakter olabilir.");

            _url = temiz;
        }
    }

    public string KimlikDogrulamaTipi
    {
        get => _kimlikDogrulamaTipi;
        set
        {
            string temiz = (value ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(temiz))
                throw new DogrulamaException("Kimlik doğrulama tipi boş bırakılamaz.");
            _kimlikDogrulamaTipi = temiz;
        }
    }

    public override string VarlikTipiAdi => "Web Uygulaması";

    public override double RiskCarpaniHesapla()
    {
        double authEtkisi = KimlikDogrulamaTipi.Contains("Yok", StringComparison.OrdinalIgnoreCase) ? 0.7 : 0.25;
        double httpEtkisi = Url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? 0.2 : 0.0;
        return Math.Round(KritiklikBazCarpani() + authEtkisi + httpEtkisi, 2);
    }

    public override int VarsayilanTaramaPortuGetir()
    {
        if (Uri.TryCreate(Url, UriKind.Absolute, out var uri))
            return uri.Port;
        return 443;
    }

    public override string TeknikOzetGetir()
    {
        return $"{base.TeknikOzetGetir()} | URL: {Url}, Auth: {KimlikDogrulamaTipi}";
    }
}

public class VeritabaniVarlik : SiberVarlik
{
    private string _veritabaniMotoru = "PostgreSQL 16";
    private int _port = 5432;

    public string VeritabaniMotoru
    {
        get => _veritabaniMotoru;
        set
        {
            string temiz = (value ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(temiz))
                throw new DogrulamaException("Veritabanı motoru boş bırakılamaz.");
            if (temiz.Length > 100)
                throw new DogrulamaException("Veritabanı motoru adı en fazla 100 karakter olabilir.");
            _veritabaniMotoru = temiz;
        }
    }

    public int Port
    {
        get => _port;
        set
        {
            if (value < 1 || value > 65535)
                throw new DogrulamaException("Veritabanı port numarası 1 ile 65535 arasında olmalıdır.");
            _port = value;
        }
    }

    public bool SifrelemeAktifMi { get; set; } = true;

    public override string VarlikTipiAdi => "Veritabanı";

    public override double RiskCarpaniHesapla()
    {
        double sifrelemeEtkisi = SifrelemeAktifMi ? 0.15 : 0.55;
        return Math.Round(KritiklikBazCarpani() + sifrelemeEtkisi, 2);
    }

    public override int VarsayilanTaramaPortuGetir() => Port;

    public override string TeknikOzetGetir()
    {
        string sifreleme = SifrelemeAktifMi ? "TDE/TLS Şifreli" : "Şifreleme Kapalı";
        return $"{base.TeknikOzetGetir()} | Motor: {VeritabaniMotoru} (Port: {Port}), {sifreleme}";
    }
}
