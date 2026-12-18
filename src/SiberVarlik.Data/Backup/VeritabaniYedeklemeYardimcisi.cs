using System.Text;
using Microsoft.Data.Sqlite;
using SiberVarlik.Core.Exceptions;

namespace SiberVarlik.Data.Backup;

/// <summary>
/// SQLite Online Backup API kullanarak dosya kilidi bozulmadan güvenli canlı yedekleme
/// ve SQLite başlık doğrulamalı geri yükleme sağlar.
/// </summary>
public static class VeritabaniYedeklemeYardimcisi
{
    private static readonly byte[] SqliteSihirliBaslik = Encoding.ASCII.GetBytes("SQLite format 3\0");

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

        using var kaynakBaglanti = new SqliteConnection($"Data Source={tamKaynak};Pooling=False");
        using var hedefBaglanti = new SqliteConnection($"Data Source={tamHedef};Pooling=False");
        kaynakBaglanti.Open();
        hedefBaglanti.Open();
        kaynakBaglanti.BackupDatabase(hedefBaglanti);
    }

    public static void YedektenGeriYukle(string yedekDosyaYolu, string hedefDbYolu)
    {
        if (string.IsNullOrWhiteSpace(yedekDosyaYolu) || !File.Exists(yedekDosyaYolu))
            throw new DogrulamaException("Geri yüklenecek yedek dosyası bulunamadı.");

        string tamYedek = Path.GetFullPath(yedekDosyaYolu);
        string tamHedef = Path.GetFullPath(hedefDbYolu);

        if (string.Equals(tamYedek, tamHedef, StringComparison.OrdinalIgnoreCase))
            throw new DogrulamaException("Kaynak ve hedef veritabanı dosyası aynı olamaz.");

        SqliteConnection.ClearAllPools();

        // Güvenlik: Dosyanın geçerli bir SQLite 3 veritabanı olduğunu sihirli bayt başlığı ile doğrula
        var baslik = new byte[16];
        using (var fs = new FileStream(tamYedek, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            if (fs.Read(baslik, 0, 16) < 16 || !baslik.SequenceEqual(SqliteSihirliBaslik))
                throw new DogrulamaException("Seçilen dosya geçerli bir SQLite 3 veritabanı yedeği değil.");
        }

        using var kaynakBaglanti = new SqliteConnection($"Data Source={tamYedek};Mode=ReadOnly;Pooling=False");
        using var hedefBaglanti = new SqliteConnection($"Data Source={tamHedef};Pooling=False");
        kaynakBaglanti.Open();
        hedefBaglanti.Open();
        kaynakBaglanti.BackupDatabase(hedefBaglanti);
    }
}
