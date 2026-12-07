namespace SiberVarlik.Data.Context;

/// <summary>
/// Kısa ömürlü, iş parçacığı güvenli AppDbContext üreticisi.
/// Uzun ömürlü paylaşımlı DbContext kaynaklı EF Core tracking çakışmalarını önler.
/// </summary>
public interface IAppDbContextFactory
{
    string VeritabaniYolu { get; }
    AppDbContext Olustur();
}

public class AppDbContextFactory : IAppDbContextFactory
{
    private readonly string _dbPath;

    public AppDbContextFactory(string? dbPath = null)
    {
        if (!string.IsNullOrWhiteSpace(dbPath))
        {
            string? dir = Path.GetDirectoryName(dbPath);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);
            _dbPath = dbPath;
        }
        else
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string klasor = Path.Combine(appData, "SiberVarlikZafiyetYonetim");
            Directory.CreateDirectory(klasor);
            _dbPath = Path.Combine(klasor, "siber_varlik.db");
        }
    }

    public string VeritabaniYolu => _dbPath;

    public AppDbContext Olustur() => new(_dbPath);
}
