using Microsoft.EntityFrameworkCore;
using SiberVarlik.Core.Entities;

namespace SiberVarlik.Data.Context;

public class AppDbContext : DbContext
{
    private readonly string _dbPath;

    public AppDbContext(string? dbPath = null)
    {
        if (!string.IsNullOrWhiteSpace(dbPath))
        {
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

    public DbSet<Core.Entities.SiberVarlik> SiberVarliklar => Set<Core.Entities.SiberVarlik>();
    public DbSet<SunucuVarlik> Sunucular => Set<SunucuVarlik>();
    public DbSet<AgCihaziVarlik> AgCihazlari => Set<AgCihaziVarlik>();
    public DbSet<WebUygulamaVarlik> WebUygulamalari => Set<WebUygulamaVarlik>();
    public DbSet<VeritabaniVarlik> Veritabanlari => Set<VeritabaniVarlik>();
    public DbSet<Zafiyet> Zafiyetler => Set<Zafiyet>();
    public DbSet<Sorumlu> Sorumlular => Set<Sorumlu>();
    public DbSet<AksiyonKaydi> AksiyonKayitlari => Set<AksiyonKaydi>();
    public DbSet<DenetimKaydi> DenetimKayitlari => Set<DenetimKaydi>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite($"Data Source={_dbPath}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // TPH (Table-Per-Hierarchy) Kalıtım Yapılandırması — 4 Alt Sınıf
        modelBuilder.Entity<Core.Entities.SiberVarlik>(entity =>
        {
            entity.ToTable("SiberVarliklar");
            entity.HasKey(v => v.Id);
            entity.Property(v => v.Ad).IsRequired().HasMaxLength(150);
            entity.Property(v => v.IpAdresi).IsRequired().HasMaxLength(45);
            entity.Property(v => v.Lokasyon).HasMaxLength(150);
            entity.HasIndex(v => v.IpAdresi);

            entity.HasDiscriminator<string>("VarlikTipi")
                .HasValue<SunucuVarlik>("Sunucu")
                .HasValue<AgCihaziVarlik>("AgCihazi")
                .HasValue<WebUygulamaVarlik>("WebUygulama")
                .HasValue<VeritabaniVarlik>("Veritabani");
        });

        modelBuilder.Entity<Sorumlu>(entity =>
        {
            entity.ToTable("Sorumlular");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.AdSoyad).IsRequired().HasMaxLength(120);
            entity.Property(s => s.Eposta).IsRequired().HasMaxLength(150);
            entity.Property(s => s.Departman).HasMaxLength(120);
            entity.Property(s => s.Unvan).HasMaxLength(100);
            entity.HasIndex(s => s.Eposta).IsUnique();
        });

        modelBuilder.Entity<Zafiyet>(entity =>
        {
            entity.ToTable("Zafiyetler");
            entity.HasKey(z => z.Id);
            entity.Property(z => z.CveKodu).IsRequired().HasMaxLength(40);
            entity.Property(z => z.Baslik).IsRequired().HasMaxLength(200);
            entity.Property(z => z.Aciklama).HasMaxLength(2000);
            entity.HasIndex(z => new { z.SiberVarlikId, z.CveKodu });

            entity.Ignore(z => z.HesaplananSeviye);
            entity.Ignore(z => z.HedefCozumTarihi);
            entity.Ignore(z => z.SlaIhlaliVarMi);
            entity.Ignore(z => z.AcikKalmaGunSayisi);

            entity.HasOne(z => z.SiberVarlik)
                .WithMany(v => v.Zafiyetler)
                .HasForeignKey(z => z.SiberVarlikId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(z => z.Sorumlu)
                .WithMany(s => s.AtananZafiyetler)
                .HasForeignKey(z => z.SorumluId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AksiyonKaydi>(entity =>
        {
            entity.ToTable("AksiyonKayitlari");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Notlar).HasMaxLength(1000);

            entity.HasOne(a => a.Zafiyet)
                .WithMany(z => z.Aksiyonlar)
                .HasForeignKey(a => a.ZafiyetId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(a => a.Sorumlu)
                .WithMany(s => s.Aksiyonlar)
                .HasForeignKey(a => a.SorumluId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<DenetimKaydi>(entity =>
        {
            entity.ToTable("DenetimKayitlari");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.HedefVarlik).IsRequired().HasMaxLength(80);
            entity.Property(d => d.Aciklama).HasMaxLength(1000);
            entity.Property(d => d.Kullanici).HasMaxLength(100);
            entity.HasIndex(d => d.OlayTarihi);
        });
    }
}
