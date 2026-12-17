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
    Kapatma = 5,
    NotEkleme = 6
}

public enum ZafiyetKategorisi
{
    Ag = 1,
    WebUygulama = 2,
    IsletimSistemi = 3,
    KimlikDogrulama = 4,
    Veritabani = 5,
    Yapilandirma = 6,
    Kriptografi = 7,
    Diger = 8
}

public enum DenetimOlayTipi
{
    Olusturma = 1,
    Guncelleme = 2,
    Silme = 3,
    DurumDegisikligi = 4,
    DisaAktarma = 5,
    YapayZekaSorgusu = 6,
    Yedekleme = 7,
    SaglikKontrolu = 8,
    IceAktarma = 9,
    NvdSorgusu = 10
}
