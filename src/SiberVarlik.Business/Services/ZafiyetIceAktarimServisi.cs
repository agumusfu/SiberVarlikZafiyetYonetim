using System.Globalization;
using System.Text;
using System.Text.Json;
using SiberVarlik.Core.DTOs;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;
using SiberVarlik.Core.Interfaces;

namespace SiberVarlik.Business.Services;

/// <summary>
/// Harici zafiyet tarayıcı çıktılarının (JSON / CSV) doğrulamalı ve güvenlik limitli (maks 5 MB, 1000 satır)
/// toplu içe aktarımını gerçekleştirir.
/// </summary>
public class ZafiyetIceAktarimServisi : IZafiyetIceAktarimServisi
{
    private const long MaksDosyaBoyutuByte = 5 * 1024 * 1024;
    private const int MaksSatirSayisi = 1000;

    private readonly IVarlikService _varlikService;
    private readonly IZafiyetService _zafiyetService;
    private readonly IDenetimService _denetimService;

    public ZafiyetIceAktarimServisi(
        IVarlikService varlikService,
        IZafiyetService zafiyetService,
        IDenetimService denetimService)
    {
        _varlikService = varlikService;
        _zafiyetService = zafiyetService;
        _denetimService = denetimService;
    }

    public IceAktarimSonucDto DosyadanIceAktar(string dosyaYolu, int varsayilanVarlikId)
    {
        if (string.IsNullOrWhiteSpace(dosyaYolu) || !File.Exists(dosyaYolu))
            throw new DogrulamaException("İçe aktarılacak dosya bulunamadı.");

        var dosyaBilgi = new FileInfo(dosyaYolu);
        if (dosyaBilgi.Length > MaksDosyaBoyutuByte)
            throw new DogrulamaException("Dosya boyutu güvenlik sınırı olan 5 MB'ı aşamaz.");

        string uzanti = dosyaBilgi.Extension.ToLowerInvariant();
        if (uzanti != ".json" && uzanti != ".csv")
            throw new DogrulamaException("Yalnızca '.json' veya '.csv' formatındaki tarama raporları içe aktarılabilir.");

        var varliklar = _varlikService.TumVarliklariGetir();
        if (!varliklar.Any(v => v.Id == varsayilanVarlikId))
            throw new DogrulamaException("Geçerli bir varsayılan hedef varlık seçilmelidir.");

        List<IceAktarimSatiri> satirlar = uzanti == ".json"
            ? JsonOku(dosyaYolu)
            : CsvOku(dosyaYolu);

        if (satirlar.Count > MaksSatirSayisi)
            throw new DogrulamaException($"Tek seferde en fazla {MaksSatirSayisi} zafiyet kaydı içe aktarılabilir.");

        var sonuc = new IceAktarimSonucDto { ToplamSatir = satirlar.Count };

        for (int i = 0; i < satirlar.Count; i++)
        {
            var s = satirlar[i];
            int satirNo = i + 1;
            try
            {
                int hedefVarlikId = varsayilanVarlikId;
                if (!string.IsNullOrWhiteSpace(s.VarlikIp))
                {
                    var eslesen = varliklar.FirstOrDefault(v =>
                        string.Equals(v.IpAdresi, s.VarlikIp.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (eslesen != null)
                        hedefVarlikId = eslesen.Id;
                }

                var kategori = Enum.TryParse<ZafiyetKategorisi>(s.Kategori, true, out var kat)
                    ? kat
                    : ZafiyetKategorisi.Diger;

                var zafiyet = new Zafiyet
                {
                    CveKodu = s.CveKodu,
                    Baslik = s.Baslik,
                    Aciklama = s.Aciklama,
                    CvssSkoru = s.CvssSkoru,
                    Kategori = kategori,
                    Durum = ZafiyetDurumu.Acik,
                    SiberVarlikId = hedefVarlikId,
                    TespitTarihi = DateTime.Now
                };

                _zafiyetService.ZafiyetEkle(zafiyet, $"Tarama raporundan toplu içe aktarıldı ({dosyaBilgi.Name}).");
                sonuc.EklenenSayisi++;
            }
            catch (IsKuraliException)
            {
                sonuc.AtlananSayisi++;
            }
            catch (Exception ex)
            {
                sonuc.HataliSayisi++;
                if (sonuc.HataMesajlari.Count < 15)
                    sonuc.HataMesajlari.Add($"Satır {satirNo} ({s.CveKodu}): {ex.Message}");
            }
        }

        _denetimService.KayitEkle(
            DenetimOlayTipi.IceAktarma,
            "Zafiyet",
            null,
            $"Toplu içe aktarım ({dosyaBilgi.Name}): {sonuc.EklenenSayisi} eklendi, {sonuc.AtlananSayisi} mükerrer atlandı, {sonuc.HataliSayisi} hatalı.");

        return sonuc;
    }

    public void OrnekJsonSablonOlustur(string dosyaYolu)
    {
        var ornek = new[]
        {
            new
            {
                CveKodu = "CVE-2024-6387",
                Baslik = "OpenSSH regreSSHion Sinyal İşleyici Yarış Durumu",
                Aciklama = "glibc tabanlı Linux sistemlerde OpenSSH sunucusunda kimlik doğrulama öncesi uzaktan kod çalıştırma riski.",
                CvssSkoru = 8.1,
                Kategori = "IsletimSistemi",
                VarlikIp = "10.20.1.15"
            },
            new
            {
                CveKodu = "CVE-2024-3094",
                Baslik = "XZ Utils Arka Kapı Tedarik Zinciri Zafiyeti",
                Aciklama = "liblzma kütüphanesi üzerinden SSH kimlik doğrulamasına müdahale riski.",
                CvssSkoru = 10.0,
                Kategori = "IsletimSistemi",
                VarlikIp = "10.20.1.15"
            }
        };

        string json = JsonSerializer.Serialize(ornek, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(dosyaYolu, json, new UTF8Encoding(false));
    }

    public void OrnekCsvSablonOlustur(string dosyaYolu)
    {
        var sb = new StringBuilder();
        sb.AppendLine("CveKodu,Baslik,Aciklama,CvssSkoru,Kategori,VarlikIp");
        sb.AppendLine("\"CVE-2024-6387\",\"OpenSSH regreSSHion Yarış Durumu\",\"OpenSSH sunucusunda kimlik doğrulama öncesi RCE riski.\",8.1,\"IsletimSistemi\",\"10.20.1.15\"");
        sb.AppendLine("\"ZAF-2026-205\",\"HTTP Güvenlik Başlıkları Eksik\",\"Web portalında CSP ve HSTS başlıkları tanımlanmamış.\",5.3,\"Yapilandirma\",\"10.20.5.42\"");
        File.WriteAllText(dosyaYolu, sb.ToString(), new UTF8Encoding(true));
    }

    private static List<IceAktarimSatiri> JsonOku(string dosyaYolu)
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var liste = JsonSerializer.Deserialize<List<IceAktarimSatiri>>(File.ReadAllText(dosyaYolu), options);
        return liste ?? new List<IceAktarimSatiri>();
    }

    private static List<IceAktarimSatiri> CsvOku(string dosyaYolu)
    {
        var sonuc = new List<IceAktarimSatiri>();
        var satirlar = File.ReadAllLines(dosyaYolu);
        if (satirlar.Length <= 1)
            return sonuc;

        for (int i = 1; i < satirlar.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(satirlar[i]))
                continue;

            var alanlar = CsvSatirAyir(satirlar[i]);
            if (alanlar.Count < 4)
                continue;

            double.TryParse(alanlar[3].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double cvss);
            sonuc.Add(new IceAktarimSatiri
            {
                CveKodu = alanlar[0].Trim(),
                Baslik = alanlar[1].Trim(),
                Aciklama = alanlar[2].Trim(),
                CvssSkoru = cvss,
                Kategori = alanlar.Count > 4 ? alanlar[4].Trim() : "Diger",
                VarlikIp = alanlar.Count > 5 ? alanlar[5].Trim() : string.Empty
            });
        }
        return sonuc;
    }

    private static List<string> CsvSatirAyir(string satir)
    {
        var alanlar = new List<string>();
        var sb = new StringBuilder();
        bool tirnakIcinde = false;

        for (int i = 0; i < satir.Length; i++)
        {
            char c = satir[i];
            if (c == '"')
            {
                if (tirnakIcinde && i + 1 < satir.Length && satir[i + 1] == '"')
                {
                    sb.Append('"');
                    i++;
                }
                else
                {
                    tirnakIcinde = !tirnakIcinde;
                }
            }
            else if (c == ',' && !tirnakIcinde)
            {
                alanlar.Add(sb.ToString());
                sb.Clear();
            }
            else
            {
                sb.Append(c);
            }
        }
        alanlar.Add(sb.ToString());
        return alanlar;
    }

    private sealed class IceAktarimSatiri
    {
        public string CveKodu { get; set; } = string.Empty;
        public string Baslik { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
        public double CvssSkoru { get; set; }
        public string Kategori { get; set; } = "Diger";
        public string VarlikIp { get; set; } = string.Empty;
    }
}
