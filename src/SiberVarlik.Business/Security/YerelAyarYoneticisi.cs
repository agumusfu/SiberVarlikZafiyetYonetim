using System.Text.Json;

namespace SiberVarlik.Business.Security;

/// <summary>
/// API anahtarını asla kaynak kod deposuna yazmadan yerel %LocalAppData% veya
/// .gitignore içindeki appsettings.local.json üzerinden güvenle yönetir.
/// </summary>
public static class YerelAyarYoneticisi
{
    public const string VarsayilanModel = "gemini-2.5-flash";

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
                        return (key.Trim(), string.IsNullOrWhiteSpace(model) ? VarsayilanModel : model.Trim());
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
        string secilenModel = string.IsNullOrWhiteSpace(model) ? VarsayilanModel : model.Trim();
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
