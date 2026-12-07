using Microsoft.Data.Sqlite;
using SiberVarlik.Core.Exceptions;

namespace SiberVarlik.Data.Backup;

/// <summary>
/// SQLite Online Backup API kullanarak dosya kilidi bozulmadan güvenli yedekleme sağlar.
/// </summary>
public static class VeritabaniYedeklemeYardimcisi
{
    public static void YedekAl(string kaynakDbYolu, string hedefYedekYolu)
    {
        if (string.IsNullOrWhiteSpace(kaynakDbYolu) || !File.Exists(kaynakDbYolu))
            throw new IsKuraliException("Kaynak veritabanı dosyası bulunamadı.");

        if (string.IsNullOrWhiteSpace(hedefYedekYolu))
            throw new DogrulamaException("Hedef yedek dosya yolu boş olamaz.");

        string tamKaynak = Path.GetFullPath(kaynakDbYolu);
        string tamHedef = Path.GetFullPath(hedefYedekYolu);

        if (string.Equals(tamKaynak, tamHedef, StringComparison.OrdinalIgnoreCase))
            throw new DogrulamaException("Yedek dosyası mevcut veritabanı ile aynı konumda olamaz.");

        if (!tamHedef.EndsWith(".db", StringComparison.OrdinalIgnoreCase) &&
            !tamHedef.EndsWith(".sqlite", StringComparison.OrdinalIgnoreCase))
        {
            throw new DogrulamaException("Yedek dosyası uzantısı '.db' veya '.sqlite' olmalıdır.");
        }

        string? hedefKlasor = Path.GetDirectoryName(tamHedef);
        if (!string.IsNullOrWhiteSpace(hedefKlasor))
            Directory.CreateDirectory(hedefKlasor);

        using var kaynakBaglanti = new SqliteConnection($"Data Source={tamKaynak}");
        using var hedefBaglanti = new SqliteConnection($"Data Source={tamHedef}");
        kaynakBaglanti.Open();
        hedefBaglanti.Open();
        kaynakBaglanti.BackupDatabase(hedefBaglanti);
    }
}
