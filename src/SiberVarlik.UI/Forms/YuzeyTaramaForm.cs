using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SiberVarlik.Core.DTOs;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Interfaces;
using SiberVarlik.UI.Helpers;

namespace SiberVarlik.UI.Forms;

/// <summary>
/// Kayıtlı bir siber varlığın çoklu TCP port ve canlı TLS/SSL sertifika analiz sonuçlarını gösterir
/// ve tespit edilen riskli bulguları tek tıkla zafiyet kaydına dönüştürür.
/// </summary>
public class YuzeyTaramaForm : XtraForm
{
    private readonly YuzeyTaramaSonucDto _sonuc;
    private readonly IZafiyetService _zafiyetService;

    public bool ZafiyetOlusturulduMu { get; private set; }

    public YuzeyTaramaForm(YuzeyTaramaSonucDto sonuc, IZafiyetService zafiyetService)
    {
        _sonuc = sonuc;
        _zafiyetService = zafiyetService;

        Text = $"Güvenlik Yüzeyi ve TLS Denetimi — {sonuc.VarlikAdi}";
        Icon = LogoUretici.UygulamaIkonuOlustur();
        Size = new Size(980, 680);
        MinimumSize = new Size(880, 600);
        StartPosition = FormStartPosition.CenterParent;

        ArayuzuOlustur();
    }

    private static LabelControl Etiket(string metin, Font? font = null, Color? renk = null)
    {
        Font f = font ?? WindowsFormsSettings.DefaultFont;
        int h = TextRenderer.MeasureText("AyĞİŞÖÜçğ", f).Height + 8;
        var l = new LabelControl
        {
            Text = metin,
            MinimumSize = new Size(0, h),
            AutoSizeMode = LabelAutoSizeMode.Default
        };
        l.Appearance.Font = f;
        l.Appearance.Options.UseFont = true;
        l.Appearance.Options.UseTextOptions = true;
        l.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        l.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        if (renk.HasValue)
        {
            l.Appearance.ForeColor = renk.Value;
            l.Appearance.Options.UseForeColor = true;
        }
        return l;
    }

    private void ArayuzuOlustur()
    {
        var anaPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };

        // Üst Özet Kutusu
        var grpOzet = new GroupControl { Text = "Hedef Varlık ve TLS / SSL Sertifika Özeti", Dock = DockStyle.Top, Height = 192 };
        var ozetDuzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(12, 8, 12, 8) };
        for (int i = 0; i < 3; i++) ozetDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        int acikSayisi = _sonuc.PortSonuclari.Count(p => p.AcikMi);
        string pingMetni = _sonuc.PingBasariliMi ? $"Yanıt alındı ({_sonuc.PingGecikmeMs} ms)" : "ICMP yanıtı yok / engelli";

        ozetDuzen.Controls.Add(Etiket(
            $"Hedef: {_sonuc.VarlikAdi} ({_sonuc.IpAdresi})  ·  Ping: {pingMetni}  ·  Açık Port: {acikSayisi}/{_sonuc.PortSonuclari.Count}",
            new Font("Segoe UI Semibold", 9.75f)), 0, 0);

        string tlsMetni = _sonuc.TlsBilgisi == null
            ? "TLS/SSL: HTTPS (443) servisi kapalı olduğu için sertifika denetimi uygulanmadı."
            : $"TLS/SSL ({_sonuc.TlsBilgisi.HedefHost}): {_sonuc.TlsBilgisi.DurumMesaji}";
        Color tlsRenk = _sonuc.TlsBilgisi?.ZayifVeyaSuresiYaklasanMi == true
            ? Color.FromArgb(198, 40, 40)
            : _sonuc.TlsBilgisi?.BasariliMi == true
                ? Color.FromArgb(21, 128, 61)
                : Color.Gray;
        ozetDuzen.Controls.Add(Etiket(tlsMetni, new Font("Segoe UI", 9.25f), tlsRenk), 0, 1);

        string bulguOzet = _sonuc.GuvenlikBulgulari.Count == 0
            ? "Önemli açık port veya sertifika riski tespit edilmedi."
            : $"Tespit Edilen Güvenlik Bulgusu: {_sonuc.GuvenlikBulgulari.Count} adet (Aşağıdan tek tıkla zafiyete dönüştürebilirsiniz).";
        ozetDuzen.Controls.Add(Etiket(
            bulguOzet,
            new Font("Segoe UI Semibold", 9f),
            _sonuc.GuvenlikBulgulari.Count > 0 ? Color.FromArgb(194, 65, 12) : Color.FromArgb(21, 128, 61)), 0, 2);

        grpOzet.Controls.Add(ozetDuzen);

        // Orta Tablo: Port Sonuçları
        var grpPortlar = new GroupControl { Text = "Kritik TCP Port Tarama Sonuçları", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var grid = new GridControl { Dock = DockStyle.Fill };
        var view = new GridView(grid);
        grid.MainView = view;
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ColumnAutoWidth = true;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.RowHeight = 30;

        grid.DataSource = _sonuc.PortSonuclari.Select(p => new
        {
            p.Port,
            Servis = p.ServisAdi,
            Durum = p.AcikMi ? "AÇIK" : "Kapalı",
            Risk = p.AcikMi && p.RiskliPortMu ? "Yüksek Risk" : p.AcikMi ? "İncele" : "-",
            Aciklama = p.GuvenlikNotu
        }).ToList();

        view.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == "Durum" && e.CellValue?.ToString() == "AÇIK")
            {
                e.Appearance.ForeColor = Color.FromArgb(21, 128, 61);
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            }
            else if (e.Column.FieldName == "Risk" && e.CellValue?.ToString() == "Yüksek Risk")
            {
                e.Appearance.ForeColor = Color.FromArgb(198, 40, 40);
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            }
        };

        view.PopulateColumns();
        if (view.Columns["Port"] != null) { view.Columns["Port"].Caption = "TCP Port"; view.Columns["Port"].Width = 85; }
        if (view.Columns["Servis"] != null) { view.Columns["Servis"].Caption = "Servis"; view.Columns["Servis"].Width = 105; }
        if (view.Columns["Durum"] != null) { view.Columns["Durum"].Caption = "Durum"; view.Columns["Durum"].Width = 85; }
        if (view.Columns["Risk"] != null) { view.Columns["Risk"].Caption = "Risk Seviyesi"; view.Columns["Risk"].Width = 120; }
        if (view.Columns["Aciklama"] != null) { view.Columns["Aciklama"].Caption = "Güvenlik Değerlendirmesi"; view.Columns["Aciklama"].Width = 480; }

        grpPortlar.Controls.Add(grid);

        // Alt Buton Çubuğu
        var altPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 10, 0, 4)
        };

        var btnKapat = new SimpleButton { Text = "Kapat", Width = 100, Height = 34 };
        btnKapat.Click += (_, _) => Close();

        var btnZafiyeteDonustur = new SimpleButton
        {
            Text = "Bulguları Zafiyete Dönüştür",
            Width = 285,
            Height = 36,
            Enabled = _sonuc.GuvenlikBulgulari.Count > 0,
            Margin = new Padding(0, 0, 10, 0)
        };
        btnZafiyeteDonustur.Click += (_, _) => BulgulariZafiyeteDonustur();

        altPanel.Controls.Add(btnKapat);
        altPanel.Controls.Add(btnZafiyeteDonustur);

        anaPanel.Controls.Add(grpPortlar);
        anaPanel.Controls.Add(grpOzet);
        anaPanel.Controls.Add(altPanel);
        Controls.Add(anaPanel);
    }

    private void BulgulariZafiyeteDonustur()
    {
        int eklenen = 0;
        int sayac = DateTime.Now.Millisecond % 800 + 100;

        foreach (string bulgu in _sonuc.GuvenlikBulgulari)
        {
            try
            {
                bool tlsMi = bulgu.StartsWith("TLS", StringComparison.OrdinalIgnoreCase);
                var zafiyet = new Zafiyet
                {
                    CveKodu = $"ZAF-{DateTime.Now.Year}-{sayac++}",
                    Baslik = bulgu.Length > 180 ? bulgu[..180] : bulgu,
                    Aciklama = $"Otomatik güvenlik yüzeyi ve TLS taraması ({_sonuc.TaramaZamani:dd.MM.yyyy HH:mm}) sırasında tespit edildi.\n{bulgu}",
                    Kategori = tlsMi ? ZafiyetKategorisi.Kriptografi : ZafiyetKategorisi.Ag,
                    CvssSkoru = tlsMi ? 6.5 : 7.4,
                    Durum = ZafiyetDurumu.Acik,
                    SiberVarlikId = _sonuc.VarlikId,
                    TespitTarihi = DateTime.Now
                };

                _zafiyetService.ZafiyetEkle(zafiyet, "Canlı yüzey denetimi bulgusundan otomatik oluşturuldu.");
                eklenen++;
            }
            catch
            {
                // Mükerrer kayıt varsa atla
            }
        }

        if (eklenen > 0)
        {
            ZafiyetOlusturulduMu = true;
            XtraMessageBox.Show($"{eklenen} güvenlik bulgusu Zafiyet Yönetimi tablosuna eklendi.", "Bulgu Aktarımı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
