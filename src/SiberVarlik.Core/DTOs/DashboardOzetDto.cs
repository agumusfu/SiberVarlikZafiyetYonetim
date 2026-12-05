using SiberVarlik.Core.Enums;

namespace SiberVarlik.Core.DTOs;

public class DashboardOzetDto
{
    public int ToplamVarlikSayisi { get; set; }
    public int ToplamZafiyetSayisi { get; set; }
    public int AcikZafiyetSayisi { get; set; }
    public int KritikAcikZafiyetSayisi { get; set; }
    public double OrtalamaCvss { get; set; }
    public Dictionary<KritiklikSeviyesi, int> SeviyeDagilimi { get; set; } = new();
    public List<VarlikRiskOzetDto> EnRiskliVarliklar { get; set; } = new();
}

public class VarlikRiskOzetDto
{
    public int VarlikId { get; set; }
    public string VarlikAdi { get; set; } = string.Empty;
    public string VarlikTipi { get; set; } = string.Empty;
    public string IpAdresi { get; set; } = string.Empty;
    public int AcikZafiyetSayisi { get; set; }
    public double RiskCarpani { get; set; }
    public double ToplamRiskSkoru { get; set; }
}
