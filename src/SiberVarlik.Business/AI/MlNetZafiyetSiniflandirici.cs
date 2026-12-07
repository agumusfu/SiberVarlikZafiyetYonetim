using Microsoft.ML;
using Microsoft.ML.Data;
using SiberVarlik.Core.Enums;

namespace SiberVarlik.Business.AI;

/// <summary>
/// Sıfır API anahtarı ve sıfır kurulumla anında çalışan yerel ML.NET (Microsoft.ML)
/// çok sınıflı metin sınıflandırma (SdcaMaximumEntropy) ve CVSS skor tahmin (Sdca Regression) motoru.
/// </summary>
public class MlNetZafiyetSiniflandirici
{
    private static readonly Lazy<MlNetZafiyetSiniflandirici> _ornek = new(() => new MlNetZafiyetSiniflandirici());
    public static MlNetZafiyetSiniflandirici Ornek => _ornek.Value;

    private readonly object _kilit = new();
    private readonly PredictionEngine<ZafiyetEgitimSatiri, KategoriTahmini> _kategoriMotoru;
    private readonly PredictionEngine<ZafiyetEgitimSatiri, CvssTahmini> _cvssMotoru;

    private MlNetZafiyetSiniflandirici()
    {
        var mlContext = new MLContext(seed: 42);
        var egitimVerisi = mlContext.Data.LoadFromEnumerable(EgitimVeriSetiOlustur());

        var kategoriPipeline = mlContext.Transforms.Conversion.MapValueToKey(
                outputColumnName: "Label",
                inputColumnName: nameof(ZafiyetEgitimSatiri.Kategori))
            .Append(mlContext.Transforms.Text.FeaturizeText(
                outputColumnName: "Features",
                inputColumnName: nameof(ZafiyetEgitimSatiri.Metin)))
            .Append(mlContext.MulticlassClassification.Trainers.SdcaMaximumEntropy("Label", "Features"))
            .Append(mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

        var kategoriModeli = kategoriPipeline.Fit(egitimVerisi);
        _kategoriMotoru = mlContext.Model.CreatePredictionEngine<ZafiyetEgitimSatiri, KategoriTahmini>(kategoriModeli);

        var cvssPipeline = mlContext.Transforms.Text.FeaturizeText(
                outputColumnName: "Features",
                inputColumnName: nameof(ZafiyetEgitimSatiri.Metin))
            .Append(mlContext.Regression.Trainers.Sdca(
                labelColumnName: nameof(ZafiyetEgitimSatiri.Cvss),
                featureColumnName: "Features"));

        var cvssModeli = cvssPipeline.Fit(egitimVerisi);
        _cvssMotoru = mlContext.Model.CreatePredictionEngine<ZafiyetEgitimSatiri, CvssTahmini>(cvssModeli);
    }

    public (ZafiyetKategorisi Kategori, float GuvenYuzdesi, double TahminiCvss, string Gerekce) TahminEt(string baslik, string aciklama)
    {
        string metin = $"{baslik} {aciklama}".Trim();
        if (string.IsNullOrWhiteSpace(metin))
            return (ZafiyetKategorisi.Diger, 0f, 5.0, "Analiz için yeterli metin girilmedi.");

        KategoriTahmini katSonuc;
        CvssTahmini cvssSonuc;

        lock (_kilit)
        {
            var girdi = new ZafiyetEgitimSatiri { Metin = metin };
            katSonuc = _kategoriMotoru.Predict(girdi);
            cvssSonuc = _cvssMotoru.Predict(girdi);
        }

        ZafiyetKategorisi kategori = Enum.TryParse<ZafiyetKategorisi>(katSonuc.TahminEdilenKategori, out var parsed)
            ? parsed
            : ZafiyetKategorisi.Diger;

        float maksOlasilik = katSonuc.Olasiliklar is { Length: > 0 } ? katSonuc.Olasiliklar.Max() : 0.5f;
        float guvenYuzde = MathF.Round(maksOlasilik * 100f, 1);
        double cvss = Math.Round(Math.Clamp((double)cvssSonuc.TahminiCvss, 1.0, 9.8), 1);

        string gerekce = $"ML.NET (SdcaMaximumEntropy + Sdca) modeli %{guvenYuzde:0.0} güvenle '{kategori}' sınıfını ve CVSS {cvss:0.0} skorunu tahmin etti.";
        return (kategori, guvenYuzde, cvss, gerekce);
    }

    private static List<ZafiyetEgitimSatiri> EgitimVeriSetiOlustur() =>
    [
        // WebUygulama
        new("SQL enjeksiyonu sql injection parametrik sorgu eksikligi veritabani sizintisi web raporu", nameof(ZafiyetKategorisi.WebUygulama), 8.6f),
        new("Cross-site scripting XSS yansiyan sakli script enjeksiyonu html encode eksik", nameof(ZafiyetKategorisi.WebUygulama), 7.2f),
        new("CSRF siteler arasi istek sahteciligi anti forgery token yok web formu", nameof(ZafiyetKategorisi.WebUygulama), 6.8f),
        new("SSRF sunucu tarafli istek sahteciligi web api url yonlendirme acigi", nameof(ZafiyetKategorisi.WebUygulama), 8.4f),
        new("Dosya yukleme zafiyeti web shell zararli dosya kontrolu eksik portal", nameof(ZafiyetKategorisi.WebUygulama), 9.1f),
        new("IDOR dogrudan nesne referansi baska kullanici verisine erisim web api", nameof(ZafiyetKategorisi.WebUygulama), 7.5f),

        // IsletimSistemi
        new("OpenSSH uzaktan kod calistirma RCE bellek tasmasi buffer overflow linux sunucu", nameof(ZafiyetKategorisi.IsletimSistemi), 9.8f),
        new("Linux cekirdek kernel yetki yukseltme local privilege escalation ubuntu", nameof(ZafiyetKategorisi.IsletimSistemi), 8.4f),
        new("Windows Server SMB uzaktan kod yurutme kritik yama eksikligi", nameof(ZafiyetKategorisi.IsletimSistemi), 9.6f),
        new("RDP uzak masaustu servisi bellek bozulmasi exploit riski windows", nameof(ZafiyetKategorisi.IsletimSistemi), 9.2f),
        new("Sudo yerel hak yukseltme isletim sistemi paket guncellemesi gerekli", nameof(ZafiyetKategorisi.IsletimSistemi), 7.8f),

        // Ag
        new("SSL VPN web portal yetki yukseltme guvenlik duvari firewall firmware acigi", nameof(ZafiyetKategorisi.Ag), 9.1f),
        new("Router switch SNMP varsayilan topluluk dizesi ag cihazi erisimi", nameof(ZafiyetKategorisi.Ag), 7.4f),
        new("DDoS hizmet reddi syn flood firewall kurali eksik dmz dis hat", nameof(ZafiyetKategorisi.Ag), 7.5f),
        new("Gereksiz acik port telnet ftp sifresiz ag servisi erisilebilir", nameof(ZafiyetKategorisi.Ag), 6.9f),
        new("FortiOS Cisco ASA firmware guvenlik acigi uzaktan erisim ag cihazi", nameof(ZafiyetKategorisi.Ag), 9.3f),

        // Veritabani
        new("Veritabani sifrelemesiz disk depolama TDE kapali mssql postgres yetkisiz erisim", nameof(ZafiyetKategorisi.Veritabani), 7.8f),
        new("PostgreSQL rol yetki yukseltme asiri yetkili servis hesabi veritabani", nameof(ZafiyetKategorisi.Veritabani), 8.0f),
        new("Oracle TNS dinleyici zafiyeti veritabani port 1521 erisim kisitlamasi yok", nameof(ZafiyetKategorisi.Veritabani), 8.8f),
        new("MongoDB Redis kimlik dogrulamasiz veritabani erisimi acik port", nameof(ZafiyetKategorisi.Veritabani), 9.0f),
        new("MySQL eski surum bellek sizintisi veritabani sunucusu yama bekliyor", nameof(ZafiyetKategorisi.Veritabani), 7.2f),

        // KimlikDogrulama
        new("Oturum dogrulama atlatma authentication bypass JWT imza kontrolu eksik", nameof(ZafiyetKategorisi.KimlikDogrulama), 9.0f),
        new("MFA cok faktorlu kimlik dogrulama eksik kaba kuvvet brute force parola", nameof(ZafiyetKategorisi.KimlikDogrulama), 7.6f),
        new("Zayif parola politikasi varsayilan admin sifresi degistirilmemis", nameof(ZafiyetKategorisi.KimlikDogrulama), 8.1f),
        new("OAuth2 oturum belirteci token suresi dolmuyor yetki kontrolu zayif", nameof(ZafiyetKategorisi.KimlikDogrulama), 7.4f),
        new("Active Directory Kerberos bilet sahteciligi hesap ele gecirme", nameof(ZafiyetKategorisi.KimlikDogrulama), 8.9f),

        // Kriptografi
        new("Zayif TLS 1.0 TLS 1.1 SSL sifreleme paketi etkin eski protokol", nameof(ZafiyetKategorisi.Kriptografi), 5.9f),
        new("Suresi dolmus SSL sertifikasi self signed guvenilmeyen sertifika https", nameof(ZafiyetKategorisi.Kriptografi), 5.3f),
        new("MD5 SHA1 zayif ozet algoritmasi parola karma kriptografi hatasi", nameof(ZafiyetKategorisi.Kriptografi), 6.5f),
        new("Hardcoded sabit sifreleme anahtari kaynak kodda gizli anahtar", nameof(ZafiyetKategorisi.Kriptografi), 7.9f),

        // Yapilandirma
        new("PostgreSQL istemci baglantilarinda zorunlu sslmode yapilandirma eksikligi", nameof(ZafiyetKategorisi.Yapilandirma), 4.8f),
        new("Dizin listeleme directory listing acik hata ayiklama debug modu uretimde", nameof(ZafiyetKategorisi.Yapilandirma), 5.3f),
        new("CORS asiri genis izin yildiz origin guvenlik basliklari HSTS CSP eksik", nameof(ZafiyetKategorisi.Yapilandirma), 5.1f),
        new("Gereksiz servis ve varsayilan ornek dosyalar sunucuda birakilmis", nameof(ZafiyetKategorisi.Yapilandirma), 4.3f),

        // Diger
        new("Ucuncu parti kutuphane lisans ve envanter uyumsuzlugu dusuk etki", nameof(ZafiyetKategorisi.Diger), 3.7f),
        new("Log saklama suresi eksikligi denetim kaydi izleme iyilestirmesi", nameof(ZafiyetKategorisi.Diger), 4.0f)
    ];

    private sealed class ZafiyetEgitimSatiri
    {
        public ZafiyetEgitimSatiri() { }

        public ZafiyetEgitimSatiri(string metin, string kategori, float cvss)
        {
            Metin = metin;
            Kategori = kategori;
            Cvss = cvss;
        }

        public string Metin { get; set; } = string.Empty;
        public string Kategori { get; set; } = string.Empty;
        public float Cvss { get; set; }
    }

    private sealed class KategoriTahmini
    {
        [ColumnName("PredictedLabel")]
        public string TahminEdilenKategori { get; set; } = string.Empty;

        [ColumnName("Score")]
        public float[]? Olasiliklar { get; set; }
    }

    private sealed class CvssTahmini
    {
        [ColumnName("Score")]
        public float TahminiCvss { get; set; }
    }
}
