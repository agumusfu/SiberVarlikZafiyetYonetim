using SiberVarlik.Core.Entities;

namespace SiberVarlik.Core.Interfaces;

/// <summary>
/// Strategy Design Pattern: Varlık risk skorunun farklı hesaplama modellerine göre
/// çalışma zamanında değiştirilebilmesini sağlar.
/// </summary>
public interface IRiskHesaplamaStratejisi
{
    string StratejiAdi { get; }
    string Aciklama { get; }
    double VarlikRiskSkoruHesapla(Entities.SiberVarlik varlik, IEnumerable<Zafiyet> acikZafiyetler);
}
