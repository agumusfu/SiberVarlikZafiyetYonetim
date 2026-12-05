using SiberVarlik.Core.Enums;

namespace SiberVarlik.Core.Entities;

public class AksiyonKaydi : BaseEntity
{
    public int ZafiyetId { get; set; }
    public Zafiyet? Zafiyet { get; set; }

    public int? SorumluId { get; set; }
    public Sorumlu? Sorumlu { get; set; }

    public AksiyonTipi AksiyonTipi { get; set; } = AksiyonTipi.Tespit;
    public string Notlar { get; set; } = string.Empty;
    public DateTime AksiyonTarihi { get; set; } = DateTime.Now;
}
