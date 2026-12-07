using SiberVarlik.Core.Enums;

namespace SiberVarlik.Core.Entities;

/// <summary>
/// Sistem üzerinde gerçekleştirilen kritik işlemlerin izlenebilirliğini sağlayan denetim günlüğü (Audit Log).
/// </summary>
public class DenetimKaydi : BaseEntity
{
    public DateTime OlayTarihi { get; set; } = DateTime.Now;
    public DenetimOlayTipi OlayTipi { get; set; } = DenetimOlayTipi.Olusturma;
    public string HedefVarlik { get; set; } = string.Empty;
    public int? HedefId { get; set; }
    public string Aciklama { get; set; } = string.Empty;
    public string Kullanici { get; set; } = Environment.UserName;
}
