using SiberVarlik.Core.Enums;

namespace SiberVarlik.Core.DTOs;

public class NvdCveBilgiDto
{
    public string CveKodu { get; set; } = string.Empty;
    public string OzetBaslik { get; set; } = string.Empty;
    public string Aciklama { get; set; } = string.Empty;
    public double CvssSkoru { get; set; }
    public string CvssVektoru { get; set; } = string.Empty;
    public string CweKodu { get; set; } = string.Empty;
    public ZafiyetKategorisi OnerilenKategori { get; set; } = ZafiyetKategorisi.Diger;
    public DateTime YayinTarihi { get; set; } = DateTime.Now;
    public string KaynakUrl { get; set; } = string.Empty;
}

public class IceAktarimSonucDto
{
    public int ToplamSatir { get; set; }
    public int EklenenSayisi { get; set; }
    public int AtlananSayisi { get; set; }
    public int HataliSayisi { get; set; }
    public List<string> HataMesajlari { get; set; } = new();
}

public class PortDurumDto
{
    public int Port { get; set; }
    public string ServisAdi { get; set; } = string.Empty;
    public bool AcikMi { get; set; }
    public bool RiskliPortMu { get; set; }
    public string GuvenlikNotu { get; set; } = string.Empty;
}

public class TlsSertifikaBilgiDto
{
    public bool KontrolEdildiMi { get; set; }
    public bool BasariliMi { get; set; }
    public string HedefHost { get; set; } = string.Empty;
    public string Protokol { get; set; } = string.Empty;
    public string Konu { get; set; } = string.Empty;
    public string Yayinci { get; set; } = string.Empty;
    public DateTime? BitisTarihi { get; set; }
    public int? KalanGun { get; set; }
    public bool ZayifVeyaSuresiYaklasanMi { get; set; }
    public string DurumMesaji { get; set; } = string.Empty;
}

public class YuzeyTaramaSonucDto
{
    public int VarlikId { get; set; }
    public string VarlikAdi { get; set; } = string.Empty;
    public string IpAdresi { get; set; } = string.Empty;
    public bool PingBasariliMi { get; set; }
    public long? PingGecikmeMs { get; set; }
    public List<PortDurumDto> PortSonuclari { get; set; } = new();
    public TlsSertifikaBilgiDto? TlsBilgisi { get; set; }
    public List<string> GuvenlikBulgulari { get; set; } = new();
    public DateTime TaramaZamani { get; set; } = DateTime.Now;
}
