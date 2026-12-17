using SiberVarlik.Core.Enums;

namespace SiberVarlik.Core.DTOs;

public class DashboardOzetDto
{
    public int ToplamVarlikSayisi { get; set; }
    public int ToplamZafiyetSayisi { get; set; }
    public int AcikZafiyetSayisi { get; set; }
    public int CozulmusZafiyetSayisi { get; set; }
    public int KritikAcikZafiyetSayisi { get; set; }
    public int SlaIhlalSayisi { get; set; }
    public double OrtalamaCvss { get; set; }
    public double CozumOraniYuzde { get; set; }
    public int GuvenlikDurusSkoru { get; set; }
    public string GuvenlikNotu { get; set; } = "A";
    public string GuvenlikDurumMetni { get; set; } = "Güvenli";
    public string AktifRiskStratejisi { get; set; } = string.Empty;
    public Dictionary<KritiklikSeviyesi, int> SeviyeDagilimi { get; set; } = new();
    public Dictionary<ZafiyetDurumu, int> DurumDagilimi { get; set; } = new();
    public Dictionary<ZafiyetKategorisi, int> KategoriDagilimi { get; set; } = new();
    public List<VarlikRiskOzetDto> EnRiskliVarliklar { get; set; } = new();
}

public class VarlikRiskOzetDto
{
    public int VarlikId { get; set; }
    public string VarlikAdi { get; set; } = string.Empty;
    public string VarlikTipi { get; set; } = string.Empty;
    public string IpAdresi { get; set; } = string.Empty;
    public int AcikZafiyetSayisi { get; set; }
    public int SlaIhlalSayisi { get; set; }
    public double RiskCarpani { get; set; }
    public double ToplamRiskSkoru { get; set; }
}

public class SorumluOzetDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string Eposta { get; set; } = string.Empty;
    public string Departman { get; set; } = string.Empty;
    public string Unvan { get; set; } = string.Empty;
    public bool AktifMi { get; set; }
    public int AcikZafiyetSayisi { get; set; }
    public int CozulenZafiyetSayisi { get; set; }
}

public class SaglikKontrolSonucDto
{
    public int VarlikId { get; set; }
    public string VarlikAdi { get; set; } = string.Empty;
    public string IpAdresi { get; set; } = string.Empty;
    public int TestEdilenPort { get; set; }
    public bool PingBasariliMi { get; set; }
    public long? PingGecikmeMs { get; set; }
    public bool PortAcikMi { get; set; }
    public string OzetMesaj { get; set; } = string.Empty;
    public DateTime KontrolZamani { get; set; } = DateTime.Now;
}
