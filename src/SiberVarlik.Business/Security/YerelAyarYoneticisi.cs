using System.Text.Json;
using System.Text.RegularExpressions;
using SiberVarlik.Core.Exceptions;

namespace SiberVarlik.Business.Security;

/// <summary>
/// API anahtarını asla kaynak kod deposuna yazmadan yerel %LocalAppData% veya
/// .gitignore içindeki appsettings.local.json üzerinden güvenle yönetir.
/// </summary>
public static class YerelAyarYoneticisi
{
    public const string VarsayilanModel = "gemini-2.5-flash";
    private static readonly Regex GecerliModelRegex = new(@"^[a-zA-Z0-9._-]{3,64}$", RegexOptions.Compiled);

    public static string ModelAdiniDogrula(string? model)
    {
        if (string.IsNullOrWhiteSpace(model))
            return VarsayilanModel;

        string temiz = model.Trim();
        if (!GecerliModelRegex.IsMatch(temiz))
            throw new DogrulamaException("Geçersiz yapay zeka model adı. Yalnızca harf, rakam, '.', '_' ve '-' kullanılabilir.");

        return temiz;
    }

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

    public static (string? ApiKey, string Model) YapayZekaAyarlariniOku()
    {
        string? envKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (!string.IsNullOrWhiteSpace(envKey))
            return (envKey.Trim(), VarsayilanModel);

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
                    string? key = aiSection.TryGetProperty("ApiKey", out var k) ? k.GetString() : null;
                    string? model = aiSection.TryGetProperty("Model", out var m) ? m.GetString() : VarsayilanModel;
                    if (!string.IsNullOrWhiteSpace(key) && !key.Contains("BURAYA_KENDI", StringComparison.OrdinalIgnoreCase))
                    {
                        string guvenliModel = GecerliModelRegex.IsMatch((model ?? string.Empty).Trim())
                            ? model!.Trim()
                            : VarsayilanModel;
                        return (key.Trim(), guvenliModel);
                    }
                }
            }
            catch
            {
                // Bozuk yapılandırma dosyasını sessizce atla
            }
        }

        return (null, VarsayilanModel);
    }

    public static void YapayZekaAyarlariniKaydet(string? apiKey, string model)
    {
        string secilenModel = ModelAdiniDogrula(model);
        var payload = new
        {
            AI = new
            {
                Provider = "Gemini",
                Model = secilenModel,
                ApiKey = (apiKey ?? string.Empty).Trim()
            }
        };

        string json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(YerelAyarDosyaYolu, json);
    }
}
