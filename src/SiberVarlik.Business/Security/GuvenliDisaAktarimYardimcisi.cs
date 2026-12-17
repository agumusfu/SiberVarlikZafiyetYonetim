using System.Net;
using System.Text;
using SiberVarlik.Core.DTOs;
using SiberVarlik.Core.Entities;

namespace SiberVarlik.Business.Security;

/// <summary>
/// CSV Formula Injection (Excel/DDE) ve HTML XSS saldırılarına karşı güvenli dışa aktarım yardımcısı.
/// </summary>
public static class GuvenliDisaAktarimYardimcisi
{
    private static readonly char[] TehlikeliBaslangicKarakterleri = ['=', '+', '-', '@', '\t', '\r'];

    /// <summary>
    /// CSV hücresini Excel formül enjeksiyonuna (=cmd|..., +..., -..., @...) karşı etkisizleştirir ve RFC 4180'e uygun kaçışlar.
    /// </summary>
    public static string CsvHucresiTemizle(string? deger)
    {
        if (string.IsNullOrEmpty(deger))
            return "\"\"";

        string temiz = deger.Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ");
        string solBosluksuz = temiz.TrimStart();

        if (solBosluksuz.Length > 0 && TehlikeliBaslangicKarakterleri.Contains(solBosluksuz[0]))
        {
            temiz = "'" + temiz;
        }

        string kacisli = temiz.Replace("\"", "\"\"");
        return $"\"{kacisli}\"";
    }

    public static void ZafiyetleriGuvenliCsvAktar(string dosyaYolu, IEnumerable<Zafiyet> zafiyetler)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Id,CveKodu,Baslik,Kategori,CvssSkoru,Seviye,Durum,SlaIhlali,Varlik,Sorumlu,TespitTarihi");

        foreach (var z in zafiyetler)
        {
            sb.AppendLine(string.Join(",",
                z.Id,
                CsvHucresiTemizle(z.CveKodu),
                CsvHucresiTemizle(z.Baslik),
                CsvHucresiTemizle(z.Kategori.ToString()),
                z.CvssSkoru.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                CsvHucresiTemizle(z.HesaplananSeviye.ToString()),
                CsvHucresiTemizle(z.Durum.ToString()),
                z.SlaIhlaliVarMi ? "Evet" : "Hayir",
                CsvHucresiTemizle(z.SiberVarlik?.Ad),
                CsvHucresiTemizle(z.Sorumlu?.AdSoyad ?? "Atanmadi"),
                CsvHucresiTemizle(z.TespitTarihi.ToString("yyyy-MM-dd"))
            ));
        }

        File.WriteAllText(dosyaYolu, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    /// <summary>
    /// Tüm metin alanlarını HTML-encode ederek XSS güvenli yönetici özet raporu oluşturur.
    /// </summary>
    public static string YoneticiHtmlRaporuOlustur(DashboardOzetDto ozet, IEnumerable<Zafiyet> zafiyetler)
    {
        static string E(string? s) => WebUtility.HtmlEncode(s ?? string.Empty);

        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"tr\"><head><meta charset=\"UTF-8\">");
        sb.AppendLine("<title>Siber Varlık ve Zafiyet Yönetim Raporu</title>");
        sb.AppendLine("""
            <style>
              body { font-family: 'Segoe UI', Arial, sans-serif; color: #1f2937; margin: 32px; background: #ffffff; }
              h1 { font-size: 22px; margin-bottom: 4px; color: #0f172a; }
              .meta { color: #64748b; font-size: 13px; margin-bottom: 24px; }
              .kpis { display: flex; gap: 14px; margin-bottom: 24px; flex-wrap: wrap; }
              .kpi { border: 1px solid #e2e8f0; border-radius: 6px; padding: 14px 18px; min-width: 150px; background: #f8fafc; }
              .kpi-label { font-size: 12px; color: #475569; text-transform: uppercase; letter-spacing: 0.4px; }
              .kpi-value { font-size: 24px; font-weight: 700; margin-top: 6px; color: #0f172a; }
              table { width: 100%; border-collapse: collapse; margin-top: 12px; margin-bottom: 28px; font-size: 13px; }
              th, td { border: 1px solid #e2e8f0; padding: 8px 10px; text-align: left; }
              th { background: #f1f5f9; font-weight: 600; }
              .badge-kritik { color: #b91c1c; font-weight: 700; }
              .badge-yuksek { color: #c2410c; font-weight: 600; }
            </style>
            """);
        sb.AppendLine("</head><body>");
        sb.AppendLine("<h1>Siber Varlık ve Zafiyet Yönetimi — Yönetici Özet Raporu</h1>");
        sb.AppendLine($"<div class=\"meta\">Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm} · Risk Stratejisi: {E(ozet.AktifRiskStratejisi)}</div>");

        sb.AppendLine("<div class=\"kpis\">");
        sb.AppendLine($"<div class=\"kpi\"><div class=\"kpi-label\">Güvenlik Puanı</div><div class=\"kpi-value\">{ozet.GuvenlikDurusSkoru}/100 ({E(ozet.GuvenlikNotu)})</div></div>");
        sb.AppendLine($"<div class=\"kpi\"><div class=\"kpi-label\">Toplam Varlık</div><div class=\"kpi-value\">{ozet.ToplamVarlikSayisi}</div></div>");
        sb.AppendLine($"<div class=\"kpi\"><div class=\"kpi-label\">Açık Zafiyet</div><div class=\"kpi-value\">{ozet.AcikZafiyetSayisi}</div></div>");
        sb.AppendLine($"<div class=\"kpi\"><div class=\"kpi-label\">Kritik Açık</div><div class=\"kpi-value\">{ozet.KritikAcikZafiyetSayisi}</div></div>");
        sb.AppendLine($"<div class=\"kpi\"><div class=\"kpi-label\">SLA İhlali</div><div class=\"kpi-value\">{ozet.SlaIhlalSayisi}</div></div>");
        sb.AppendLine($"<div class=\"kpi\"><div class=\"kpi-label\">Ortalama CVSS</div><div class=\"kpi-value\">{ozet.OrtalamaCvss:0.00}</div></div>");
        sb.AppendLine($"<div class=\"kpi\"><div class=\"kpi-label\">Çözüm Oranı</div><div class=\"kpi-value\">%{ozet.CozumOraniYuzde:0.0}</div></div>");
        sb.AppendLine("</div>");

        sb.AppendLine("<h2>En Riskli Varlıklar</h2>");
        sb.AppendLine("<table><thead><tr><th>Varlık Adı</th><th>Tip</th><th>IP Adresi</th><th>Açık Zafiyet</th><th>SLA İhlali</th><th>Çarpan</th><th>Risk Skoru</th></tr></thead><tbody>");
        foreach (var v in ozet.EnRiskliVarliklar)
        {
            sb.AppendLine($"<tr><td>{E(v.VarlikAdi)}</td><td>{E(v.VarlikTipi)}</td><td>{E(v.IpAdresi)}</td><td>{v.AcikZafiyetSayisi}</td><td>{v.SlaIhlalSayisi}</td><td>{v.RiskCarpani:0.00}x</td><td><strong>{v.ToplamRiskSkoru:0.00}</strong></td></tr>");
        }
        sb.AppendLine("</tbody></table>");

        sb.AppendLine("<h2>Zafiyet Listesi</h2>");
        sb.AppendLine("<table><thead><tr><th>CVE</th><th>Başlık</th><th>Kategori</th><th>CVSS</th><th>Seviye</th><th>Durum</th><th>SLA</th><th>Varlık</th><th>Sorumlu</th></tr></thead><tbody>");
        foreach (var z in zafiyetler)
        {
            string css = z.CvssSkoru >= 9.0 ? "badge-kritik" : z.CvssSkoru >= 7.0 ? "badge-yuksek" : "";
            sb.AppendLine($"<tr><td>{E(z.CveKodu)}</td><td>{E(z.Baslik)}</td><td>{E(z.Kategori.ToString())}</td><td class=\"{css}\">{z.CvssSkoru:0.0}</td><td>{E(z.HesaplananSeviye.ToString())}</td><td>{E(z.Durum.ToString())}</td><td>{(z.SlaIhlaliVarMi ? "Aşıldı" : "Normal")}</td><td>{E(z.SiberVarlik?.Ad)}</td><td>{E(z.Sorumlu?.AdSoyad ?? "Atanmadı")}</td></tr>");
        }
        sb.AppendLine("</tbody></table>");
        sb.AppendLine("</body></html>");
        return sb.ToString();
    }
}
