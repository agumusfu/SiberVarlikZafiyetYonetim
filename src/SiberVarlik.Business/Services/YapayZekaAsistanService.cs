using System.Text;
using System.Text.Json;
using SiberVarlik.Core.DTOs;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Interfaces;

namespace SiberVarlik.Business.Services;

/// <summary>
/// Google Gemini bulut API'si ile çalışan, API anahtarı tanımlı olmadığında ise
/// yerel akıllı analiz motoru (Fallback) ile kesintisiz hizmet veren Yapay Zeka servisi.
/// Güvenlik gereği API anahtarı asla kaynak kodda tutulmaz; ortam değişkeninden veya
/// .gitignore ile hariç tutulan appsettings.local.json dosyasından okunur.
/// </summary>
public class YapayZekaAsistanService : IYapayZekaServisi
{
    private readonly HttpClient _httpClient;
    private readonly string? _apiKey;
    private readonly string _model;

    public YapayZekaAsistanService(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
        (_apiKey, _model) = YapilandirmaYukle();
    }

    public bool BulutApiAktifMi => !string.IsNullOrWhiteSpace(_apiKey);

    public string AktifModAdi => BulutApiAktifMi
        ? $"Bulut Yapay Zeka ({_model})"
        : "Yerel Akıllı Analiz Modu (GEMINI_API_KEY tanımlanırsa Bulut API aktif olur)";

    public async Task<string> ZafiyetCozumOnerisiUretAsync(Zafiyet zafiyet)
    {
        string varlikBilgisi = zafiyet.SiberVarlik?.TeknikOzetGetir() ?? $"Varlık ID: {zafiyet.SiberVarlikId}";

        if (BulutApiAktifMi)
        {
            string prompt = $"""
                Sen bir kıdemli siber güvenlik ve zafiyet yönetimi uzmanısın. Aşağıdaki zafiyet için Türkçe, maddeli, uygulanabilir ve kısa bir teknik çözüm rehberi hazırla:
                - CVE Kodu: {zafiyet.CveKodu}
                - Başlık: {zafiyet.Baslik}
                - CVSS Skoru: {zafiyet.CvssSkoru} ({zafiyet.HesaplananSeviye})
                - Durum: {zafiyet.Durum}
                - Etkilenen Varlık: {varlikBilgisi}
                - Açıklama: {zafiyet.Aciklama}

                Yanıtı şu 3 başlık altında ver:
                1) Risk Özeti ve Öncelik
                2) Acil İyileştirme (Remediation) Adımları
                3) Doğrulama ve Tekrarını Önleme
                """;

            var bulutYanit = await GeminiApiCagirAsync(prompt);
            if (!string.IsNullOrWhiteSpace(bulutYanit))
                return bulutYanit;
        }

        return YerelCozumOnerisiUret(zafiyet, varlikBilgisi);
    }

    public async Task<string> GuvenlikAsistaniSorAsync(
        string kullaniciSorusu,
        DashboardOzetDto ozet,
        List<Zafiyet> acikZafiyetler)
    {
        if (string.IsNullOrWhiteSpace(kullaniciSorusu))
            return "Lütfen analiz edilmesini istediğiniz soruyu yazınız.";

        if (BulutApiAktifMi)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Sen bir kurumsal Siber Varlık ve Zafiyet Yönetim Sistemi yapay zeka asistanısın.");
            sb.AppendLine("Aşağıdaki canlı veritabanı özetine göre kullanıcının sorusunu Türkçe ve net biçimde yanıtla:");
            sb.AppendLine($"- Toplam Varlık: {ozet.ToplamVarlikSayisi}");
            sb.AppendLine($"- Açık Zafiyet: {ozet.AcikZafiyetSayisi} (Kritik: {ozet.KritikAcikZafiyetSayisi}, Ort. CVSS: {ozet.OrtalamaCvss})");
            sb.AppendLine("Açık Zafiyet Listesi:");
            foreach (var z in acikZafiyetler.Take(10))
            {
                sb.AppendLine($"  * {z.CveKodu} | {z.Baslik} | CVSS: {z.CvssSkoru} | Varlık: {z.SiberVarlik?.Ad} | Durum: {z.Durum}");
            }
            sb.AppendLine();
            sb.AppendLine($"Kullanıcı Sorusu: {kullaniciSorusu}");

            var bulutYanit = await GeminiApiCagirAsync(sb.ToString());
            if (!string.IsNullOrWhiteSpace(bulutYanit))
                return bulutYanit;
        }

        return YerelAsistanYanitiUret(kullaniciSorusu, ozet, acikZafiyetler);
    }

    private async Task<string?> GeminiApiCagirAsync(string prompt)
    {
        try
        {
            string url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";
            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[] { new { text = prompt } }
                    }
                }
            };

            string json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync(url, content);

            if (!response.IsSuccessStatusCode)
                return null;

            string body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);

            if (doc.RootElement.TryGetProperty("candidates", out var candidates) &&
                candidates.GetArrayLength() > 0)
            {
                return candidates[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString();
            }
        }
        catch
        {
            // Ağ hatası veya API erişim sorununda yerel analiz moduna düşülür.
        }

        return null;
    }

    private static string YerelCozumOnerisiUret(Zafiyet zafiyet, string varlikBilgisi)
    {
        string sla = zafiyet.HesaplananSeviye switch
        {
            KritiklikSeviyesi.Kritik => "24 Saat (Acil Müdahale)",
            KritiklikSeviyesi.Yuksek => "72 Saat (Yüksek Öncelik)",
            KritiklikSeviyesi.Orta => "14 Gün (Planlı Bakım)",
            _ => "30 Gün (Rutin İyileştirme)"
        };

        string teknikTavsiye = zafiyet.Baslik.ToLowerInvariant() switch
        {
            var b when b.Contains("sql") => "Tüm sorguları parametrik sorgu / EF Core LINQ yapısına geçirin ve WAF üzerinde SQLi kurallarını aktif edin.",
            var b when b.Contains("ssh") => "OpenSSH paketini üreticinin yayınladığı en güncel güvenlik sürümüne yükseltin, parola ile girişi kapatıp anahtar tabanlı doğrulamaya geçin.",
            var b when b.Contains("vpn") || b.Contains("firmware") => "Cihaz firmware sürümünü en güncel sürüme yükseltin, yönetim arayüzünü dış ağa kapatın ve MFA zorunluluğu getirin.",
            var b when b.Contains("tls") || b.Contains("ssl") => "TLS 1.0/1.1 ve zayıf cipher paketlerini devre dışı bırakın; yalnızca TLS 1.2 ve TLS 1.3 kullanımını zorunlu kılın.",
            _ => "Etkilenen yazılım/bileşen için üretici güvenlik yamasını uygulayın, geçici olarak ağ segmentasyonu ile erişimi kısıtlayın."
        };

        return $"""
            [Yerel Akıllı Analiz Motoru — {zafiyet.CveKodu}]

            1) Risk Özeti ve Öncelik
            • Zafiyet: {zafiyet.Baslik}
            • Etkilenen Varlık: {varlikBilgisi}
            • CVSS Skoru: {zafiyet.CvssSkoru:0.0} ({zafiyet.HesaplananSeviye})
            • Önerilen Müdahale SLA Süresi: {sla}

            2) Acil İyileştirme (Remediation) Adımları
            • {teknikTavsiye}
            • Değişiklik öncesi yapılandırma yedeği ve anlık görüntü (snapshot) alın.
            • İlgili sistem günlüklerini (SIEM / syslog) istismar belirtisi (IoC) açısından inceleyin.

            3) Doğrulama ve Tekrarını Önleme
            • Yama sonrası zafiyet taramasını tekrarlayarak açığın kapandığını doğrulayın.
            • Zafiyet durumunu sistemde 'Çözüldü' olarak güncelleyip aksiyon kaydı ekleyin.

            Not: Daha detaylı üretken yapay zeka yanıtları için GEMINI_API_KEY ortam değişkenini veya appsettings.local.json dosyasını tanımlayabilirsiniz.
            """;
    }

    private static string YerelAsistanYanitiUret(
        string soru,
        DashboardOzetDto ozet,
        List<Zafiyet> acikZafiyetler)
    {
        var enRiskli = ozet.EnRiskliVarliklar.FirstOrDefault();
        var enKritikZafiyet = acikZafiyetler.OrderByDescending(z => z.CvssSkoru).FirstOrDefault();

        var sb = new StringBuilder();
        sb.AppendLine("[Yerel Güvenlik Asistanı Yanıtı]");
        sb.AppendLine($"Sorunuz: \"{soru}\"");
        sb.AppendLine();
        sb.AppendLine($"• Mevcut Durum: {ozet.ToplamVarlikSayisi} kayıtlı varlık üzerinde {ozet.AcikZafiyetSayisi} açık zafiyet bulunuyor (Kritik: {ozet.KritikAcikZafiyetSayisi}, Ortalama CVSS: {ozet.OrtalamaCvss:0.00}).");

        if (enRiskli != null)
        {
            sb.AppendLine($"• En Yüksek Riskli Varlık: {enRiskli.VarlikAdi} ({enRiskli.VarlikTipi} - {enRiskli.IpAdresi}) | Toplam Risk Skoru: {enRiskli.ToplamRiskSkoru:0.00} (Polimorfik Çarpan: {enRiskli.RiskCarpani:0.00}x).");
        }

        if (enKritikZafiyet != null)
        {
            sb.AppendLine($"• İlk Müdahale Önerisi: {enKritikZafiyet.CveKodu} — {enKritikZafiyet.Baslik} (CVSS {enKritikZafiyet.CvssSkoru:0.0}) kaydına öncelik verilmelidir.");
        }
        else
        {
            sb.AppendLine("• Harika! Şu anda açık durumda bekleyen zafiyet bulunmuyor.");
        }

        return sb.ToString();
    }

    private static (string? ApiKey, string Model) YapilandirmaYukle()
    {
        string defaultModel = "gemini-2.5-flash";

        string? envKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (!string.IsNullOrWhiteSpace(envKey))
            return (envKey.Trim(), defaultModel);

        try
        {
            string localConfig = Path.Combine(AppContext.BaseDirectory, "appsettings.local.json");
            if (!File.Exists(localConfig))
                localConfig = Path.Combine(Directory.GetCurrentDirectory(), "appsettings.local.json");

            if (File.Exists(localConfig))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(localConfig));
                if (doc.RootElement.TryGetProperty("AI", out var aiSection))
                {
                    string? key = aiSection.TryGetProperty("ApiKey", out var k) ? k.GetString() : null;
                    string? model = aiSection.TryGetProperty("Model", out var m) ? m.GetString() : defaultModel;
                    if (!string.IsNullOrWhiteSpace(key) && !key.Contains("BURAYA_KENDI"))
                        return (key.Trim(), string.IsNullOrWhiteSpace(model) ? defaultModel : model.Trim());
                }
            }
        }
        catch
        {
            // Yapılandırma okunamazsa yerel modda devam edilir.
        }

        return (null, defaultModel);
    }
}
