namespace SiberVarlik.Core.Enums;

public enum KritiklikSeviyesi
{
    Dusuk = 1,
    Orta = 2,
    Yuksek = 3,
    Kritik = 4
}

public enum ZafiyetDurumu
{
    Acik = 1,
    Inceleniyor = 2,
    Cozuluyor = 3,
    Cozuldu = 4,
    RiskKabulEdildi = 5
}

public enum VarlikDurumu
{
    Aktif = 1,
    Bakimda = 2,
    Karantinada = 3,
    Emekli = 4
}

public enum AksiyonTipi
{
    Tespit = 1,
    Atama = 2,
    YamaUygulama = 3,
    Dogrulama = 4,
    Kapatma = 5
}
