using System.Text.Json;
using System.Text.RegularExpressions;
using SiberVarlik.Core.Exceptions;

namespace SiberVarlik.Business.Security;

public record YapayZekaYapilandirma(string Saglayici, string? ApiKey, string Model, string? OzelEndpoint = null);

/// <summary>
/// Google Gemini (varsayılan) ve alternatif ücretsiz LLM sağlayıcılarının token/model ayarlarını
/// asla kaynak kod deposuna yazmadan yerel %LocalAppData% üzerinden güvenle yönetir.
/// Desteklenen sağlayıcılar: Gemini (Varsayılan), Groq, OpenRouter, Ollama, Auto (Sadece ML.NET).
/// </summary>
public static class YerelAyarYoneticisi
{
    public const string VarsayilanSaglayici = "Gemini";
    public const string VarsayilanGeminiModel = "gemini-3.5-flash-lite";
    public const string VarsayilanGroqModel = "llama-3.3-70b-versatile";
    public const string VarsayilanOpenRouterModel = "meta-llama/llama-3.3-70b-instruct:free";
    public const string VarsayilanOllamaModel = "llama3.2";

    private static readonly Regex GecerliModelRegex = new(@"^[a-zA-Z0-9._:/-]{2,90}$", RegexOptions.Compiled);
    private static readonly HashSet<string> GecerliSaglayicilar = new(StringComparer.OrdinalIgnoreCase)
    {
        "Gemini", "Groq", "OpenRouter", "Ollama", "Auto"
    };

    private static readonly HashSet<string> EmekliGeminiModelleri = new(StringComparer.OrdinalIgnoreCase)
    {
        "gemini-1.5-flash", "gemini-1.5-pro", "gemini-2.0-flash", "gemini-2.5-flash", "gemini-2.5-pro", "gemini-2.5-flash-lite"
    };

    public static string YerelAyarDosyaYolu
    {
        get
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string klasor = Path.Combine(appData, "SiberVarlikZafiyetYonetim");
            Directory.CreateDirectory(klasor);
            return Path.Combine(klasor, "appsettings.local.json");
        }
    }

    public static string VarsayilanModelGetir(string saglayici) => saglayici.ToLowerInvariant() switch
    {
        "gemini" => VarsayilanGeminiModel,
        "groq" => VarsayilanGroqModel,
        "openrouter" => VarsayilanOpenRouterModel,
        "ollama" => VarsayilanOllamaModel,
        _ => "ML.NET (Yerleşik)"
    };

    public static IReadOnlyList<string> HazirModelleriGetir(string saglayici) => saglayici.ToLowerInvariant() switch
    {
        "gemini" => new[]
        {
            "gemini-3.5-flash-lite",
            "gemini-3.1-flash-lite",
            "gemini-3-flash-preview",
            "gemini-3.5-flash",
            "gemma-4-31b-it",
            "gemini-flash-latest"
        },
        "groq" => new[]
        {
            "llama-3.3-70b-versatile",
            "llama-3.1-8b-instant",
            "qwen/qwen3-32b",
            "deepseek-r1-distill-llama-70b"
        },
        "openrouter" => new[]
        {
            "meta-llama/llama-3.3-70b-instruct:free",
            "google/gemma-3-27b-it:free",
            "qwen/qwen3-32b:free",
            "deepseek/deepseek-r1:free"
        },
        "ollama" => new[]
        {
            "llama3.2",
            "qwen2.5:7b",
            "mistral",
            "gemma3:4b"
        },
        _ => new[] { "ML.NET (Yerleşik)" }
    };

    public static string ModelAdiniDogrula(string? model, string saglayici = "Gemini")
    {
        if (saglayici.Equals("Auto", StringComparison.OrdinalIgnoreCase))
            return "ML.NET (Yerleşik)";

        if (string.IsNullOrWhiteSpace(model))
            return VarsayilanModelGetir(saglayici);

        string temiz = model.Trim();
        if (temiz.StartsWith("models/", StringComparison.OrdinalIgnoreCase))
            temiz = temiz["models/".Length..];

        if (!GecerliModelRegex.IsMatch(temiz) || temiz.Contains("..") || temiz.Contains('?') || temiz.Contains('&'))
            throw new DogrulamaException("Geçersiz yapay zeka model adı. Path traversal veya sorgu karakteri içeremez.");

        return temiz;
    }

    public static string SaglayiciDogrula(string? saglayici)
    {
        if (string.IsNullOrWhiteSpace(saglayici))
            return VarsayilanSaglayici;

        string temiz = saglayici.Trim();
        return GecerliSaglayicilar.Contains(temiz)
            ? temiz
            : throw new DogrulamaException($"Desteklenmeyen yapay zeka sağlayıcısı: '{saglayici}'.");
    }

    public static YapayZekaYapilandirma YapayZekaAyarlariniOku()
    {
        string? geminiEnv = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
            ?? Environment.GetEnvironmentVariable("GOOGLE_API_KEY");
        if (!string.IsNullOrWhiteSpace(geminiEnv))
            return new YapayZekaYapilandirma("Gemini", geminiEnv.Trim(), VarsayilanGeminiModel);

        string? groqEnv = Environment.GetEnvironmentVariable("GROQ_API_KEY");
        if (!string.IsNullOrWhiteSpace(groqEnv))
            return new YapayZekaYapilandirma("Groq", groqEnv.Trim(), VarsayilanGroqModel);

        string? openRouterEnv = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");
        if (!string.IsNullOrWhiteSpace(openRouterEnv))
            return new YapayZekaYapilandirma("OpenRouter", openRouterEnv.Trim(), VarsayilanOpenRouterModel);

        string[] adayYollar =
        [
            YerelAyarDosyaYolu,
            Path.Combine(AppContext.BaseDirectory, "appsettings.local.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "appsettings.local.json")
        ];

        foreach (string yol in adayYollar)
        {
            if (!File.Exists(yol))
                continue;

            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(yol));
                if (doc.RootElement.TryGetProperty("AI", out var aiSection))
                {
                    string provider = aiSection.TryGetProperty("Provider", out var p) && !string.IsNullOrWhiteSpace(p.GetString())
                        ? p.GetString()!.Trim()
                        : VarsayilanSaglayici;
                    if (!GecerliSaglayicilar.Contains(provider))
                        provider = VarsayilanSaglayici;

                    string? key = aiSection.TryGetProperty("ApiKey", out var k) ? k.GetString() : null;
                    if (!string.IsNullOrWhiteSpace(key) && key.Contains("BURAYA_", StringComparison.OrdinalIgnoreCase))
                        key = null;

                    string? modelRaw = aiSection.TryGetProperty("Model", out var m) ? m.GetString() : null;
                    string model = !string.IsNullOrWhiteSpace(modelRaw) && GecerliModelRegex.IsMatch(modelRaw.Trim()) && !modelRaw.Contains("..")
                        ? modelRaw.Trim()
                        : VarsayilanModelGetir(provider);

                    // Google tarafından yeni kullanıcılara kapatılan eski Gemini modellerini güncel varsayılana otomatik yükselt
                    if (provider.Equals("Gemini", StringComparison.OrdinalIgnoreCase) && EmekliGeminiModelleri.Contains(model))
                        model = VarsayilanGeminiModel;

                    return new YapayZekaYapilandirma(provider, string.IsNullOrWhiteSpace(key) ? null : key.Trim(), model);
                }
            }
            catch
            {
                // Bozuk yapılandırma dosyasını sessizce atla
            }
        }

        return new YapayZekaYapilandirma(VarsayilanSaglayici, null, VarsayilanGeminiModel);
    }

    public static void YapayZekaAyarlariniKaydet(string saglayici, string? apiKey, string model)
    {
        string dogrulanmisSaglayici = SaglayiciDogrula(saglayici);
        string secilenModel = ModelAdiniDogrula(model, dogrulanmisSaglayici);

        var payload = new
        {
            AI = new
            {
                Provider = dogrulanmisSaglayici,
                Model = secilenModel,
                ApiKey = (apiKey ?? string.Empty).Trim()
            }
        };

        string json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(YerelAyarDosyaYolu, json);
    }
}
