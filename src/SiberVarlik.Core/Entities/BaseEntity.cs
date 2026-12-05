namespace SiberVarlik.Core.Entities;

/// <summary>
/// Tüm veritabanı varlıkları için ortak soyut temel sınıf (Abstract Base Class).
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    public DateTime? GuncellemeTarihi { get; set; }
}
