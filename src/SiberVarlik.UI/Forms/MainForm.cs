using System.Diagnostics;
using System.IO;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraPrinting;
using SiberVarlik.Business.Security;
using SiberVarlik.Business.Strategies;
using SiberVarlik.Core.DTOs;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Interfaces;
using SiberVarlik.Data.Backup;
using SiberVarlik.Data.Context;

namespace SiberVarlik.UI.Forms;

public class MainForm : XtraForm
{
    private readonly IAppDbContextFactory _dbFactory;
    private readonly IVarlikService _varlikService;
    private readonly IZafiyetService _zafiyetService;
    private readonly ISorumluService _sorumluService;
    private readonly IDenetimService _denetimService;
    private readonly IYapayZekaServisi _yapayZekaServisi;

    // Çerçeve ve Gezinme
    private AccordionControl _sidebar = null!;
    private NavigationFrame _navFrame = null!;
    private LabelControl _lblSayfaBaslik = null!;
    private LabelControl _lblSayfaAltBaslik = null!;
    private LabelControl _lblDurumBilgisi = null!;

    // 1. Genel Bakış (Dashboard)
    private LabelControl _lblToplamVarlik = null!;
    private LabelControl _lblAcikZafiyet = null!;
    private LabelControl _lblKritikZafiyet = null!;
    private LabelControl _lblSlaIhlal = null!;
    private LabelControl _lblCozumOrani = null!;
    private ComboBoxEdit _cmbStrateji = null!;
    private ChartControl _chartSeviye = null!;
    private ChartControl _chartRisk = null!;
    private GridControl _gridRiskliVarliklar = null!;
    private GridView _viewRiskliVarliklar = null!;

    // 2. Siber Varlıklar
    private ComboBoxEdit _cmbVarlikTipFiltre = null!;
    private GridControl _gridVarliklar = null!;
    private GridView _viewVarliklar = null!;
    private LabelControl _lblVarlikDetay = null!;

    // 3. Zafiyet Yönetimi
    private ComboBoxEdit _cmbZafiyetDurumFiltre = null!;
    private GridControl _gridZafiyetler = null!;
    private GridView _viewZafiyetler = null!;
    private GridControl _gridAksiyonlar = null!;
    private GridView _viewAksiyonlar = null!;

    // 4. Güvenlik Ekibi (Sorumlular)
    private GridControl _gridSorumlular = null!;
    private GridView _viewSorumlular = null!;

    // 5. Yapay Zeka Asistanı
    private LabelControl _lblAiMod = null!;
    private TextEdit _txtAiSoru = null!;
    private MemoEdit _txtAiSohbet = null!;
    private SimpleButton _btnAiSor = null!;

    // 7. Ayarlar ve Denetim Günlüğü
    private ComboBoxEdit _cmbAiSaglayici = null!;
    private TextEdit _txtApiKey = null!;
    private TextEdit _txtAiModel = null!;
    private LabelControl _lblAiSaglayiciNot = null!;
    private GridControl _gridDenetim = null!;
    private GridView _viewDenetim = null!;

    // Önbellek verileri
    private List<Core.Entities.SiberVarlik> _sonVarliklar = new();
    private List<Zafiyet> _sonZafiyetler = new();
    private List<SorumluOzetDto> _sonSorumluOzetleri = new();
    private DashboardOzetDto _sonOzet = new();

    public MainForm(
        IAppDbContextFactory dbFactory,
        IVarlikService varlikService,
        IZafiyetService zafiyetService,
        ISorumluService sorumluService,
        IDenetimService denetimService,
        IYapayZekaServisi yapayZekaServisi)
    {
        _dbFactory = dbFactory;
        _varlikService = varlikService;
        _zafiyetService = zafiyetService;
        _sorumluService = sorumluService;
        _denetimService = denetimService;
        _yapayZekaServisi = yapayZekaServisi;

        Text = "Siber Varlık ve Zafiyet Yönetim Sistemi";
        Size = new Size(1420, 880);
        MinimumSize = new Size(1160, 720);
        StartPosition = FormStartPosition.CenterScreen;

        ArayuzuOlustur();
        TumVerileriYenile();
    }

    private static SimpleButton ButonOlustur(string metin, EventHandler tiklama)
    {
        var btn = new SimpleButton
        {
            Text = metin,
            Height = 34,
            Margin = new Padding(0, 0, 8, 6)
        };
        int olculen = TextRenderer.MeasureText(metin, btn.Appearance.Font).Width + 42;
        btn.Width = Math.Max(92, olculen);
        btn.Click += tiklama;
        return btn;
    }

    private static LabelControl EtiketOlustur(string metin, Font? font = null, Color? renk = null)
    {
        var lbl = new LabelControl
        {
            Text = metin,
            AutoSizeMode = LabelAutoSizeMode.Default
        };
        lbl.Appearance.Options.UseTextOptions = true;
        lbl.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        if (font != null) lbl.Appearance.Font = font;
        if (renk.HasValue) lbl.Appearance.ForeColor = renk.Value;
        return lbl;
    }

    private void ArayuzuOlustur()
    {
        // Sol Gezinme Menüsü (DevExpress AccordionControl)
        _sidebar = new AccordionControl
        {
            Dock = DockStyle.Fill,
            ScrollBarMode = ScrollBarMode.Auto,
            AllowItemSelection = true
        };

        var markaPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 82,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(16, 12, 12, 8)
        };
        var markaDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        markaDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        markaDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var lblMarka = EtiketOlustur("SİBER VARLIK", new Font("Segoe UI Semibold", 12f));
        var lblAltMarka = EtiketOlustur("Zafiyet ve Risk Yönetimi", new Font("Segoe UI", 8.75f), Color.Gray);
        lblAltMarka.Margin = new Padding(0, 4, 0, 0);

        markaDuzen.Controls.Add(lblMarka, 0, 0);
        markaDuzen.Controls.Add(lblAltMarka, 0, 1);
        markaPanel.Controls.Add(markaDuzen);

        var solKapsayici = new PanelControl { Dock = DockStyle.Left, Width = 248, BorderStyle = BorderStyles.Simple };
        solKapsayici.Controls.Add(_sidebar);
        solKapsayici.Controls.Add(markaPanel);

        // Sağ Ana Alan
        var sagAlan = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder };

        // Üst Başlık Çubuğu (High-DPI uyumlu TableLayoutPanel)
        var ustBar = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 84,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(20, 12, 20, 10)
        };

        var baslikDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        baslikDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        baslikDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _lblSayfaBaslik = EtiketOlustur("Genel Bakış", new Font("Segoe UI Semibold", 14f));
        _lblSayfaAltBaslik = EtiketOlustur("Kurumsal siber varlık, açık zafiyet ve SLA risk özeti", new Font("Segoe UI", 9f), Color.Gray);
        _lblSayfaAltBaslik.Margin = new Padding(0, 4, 0, 0);

        baslikDuzen.Controls.Add(_lblSayfaBaslik, 0, 0);
        baslikDuzen.Controls.Add(_lblSayfaAltBaslik, 0, 1);

        var sagAksiyonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 10, 0, 0),
            WrapContents = false
        };

        var btnYenile = ButonOlustur("Yenile", (_, _) => TumVerileriYenile());
        btnYenile.Margin = new Padding(8, 0, 0, 0);

        var tglTema = new ToggleSwitch { Width = 185, Height = 30, Margin = new Padding(0, 2, 0, 0) };
        tglTema.Properties.OffText = "Açık Tema";
        tglTema.Properties.OnText = "Koyu Tema";
        tglTema.Toggled += (_, _) =>
        {
            if (tglTema.IsOn)
                UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Darkness);
            else
                UserLookAndFeel.Default.SetSkinStyle("WXI");
        };

        sagAksiyonPanel.Controls.Add(btnYenile);
        sagAksiyonPanel.Controls.Add(tglTema);

        ustBar.Controls.Add(baslikDuzen);
        ustBar.Controls.Add(sagAksiyonPanel);

        // Alt Durum Çubuğu
        var altBar = new PanelControl { Dock = DockStyle.Bottom, Height = 30, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(16, 5, 16, 5) };
        _lblDurumBilgisi = EtiketOlustur("Hazır", new Font("Segoe UI", 8.5f), Color.Gray);
        _lblDurumBilgisi.Dock = DockStyle.Left;

        var lblVeritabani = EtiketOlustur($"SQLite: {Path.GetFileName(_dbFactory.VeritabaniYolu)}", new Font("Segoe UI", 8.5f), Color.Gray);
        lblVeritabani.Dock = DockStyle.Right;

        altBar.Controls.Add(_lblDurumBilgisi);
        altBar.Controls.Add(lblVeritabani);

        // Sayfalar (NavigationFrame)
        _navFrame = new NavigationFrame { Dock = DockStyle.Fill, AllowTransitionAnimation = DefaultBoolean.False };
        _navFrame.Pages.Add(SayfaOlustur("Dashboard", GenelBakisSayfasiOlustur()));
        _navFrame.Pages.Add(SayfaOlustur("Varliklar", VarliklarSayfasiOlustur()));
        _navFrame.Pages.Add(SayfaOlustur("Zafiyetler", ZafiyetlerSayfasiOlustur()));
        _navFrame.Pages.Add(SayfaOlustur("Sorumlular", SorumlularSayfasiOlustur()));
        _navFrame.Pages.Add(SayfaOlustur("YapayZeka", YapayZekaSayfasiOlustur()));
        _navFrame.Pages.Add(SayfaOlustur("Raporlar", RaporlarSayfasiOlustur()));
        _navFrame.Pages.Add(SayfaOlustur("Ayarlar", AyarlarSayfasiOlustur()));

        MenuOgeleriniDoldur();

        sagAlan.Controls.Add(_navFrame);
        sagAlan.Controls.Add(ustBar);
        sagAlan.Controls.Add(altBar);

        Controls.Add(sagAlan);
        Controls.Add(solKapsayici);
    }

    private static NavigationPage SayfaOlustur(string ad, Control icerik)
    {
        var page = new NavigationPage { Caption = ad, Padding = new Padding(18, 6, 18, 12) };
        icerik.Dock = DockStyle.Fill;
        page.Controls.Add(icerik);
        return page;
    }

    private void MenuOgeleriniDoldur()
    {
        var grpYonetim = new AccordionControlElement { Text = "ENVANTER VE RİSK", Style = ElementStyle.Group, Expanded = true };
        grpYonetim.Elements.Add(MenuOgesi("Genel Bakış", 0, "Kurumsal siber varlık, açık zafiyet ve SLA risk özeti"));
        grpYonetim.Elements.Add(MenuOgesi("Siber Varlıklar", 1, "Sunucu, ağ cihazı, web uygulaması ve veritabanı envanteri"));
        grpYonetim.Elements.Add(MenuOgesi("Zafiyet Yönetimi", 2, "CVE kayıtları, CVSS derecelendirmesi, SLA takibi ve aksiyon geçmişi"));
        grpYonetim.Elements.Add(MenuOgesi("Güvenlik Ekibi", 3, "Sorumlu personel yönetimi ve zafiyet iş yükü dağılımı"));

        var grpOperasyon = new AccordionControlElement { Text = "ANALİZ VE SİSTEM", Style = ElementStyle.Group, Expanded = true };
        grpOperasyon.Elements.Add(MenuOgesi("Yapay Zeka Asistanı", 4, "Yerleşik ML.NET ve çoklu ücretsiz LLM sağlayıcılı güvenlik analizi"));
        grpOperasyon.Elements.Add(MenuOgesi("Raporlar ve Yedekleme", 5, "Yönetici HTML, güvenli CSV, PDF baskı önizleme ve SQLite yedekleme"));
        grpOperasyon.Elements.Add(MenuOgesi("Ayarlar ve Denetim", 6, "Yapay zeka sağlayıcı yapılandırması ve sistem denetim günlüğü (Audit Log)"));

        _sidebar.Elements.Add(grpYonetim);
        _sidebar.Elements.Add(grpOperasyon);
        _sidebar.SelectedElement = grpYonetim.Elements[0];
    }

    private AccordionControlElement MenuOgesi(string baslik, int sayfaIndex, string altBaslik)
    {
        var el = new AccordionControlElement { Text = baslik, Style = ElementStyle.Item };
        el.Click += (_, _) =>
        {
            _navFrame.SelectedPageIndex = sayfaIndex;
            _lblSayfaBaslik.Text = baslik;
            _lblSayfaAltBaslik.Text = altBaslik;
            if (sayfaIndex == 6) DenetimGunlugunuYenile();
        };
        return el;
    }

    // ==================== 1. GENEL BAKIŞ (DASHBOARD) ====================
    private Control GenelBakisSayfasiOlustur()
    {
        var kok = new PanelControl { BorderStyle = BorderStyles.NoBorder };

        // Üst strateji seçici barı (FlowLayoutPanel ile sıfır çakışma)
        var ustSecim = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 10)
        };
        var lblStrateji = EtiketOlustur("Risk Hesaplama Stratejisi (Strategy Pattern):");
        lblStrateji.Margin = new Padding(0, 7, 12, 0);

        _cmbStrateji = new ComboBoxEdit { Width = 310 };
        _cmbStrateji.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbStrateji.Properties.Items.AddRange(new object[]
        {
            "SLA Ağırlıklı Kurumsal Risk",
            "Standart CVSS × Varlık Çarpanı"
        });
        _cmbStrateji.SelectedIndex = 0;
        _cmbStrateji.SelectedIndexChanged += (_, _) =>
        {
            IRiskHesaplamaStratejisi strateji = _cmbStrateji.SelectedIndex == 0
                ? new SlaAgirlikliKurumsalRiskStratejisi()
                : new StandartCvssRiskStratejisi();
            _zafiyetService.RiskStratejisiDegistir(strateji);
            TumVerileriYenile();
        };
        ustSecim.Controls.Add(lblStrateji);
        ustSecim.Controls.Add(_cmbStrateji);

        // 5 sade metrik kartı
        var kpiPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 108,
            ColumnCount = 5,
            RowCount = 1,
            Padding = new Padding(0, 0, 0, 10)
        };
        for (int i = 0; i < 5; i++)
            kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));

        _lblToplamVarlik = SadeKpiKarti(kpiPanel, 0, "TOPLAM VARLIK", Color.FromArgb(37, 99, 235));
        _lblAcikZafiyet = SadeKpiKarti(kpiPanel, 1, "AÇIK ZAFİYET", Color.FromArgb(217, 119, 6));
        _lblKritikZafiyet = SadeKpiKarti(kpiPanel, 2, "KRİTİK AÇIK", Color.FromArgb(198, 40, 40));
        _lblSlaIhlal = SadeKpiKarti(kpiPanel, 3, "SLA İHLALİ", Color.FromArgb(153, 27, 27));
        _lblCozumOrani = SadeKpiKarti(kpiPanel, 4, "ÇÖZÜM ORANI", Color.FromArgb(21, 128, 61));

        // Grafikler (DevExpress ChartControl)
        var grafikPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 250,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 0, 0, 10)
        };
        grafikPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
        grafikPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));

        _chartSeviye = new ChartControl { Dock = DockStyle.Fill, BorderOptions = { Visibility = DefaultBoolean.False } };
        var grpGrafik1 = new GroupControl { Text = "Açık Zafiyetlerin Kritiklik Dağılımı", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
        grpGrafik1.Controls.Add(_chartSeviye);

        _chartRisk = new ChartControl { Dock = DockStyle.Fill, BorderOptions = { Visibility = DefaultBoolean.False } };
        var grpGrafik2 = new GroupControl { Text = "Varlık Bazlı Risk Skoru Karşılaştırması", Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0) };
        grpGrafik2.Controls.Add(_chartRisk);

        grafikPanel.Controls.Add(grpGrafik1, 0, 0);
        grafikPanel.Controls.Add(grpGrafik2, 1, 0);

        // Alt Tablo: En Riskli Varlıklar
        var grpRiskTablo = new GroupControl { Text = "Varlık Risk Sıralaması (Polimorfik Risk Çarpanı ve SLA Etkisi)", Dock = DockStyle.Fill };
        (_gridRiskliVarliklar, _viewRiskliVarliklar) = GridOlustur(aramaPaneliGoster: false);
        _viewRiskliVarliklar.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == "SlaIhlalSayisi" && Convert.ToInt32(e.CellValue ?? 0) > 0)
            {
                e.Appearance.ForeColor = Color.FromArgb(185, 28, 28);
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            }
        };
        grpRiskTablo.Controls.Add(_gridRiskliVarliklar);

        kok.Controls.Add(grpRiskTablo);
        kok.Controls.Add(grafikPanel);
        kok.Controls.Add(kpiPanel);
        kok.Controls.Add(ustSecim);
        return kok;
    }

    private static LabelControl SadeKpiKarti(TableLayoutPanel parent, int col, string baslik, Color vurguRengi)
    {
        var kart = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(col == 0 ? 0 : 8, 0, 0, 0), BorderStyle = BorderStyles.Simple };
        var serit = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = vurguRengi };

        var icDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(12, 10, 8, 8)
        };
        icDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        icDuzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var lblBaslik = EtiketOlustur(baslik, new Font("Segoe UI Semibold", 8f), Color.Gray);
        var lblDeger = EtiketOlustur("0", new Font("Segoe UI Semibold", 20f), vurguRengi);
        lblDeger.Margin = new Padding(0, 4, 0, 0);

        icDuzen.Controls.Add(lblBaslik, 0, 0);
        icDuzen.Controls.Add(lblDeger, 0, 1);

        kart.Controls.Add(icDuzen);
        kart.Controls.Add(serit);
        parent.Controls.Add(kart, col, 0);
        return lblDeger;
    }

    // ==================== 2. SİBER VARLIKLAR ====================
    private Control VarliklarSayfasiOlustur()
    {
        var kok = new PanelControl { BorderStyle = BorderStyles.NoBorder };

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(0, 4, 0, 8)
        };

        toolbar.Controls.Add(ButonOlustur("Yeni Varlık", (_, _) => VarlikEkle()));
        toolbar.Controls.Add(ButonOlustur("Düzenle", (_, _) => VarlikDuzenle()));
        toolbar.Controls.Add(ButonOlustur("Sil", (_, _) => VarlikSil()));
        toolbar.Controls.Add(ButonOlustur("Erişilebilirlik Testi (Ping/Port)", async (_, _) => await SeciliVarlikSaglikKontroluAsync()));
        toolbar.Controls.Add(ButonOlustur("Excel (.xlsx)", (_, _) => GridDisaAktar(_viewVarliklar, "SiberVarliklar.xlsx", true)));
        toolbar.Controls.Add(ButonOlustur("Baskı Önizleme", (_, _) => GridBaskiOnizleme(_gridVarliklar, "Siber Varlık Envanteri")));

        _cmbVarlikTipFiltre = new ComboBoxEdit { Width = 170, Margin = new Padding(8, 4, 0, 6) };
        _cmbVarlikTipFiltre.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbVarlikTipFiltre.Properties.Items.AddRange(new object[] { "Tümü", "Sunucu", "Ağ Cihazı", "Web Uygulaması", "Veritabanı" });
        _cmbVarlikTipFiltre.SelectedIndex = 0;
        _cmbVarlikTipFiltre.SelectedIndexChanged += (_, _) => VarlikTablosunuDoldur();
        toolbar.Controls.Add(_cmbVarlikTipFiltre);

        (_gridVarliklar, _viewVarliklar) = GridOlustur();
        _viewVarliklar.DoubleClick += (_, _) => VarlikDuzenle();
        _viewVarliklar.FocusedRowChanged += (_, _) => SeciliVarlikDetayGuncelle();

        var detayPanel = new GroupControl { Text = "Seçili Varlık Polimorfik Teknik Özeti", Dock = DockStyle.Bottom, Height = 82, Padding = new Padding(12, 8, 12, 8) };
        _lblVarlikDetay = EtiketOlustur("Detayları görmek için listeden bir varlık seçiniz.", new Font("Segoe UI", 9.5f));
        _lblVarlikDetay.Dock = DockStyle.Fill;
        _lblVarlikDetay.AutoSizeMode = LabelAutoSizeMode.None;
        detayPanel.Controls.Add(_lblVarlikDetay);

        kok.Controls.Add(_gridVarliklar);
        kok.Controls.Add(detayPanel);
        kok.Controls.Add(toolbar);
        return kok;
    }

    // ==================== 3. ZAFİYET YÖNETİMİ ====================
    private Control ZafiyetlerSayfasiOlustur()
    {
        var kok = new PanelControl { BorderStyle = BorderStyles.NoBorder };

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(0, 4, 0, 8)
        };

        toolbar.Controls.Add(ButonOlustur("Yeni Zafiyet", (_, _) => ZafiyetEkle()));
        toolbar.Controls.Add(ButonOlustur("Düzenle", (_, _) => ZafiyetDuzenle()));
        toolbar.Controls.Add(ButonOlustur("Çözüldü İşaretle", (_, _) => ZafiyetCozulduIsaretle()));
        toolbar.Controls.Add(ButonOlustur("Aksiyon Notu", (_, _) => ZafiyetAksiyonNotuEkle()));
        toolbar.Controls.Add(ButonOlustur("Sil", (_, _) => ZafiyetSil()));
        toolbar.Controls.Add(ButonOlustur("AI Çözüm Önerisi", async (_, _) => await SeciliZafiyetIcinAiOnerisiAlAsync()));
        toolbar.Controls.Add(ButonOlustur("Güvenli CSV", (_, _) => GuvenliCsvDisaAktar()));
        toolbar.Controls.Add(ButonOlustur("PDF Rapor", (_, _) => GridDisaAktar(_viewZafiyetler, "ZafiyetRaporu.pdf", false)));

        _cmbZafiyetDurumFiltre = new ComboBoxEdit { Width = 160, Margin = new Padding(6, 4, 0, 6) };
        _cmbZafiyetDurumFiltre.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbZafiyetDurumFiltre.Properties.Items.AddRange(new object[] { "Tümü", "Sadece Açıklar", "SLA İhlalleri", "Çözülenler" });
        _cmbZafiyetDurumFiltre.SelectedIndex = 0;
        _cmbZafiyetDurumFiltre.SelectedIndexChanged += (_, _) => ZafiyetTablosunuDoldur();
        toolbar.Controls.Add(_cmbZafiyetDurumFiltre);

        var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 420 };

        (_gridZafiyetler, _viewZafiyetler) = GridOlustur();
        _viewZafiyetler.FocusedRowChanged += (_, _) => SeciliZafiyetAksiyonlariniYukle();
        _viewZafiyetler.DoubleClick += (_, _) => ZafiyetDuzenle();
        _viewZafiyetler.RowCellStyle += ZafiyetSatirRenklendir;

        var grpAksiyon = new GroupControl { Text = "Seçili Zafiyetin Aksiyon ve İyileştirme Geçmişi", Dock = DockStyle.Fill };
        (_gridAksiyonlar, _viewAksiyonlar) = GridOlustur(aramaPaneliGoster: false);
        grpAksiyon.Controls.Add(_gridAksiyonlar);

        split.Panel1.Controls.Add(_gridZafiyetler);
        split.Panel2.Controls.Add(grpAksiyon);

        kok.Controls.Add(split);
        kok.Controls.Add(toolbar);
        return kok;
    }

    private void ZafiyetSatirRenklendir(object sender, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName == "Seviye")
        {
            string val = e.CellValue?.ToString() ?? string.Empty;
            if (val == nameof(KritiklikSeviyesi.Kritik))
            {
                e.Appearance.ForeColor = Color.FromArgb(185, 28, 28);
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            }
            else if (val == nameof(KritiklikSeviyesi.Yuksek))
            {
                e.Appearance.ForeColor = Color.FromArgb(194, 65, 12);
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            }
        }
        else if (e.Column.FieldName == "SlaDurumu" && (e.CellValue?.ToString()?.Contains("İhlal") ?? false))
        {
            e.Appearance.ForeColor = Color.FromArgb(185, 28, 28);
            e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
        }
        else if (e.Column.FieldName == "Durum" && e.CellValue?.ToString() == nameof(ZafiyetDurumu.Cozuldu))
        {
            e.Appearance.ForeColor = Color.FromArgb(21, 128, 61);
        }
    }

    // ==================== 4. GÜVENLİK EKİBİ (SORUMLULAR) ====================
    private Control SorumlularSayfasiOlustur()
    {
        var kok = new PanelControl { BorderStyle = BorderStyles.NoBorder };

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(0, 4, 0, 8)
        };
        toolbar.Controls.Add(ButonOlustur("Yeni Sorumlu", (_, _) => SorumluEkle()));
        toolbar.Controls.Add(ButonOlustur("Düzenle", (_, _) => SorumluDuzenle()));
        toolbar.Controls.Add(ButonOlustur("Sil", (_, _) => SorumluSil()));

        (_gridSorumlular, _viewSorumlular) = GridOlustur();
        _viewSorumlular.DoubleClick += (_, _) => SorumluDuzenle();

        kok.Controls.Add(_gridSorumlular);
        kok.Controls.Add(toolbar);
        return kok;
    }

    // ==================== 5. YAPAY ZEKA ASİSTANI ====================
    private Control YapayZekaSayfasiOlustur()
    {
        var kok = new PanelControl { BorderStyle = BorderStyles.NoBorder };

        var ustPanel = new PanelControl { Dock = DockStyle.Top, AutoSize = true, BorderStyle = BorderStyles.Simple, Padding = new Padding(14, 12, 14, 10) };

        var ustDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 3
        };
        ustDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        ustDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        ustDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _lblAiMod = EtiketOlustur($"Aktif Mod: {_yapayZekaServisi.AktifModAdi}", new Font("Segoe UI Semibold", 9.5f), Color.FromArgb(37, 99, 235));
        _lblAiMod.Margin = new Padding(0, 0, 0, 10);

        var soruSatiri = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 1 };
        soruSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        soruSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        soruSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _txtAiSoru = new TextEdit { Dock = DockStyle.Fill, Margin = new Padding(0, 3, 10, 0) };
        _txtAiSoru.Properties.NullValuePrompt = "Doğal dilde soru yazın (Örn: SLA süresi aşan kritik zafiyetler için bugün ne yapmalıyız?)";
        _txtAiSoru.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await AiAsistanaSorAsync(_txtAiSoru.Text);
            }
        };

        _btnAiSor = ButonOlustur("Analiz Et", async (_, _) => await AiAsistanaSorAsync(_txtAiSoru.Text));
        var btnTemizle = ButonOlustur("Temizle", (_, _) => _txtAiSohbet.Text = string.Empty);
        btnTemizle.Margin = new Padding(0, 0, 0, 6);

        soruSatiri.Controls.Add(_txtAiSoru, 0, 0);
        soruSatiri.Controls.Add(_btnAiSor, 1, 0);
        soruSatiri.Controls.Add(btnTemizle, 2, 0);

        var hizliPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 6, 0, 0) };
        hizliPanel.Controls.Add(ButonOlustur("Kritik Risk Özeti", async (_, _) => await AiAsistanaSorAsync("Sistemdeki en kritik riskleri ve öncelik sırasını özetle.")));
        hizliPanel.Controls.Add(ButonOlustur("SLA İhlal Analizi", async (_, _) => await AiAsistanaSorAsync("SLA süresini aşan açık zafiyetleri listele ve acil müdahale sırası oluştur.")));
        hizliPanel.Controls.Add(ButonOlustur("Haftalık Yama Planı", async (_, _) => await AiAsistanaSorAsync("Açık zafiyetler için haftalık önceliklendirilmiş yama planı hazırla.")));
        hizliPanel.Controls.Add(ButonOlustur("Yönetici Özeti", async (_, _) => await AiAsistanaSorAsync("Üst yönetim için mevcut siber güvenlik duruşunu 5 maddede özetle.")));

        ustDuzen.Controls.Add(_lblAiMod, 0, 0);
        ustDuzen.Controls.Add(soruSatiri, 0, 1);
        ustDuzen.Controls.Add(hizliPanel, 0, 2);
        ustPanel.Controls.Add(ustDuzen);

        _txtAiSohbet = new MemoEdit
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Properties = { Appearance = { Font = new Font("Consolas", 9.75f) }, ScrollBars = ScrollBars.Vertical }
        };
        _txtAiSohbet.Text = "Yapay Zeka Güvenlik Asistanı hazır (Yerleşik ML.NET modeli sıfır ayar ile aktif).\r\nCanlı veritabanı özetini kullanarak yukarıdaki hızlı analiz şablonlarını hemen test edebilir veya kendi sorunuzu sorabilirsiniz.\r\n";

        kok.Controls.Add(_txtAiSohbet);
        kok.Controls.Add(ustPanel);
        return kok;
    }

    // ==================== 6. RAPORLAR VE YEDEKLEME ====================
    private Control RaporlarSayfasiOlustur()
    {
        var kok = new PanelControl { BorderStyle = BorderStyles.NoBorder };

        var kartlar = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(4), AutoScroll = true };

        void RaporKartiEkle(string baslik, string aciklama, string butonMetni, Action islem)
        {
            var grp = new GroupControl { Text = baslik, Size = new Size(375, 186), Margin = new Padding(0, 0, 14, 14) };
            var icDuzen = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(12, 10, 12, 12)
            };
            icDuzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            icDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lbl = EtiketOlustur(aciklama, new Font("Segoe UI", 9.25f), Color.Gray);
            lbl.Dock = DockStyle.Fill;
            lbl.AutoSizeMode = LabelAutoSizeMode.Vertical;

            var btn = ButonOlustur(butonMetni, (_, _) => islem());
            btn.Margin = new Padding(0, 8, 0, 0);

            icDuzen.Controls.Add(lbl, 0, 0);
            icDuzen.Controls.Add(btn, 0, 1);
            grp.Controls.Add(icDuzen);
            kartlar.Controls.Add(grp);
        }

        RaporKartiEkle(
            "Yönetici Özet Raporu (HTML)",
            "KPI özetleri, polimorfik risk sıralaması ve zafiyet listesini XSS korumalı şık HTML rapor olarak dışa aktarır.",
            "HTML Rapor Oluştur",
            YoneticiHtmlRaporuDisaAktar);

        RaporKartiEkle(
            "Güvenli Zafiyet Listesi (CSV)",
            "CSV Formula Injection (=, +, -, @) koruması uygulanmış temiz CSV tablosu üretir.",
            "Güvenli CSV Aktar",
            GuvenliCsvDisaAktar);

        RaporKartiEkle(
            "DevExpress Baskı ve PDF Önizleme",
            "Zafiyet tablosunu DevExpress PrintingSystem önizleme penceresinde açar; PDF veya yazıcıya aktarabilirsiniz.",
            "Baskı Önizlemeyi Aç",
            () => GridBaskiOnizleme(_gridZafiyetler, "Zafiyet Yönetimi Raporu"));

        RaporKartiEkle(
            "SQLite Canlı Veritabanı Yedekleme",
            "SQLite Online Backup API ile aktif bağlantı bozulmadan veritabanının eksiksiz yedeğini alır.",
            "Veritabanı Yedeği Al (.db)",
            VeritabaniYedegiAl);

        kok.Controls.Add(kartlar);
        return kok;
    }

    // ==================== 7. AYARLAR VE DENETİM GÜNLÜĞÜ ====================
    private Control AyarlarSayfasiOlustur()
    {
        var kok = new PanelControl { BorderStyle = BorderStyles.NoBorder };
        var mevcutAyar = YerelAyarYoneticisi.YapayZekaAyarlariniOku();

        var grpAi = new GroupControl
        {
            Text = "Yapay Zeka Sağlayıcı Yapılandırması (ML.NET Yerleşik + Ücretsiz Bulut / Yerel LLM)",
            Dock = DockStyle.Top,
            Height = 250
        };

        var formDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5,
            Padding = new Padding(14, 10, 14, 10)
        };
        formDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165));
        formDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        for (int i = 0; i < 5; i++)
            formDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _cmbAiSaglayici = new ComboBoxEdit { Width = 320, Margin = new Padding(0, 0, 0, 8) };
        _cmbAiSaglayici.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbAiSaglayici.Properties.Items.AddRange(new object[] { "Auto", "Groq", "OpenRouter", "Gemini", "Ollama" });
        _cmbAiSaglayici.SelectedItem = mevcutAyar.Saglayici;
        if (_cmbAiSaglayici.SelectedIndex < 0) _cmbAiSaglayici.SelectedIndex = 0;

        _txtApiKey = new TextEdit { Width = 520, Margin = new Padding(0, 0, 0, 8) };
        _txtApiKey.Properties.UseSystemPasswordChar = true;

        _txtAiModel = new TextEdit { Width = 320, Text = mevcutAyar.Model, Margin = new Padding(0, 0, 0, 8) };

        _lblAiSaglayiciNot = EtiketOlustur(string.Empty, new Font("Segoe UI", 8.5f), Color.Gray);
        _lblAiSaglayiciNot.Margin = new Padding(0, 0, 0, 8);

        void SaglayiciSecimiGuncelle(bool modelVarsayilanaSifirla)
        {
            string s = _cmbAiSaglayici.SelectedItem?.ToString() ?? "Auto";
            bool anahtarGerekli = s is "Groq" or "OpenRouter" or "Gemini";
            _txtApiKey.Enabled = anahtarGerekli;
            _txtAiModel.Enabled = s != "Auto";

            if (modelVarsayilanaSifirla)
                _txtAiModel.Text = YerelAyarYoneticisi.VarsayilanModelGetir(s);

            _txtApiKey.Properties.NullValuePrompt = !anahtarGerekli
                ? "Bu mod için API anahtarı gerekmez"
                : _yapayZekaServisi.BulutApiAktifMi
                    ? "Kayıtlı anahtar mevcut (değiştirmek için yenisini girin)"
                    : "Yalnızca yerel %LocalAppData% klasörüne kaydedilir (Git'e yüklenmez)";

            _lblAiSaglayiciNot.Text = s switch
            {
                "Groq" => "Groq (Ücretsiz & Çok Hızlı): console.groq.com adresinden ücretsiz anahtar alabilirsiniz (llama-3.3-70b-versatile).",
                "OpenRouter" => "OpenRouter (Ücretsiz Modeller): openrouter.ai üzerinden ücretsiz anahtar ile ':free' modellerini kullanabilirsiniz.",
                "Gemini" => "Google Gemini (Ücretsiz Katman): aistudio.google.com üzerinden ücretsiz anahtar alabilirsiniz (x-goog-api-key başlığı ile güvenli).",
                "Ollama" => "Ollama (Yerel Ücretsiz LLM): Bilgisayarınızda Ollama çalışıyorsa anahtar olmadan http://localhost:11434 üzerinden bağlanır.",
                _ => "Auto Modu: Sıfır ayar ile yerleşik ML.NET makine öğrenmesi ve akıllı analiz motoru anında çalışır."
            };
        }

        _cmbAiSaglayici.SelectedIndexChanged += (_, _) => SaglayiciSecimiGuncelle(modelVarsayilanaSifirla: true);
        SaglayiciSecimiGuncelle(modelVarsayilanaSifirla: false);

        var butonSatiri = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 2, 0, 0) };
        butonSatiri.Controls.Add(ButonOlustur("Ayarları Kaydet", (_, _) =>
        {
            try
            {
                string saglayici = _cmbAiSaglayici.SelectedItem?.ToString() ?? "Auto";
                string? girilenAnahtar = string.IsNullOrWhiteSpace(_txtApiKey.Text)
                    ? YerelAyarYoneticisi.YapayZekaAyarlariniOku().ApiKey
                    : _txtApiKey.Text;
                if (saglayici is "Auto" or "Ollama")
                    girilenAnahtar = string.Empty;

                YerelAyarYoneticisi.YapayZekaAyarlariniKaydet(saglayici, girilenAnahtar, _txtAiModel.Text);
                _yapayZekaServisi.YapilandirmayiYenile();
                _lblAiMod.Text = $"Aktif Mod: {_yapayZekaServisi.AktifModAdi}";
                _denetimService.KayitEkle(DenetimOlayTipi.Guncelleme, "Ayarlar", null, $"Yapay zeka sağlayıcısı güncellendi: {saglayici}");
                DenetimGunlugunuYenile();
                XtraMessageBox.Show($"Yapılandırma kaydedildi.\nAktif Mod: {_yapayZekaServisi.AktifModAdi}", "Ayarlar", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }));

        butonSatiri.Controls.Add(ButonOlustur("Bağlantıyı Test Et", async (_, _) =>
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                var (basarili, mesaj) = await _yapayZekaServisi.BaglantiyiTestEtAsync();
                XtraMessageBox.Show(mesaj, "Yapay Zeka Bağlantı Testi", MessageBoxButtons.OK, basarili ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }));

        butonSatiri.Controls.Add(ButonOlustur("Varsayılana Sıfırla (ML.NET)", (_, _) =>
        {
            _cmbAiSaglayici.SelectedItem = "Auto";
            _txtApiKey.Text = string.Empty;
            YerelAyarYoneticisi.YapayZekaAyarlariniKaydet("Auto", string.Empty, YerelAyarYoneticisi.VarsayilanOllamaModel);
            _yapayZekaServisi.YapilandirmayiYenile();
            _lblAiMod.Text = $"Aktif Mod: {_yapayZekaServisi.AktifModAdi}";
            XtraMessageBox.Show("Yerleşik ML.NET (Auto) moduna geçildi.", "Ayarlar", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }));

        void SatirEkle(int satir, string etiket, Control kontrol)
        {
            var lbl = EtiketOlustur(etiket);
            lbl.Margin = new Padding(0, 6, 8, 8);
            formDuzen.Controls.Add(lbl, 0, satir);
            formDuzen.Controls.Add(kontrol, 1, satir);
        }

        SatirEkle(0, "Yapay Zeka Sağlayıcısı:", _cmbAiSaglayici);
        SatirEkle(1, "API Anahtarı:", _txtApiKey);
        SatirEkle(2, "Model Adı:", _txtAiModel);
        formDuzen.Controls.Add(_lblAiSaglayiciNot, 1, 3);
        formDuzen.Controls.Add(butonSatiri, 1, 4);

        grpAi.Controls.Add(formDuzen);

        var grpDenetim = new GroupControl { Text = "Sistem Denetim Günlüğü (Audit Log — Son 200 İşlem)", Dock = DockStyle.Fill, Padding = new Padding(8) };
        (_gridDenetim, _viewDenetim) = GridOlustur();
        grpDenetim.Controls.Add(_gridDenetim);

        kok.Controls.Add(grpDenetim);
        kok.Controls.Add(grpAi);
        return kok;
    }

    private static (GridControl Grid, GridView View) GridOlustur(bool aramaPaneliGoster = true)
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        var view = new GridView(grid);
        grid.MainView = view;
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsView.ColumnAutoWidth = false;
        view.OptionsFind.AlwaysVisible = aramaPaneliGoster;
        view.OptionsView.ShowAutoFilterRow = aramaPaneliGoster;
        view.RowHeight = 30;
        return (grid, view);
    }

    private static void SutunlariOptimizeEt(GridView view)
    {
        view.BestFitColumns();
        foreach (DevExpress.XtraGrid.Columns.GridColumn col in view.Columns)
        {
            col.Width = Math.Clamp(col.Width + 18, 75, 480);
        }
    }

    // ==================== VERİ YENİLEME VE GRAFİKLER ====================
    private void TumVerileriYenile()
    {
        try
        {
            _sonVarliklar = _varlikService.TumVarliklariGetir();
            _sonZafiyetler = _zafiyetService.TumZafiyetleriGetir();
            _sonSorumluOzetleri = _sorumluService.SorumluOzetleriniGetir();
            _sonOzet = _zafiyetService.DashboardOzetiGetir();

            // KPI Kartları
            _lblToplamVarlik.Text = _sonOzet.ToplamVarlikSayisi.ToString();
            _lblAcikZafiyet.Text = _sonOzet.AcikZafiyetSayisi.ToString();
            _lblKritikZafiyet.Text = _sonOzet.KritikAcikZafiyetSayisi.ToString();
            _lblSlaIhlal.Text = _sonOzet.SlaIhlalSayisi.ToString();
            _lblCozumOrani.Text = $"%{_sonOzet.CozumOraniYuzde:0.0}";

            GrafikleriGuncelle();

            _gridRiskliVarliklar.DataSource = _sonOzet.EnRiskliVarliklar;
            SutunlariOptimizeEt(_viewRiskliVarliklar);

            VarlikTablosunuDoldur();
            ZafiyetTablosunuDoldur();

            _gridSorumlular.DataSource = _sonSorumluOzetleri;
            SutunlariOptimizeEt(_viewSorumlular);

            DenetimGunlugunuYenile();
            _lblDurumBilgisi.Text = $"Son güncelleme: {DateTime.Now:HH:mm:ss} · Strateji: {_sonOzet.AktifRiskStratejisi} · Ort. CVSS: {_sonOzet.OrtalamaCvss:0.00}";
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Veriler yüklenirken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void GrafikleriGuncelle()
    {
        // 1. Kritiklik Dağılımı (Doughnut)
        _chartSeviye.Series.Clear();
        var seriSeviye = new Series("Kritiklik", ViewType.Doughnut);
        var renkler = new Dictionary<KritiklikSeviyesi, Color>
        {
            [KritiklikSeviyesi.Kritik] = Color.FromArgb(198, 40, 40),
            [KritiklikSeviyesi.Yuksek] = Color.FromArgb(217, 119, 6),
            [KritiklikSeviyesi.Orta] = Color.FromArgb(37, 99, 235),
            [KritiklikSeviyesi.Dusuk] = Color.FromArgb(21, 128, 61)
        };

        foreach (var kv in _sonOzet.SeviyeDagilimi)
        {
            if (kv.Value <= 0) continue;
            var pt = new SeriesPoint(kv.Key.ToString(), kv.Value) { Color = renkler[kv.Key] };
            seriSeviye.Points.Add(pt);
        }
        seriSeviye.Label.TextPattern = "{A}: {V}";
        if (seriSeviye.View is DoughnutSeriesView dv)
            dv.HoleRadiusPercent = 58;
        _chartSeviye.Series.Add(seriSeviye);
        _chartSeviye.Legend.Visibility = DefaultBoolean.True;

        // 2. Varlık Risk Skoru (Bar Chart)
        _chartRisk.Series.Clear();
        var seriRisk = new Series("Risk Skoru", ViewType.Bar);
        foreach (var v in _sonOzet.EnRiskliVarliklar.Take(6))
        {
            string kisaAd = v.VarlikAdi.Length > 24 ? v.VarlikAdi[..24] + "…" : v.VarlikAdi;
            var pt = new SeriesPoint(kisaAd, v.ToplamRiskSkoru)
            {
                Color = v.ToplamRiskSkoru >= 15 ? Color.FromArgb(198, 40, 40)
                    : v.ToplamRiskSkoru >= 8 ? Color.FromArgb(217, 119, 6)
                    : Color.FromArgb(37, 99, 235)
            };
            seriRisk.Points.Add(pt);
        }
        seriRisk.LabelsVisibility = DefaultBoolean.True;
        _chartRisk.Series.Add(seriRisk);
        _chartRisk.Legend.Visibility = DefaultBoolean.False;
        if (_chartRisk.Diagram is XYDiagram diagram)
        {
            diagram.Rotated = true;
            diagram.AxisX.Label.Font = new Font("Segoe UI", 8.5f);
        }
    }

    private void VarlikTablosunuDoldur()
    {
        string filtre = _cmbVarlikTipFiltre.SelectedItem?.ToString() ?? "Tümü";
        var kaynak = filtre == "Tümü"
            ? _sonVarliklar
            : _sonVarliklar.Where(v => v.VarlikTipiAdi == filtre).ToList();

        _gridVarliklar.DataSource = kaynak.Select(v => new
        {
            v.Id,
            Tip = v.VarlikTipiAdi,
            v.Ad,
            v.IpAdresi,
            v.Lokasyon,
            v.Kritiklik,
            v.Durum,
            AcikZafiyet = v.Zafiyetler.Count(z => z.Durum != ZafiyetDurumu.Cozuldu && z.Durum != ZafiyetDurumu.RiskKabulEdildi),
            RiskCarpani = v.RiskCarpaniHesapla(),
            VarsayilanPort = v.VarsayilanTaramaPortuGetir()
        }).ToList();
        SutunlariOptimizeEt(_viewVarliklar);
        SeciliVarlikDetayGuncelle();
    }

    private void SeciliVarlikDetayGuncelle()
    {
        int? id = SeciliIdGetir(_viewVarliklar);
        var varlik = id.HasValue ? _sonVarliklar.FirstOrDefault(v => v.Id == id.Value) : null;
        if (varlik == null)
        {
            _lblVarlikDetay.Text = "Detayları görmek için listeden bir varlık seçiniz.";
            return;
        }

        var aciklar = varlik.Zafiyetler.Where(z => z.Durum != ZafiyetDurumu.Cozuldu && z.Durum != ZafiyetDurumu.RiskKabulEdildi);
        double skor = _zafiyetService.AktifStrateji.VarlikRiskSkoruHesapla(varlik, aciklar);
        _lblVarlikDetay.Text = $"{varlik.TeknikOzetGetir()}  |  Polimorfik Çarpan: {varlik.RiskCarpaniHesapla():0.00}x  |  Aktif Strateji Risk Skoru: {skor:0.00}";
    }

    private void ZafiyetTablosunuDoldur()
    {
        string filtre = _cmbZafiyetDurumFiltre.SelectedItem?.ToString() ?? "Tümü";
        IEnumerable<Zafiyet> kaynak = _sonZafiyetler;

        if (filtre == "Sadece Açıklar")
            kaynak = kaynak.Where(z => z.Durum != ZafiyetDurumu.Cozuldu && z.Durum != ZafiyetDurumu.RiskKabulEdildi);
        else if (filtre == "SLA İhlalleri")
            kaynak = kaynak.Where(z => z.SlaIhlaliVarMi);
        else if (filtre == "Çözülenler")
            kaynak = kaynak.Where(z => z.Durum == ZafiyetDurumu.Cozuldu);

        _gridZafiyetler.DataSource = kaynak.Select(z => new
        {
            z.Id,
            z.CveKodu,
            z.Baslik,
            z.Kategori,
            CVSS = z.CvssSkoru,
            Seviye = z.HesaplananSeviye,
            z.Durum,
            SlaDurumu = z.Durum == ZafiyetDurumu.Cozuldu ? "Kapandı"
                : z.SlaIhlaliVarMi ? $"SLA İhlali ({z.HedefCozumTarihi:dd.MM})"
                : $"Hedefte ({z.HedefCozumTarihi:dd.MM})",
            Varlik = z.SiberVarlik?.Ad ?? "-",
            Sorumlu = z.Sorumlu?.AdSoyad ?? "Atanmadı",
            Tespit = z.TespitTarihi.ToString("dd.MM.yyyy")
        }).ToList();
        SutunlariOptimizeEt(_viewZafiyetler);
        SeciliZafiyetAksiyonlariniYukle();
    }

    private void DenetimGunlugunuYenile()
    {
        var kayitlar = _denetimService.SonKayitlariGetir(200);
        _gridDenetim.DataSource = kayitlar.Select(k => new
        {
            Tarih = k.OlayTarihi.ToString("dd.MM.yyyy HH:mm:ss"),
            Olay = k.OlayTipi,
            k.HedefVarlik,
            k.HedefId,
            k.Kullanici,
            k.Aciklama
        }).ToList();
        SutunlariOptimizeEt(_viewDenetim);
    }

    private static int? SeciliIdGetir(GridView view)
    {
        if (view.FocusedRowHandle < 0) return null;
        object? val = view.GetFocusedRowCellValue("Id");
        return val != null ? Convert.ToInt32(val) : null;
    }

    // ==================== CRUD VE OPERASYON İŞLEMLERİ ====================
    private void VarlikEkle()
    {
        using var form = new VarlikEditForm();
        if (form.ShowDialog(this) == DialogResult.OK && form.SonucVarlik != null)
        {
            try
            {
                _varlikService.VarlikEkle(form.SonucVarlik);
                TumVerileriYenile();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void VarlikDuzenle()
    {
        int? id = SeciliIdGetir(_viewVarliklar);
        if (!id.HasValue) return;

        var varlik = _varlikService.VarlikGetir(id.Value);
        using var form = new VarlikEditForm(varlik);
        if (form.ShowDialog(this) == DialogResult.OK && form.SonucVarlik != null)
        {
            try
            {
                _varlikService.VarlikGuncelle(form.SonucVarlik);
                TumVerileriYenile();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Güncelleme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void VarlikSil()
    {
        int? id = SeciliIdGetir(_viewVarliklar);
        if (!id.HasValue) return;

        if (XtraMessageBox.Show("Seçili siber varlığı ve bağlı tüm zafiyet kayıtlarını silmek istediğinize emin misiniz?",
            "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            _varlikService.VarlikSil(id.Value);
            TumVerileriYenile();
        }
    }

    private async Task SeciliVarlikSaglikKontroluAsync()
    {
        int? id = SeciliIdGetir(_viewVarliklar);
        if (!id.HasValue)
        {
            XtraMessageBox.Show("Lütfen test edilecek varlığı seçiniz.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            Cursor = Cursors.WaitCursor;
            _lblDurumBilgisi.Text = "Erişilebilirlik testi çalışıyor...";
            var sonuc = await _varlikService.VarlikSaglikKontroluYapAsync(id.Value, 1500);
            DenetimGunlugunuYenile();
            XtraMessageBox.Show(
                $"Varlık: {sonuc.VarlikAdi}\nIP: {sonuc.IpAdresi}\nTest Edilen Port: TCP/{sonuc.TestEdilenPort}\n\nSonuç: {sonuc.OzetMesaj}",
                "Erişilebilirlik Kontrol Sonucu",
                MessageBoxButtons.OK,
                sonuc.PingBasariliMi || sonuc.PortAcikMi ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Erişilebilirlik testi başarısız oldu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void ZafiyetEkle()
    {
        var sorumlular = _sorumluService.TumSorumlulariGetir();
        using var form = new ZafiyetEditForm(_sonVarliklar, sorumlular, null, _yapayZekaServisi);
        if (form.ShowDialog(this) == DialogResult.OK && form.SonucZafiyet != null)
        {
            try
            {
                _zafiyetService.ZafiyetEkle(form.SonucZafiyet, form.AksiyonNotu);
                TumVerileriYenile();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void ZafiyetDuzenle()
    {
        int? id = SeciliIdGetir(_viewZafiyetler);
        if (!id.HasValue) return;

        var zafiyet = _zafiyetService.ZafiyetGetir(id.Value);
        var sorumlular = _sorumluService.TumSorumlulariGetir();
        using var form = new ZafiyetEditForm(_sonVarliklar, sorumlular, zafiyet, _yapayZekaServisi);
        if (form.ShowDialog(this) == DialogResult.OK && form.SonucZafiyet != null)
        {
            try
            {
                _zafiyetService.ZafiyetGuncelle(form.SonucZafiyet, form.AksiyonNotu);
                TumVerileriYenile();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Güncelleme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void ZafiyetCozulduIsaretle()
    {
        int? id = SeciliIdGetir(_viewZafiyetler);
        if (!id.HasValue) return;

        _zafiyetService.ZafiyetDurumGuncelle(id.Value, ZafiyetDurumu.Cozuldu, null, "Zafiyet yamalandı ve doğrulama tamamlandı.");
        TumVerileriYenile();
    }

    private void ZafiyetAksiyonNotuEkle()
    {
        int? id = SeciliIdGetir(_viewZafiyetler);
        if (!id.HasValue) return;

        string? not = XtraInputBox.Show("Zafiyet geçmişine eklenecek aksiyon veya doğrulama notunu yazınız:", "Aksiyon Notu Ekle", string.Empty);
        if (string.IsNullOrWhiteSpace(not)) return;

        try
        {
            _zafiyetService.ZafiyetAksiyonNotuEkle(id.Value, AksiyonTipi.NotEkleme, null, not);
            SeciliZafiyetAksiyonlariniYukle();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ZafiyetSil()
    {
        int? id = SeciliIdGetir(_viewZafiyetler);
        if (!id.HasValue) return;

        if (XtraMessageBox.Show("Seçili zafiyet kaydını silmek istediğinize emin misiniz?",
            "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            _zafiyetService.ZafiyetSil(id.Value);
            TumVerileriYenile();
        }
    }

    private void SeciliZafiyetAksiyonlariniYukle()
    {
        int? id = SeciliIdGetir(_viewZafiyetler);
        if (!id.HasValue)
        {
            _gridAksiyonlar.DataSource = null;
            return;
        }

        var aksiyonlar = _zafiyetService.ZafiyetAksiyonlariniGetir(id.Value);
        _gridAksiyonlar.DataSource = aksiyonlar.Select(a => new
        {
            Tarih = a.AksiyonTarihi.ToString("dd.MM.yyyy HH:mm"),
            Islem = a.AksiyonTipi,
            Sorumlu = a.Sorumlu?.AdSoyad ?? "-",
            a.Notlar
        }).ToList();
        SutunlariOptimizeEt(_viewAksiyonlar);
    }

    private void SorumluEkle()
    {
        using var form = new SorumluEditForm();
        if (form.ShowDialog(this) == DialogResult.OK && form.SonucSorumlu != null)
        {
            try
            {
                _sorumluService.SorumluEkle(form.SonucSorumlu);
                TumVerileriYenile();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void SorumluDuzenle()
    {
        int? id = SeciliIdGetir(_viewSorumlular);
        if (!id.HasValue) return;

        var sorumlu = _sorumluService.SorumluGetir(id.Value);
        using var form = new SorumluEditForm(sorumlu);
        if (form.ShowDialog(this) == DialogResult.OK && form.SonucSorumlu != null)
        {
            try
            {
                _sorumluService.SorumluGuncelle(form.SonucSorumlu);
                TumVerileriYenile();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Güncelleme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void SorumluSil()
    {
        int? id = SeciliIdGetir(_viewSorumlular);
        if (!id.HasValue) return;

        if (XtraMessageBox.Show("Seçili sorumluyu silmek istediğinize emin misiniz? Atanmış zafiyetler 'Atanmadı' olarak güncellenir.",
            "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            _sorumluService.SorumluSil(id.Value);
            TumVerileriYenile();
        }
    }

    // ==================== YAPAY ZEKA VE DIŞA AKTARMA ====================
    private async Task SeciliZafiyetIcinAiOnerisiAlAsync()
    {
        int? id = SeciliIdGetir(_viewZafiyetler);
        if (!id.HasValue)
        {
            XtraMessageBox.Show("Lütfen önce listeden bir zafiyet seçiniz.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            Cursor = Cursors.WaitCursor;
            var zafiyet = _zafiyetService.ZafiyetGetir(id.Value);
            string oneri = await _yapayZekaServisi.ZafiyetCozumOnerisiUretAsync(zafiyet);
            XtraMessageBox.Show(oneri, $"Yapay Zeka Çözüm Önerisi — {zafiyet.CveKodu}", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Yapay zeka önerisi alınırken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private async Task AiAsistanaSorAsync(string soru)
    {
        if (string.IsNullOrWhiteSpace(soru)) return;

        try
        {
            _btnAiSor.Enabled = false;
            Cursor = Cursors.WaitCursor;
            var aciklar = _sonZafiyetler
                .Where(z => z.Durum != ZafiyetDurumu.Cozuldu && z.Durum != ZafiyetDurumu.RiskKabulEdildi)
                .ToList();

            string yanit = await _yapayZekaServisi.GuvenlikAsistaniSorAsync(soru, _sonOzet, aciklar);
            string blok = $"[{DateTime.Now:HH:mm:ss}] SORU: {soru.Trim()}\r\n{yanit.Replace("\n", Environment.NewLine)}\r\n{new string('-', 72)}\r\n\r\n";
            _txtAiSohbet.Text = blok + _txtAiSohbet.Text;
            _txtAiSoru.Text = string.Empty;
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Asistan yanıtı alınırken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _btnAiSor.Enabled = true;
            Cursor = Cursors.Default;
        }
    }

    private void GridDisaAktar(GridView view, string varsayilanDosya, bool excelMi)
    {
        using var dialog = new SaveFileDialog
        {
            FileName = varsayilanDosya,
            Filter = excelMi ? "Excel Dosyası (*.xlsx)|*.xlsx" : "PDF Dosyası (*.pdf)|*.pdf"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            if (excelMi) view.ExportToXlsx(dialog.FileName);
            else view.ExportToPdf(dialog.FileName);

            _denetimService.KayitEkle(DenetimOlayTipi.DisaAktarma, "Rapor", null, $"Tablo dışa aktarıldı: {Path.GetFileName(dialog.FileName)}");
            XtraMessageBox.Show($"Rapor kaydedildi:\n{dialog.FileName}", "Dışa Aktarma", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void GridBaskiOnizleme(GridControl grid, string raporBasligi)
    {
        using var ps = new PrintingSystem();
        using var link = new PrintableComponentLink(ps)
        {
            Component = grid,
            Landscape = true
        };
        link.PageHeaderFooter = new PageHeaderFooter(
            new PageHeaderArea(new[] { raporBasligi, string.Empty, DateTime.Now.ToString("dd.MM.yyyy HH:mm") }, new Font("Segoe UI Semibold", 10f), BrickAlignment.Near),
            new PageFooterArea(new[] { "Siber Varlık ve Zafiyet Yönetim Sistemi", string.Empty, "Sayfa [Page # / Pages #]" }, new Font("Segoe UI", 8.5f), BrickAlignment.Near));
        link.CreateDocument();
        link.ShowRibbonPreviewDialog(UserLookAndFeel.Default);
    }

    private void GuvenliCsvDisaAktar()
    {
        using var dialog = new SaveFileDialog
        {
            FileName = $"Zafiyetler_{DateTime.Now:yyyyMMdd}.csv",
            Filter = "CSV Dosyası (*.csv)|*.csv"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            GuvenliDisaAktarimYardimcisi.ZafiyetleriGuvenliCsvAktar(dialog.FileName, _sonZafiyetler);
            _denetimService.KayitEkle(DenetimOlayTipi.DisaAktarma, "CSV", null, $"Formula-injection korumalı CSV dışa aktarıldı: {Path.GetFileName(dialog.FileName)}");
            XtraMessageBox.Show($"Güvenli CSV raporu kaydedildi:\n{dialog.FileName}", "Dışa Aktarma", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void YoneticiHtmlRaporuDisaAktar()
    {
        using var dialog = new SaveFileDialog
        {
            FileName = $"Yonetici_Guvenlik_Raporu_{DateTime.Now:yyyyMMdd}.html",
            Filter = "HTML Rapor (*.html)|*.html"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            string html = GuvenliDisaAktarimYardimcisi.YoneticiHtmlRaporuOlustur(_sonOzet, _sonZafiyetler);
            File.WriteAllText(dialog.FileName, html);
            _denetimService.KayitEkle(DenetimOlayTipi.DisaAktarma, "HTML", null, $"Yönetici HTML raporu oluşturuldu: {Path.GetFileName(dialog.FileName)}");

            if (dialog.FileName.EndsWith(".html", StringComparison.OrdinalIgnoreCase) &&
                XtraMessageBox.Show("HTML yönetici raporu oluşturuldu. Varsayılan tarayıcıda açılsın mı?",
                "Rapor Hazır", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
            }
        }
    }

    private void VeritabaniYedegiAl()
    {
        using var dialog = new SaveFileDialog
        {
            FileName = $"siber_varlik_yedek_{DateTime.Now:yyyyMMdd_HHmm}.db",
            Filter = "SQLite Veritabanı (*.db)|*.db"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            try
            {
                VeritabaniYedeklemeYardimcisi.YedekAl(_dbFactory.VeritabaniYolu, dialog.FileName);
                _denetimService.KayitEkle(DenetimOlayTipi.Yedekleme, "Veritabani", null, $"SQLite canlı yedeği alındı: {Path.GetFileName(dialog.FileName)}");
                XtraMessageBox.Show($"Veritabanı yedeği başarıyla alındı:\n{dialog.FileName}", "Yedekleme", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Yedekleme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
