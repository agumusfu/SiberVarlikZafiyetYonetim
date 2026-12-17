using System.Text.Json;
using System.Text.RegularExpressions;
using SiberVarlik.Core.DTOs;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;
using SiberVarlik.Core.Interfaces;

namespace SiberVarlik.Business.Services;

/// <summary>
/// Resmi NIST NVD 2.0 (National Vulnerability Database) REST API üzerinden
/// anahtarsız ve canlı CVE istihbaratı (CVSS, CWE, açıklama, yayın tarihi) çeker.
/// </summary>
public class NvdCveIstihbaratService : INvdIstihbaratServisi
{
    private static readonly Regex StrictNvdCveRegex = new(@"^CVE-\d{4}-\d{4,7}$", RegexOptions.Compiled);

    private readonly HttpClient _httpClient;
    private readonly IDenetimService? _denetimService;

    public NvdCveIstihbaratService(HttpClient? httpClient = null, IDenetimService? denetimService = null)
    {
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        _denetimService = denetimService;
    }

    public async Task<NvdCveBilgiDto> CveSorgulaAsync(string cveKodu)
    {
        if (string.IsNullOrWhiteSpace(cveKodu))
            throw new DogrulamaException("Sorgulanacak CVE kodu boş olamaz (Örn: CVE-2024-6387).");

        string temizCve = cveKodu.Trim().ToUpperInvariant();
        if (!StrictNvdCveRegex.IsMatch(temizCve))
            throw new DogrulamaException("NIST NVD sorgusu için standart CVE formatı giriniz (Örn: CVE-2024-6387 veya CVE-2021-44228).");

        string url = $"https://services.nvd.nist.gov/rest/json/cves/2.0?cveId={Uri.EscapeDataString(temizCve)}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd("SiberVarlikZafiyetYonetim/2.0");

        using var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new IsKuraliException($"NIST NVD servisi yanıt vermedi (HTTP {(int)response.StatusCode}).");

        string json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);

        if (!doc.RootElement.TryGetProperty("vulnerabilities", out var vulns) || vulns.GetArrayLength() == 0)
            throw new IsKuraliException($"NIST NVD veritabanında '{temizCve}' kodlu kayıt bulunamadı.");

        var cveEl = vulns[0].GetProperty("cve");

        string aciklama = AciklamaCikar(cveEl);
        string ozetBaslik = BaslikOlustur(temizCve, aciklama);
        var (cvssSkor, vektor) = CvssCikar(cveEl);
        string cwe = CweCikar(cveEl);
        DateTime yayinTarihi = cveEl.TryGetProperty("published", out var pub) && DateTime.TryParse(pub.GetString(), out var dt)
            ? dt
            : DateTime.Now;

        _denetimService?.KayitEkle(
            DenetimOlayTipi.NvdSorgusu,
            "NIST-NVD",
            null,
            $"{temizCve} canlı NVD istihbaratı çekildi (CVSS: {cvssSkor:0.0}, {cwe}).");

        return new NvdCveBilgiDto
        {
            CveKodu = temizCve,
            OzetBaslik = ozetBaslik,
            Aciklama = aciklama.Length > 1950 ? aciklama[..1950] : aciklama,
            CvssSkoru = Math.Clamp(Math.Round(cvssSkor, 1), 0.0, 10.0),
            CvssVektoru = vektor,
            CweKodu = cwe,
            OnerilenKategori = CweKategoriEsle(cwe, aciklama),
            YayinTarihi = yayinTarihi,
            KaynakUrl = $"https://nvd.nist.gov/vuln/detail/{temizCve}"
        };
    }

    private static string AciklamaCikar(JsonElement cveEl)
    {
        if (cveEl.TryGetProperty("descriptions", out var descs))
        {
            string? ilk = null;
            foreach (var d in descs.EnumerateArray())
            {
                string? val = d.TryGetProperty("value", out var v) ? v.GetString() : null;
                ilk ??= val;
                if (d.TryGetProperty("lang", out var l) && string.Equals(l.GetString(), "en", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(val))
                    return val.Trim();
            }
            if (!string.IsNullOrWhiteSpace(ilk))
                return ilk.Trim();
        }
        return "NIST NVD üzerinde açıklama bulunamadı.";
    }

    private static string BaslikOlustur(string cveKodu, string aciklama)
    {
        int nokta = aciklama.IndexOf('.');
        string ilkCumle = nokta > 15 && nokta < 150 ? aciklama[..nokta] : aciklama;
        string temiz = ilkCumle.Replace("\r", " ").Replace("\n", " ").Trim();
        if (temiz.Length > 155)
            temiz = temiz[..152] + "...";
        return string.IsNullOrWhiteSpace(temiz) ? $"{cveKodu} Güvenlik Zafiyeti" : temiz;
    }

    private static (double Skor, string Vektor) CvssCikar(JsonElement cveEl)
    {
        if (!cveEl.TryGetProperty("metrics", out var metrics))
            return (7.0, string.Empty);

        string[] oncelik = ["cvssMetricV31", "cvssMetricV40", "cvssMetricV30", "cvssMetricV2"];
        foreach (string anahtar in oncelik)
        {
            if (metrics.TryGetProperty(anahtar, out var arr) && arr.GetArrayLength() > 0)
            {
                var first = arr[0];
                if (first.TryGetProperty("cvssData", out var data))
                {
                    double skor = data.TryGetProperty("baseScore", out var bs) ? bs.GetDouble() : 7.0;
                    string vektor = data.TryGetProperty("vectorString", out var vs) ? vs.GetString() ?? string.Empty : string.Empty;
                    return (skor, vektor);
                }
            }
        }

        return (7.0, string.Empty);
    }

    private static string CweCikar(JsonElement cveEl)
    {
        if (cveEl.TryGetProperty("weaknesses", out var weaknesses))
        {
            foreach (var w in weaknesses.EnumerateArray())
            {
                if (w.TryGetProperty("description", out var ds))
                {
                    foreach (var d in ds.EnumerateArray())
                    {
                        string? val = d.TryGetProperty("value", out var v) ? v.GetString() : null;
                        if (!string.IsNullOrWhiteSpace(val) && val.StartsWith("CWE-", StringComparison.OrdinalIgnoreCase))
                            return val.Trim().ToUpperInvariant();
                    }
                }
            }
        }
        return "NVD-CWE-noinfo";
    }

    public static ZafiyetKategorisi CweKategoriEsle(string cwe, string aciklama)
    {
        string c = cwe.ToUpperInvariant();
        if (c is "CWE-89" or "CWE-79" or "CWE-352" or "CWE-918" or "CWE-434" or "CWE-22" or "CWE-601")
            return ZafiyetKategorisi.WebUygulama;
        if (c is "CWE-287" or "CWE-306" or "CWE-798" or "CWE-284" or "CWE-863" or "CWE-639")
            return ZafiyetKategorisi.KimlikDogrulama;
        if (c is "CWE-310" or "CWE-326" or "CWE-327" or "CWE-295" or "CWE-319")
            return ZafiyetKategorisi.Kriptografi;
        if (c is "CWE-119" or "CWE-120" or "CWE-125" or "CWE-416" or "CWE-787" or "CWE-362" or "CWE-78")
            return ZafiyetKategorisi.IsletimSistemi;
        if (c is "CWE-16" or "CWE-732" or "CWE-200")
            return ZafiyetKategorisi.Yapilandirma;

        string lower = aciklama.ToLowerInvariant();
        if (lower.Contains("sql") || lower.Contains("xss") || lower.Contains("http"))
            return ZafiyetKategorisi.WebUygulama;
        if (lower.Contains("ssh") || lower.Contains("kernel") || lower.Contains("memory"))
            return ZafiyetKategorisi.IsletimSistemi;
        if (lower.Contains("vpn") || lower.Contains("router") || lower.Contains("firewall"))
            return ZafiyetKategorisi.Ag;
        if (lower.Contains("database") || lower.Contains("postgres") || lower.Contains("mysql"))
            return ZafiyetKategorisi.Veritabani;

        return ZafiyetKategorisi.Diger;
    }
}
