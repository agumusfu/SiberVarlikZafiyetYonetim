using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Interfaces;

namespace SiberVarlik.Business.Strategies;

/// <summary>
/// Standart CVSS Risk Stratejisi: Açık zafiyetlerin CVSS toplamını varlığın polimorfik risk çarpanı ile çarpar.
/// </summary>
public class StandartCvssRiskStratejisi : IRiskHesaplamaStratejisi
{
    public string StratejiAdi => "Standart CVSS × Varlık Çarpanı";
    public string Aciklama => "Açık zafiyetlerin CVSS toplamını varlık tipine özgü polimorfik çarpanla ölçekler.";

    public double VarlikRiskSkoruHesapla(Core.Entities.SiberVarlik varlik, IEnumerable<Zafiyet> acikZafiyetler)
    {
        double toplamCvss = acikZafiyetler.Sum(z => z.CvssSkoru);
        return Math.Round(toplamCvss * varlik.RiskCarpaniHesapla(), 2);
    }
}

/// <summary>
/// SLA Ağırlıklı Kurumsal Risk Stratejisi: SLA süresi aşılmış zafiyetlere +%25, kritik (CVSS >= 9.0) zafiyetlere +%15 ek risk uygular.
/// </summary>
public class SlaAgirlikliKurumsalRiskStratejisi : IRiskHesaplamaStratejisi
{
    public string StratejiAdi => "SLA Ağırlıklı Kurumsal Risk";
    public string Aciklama => "Kritik CVSS (>=9.0) için +%15 ve SLA ihlali olan açık kayıtlar için +%25 ek risk katsayısı uygular.";

    public double VarlikRiskSkoruHesapla(Core.Entities.SiberVarlik varlik, IEnumerable<Zafiyet> acikZafiyetler)
    {
        double agirlikliToplam = 0;
        foreach (var z in acikZafiyetler)
        {
            double puan = z.CvssSkoru;
            if (z.HesaplananSeviye == KritiklikSeviyesi.Kritik)
                puan *= 1.15;
            if (z.SlaIhlaliVarMi)
                puan *= 1.25;
            agirlikliToplam += puan;
        }

        return Math.Round(agirlikliToplam * varlik.RiskCarpaniHesapla(), 2);
    }
}
