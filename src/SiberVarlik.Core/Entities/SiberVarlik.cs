using System.Net;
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

    public string Ad
    {
        get => _ad;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaException("Varlık adı boş bırakılamaz.");
            _ad = value.Trim();
        }
    }

    public string IpAdresi
    {
        get => _ipAdresi;
        set
        {
            if (string.IsNullOrWhiteSpace(value) || !IPAddress.TryParse(value.Trim(), out _))
                throw new DogrulamaException($"Geçerli bir IP adresi giriniz (Girilen: '{value}').");
            _ipAdresi = value.Trim();
        }
    }

    public string Lokasyon { get; set; } = "Merkez Veri Merkezi";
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

    public string IsletimSistemi { get; set; } = "Ubuntu Server 24.04 LTS";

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

    public override string TeknikOzetGetir()
    {
        return $"{base.TeknikOzetGetir()} | OS: {IsletimSistemi}, Açık Port: {AcikPortSayisi}";
    }
}

public class AgCihaziVarlik : SiberVarlik
{
    public string FirmwareSurumu { get; set; } = "v1.0.0";
    public bool InternetErisimiVarMi { get; set; }

    public override string VarlikTipiAdi => "Ağ Cihazı";

    public override double RiskCarpaniHesapla()
    {
        double internetEtkisi = InternetErisimiVarMi ? 0.5 : 0.1;
        return Math.Round(KritiklikBazCarpani() + internetEtkisi, 2);
    }

    public override string TeknikOzetGetir()
    {
        string erisim = InternetErisimiVarMi ? "İnternete Açık" : "İç Ağ";
        return $"{base.TeknikOzetGetir()} | Firmware: {FirmwareSurumu}, {erisim}";
    }
}

public class WebUygulamaVarlik : SiberVarlik
{
    public string Url { get; set; } = "https://uygulama.kurum.local";
    public string KimlikDogrulamaTipi { get; set; } = "OAuth2 / JWT";

    public override string VarlikTipiAdi => "Web Uygulaması";

    public override double RiskCarpaniHesapla()
    {
        double authEtkisi = KimlikDogrulamaTipi.Contains("Yok", StringComparison.OrdinalIgnoreCase) ? 0.7 : 0.25;
        return Math.Round(KritiklikBazCarpani() + authEtkisi, 2);
    }

    public override string TeknikOzetGetir()
    {
        return $"{base.TeknikOzetGetir()} | URL: {Url}, Auth: {KimlikDogrulamaTipi}";
    }
}
