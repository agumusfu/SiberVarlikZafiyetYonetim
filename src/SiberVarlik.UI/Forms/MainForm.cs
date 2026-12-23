using System.Diagnostics;
using System.IO;
using DevExpress.Data;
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
using SiberVarlik.UI.Helpers;

namespace SiberVarlik.UI.Forms;

public class MainForm : XtraForm
{
    private readonly IAppDbContextFactory _dbFactory;
    private readonly IVarlikService _varlikService;
    private readonly IZafiyetService _zafiyetService;
    private readonly ISorumluService _sorumluService;
    private readonly IDenetimService _denetimService;
    private readonly IYapayZekaServisi _yapayZekaServisi;
    private readonly INvdIstihbaratServisi _nvdServisi;
    private readonly IZafiyetIceAktarimServisi _iceAktarimServisi;
    private readonly IAgGuvenlikDenetciServisi _agDenetciServisi;

    // Çerçeve ve Gezinme
    private AccordionControl _sidebar = null!;
    private AccordionControlElement _menuAyarlar = null!;
    private NavigationFrame _navFrame = null!;
    private LabelControl _lblSayfaBaslik = null!;
    private LabelControl _lblSayfaAltBaslik = null!;
    private LabelControl _lblDurumBilgisi = null!;
    private Panel _ustAyirici = null!;

    // 1. Genel Bakış (Dashboard)
    private LabelControl _lblDurusSkoru = null!;
    private LabelControl _lblDurusMetni = null!;
    private ProgressBarControl _prgDurusSkoru = null!;
    private Panel _seritDurus = null!;
    private LabelControl _lblToplamVarlik = null!;
    private LabelControl _lblAcikZafiyet = null!;
    private LabelControl _lblKritikSla = null!;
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
    private ComboBoxEdit _cmbHizliSaglayici = null!;
    private ComboBoxEdit _cmbHizliModel = null!;
    private SimpleButton _btnHizliOllamaTara = null!;
    private TextEdit _txtAiSoru = null!;
    private MemoEdit _txtAiSohbet = null!;
    private SimpleButton _btnAiSor = null!;

    // 7. Ayarlar ve Denetim Günlüğü
    private ComboBoxEdit _cmbAiSaglayici = null!;
    private TextEdit _txtApiKey = null!;
    private ComboBoxEdit _cmbAiModel = null!;
    private SimpleButton _btnAyarOllamaTara = null!;
    private LabelControl _lblAiSaglayiciNot = null!;
    private GridControl _gridDenetim = null!;
    private GridView _viewDenetim = null!;

    private bool _aiArayuzSenkronizeEdiliyor;
    private bool _koyuTemaAktif;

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
        IYapayZekaServisi yapayZekaServisi,
        INvdIstihbaratServisi nvdServisi,
        IZafiyetIceAktarimServisi iceAktarimServisi,
        IAgGuvenlikDenetciServisi agDenetciServisi)
    {
        _dbFactory = dbFactory;
        _varlikService = varlikService;
        _zafiyetService = zafiyetService;
        _sorumluService = sorumluService;
        _denetimService = denetimService;
        _yapayZekaServisi = yapayZekaServisi;
        _nvdServisi = nvdServisi;
        _iceAktarimServisi = iceAktarimServisi;
        _agDenetciServisi = agDenetciServisi;

        Text = "Siber Varlık ve Zafiyet Yönetim Sistemi";
        Icon = LogoUretici.UygulamaIkonuOlustur();
        Size = new Size(1460, 900);
        MinimumSize = new Size(1200, 740);
        StartPosition = FormStartPosition.CenterScreen;

        ArayuzuOlustur();
        AiSecicileriniSenkronizeEt();
        TumVerileriYenile();
    }

    private static SimpleButton ButonOlustur(string metin, EventHandler tiklama, bool birincilVurgu = false)
    {
        var btn = new SimpleButton
        {
            Text = metin,
            Height = 36,
            Margin = new Padding(0, 0, 8, 6)
        };
        if (birincilVurgu)
        {
            btn.Appearance.Font = new Font("Segoe UI Semibold", 9.25f);
            btn.Appearance.Options.UseFont = true;
        }
        int olculen = TextRenderer.MeasureText(metin, btn.Appearance.Font).Width + 44;
        btn.Width = Math.Max(94, olculen);
        btn.Click += tiklama;
        return btn;
    }

    /// <summary>
    /// High-DPI ortamlarında DevExpress LabelControl metinlerinin üstten/alttan kırpılmasını kesin olarak önler.
    /// </summary>
    private static LabelControl EtiketOlustur(string metin, Font? font = null, Color? renk = null)
    {
        Font etkinFont = font ?? WindowsFormsSettings.DefaultFont;
        int satirYuksekligi = TextRenderer.MeasureText("AyĞİŞÖÜçğ", etkinFont).Height + 8;

        var lbl = new LabelControl
        {
            Text = metin,
            AutoSizeMode = LabelAutoSizeMode.Default,
            MinimumSize = new Size(0, satirYuksekligi)
        };
        lbl.Appearance.Font = etkinFont;
        lbl.Appearance.Options.UseFont = true;
        lbl.Appearance.Options.UseTextOptions = true;
        lbl.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        lbl.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        if (renk.HasValue)
        {
            lbl.Appearance.ForeColor = renk.Value;
            lbl.Appearance.Options.UseForeColor = true;
        }
        return lbl;
    }

    private void ArayuzuOlustur()
    {
        // Sol Gezinme Menüsü (DevExpress AccordionControl + Vektörel İkonlar)
        _sidebar = new AccordionControl
        {
            Dock = DockStyle.Fill,
            ScrollBarMode = ScrollBarMode.Auto,
            AllowItemSelection = true
        };
        _sidebar.Appearance.Item.Normal.Font = new Font("Segoe UI", 9.5f);
        _sidebar.Appearance.Item.Normal.Options.UseFont = true;
        _sidebar.Appearance.Item.Pressed.Font = new Font("Segoe UI Semibold", 9.5f);
        _sidebar.Appearance.Item.Pressed.Options.UseFont = true;
        _sidebar.Appearance.Group.Normal.Font = new Font("Segoe UI Semibold", 8.25f);
        _sidebar.Appearance.Group.Normal.Options.UseFont = true;

        // Sol Üst Marka ve Logo Alanı
        var markaPanel = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(0, 96),
            Padding = new Padding(14, 14, 12, 14)
        };

        var markaDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 2
        };
        markaDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        markaDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        markaDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        markaDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var picLogo = new PictureBox
        {
            Image = LogoUretici.LogoBitmapOlustur(44),
            Size = new Size(44, 44),
            SizeMode = PictureBoxSizeMode.Zoom,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 2, 12, 2)
        };

        var lblMarka = EtiketOlustur("SİBER VARLIK", new Font("Segoe UI Semibold", 11.5f));
        lblMarka.Margin = new Padding(0);

        var lblAltMarka = EtiketOlustur("Zafiyet ve Risk Yönetimi", new Font("Segoe UI", 8.5f), Color.Gray);
        lblAltMarka.Margin = new Padding(0, 2, 0, 0);

        markaDuzen.Controls.Add(picLogo, 0, 0);
        markaDuzen.SetRowSpan(picLogo, 2);
        markaDuzen.Controls.Add(lblMarka, 1, 0);
        markaDuzen.Controls.Add(lblAltMarka, 1, 1);
        markaPanel.Controls.Add(markaDuzen);

        var solKapsayici = new PanelControl { Dock = DockStyle.Left, Width = 268, BorderStyle = BorderStyles.Simple };
        solKapsayici.Controls.Add(_sidebar);
        solKapsayici.Controls.Add(markaPanel);

        // Sağ Ana Alan
        var sagAlan = new Panel { Dock = DockStyle.Fill };

        // Üst Başlık Çubuğu
        var ustBar = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(0, 92),
            Padding = new Padding(22, 14, 22, 12)
        };

        var baslikDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2
        };
        baslikDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        baslikDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _lblSayfaBaslik = EtiketOlustur("Genel Bakış", new Font("Segoe UI Semibold", 15f));
        _lblSayfaAltBaslik = EtiketOlustur("Kurumsal siber güvenlik duruşu, açık zafiyetler ve SLA risk özeti", new Font("Segoe UI", 9.25f), Color.Gray);
        _lblSayfaAltBaslik.Margin = new Padding(0, 2, 0, 0);

        baslikDuzen.Controls.Add(_lblSayfaBaslik, 0, 0);
        baslikDuzen.Controls.Add(_lblSayfaAltBaslik, 0, 1);

        var sagAksiyonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(12, 12, 0, 0),
            WrapContents = false
        };

        var btnYenile = ButonOlustur("Yenile", (_, _) => TumVerileriYenile());
        btnYenile.Margin = new Padding(8, 0, 0, 0);

        var tglTema = new ToggleSwitch { Width = 195, Height = 32, Margin = new Padding(0, 2, 0, 0) };
        tglTema.Properties.OffText = "Açık Tema";
        tglTema.Properties.OnText = "Koyu Tema";
        tglTema.Toggled += (_, _) =>
        {
            _koyuTemaAktif = tglTema.IsOn;
            if (_koyuTemaAktif)
                UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Darkness);
            else
                UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Default);

            _ustAyirici.BackColor = _koyuTemaAktif ? Color.FromArgb(48, 50, 54) : Color.FromArgb(226, 232, 240);
            _viewZafiyetler.RefreshData();
            _viewRiskliVarliklar.RefreshData();
        };

        sagAksiyonPanel.Controls.Add(btnYenile);
        sagAksiyonPanel.Controls.Add(tglTema);

        ustBar.Controls.Add(baslikDuzen);
        ustBar.Controls.Add(sagAksiyonPanel);

        _ustAyirici = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(226, 232, 240) };

        // Alt Durum Çubuğu
        var altBar = new Panel { Dock = DockStyle.Bottom, Height = 34, Padding = new Padding(20, 4, 20, 4) };
        _lblDurumBilgisi = EtiketOlustur("Hazır", new Font("Segoe UI", 8.5f), Color.Gray);
        _lblDurumBilgisi.Dock = DockStyle.Left;

        var lblVeritabani = EtiketOlustur($"SQLite: {Path.GetFileName(_dbFactory.VeritabaniYolu)} · NIST NVD 2.0 & ML.NET", new Font("Segoe UI", 8.5f), Color.Gray);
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
        sagAlan.Controls.Add(_ustAyirici);
        sagAlan.Controls.Add(ustBar);
        sagAlan.Controls.Add(altBar);

        Controls.Add(sagAlan);
        Controls.Add(solKapsayici);
    }

    private static NavigationPage SayfaOlustur(string ad, Control icerik)
    {
        var page = new NavigationPage { Caption = ad, Padding = new Padding(20, 12, 20, 12) };
        icerik.Dock = DockStyle.Fill;
        page.Controls.Add(icerik);
        return page;
    }

    private void MenuOgeleriniDoldur()
    {
        var grpYonetim = new AccordionControlElement { Text = "ENVANTER VE RİSK", Style = ElementStyle.Group, Expanded = true };
        grpYonetim.Elements.Add(MenuOgesi("Genel Bakış", "Dashboard", 0, "Kurumsal siber güvenlik duruşu, açık zafiyetler ve SLA risk özeti"));
        grpYonetim.Elements.Add(MenuOgesi("Siber Varlıklar", "Varliklar", 1, "Sunucu, ağ cihazı, web uygulaması ve veritabanı envanteri ile canlı yüzey denetimi"));
        grpYonetim.Elements.Add(MenuOgesi("Zafiyet Yönetimi", "Zafiyetler", 2, "NIST NVD 2.0 CVE istihbaratı, CVSS/SLA takibi, toplu içe aktarım ve aksiyon geçmişi"));
        grpYonetim.Elements.Add(MenuOgesi("Güvenlik Ekibi", "Ekip", 3, "Sorumlu personel yönetimi ve zafiyet iş yükü dağılımı"));

        var grpOperasyon = new AccordionControlElement { Text = "ANALİZ VE SİSTEM", Style = ElementStyle.Group, Expanded = true };
        grpOperasyon.Elements.Add(MenuOgesi("Yapay Zeka Asistanı", "YapayZeka", 4, "Google Gemini (varsayılan), yerleşik ML.NET ve alternatif ücretsiz LLM destekli analiz"));
        grpOperasyon.Elements.Add(MenuOgesi("Raporlar ve Yedekleme", "Raporlar", 5, "Yönetici HTML, güvenli CSV, tarama şablonları, baskı önizleme ve SQLite yedekleme"));
        _menuAyarlar = MenuOgesi("Ayarlar ve Denetim", "Ayarlar", 6, "Google Gemini API token yapılandırması ve sistem denetim günlüğü (Audit Log)");
        grpOperasyon.Elements.Add(_menuAyarlar);

        _sidebar.Elements.Add(grpYonetim);
        _sidebar.Elements.Add(grpOperasyon);
        _sidebar.SelectedElement = grpYonetim.Elements[0];
    }

    private AccordionControlElement MenuOgesi(string baslik, string ikonTuru, int sayfaIndex, string altBaslik)
    {
        var el = new AccordionControlElement { Text = baslik, Style = ElementStyle.Item };
        el.ImageOptions.Image = IkonUretici.MenuIkonuOlustur(ikonTuru, 18);
        el.Click += (_, _) => SayfayaGit(sayfaIndex, baslik, altBaslik, el);
        return el;
    }

    private void SayfayaGit(int sayfaIndex, string baslik, string altBaslik, AccordionControlElement? menuOgesi = null)
    {
        _navFrame.SelectedPageIndex = sayfaIndex;
        _lblSayfaBaslik.Text = baslik;
        _lblSayfaAltBaslik.Text = altBaslik;
        if (menuOgesi != null) _sidebar.SelectedElement = menuOgesi;
        if (sayfaIndex == 6) DenetimGunlugunuYenile();
    }

    // ==================== 1. GENEL BAKIŞ (DASHBOARD) ====================
    private Control GenelBakisSayfasiOlustur()
    {
        var kok = new Panel();

        var ustSecim = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Padding = new Padding(0, 0, 0, 10)
        };
        var lblStrateji = EtiketOlustur("Risk Hesaplama Stratejisi (Strategy Pattern):");
        lblStrateji.Margin = new Padding(0, 4, 12, 0);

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

        // 5 Kurumsal KPI Kartı (1. Kart: Kurumsal Güvenlik Duruş Puanı + ProgressBar)
        var kpiPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 132,
            ColumnCount = 5,
            RowCount = 1,
            Padding = new Padding(0, 0, 0, 12)
        };
        kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26f));
        for (int i = 1; i < 5; i++)
            kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18.5f));

        GuvenlikDurusKartiOlustur(kpiPanel, 0);
        _lblToplamVarlik = SadeKpiKarti(kpiPanel, 1, "TOPLAM VARLIK", Color.FromArgb(37, 99, 235));
        _lblAcikZafiyet = SadeKpiKarti(kpiPanel, 2, "AÇIK ZAFİYET", Color.FromArgb(217, 119, 6));
        _lblKritikSla = SadeKpiKarti(kpiPanel, 3, "KRİTİK / SLA İHLALİ", Color.FromArgb(198, 40, 40));
        _lblCozumOrani = SadeKpiKarti(kpiPanel, 4, "ÇÖZÜM ORANI", Color.FromArgb(21, 128, 61));

        // Grafikler (DevExpress ChartControl)
        var grafikPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 250,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 0, 0, 12)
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

        // Alt Tablo: En Riskli Varlıklar (Footer özetli)
        var grpRiskTablo = new GroupControl { Text = "Varlık Risk Sıralaması (Polimorfik Risk Çarpanı ve SLA Etkisi)", Dock = DockStyle.Fill };
        (_gridRiskliVarliklar, _viewRiskliVarliklar) = GridOlustur(aramaPaneliGoster: false, footerGoster: true);
        _viewRiskliVarliklar.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == "SlaIhlalSayisi" && Convert.ToInt32(e.CellValue ?? 0) > 0)
            {
                e.Appearance.ForeColor = Color.FromArgb(198, 40, 40);
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            }
            else if (e.Column.FieldName == "ToplamRiskSkoru" && Convert.ToDouble(e.CellValue ?? 0) >= 15.0)
            {
                e.Appearance.ForeColor = Color.FromArgb(198, 40, 40);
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

    private void GuvenlikDurusKartiOlustur(TableLayoutPanel parent, int col)
    {
        var kart = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(0), BorderStyle = BorderStyles.Simple };
        _seritDurus = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = Color.FromArgb(37, 99, 235) };

        var icDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12, 8, 12, 8)
        };
        icDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        icDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        icDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var lblBaslik = EtiketOlustur("KURUMSAL GÜVENLİK PUANI", new Font("Segoe UI Semibold", 8f), Color.Gray);
        _lblDurusSkoru = EtiketOlustur("100 / 100 · A", new Font("Segoe UI Semibold", 17f), Color.FromArgb(21, 128, 61));
        _lblDurusMetni = EtiketOlustur("Güçlü Güvenlik Duruşu", new Font("Segoe UI", 8.25f), Color.Gray);

        _prgDurusSkoru = new ProgressBarControl { Dock = DockStyle.Bottom, Height = 10 };
        _prgDurusSkoru.Properties.Minimum = 0;
        _prgDurusSkoru.Properties.Maximum = 100;
        _prgDurusSkoru.Properties.ShowTitle = false;

        icDuzen.Controls.Add(lblBaslik, 0, 0);
        icDuzen.Controls.Add(_lblDurusSkoru, 0, 1);
        icDuzen.Controls.Add(_lblDurusMetni, 0, 2);

        kart.Controls.Add(icDuzen);
        kart.Controls.Add(_prgDurusSkoru);
        kart.Controls.Add(_seritDurus);
        parent.Controls.Add(kart, col, 0);
    }

    private static LabelControl SadeKpiKarti(TableLayoutPanel parent, int col, string baslik, Color vurguRengi)
    {
        var kart = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(10, 0, 0, 0), BorderStyle = BorderStyles.Simple };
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
        lblDeger.Margin = new Padding(0, 6, 0, 0);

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
        var kok = new Panel();

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(0, 2, 0, 8)
        };

        toolbar.Controls.Add(ButonOlustur("Yeni Varlık", (_, _) => VarlikEkle(), birincilVurgu: true));
        toolbar.Controls.Add(ButonOlustur("Düzenle", (_, _) => VarlikDuzenle()));
        toolbar.Controls.Add(ButonOlustur("Sil", (_, _) => VarlikSil()));
        toolbar.Controls.Add(ButonOlustur("Güvenlik Yüzeyi ve TLS Tara", async (_, _) => await SeciliVarlikYuzeyTaramasiYapAsync(), birincilVurgu: true));
        toolbar.Controls.Add(ButonOlustur("Excel (.xlsx)", (_, _) => GridDisaAktar(_viewVarliklar, "SiberVarliklar.xlsx", true)));
        toolbar.Controls.Add(ButonOlustur("Baskı Önizleme", (_, _) => GridBaskiOnizleme(_gridVarliklar, "Siber Varlık Envanteri")));

        _cmbVarlikTipFiltre = new ComboBoxEdit { Width = 175, Margin = new Padding(8, 4, 0, 6) };
        _cmbVarlikTipFiltre.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbVarlikTipFiltre.Properties.Items.AddRange(new object[] { "Tümü", "Sunucu", "Ağ Cihazı", "Web Uygulaması", "Veritabanı" });
        _cmbVarlikTipFiltre.SelectedIndex = 0;
        _cmbVarlikTipFiltre.SelectedIndexChanged += (_, _) => VarlikTablosunuDoldur();
        toolbar.Controls.Add(_cmbVarlikTipFiltre);

        (_gridVarliklar, _viewVarliklar) = GridOlustur(footerGoster: true);
        _viewVarliklar.DoubleClick += (_, _) => VarlikDuzenle();
        _viewVarliklar.FocusedRowChanged += (_, _) => SeciliVarlikDetayGuncelle();

        var detayPanel = new GroupControl { Text = "Seçili Varlık Polimorfik Teknik Özeti", Dock = DockStyle.Bottom, Height = 96, Padding = new Padding(12, 8, 12, 8) };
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
        var kok = new Panel();

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(0, 2, 0, 8)
        };

        toolbar.Controls.Add(ButonOlustur("Yeni Zafiyet", (_, _) => ZafiyetEkle(), birincilVurgu: true));
        toolbar.Controls.Add(ButonOlustur("Düzenle", (_, _) => ZafiyetDuzenle()));
        toolbar.Controls.Add(ButonOlustur("Çözüldü İşaretle", (_, _) => ZafiyetCozulduIsaretle()));
        toolbar.Controls.Add(ButonOlustur("Aksiyon Notu", (_, _) => ZafiyetAksiyonNotuEkle()));
        toolbar.Controls.Add(ButonOlustur("Sil", (_, _) => ZafiyetSil()));
        toolbar.Controls.Add(ButonOlustur("AI Çözüm Önerisi", async (_, _) => await SeciliZafiyetIcinAiOnerisiAlAsync(), birincilVurgu: true));
        toolbar.Controls.Add(ButonOlustur("Toplu İçe Aktar (JSON/CSV)", (_, _) => ZafiyetTopluIceAktar()));
        toolbar.Controls.Add(ButonOlustur("Güvenli CSV", (_, _) => GuvenliCsvDisaAktar()));
        toolbar.Controls.Add(ButonOlustur("PDF Rapor", (_, _) => GridDisaAktar(_viewZafiyetler, "ZafiyetRaporu.pdf", false)));
        toolbar.Controls.Add(ButonOlustur("Gruplama Paneli", (_, _) =>
        {
            _viewZafiyetler.OptionsView.ShowGroupPanel = !_viewZafiyetler.OptionsView.ShowGroupPanel;
        }));

        _cmbZafiyetDurumFiltre = new ComboBoxEdit { Width = 165, Margin = new Padding(6, 4, 0, 6) };
        _cmbZafiyetDurumFiltre.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbZafiyetDurumFiltre.Properties.Items.AddRange(new object[] { "Tümü", "Sadece Açıklar", "SLA İhlalleri", "Çözülenler" });
        _cmbZafiyetDurumFiltre.SelectedIndex = 0;
        _cmbZafiyetDurumFiltre.SelectedIndexChanged += (_, _) => ZafiyetTablosunuDoldur();
        toolbar.Controls.Add(_cmbZafiyetDurumFiltre);

        var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 430 };

        (_gridZafiyetler, _viewZafiyetler) = GridOlustur(footerGoster: true);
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
                e.Appearance.ForeColor = _koyuTemaAktif ? Color.FromArgb(248, 113, 113) : Color.FromArgb(185, 28, 28);
                if (!_koyuTemaAktif) e.Appearance.BackColor = Color.FromArgb(254, 242, 242);
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            }
            else if (val == nameof(KritiklikSeviyesi.Yuksek))
            {
                e.Appearance.ForeColor = _koyuTemaAktif ? Color.FromArgb(251, 146, 60) : Color.FromArgb(194, 65, 12);
                if (!_koyuTemaAktif) e.Appearance.BackColor = Color.FromArgb(255, 247, 237);
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            }
            else if (val == nameof(KritiklikSeviyesi.Orta))
            {
                e.Appearance.ForeColor = _koyuTemaAktif ? Color.FromArgb(96, 165, 250) : Color.FromArgb(29, 78, 216);
            }
        }
        else if (e.Column.FieldName == "SlaDurumu" && (e.CellValue?.ToString()?.Contains("İhlal") ?? false))
        {
            e.Appearance.ForeColor = _koyuTemaAktif ? Color.FromArgb(248, 113, 113) : Color.FromArgb(185, 28, 28);
            e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
        }
        else if (e.Column.FieldName == "Durum" && e.CellValue?.ToString() == nameof(ZafiyetDurumu.Cozuldu))
        {
            e.Appearance.ForeColor = _koyuTemaAktif ? Color.FromArgb(74, 222, 128) : Color.FromArgb(21, 128, 61);
        }
    }

    // ==================== 4. GÜVENLİK EKİBİ (SORUMLULAR) ====================
    private Control SorumlularSayfasiOlustur()
    {
        var kok = new Panel();

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(0, 2, 0, 8)
        };
        toolbar.Controls.Add(ButonOlustur("Yeni Sorumlu", (_, _) => SorumluEkle(), birincilVurgu: true));
        toolbar.Controls.Add(ButonOlustur("Düzenle", (_, _) => SorumluDuzenle()));
        toolbar.Controls.Add(ButonOlustur("Sil", (_, _) => SorumluSil()));

        (_gridSorumlular, _viewSorumlular) = GridOlustur(footerGoster: true);
        _viewSorumlular.DoubleClick += (_, _) => SorumluDuzenle();

        kok.Controls.Add(_gridSorumlular);
        kok.Controls.Add(toolbar);
        return kok;
    }

    // ==================== 5. YAPAY ZEKA ASİSTANI ====================
    private Control YapayZekaSayfasiOlustur()
    {
        var kok = new Panel();

        var ustPanel = new PanelControl { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BorderStyle = BorderStyles.Simple, Padding = new Padding(14, 12, 14, 12) };

        var ustDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 4
        };
        for (int i = 0; i < 4; i++)
            ustDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // Satır 0: Konforlu Hızlı Sağlayıcı + Model Seçim Barı (Varsayılan: Google Gemini)
        var modelSecimBari = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0, 0, 0, 8)
        };

        var lblSag = EtiketOlustur("Sağlayıcı:");
        lblSag.Margin = new Padding(0, 5, 6, 4);

        _cmbHizliSaglayici = new ComboBoxEdit { Width = 145, Margin = new Padding(0, 2, 14, 4) };
        _cmbHizliSaglayici.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbHizliSaglayici.Properties.Items.AddRange(new object[] { "Gemini", "Groq", "OpenRouter", "Ollama", "Auto" });
        _cmbHizliSaglayici.SelectedIndexChanged += (_, _) => HizliModelSecimiDegisti(saglayiciDegisti: true);

        var lblMod = EtiketOlustur("Model:");
        lblMod.Margin = new Padding(0, 5, 6, 4);

        _cmbHizliModel = new ComboBoxEdit { Width = 310, Margin = new Padding(0, 2, 10, 4) };
        _cmbHizliModel.Properties.TextEditStyle = TextEditStyles.Standard;
        _cmbHizliModel.SelectedIndexChanged += (_, _) => HizliModelSecimiDegisti(saglayiciDegisti: false);

        _btnHizliOllamaTara = ButonOlustur("Canlı Modelleri Tara", async (_, _) => await CanliModelleriTaraVeDoldurAsync());
        _btnHizliOllamaTara.Visible = true;

        var btnApiAyar = ButonOlustur("Google Token / Ayarlar", (_, _) =>
            SayfayaGit(6, "Ayarlar ve Denetim", "Google Gemini API token yapılandırması ve sistem denetim günlüğü (Audit Log)", _menuAyarlar));

        modelSecimBari.Controls.AddRange(new Control[] { lblSag, _cmbHizliSaglayici, lblMod, _cmbHizliModel, _btnHizliOllamaTara, btnApiAyar });

        _lblAiMod = EtiketOlustur($"Aktif Mod: {_yapayZekaServisi.AktifModAdi}", new Font("Segoe UI Semibold", 9.25f), Color.FromArgb(37, 99, 235));
        _lblAiMod.Margin = new Padding(0, 0, 0, 8);

        var soruSatiri = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 1 };
        soruSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        soruSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        soruSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _txtAiSoru = new TextEdit { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 10, 0) };
        _txtAiSoru.Properties.NullValuePrompt = "Doğal dilde soru yazın (Örn: SLA süresi aşan kritik zafiyetler için bugün ne yapmalıyız?)";
        _txtAiSoru.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await AiAsistanaSorAsync(_txtAiSoru.Text);
            }
        };

        _btnAiSor = ButonOlustur("Analiz Et", async (_, _) => await AiAsistanaSorAsync(_txtAiSoru.Text), birincilVurgu: true);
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

        ustDuzen.Controls.Add(modelSecimBari, 0, 0);
        ustDuzen.Controls.Add(_lblAiMod, 0, 1);
        ustDuzen.Controls.Add(soruSatiri, 0, 2);
        ustDuzen.Controls.Add(hizliPanel, 0, 3);
        ustPanel.Controls.Add(ustDuzen);

        _txtAiSohbet = new MemoEdit
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Properties = { Appearance = { Font = new Font("Consolas", 9.75f) }, ScrollBars = ScrollBars.Vertical }
        };
        _txtAiSohbet.Text = "Yapay Zeka Güvenlik Asistanı hazır.\r\nVarsayılan sağlayıcı Google Gemini (gemini-3.5-flash-lite) olarak yapılandırılmıştır; token girilmemişse yerleşik ML.NET motoru otomatik olarak devreye girer.\r\n";

        kok.Controls.Add(_txtAiSohbet);
        kok.Controls.Add(ustPanel);
        return kok;
    }

    // ==================== 6. RAPORLAR VE YEDEKLEME ====================
    private Control RaporlarSayfasiOlustur()
    {
        var kok = new Panel();

        var kartlar = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(4), AutoScroll = true };

        void RaporKartiEkle(string baslik, string aciklama, string butonMetni, Action islem)
        {
            var grp = new GroupControl { Text = baslik, Size = new Size(392, 224), Margin = new Padding(0, 0, 14, 14) };
            var icDuzen = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(14, 12, 14, 14)
            };
            icDuzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            icDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lbl = new LabelControl
            {
                Text = aciklama,
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Padding = new Padding(0, 2, 0, 6)
            };
            lbl.Appearance.Font = new Font("Segoe UI", 9.25f);
            lbl.Appearance.ForeColor = Color.Gray;
            lbl.Appearance.Options.UseFont = true;
            lbl.Appearance.Options.UseForeColor = true;
            lbl.Appearance.Options.UseTextOptions = true;
            lbl.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
            lbl.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            lbl.Appearance.TextOptions.VAlignment = VertAlignment.Top;

            var btn = ButonOlustur(butonMetni, (_, _) => islem());
            btn.Margin = new Padding(0, 8, 0, 0);

            icDuzen.Controls.Add(lbl, 0, 0);
            icDuzen.Controls.Add(btn, 0, 1);
            grp.Controls.Add(icDuzen);
            kartlar.Controls.Add(grp);
        }

        RaporKartiEkle(
            "Yönetici Özet Raporu (HTML)",
            "Kurumsal güvenlik puanı (A-F), polimorfik risk sıralaması ve zafiyet listesini XSS korumalı şık HTML rapor olarak dışa aktarır.",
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

        RaporKartiEkle(
            "Veritabanı Yedekten Geri Yükleme",
            "Daha önce alınmış geçerli bir SQLite (.db) yedeğini başlık doğrulamasıyla güvenli biçimde geri yükler.",
            "Yedekten Geri Yükle (.db)",
            VeritabaniYedektenGeriYukle);

        RaporKartiEkle(
            "Örnek Tarama Şablonu (JSON)",
            "Harici tarayıcı çıktısı test etmek için doğrulamaya hazır örnek JSON şablonu kaydeder.",
            "Örnek JSON Şablonu Kaydet",
            OrnekJsonSablonKaydet);

        RaporKartiEkle(
            "Örnek Tarama Şablonu (CSV)",
            "Toplu zafiyet içe aktarma özelliğini denemek için örnek CSV tarama dosyası oluşturur.",
            "Örnek CSV Şablonu Kaydet",
            OrnekCsvSablonKaydet);

        kok.Controls.Add(kartlar);
        return kok;
    }

    // ==================== 7. AYARLAR VE DENETİM GÜNLÜĞÜ ====================
    private Control AyarlarSayfasiOlustur()
    {
        var kok = new Panel();

        var grpAi = new GroupControl
        {
            Text = "Yapay Zeka Token ve Model Yapılandırması (Varsayılan: Google Gemini)",
            Dock = DockStyle.Top,
            Height = 285
        };

        var formDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5,
            Padding = new Padding(14, 10, 14, 10)
        };
        formDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        formDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        for (int i = 0; i < 5; i++)
            formDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _cmbAiSaglayici = new ComboBoxEdit { Width = 340, Margin = new Padding(0, 0, 0, 8) };
        _cmbAiSaglayici.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbAiSaglayici.Properties.Items.AddRange(new object[] { "Gemini", "Groq", "OpenRouter", "Ollama", "Auto" });
        _cmbAiSaglayici.SelectedIndexChanged += (_, _) =>
        {
            if (_aiArayuzSenkronizeEdiliyor) return;
            string s = _cmbAiSaglayici.SelectedItem?.ToString() ?? "Gemini";
            ModelListesiniDoldur(_cmbAiModel, s, YerelAyarYoneticisi.VarsayilanModelGetir(s));
            AyarAlanDurumlariniGuncelle(s);
        };

        var tokenSatiri = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 8) };
        _txtApiKey = new TextEdit { Width = 460, Margin = new Padding(0, 2, 10, 0) };
        _txtApiKey.Properties.UseSystemPasswordChar = true;

        var btnGoogleTokenAl = ButonOlustur("Ücretsiz Google Token Al", (_, _) =>
        {
            Process.Start(new ProcessStartInfo("https://aistudio.google.com/apikey") { UseShellExecute = true });
        });
        tokenSatiri.Controls.Add(_txtApiKey);
        tokenSatiri.Controls.Add(btnGoogleTokenAl);

        var modelSatiri = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 8) };
        _cmbAiModel = new ComboBoxEdit { Width = 340, Margin = new Padding(0, 2, 10, 0) };
        _cmbAiModel.Properties.TextEditStyle = TextEditStyles.Standard;
        _btnAyarOllamaTara = ButonOlustur("Canlı Modelleri Tara", async (_, _) => await CanliModelleriTaraVeDoldurAsync());
        _btnAyarOllamaTara.Visible = true;
        modelSatiri.Controls.Add(_cmbAiModel);
        modelSatiri.Controls.Add(_btnAyarOllamaTara);

        _lblAiSaglayiciNot = EtiketOlustur(string.Empty, new Font("Segoe UI", 8.75f), Color.Gray);
        _lblAiSaglayiciNot.Margin = new Padding(0, 0, 0, 8);

        var butonSatiri = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 2, 0, 0) };
        butonSatiri.Controls.Add(ButonOlustur("Ayarları Kaydet", (_, _) => AiAyarlariniKaydet(bildirimGoster: true), birincilVurgu: true));

        butonSatiri.Controls.Add(ButonOlustur("Bağlantıyı Test Et", async (_, _) =>
        {
            try
            {
                // Kullanıcı Kaydet'e basmadan Test'e bastıysa mevcut formdaki token/modeli otomatik kaydet
                if (!AiAyarlariniKaydet(bildirimGoster: false))
                    return;

                Cursor = Cursors.WaitCursor;
                var (basarili, mesaj) = await _yapayZekaServisi.BaglantiyiTestEtAsync();
                AiSecicileriniSenkronizeEt();
                XtraMessageBox.Show(mesaj, "Yapay Zeka Bağlantı Testi", MessageBoxButtons.OK, basarili ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }));

        butonSatiri.Controls.Add(ButonOlustur("Tokenı Temizle (Gemini Varsayılan)", (_, _) =>
        {
            _txtApiKey.Text = string.Empty;
            YerelAyarYoneticisi.YapayZekaAyarlariniKaydet("Gemini", string.Empty, YerelAyarYoneticisi.VarsayilanGeminiModel);
            _yapayZekaServisi.YapilandirmayiYenile();
            AiSecicileriniSenkronizeEt();
            XtraMessageBox.Show("Yerel API tokenı temizlendi. Varsayılan Google Gemini profilinde yerleşik ML.NET aktif.", "Ayarlar", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }));

        void SatirEkle(int satir, string etiket, Control kontrol)
        {
            var lbl = EtiketOlustur(etiket);
            lbl.Margin = new Padding(0, 4, 14, 8);
            formDuzen.Controls.Add(lbl, 0, satir);
            formDuzen.Controls.Add(kontrol, 1, satir);
        }

        SatirEkle(0, "Yapay Zeka Sağlayıcısı:", _cmbAiSaglayici);
        SatirEkle(1, "Google / API Tokenı:", tokenSatiri);
        SatirEkle(2, "Model Seçimi:", modelSatiri);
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

    // ==================== AI SAĞLAYICI / MODEL SENKRONİZASYONU ====================
    private static void ModelListesiniDoldur(ComboBoxEdit combo, string saglayici, string? seciliModel, IEnumerable<string>? ekModeller = null)
    {
        combo.Properties.Items.Clear();
        var modeller = new List<string>(YerelAyarYoneticisi.HazirModelleriGetir(saglayici));
        if (ekModeller != null)
        {
            foreach (var m in ekModeller)
            {
                if (!modeller.Contains(m, StringComparer.OrdinalIgnoreCase))
                    modeller.Insert(0, m);
            }
        }

        foreach (var m in modeller)
            combo.Properties.Items.Add(m);

        string hedef = !string.IsNullOrWhiteSpace(seciliModel) ? seciliModel : modeller[0];
        if (!modeller.Contains(hedef, StringComparer.OrdinalIgnoreCase))
            combo.Properties.Items.Insert(0, hedef);
        combo.Text = hedef;
    }

    private void AyarAlanDurumlariniGuncelle(string saglayici)
    {
        bool anahtarGerekli = saglayici is "Gemini" or "Groq" or "OpenRouter";
        bool canliTaramaDestekli = saglayici.Equals("Ollama", StringComparison.OrdinalIgnoreCase)
            || saglayici.Equals("Gemini", StringComparison.OrdinalIgnoreCase);

        _txtApiKey.Enabled = anahtarGerekli;
        _cmbAiModel.Enabled = !saglayici.Equals("Auto", StringComparison.OrdinalIgnoreCase);
        _cmbHizliModel.Enabled = !saglayici.Equals("Auto", StringComparison.OrdinalIgnoreCase);
        _btnAyarOllamaTara.Visible = canliTaramaDestekli;
        _btnHizliOllamaTara.Visible = canliTaramaDestekli;

        _txtApiKey.Properties.NullValuePrompt = !anahtarGerekli
            ? "Bu mod için API tokenı gerekmez"
            : _yapayZekaServisi.BulutApiAktifMi
                ? "Kayıtlı token mevcut (değiştirmek için yenisini girin)"
                : "Yalnızca yerel %LocalAppData% klasörüne kaydedilir (Git'e yüklenmez)";

        _lblAiSaglayiciNot.Text = saglayici switch
        {
            "Gemini" => "Varsayılan: Google Gemini — GEMINI_API_KEY / GOOGLE_API_KEY ortam değişkeni veya yerel token ile x-goog-api-key başlığı üzerinden güvenli çalışır.",
            "Groq" => "Groq (Ücretsiz & Çok Hızlı): console.groq.com adresinden ücretsiz anahtar alabilirsiniz.",
            "OpenRouter" => "OpenRouter (Ücretsiz Modeller): openrouter.ai üzerinden ':free' modellerini kullanabilirsiniz.",
            "Ollama" => "Ollama (Yerel Ücretsiz LLM): Bilgisayarınızda Ollama açıksa anahtarsız bağlanır; 'Ollama Tara' ile yüklü modeller gelir.",
            _ => "Auto Modu: Yalnızca yerleşik ML.NET makine öğrenmesi ve akıllı analiz motorunu çevrimdışı çalıştırır."
        };
    }

    private void AiSecicileriniSenkronizeEt()
    {
        _aiArayuzSenkronizeEdiliyor = true;
        try
        {
            string saglayici = _yapayZekaServisi.AktifSaglayici;
            string model = _yapayZekaServisi.AktifModel;

            _cmbAiSaglayici.SelectedItem = saglayici;
            if (_cmbAiSaglayici.SelectedIndex < 0) _cmbAiSaglayici.SelectedIndex = 0;

            _cmbHizliSaglayici.SelectedItem = saglayici;
            if (_cmbHizliSaglayici.SelectedIndex < 0) _cmbHizliSaglayici.SelectedIndex = 0;

            ModelListesiniDoldur(_cmbAiModel, saglayici, model);
            ModelListesiniDoldur(_cmbHizliModel, saglayici, model);
            AyarAlanDurumlariniGuncelle(saglayici);
            _lblAiMod.Text = $"Aktif Mod: {_yapayZekaServisi.AktifModAdi}";
        }
        finally
        {
            _aiArayuzSenkronizeEdiliyor = false;
        }
    }

    private void HizliModelSecimiDegisti(bool saglayiciDegisti)
    {
        if (_aiArayuzSenkronizeEdiliyor) return;

        try
        {
            string saglayici = _cmbHizliSaglayici.SelectedItem?.ToString() ?? "Gemini";
            string model = saglayiciDegisti
                ? YerelAyarYoneticisi.VarsayilanModelGetir(saglayici)
                : _cmbHizliModel.Text;

            string? mevcutAnahtar = YerelAyarYoneticisi.YapayZekaAyarlariniOku().ApiKey;
            YerelAyarYoneticisi.YapayZekaAyarlariniKaydet(saglayici, mevcutAnahtar, model);
            _yapayZekaServisi.YapilandirmayiYenile();
            AiSecicileriniSenkronizeEt();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Model Seçim Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private bool AiAyarlariniKaydet(bool bildirimGoster)
    {
        try
        {
            string saglayici = _cmbAiSaglayici.SelectedItem?.ToString() ?? "Gemini";
            string? girilenAnahtar = string.IsNullOrWhiteSpace(_txtApiKey.Text)
                ? YerelAyarYoneticisi.YapayZekaAyarlariniOku().ApiKey
                : _txtApiKey.Text;
            if (saglayici is "Auto" or "Ollama")
                girilenAnahtar = string.Empty;

            YerelAyarYoneticisi.YapayZekaAyarlariniKaydet(saglayici, girilenAnahtar, _cmbAiModel.Text);
            _yapayZekaServisi.YapilandirmayiYenile();
            AiSecicileriniSenkronizeEt();

            if (bildirimGoster)
            {
                _denetimService.KayitEkle(DenetimOlayTipi.Guncelleme, "Ayarlar", null, $"Yapay zeka yapılandırıldı: {saglayici} ({_yapayZekaServisi.AktifModel})");
                DenetimGunlugunuYenile();
                XtraMessageBox.Show($"Yapılandırma kaydedildi.\nAktif Mod: {_yapayZekaServisi.AktifModAdi}", "Ayarlar", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            return true;
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    private async Task CanliModelleriTaraVeDoldurAsync()
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            string saglayici = _cmbAiSaglayici.SelectedItem?.ToString() ?? _yapayZekaServisi.AktifSaglayici;

            if (saglayici.Equals("Gemini", StringComparison.OrdinalIgnoreCase))
            {
                string? anahtar = !string.IsNullOrWhiteSpace(_txtApiKey.Text)
                    ? _txtApiKey.Text
                    : YerelAyarYoneticisi.YapayZekaAyarlariniOku().ApiKey;

                if (string.IsNullOrWhiteSpace(anahtar))
                {
                    XtraMessageBox.Show("Google modellerini listelemek için önce Ayarlar kısmından Google API tokenınızı giriniz.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var geminiModelleri = await _yapayZekaServisi.CanliGeminiModelleriniGetirAsync(anahtar);
                if (geminiModelleri.Count == 0)
                {
                    XtraMessageBox.Show("Google API üzerinden aktif model listesi alınamadı. Tokenınızı ve internet bağlantınızı kontrol edin.", "Google Model Taraması", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _aiArayuzSenkronizeEdiliyor = true;
                try
                {
                    ModelListesiniDoldur(_cmbAiModel, "Gemini", _cmbAiModel.Text, geminiModelleri);
                    ModelListesiniDoldur(_cmbHizliModel, "Gemini", _cmbHizliModel.Text, geminiModelleri);
                }
                finally
                {
                    _aiArayuzSenkronizeEdiliyor = false;
                }

                XtraMessageBox.Show($"Google hesabınızla uyumlu {geminiModelleri.Count} aktif metin modeli listeye eklendi.", "Google Modelleri", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var bulunanlar = await _yapayZekaServisi.YerelOllamaModelleriniGetirAsync();
            if (bulunanlar.Count == 0)
            {
                XtraMessageBox.Show(
                    "Yerel Ollama servisi (http://localhost:11434) üzerinde yüklü model bulunamadı.\nOllama çalışıyorsa bir model çekin (ör. 'ollama pull llama3.2') ve tekrar tarayın.",
                    "Ollama Taraması",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            _aiArayuzSenkronizeEdiliyor = true;
            try
            {
                ModelListesiniDoldur(_cmbAiModel, "Ollama", bulunanlar[0], bulunanlar);
                ModelListesiniDoldur(_cmbHizliModel, "Ollama", bulunanlar[0], bulunanlar);
            }
            finally
            {
                _aiArayuzSenkronizeEdiliyor = false;
            }

            XtraMessageBox.Show($"{bulunanlar.Count} yerel Ollama modeli bulundu ve listeye eklendi:\n• {string.Join("\n• ", bulunanlar)}",
                "Ollama Modelleri", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private static (GridControl Grid, GridView View) GridOlustur(bool aramaPaneliGoster = true, bool footerGoster = false)
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        var view = new GridView(grid);
        grid.MainView = view;
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsView.ColumnAutoWidth = false;
        view.OptionsView.ShowFooter = footerGoster;
        view.OptionsFind.AlwaysVisible = aramaPaneliGoster;
        view.OptionsView.ShowAutoFilterRow = aramaPaneliGoster;
        view.RowHeight = 32;
        return (grid, view);
    }

    private static void SutunBaslikVeOzetAyarla(GridView view, Dictionary<string, string> basliklar, params (string Alan, SummaryItemType Tip, string Format)[] ozetler)
    {
        foreach (var kv in basliklar)
        {
            var col = view.Columns[kv.Key];
            if (col != null)
                col.Caption = kv.Value;
        }

        foreach (var (alan, tip, format) in ozetler)
        {
            var col = view.Columns[alan];
            if (col != null)
            {
                col.SummaryItem.SummaryType = tip;
                col.SummaryItem.DisplayFormat = format;
            }
        }

        view.BestFitColumns();
        foreach (DevExpress.XtraGrid.Columns.GridColumn col in view.Columns)
        {
            col.Width = Math.Clamp(col.Width + 22, 82, 480);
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

            // Güvenlik Duruşu Kartı
            Color durusRengi = _sonOzet.GuvenlikDurusSkoru >= 75 ? Color.FromArgb(21, 128, 61)
                : _sonOzet.GuvenlikDurusSkoru >= 50 ? Color.FromArgb(217, 119, 6)
                : Color.FromArgb(198, 40, 40);
            _lblDurusSkoru.Text = $"{_sonOzet.GuvenlikDurusSkoru} / 100 · {_sonOzet.GuvenlikNotu}";
            _lblDurusSkoru.Appearance.ForeColor = durusRengi;
            _seritDurus.BackColor = durusRengi;
            _lblDurusMetni.Text = _sonOzet.GuvenlikDurumMetni;
            _prgDurusSkoru.EditValue = _sonOzet.GuvenlikDurusSkoru;

            _lblToplamVarlik.Text = _sonOzet.ToplamVarlikSayisi.ToString();
            _lblAcikZafiyet.Text = _sonOzet.AcikZafiyetSayisi.ToString();
            _lblKritikSla.Text = $"{_sonOzet.KritikAcikZafiyetSayisi} / {_sonOzet.SlaIhlalSayisi}";
            _lblCozumOrani.Text = $"%{_sonOzet.CozumOraniYuzde:0.0}";

            GrafikleriGuncelle();

            _gridRiskliVarliklar.DataSource = _sonOzet.EnRiskliVarliklar;
            SutunBaslikVeOzetAyarla(
                _viewRiskliVarliklar,
                new Dictionary<string, string>
                {
                    ["VarlikId"] = "ID",
                    ["VarlikAdi"] = "Varlık Adı",
                    ["VarlikTipi"] = "Varlık Tipi",
                    ["IpAdresi"] = "IP Adresi",
                    ["AcikZafiyetSayisi"] = "Açık Zafiyet",
                    ["SlaIhlalSayisi"] = "SLA İhlali",
                    ["RiskCarpani"] = "Risk Çarpanı",
                    ["ToplamRiskSkoru"] = "Toplam Risk Skoru"
                },
                ("VarlikAdi", SummaryItemType.Count, "Toplam: {0} varlık"),
                ("AcikZafiyetSayisi", SummaryItemType.Sum, "Toplam: {0}"),
                ("SlaIhlalSayisi", SummaryItemType.Sum, "İhlal: {0}"),
                ("ToplamRiskSkoru", SummaryItemType.Average, "Ort: {0:0.00}"));

            VarlikTablosunuDoldur();
            ZafiyetTablosunuDoldur();

            _gridSorumlular.DataSource = _sonSorumluOzetleri;
            SutunBaslikVeOzetAyarla(
                _viewSorumlular,
                new Dictionary<string, string>
                {
                    ["Id"] = "ID",
                    ["AdSoyad"] = "Ad Soyad",
                    ["Eposta"] = "E-posta",
                    ["Departman"] = "Departman",
                    ["Unvan"] = "Ünvan",
                    ["AktifMi"] = "Aktif",
                    ["AcikZafiyetSayisi"] = "Açık Görev",
                    ["CozulenZafiyetSayisi"] = "Çözülen"
                },
                ("AdSoyad", SummaryItemType.Count, "Ekip: {0} kişi"),
                ("AcikZafiyetSayisi", SummaryItemType.Sum, "Toplam: {0}"),
                ("CozulenZafiyetSayisi", SummaryItemType.Sum, "Çözülen: {0}"));

            DenetimGunlugunuYenile();
            _lblDurumBilgisi.Text = $"Güncelleme: {DateTime.Now:HH:mm:ss} · Güvenlik Notu: {_sonOzet.GuvenlikNotu} ({_sonOzet.GuvenlikDurusSkoru}/100) · AI: {_yapayZekaServisi.AktifSaglayici} · Ort. CVSS: {_sonOzet.OrtalamaCvss:0.00}";
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Veriler yüklenirken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void GrafikleriGuncelle()
    {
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

        SutunBaslikVeOzetAyarla(
            _viewVarliklar,
            new Dictionary<string, string>
            {
                ["Id"] = "ID",
                ["Tip"] = "Varlık Tipi",
                ["Ad"] = "Varlık Adı",
                ["IpAdresi"] = "IP Adresi",
                ["Lokasyon"] = "Lokasyon / VLAN",
                ["Kritiklik"] = "Kritiklik",
                ["Durum"] = "Durum",
                ["AcikZafiyet"] = "Açık Zafiyet",
                ["RiskCarpani"] = "Risk Çarpanı",
                ["VarsayilanPort"] = "Varsayılan Port"
            },
            ("Ad", SummaryItemType.Count, "Toplam: {0} varlık"),
            ("AcikZafiyet", SummaryItemType.Sum, "Açık: {0}"));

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

        SutunBaslikVeOzetAyarla(
            _viewZafiyetler,
            new Dictionary<string, string>
            {
                ["Id"] = "ID",
                ["CveKodu"] = "CVE / Kod",
                ["Baslik"] = "Zafiyet Başlığı",
                ["Kategori"] = "Kategori",
                ["CVSS"] = "CVSS",
                ["Seviye"] = "Kritiklik",
                ["Durum"] = "Durum",
                ["SlaDurumu"] = "SLA Durumu",
                ["Varlik"] = "Etkilenen Varlık",
                ["Sorumlu"] = "Sorumlu",
                ["Tespit"] = "Tespit Tarihi"
            },
            ("CveKodu", SummaryItemType.Count, "Toplam: {0} kayıt"),
            ("CVSS", SummaryItemType.Average, "Ort: {0:0.00}"));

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

        SutunBaslikVeOzetAyarla(
            _viewDenetim,
            new Dictionary<string, string>
            {
                ["Tarih"] = "Tarih / Saat",
                ["Olay"] = "Olay Tipi",
                ["HedefVarlik"] = "Hedef",
                ["HedefId"] = "Kayıt ID",
                ["Kullanici"] = "Kullanıcı",
                ["Aciklama"] = "İşlem Açıklaması"
            });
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

    private async Task SeciliVarlikYuzeyTaramasiYapAsync()
    {
        int? id = SeciliIdGetir(_viewVarliklar);
        if (!id.HasValue)
        {
            XtraMessageBox.Show("Lütfen taranacak siber varlığı listeden seçiniz.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            Cursor = Cursors.WaitCursor;
            _lblDurumBilgisi.Text = "Paralel TCP port ve canlı TLS/SSL sertifika denetimi çalışıyor...";
            var sonuc = await _agDenetciServisi.GuvenlikYuzeyiTaraAsync(id.Value, 900);
            DenetimGunlugunuYenile();

            using var dialog = new YuzeyTaramaForm(sonuc, _zafiyetService);
            dialog.ShowDialog(this);
            if (dialog.ZafiyetOlusturulduMu)
                TumVerileriYenile();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Güvenlik yüzeyi taraması başarısız oldu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void ZafiyetEkle()
    {
        var sorumlular = _sorumluService.TumSorumlulariGetir();
        using var form = new ZafiyetEditForm(_sonVarliklar, sorumlular, null, _yapayZekaServisi, _nvdServisi);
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
        using var form = new ZafiyetEditForm(_sonVarliklar, sorumlular, zafiyet, _yapayZekaServisi, _nvdServisi);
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

    private void ZafiyetTopluIceAktar()
    {
        if (_sonVarliklar.Count == 0)
        {
            XtraMessageBox.Show("Toplu içe aktarım için sistemde en az bir siber varlık kayıtlı olmalıdır.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Title = "Zafiyet Tarama Raporu Seç (JSON veya CSV)",
            Filter = "Tarama Raporu (*.json;*.csv)|*.json;*.csv|JSON Dosyası (*.json)|*.json|CSV Dosyası (*.csv)|*.csv"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            var sonuc = _iceAktarimServisi.DosyadanIceAktar(dialog.FileName, _sonVarliklar[0].Id);
            TumVerileriYenile();

            string hataOzet = sonuc.HataMesajlari.Count > 0
                ? "\n\nHata Detayları:\n• " + string.Join("\n• ", sonuc.HataMesajlari.Take(5))
                : string.Empty;

            XtraMessageBox.Show(
                $"Toplu İçe Aktarım Tamamlandı\n\n• Okunan Satır: {sonuc.ToplamSatir}\n• Eklenen Zafiyet: {sonuc.EklenenSayisi}\n• Mükerrer Atlanan: {sonuc.AtlananSayisi}\n• Hatalı Satır: {sonuc.HataliSayisi}{hataOzet}",
                "Toplu İçe Aktarım Sonucu",
                MessageBoxButtons.OK,
                sonuc.HataliSayisi > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "İçe Aktarım Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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

        SutunBaslikVeOzetAyarla(
            _viewAksiyonlar,
            new Dictionary<string, string>
            {
                ["Tarih"] = "Tarih / Saat",
                ["Islem"] = "İşlem Tipi",
                ["Sorumlu"] = "Sorumlu",
                ["Notlar"] = "Aksiyon Notu"
            });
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
            if (excelMi)
            {
                view.ExportToXlsx(dialog.FileName);
            }
            else
            {
                view.OptionsPrint.AutoWidth = true;
                view.OptionsPrint.UsePrintStyles = true;
                view.AppearancePrint.Row.Options.UseTextOptions = true;
                view.AppearancePrint.Row.TextOptions.WordWrap = WordWrap.Wrap;
                view.OptionsView.RowAutoHeight = true;

                using var ps = new PrintingSystem();
                using var link = new PrintableComponentLink(ps)
                {
                    Component = view.GridControl,
                    Landscape = true,
                    PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4,
                    Margins = new System.Drawing.Printing.Margins(25, 25, 45, 45)
                };
                link.PageHeaderFooter = new PageHeaderFooter(
                    new PageHeaderArea(new[] { "Siber Varlık ve Zafiyet Yönetim Sistemi — Tablo Raporu", string.Empty, DateTime.Now.ToString("dd.MM.yyyy HH:mm") }, new Font("Segoe UI Semibold", 10f), BrickAlignment.Near),
                    new PageFooterArea(new[] { "Kurumsal Güvenlik Raporu", string.Empty, "[Page # of Pages #]" }, new Font("Segoe UI", 8.5f), BrickAlignment.Near));
                link.CreateDocument();
                link.ExportToPdf(dialog.FileName);
            }

            _denetimService.KayitEkle(DenetimOlayTipi.DisaAktarma, "Rapor", null, $"Tablo dışa aktarıldı: {Path.GetFileName(dialog.FileName)}");
            XtraMessageBox.Show($"Rapor kaydedildi:\n{dialog.FileName}", "Dışa Aktarma", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void GridBaskiOnizleme(GridControl grid, string raporBasligi)
    {
        if (grid.MainView is GridView gv)
        {
            gv.OptionsPrint.AutoWidth = true;
            gv.OptionsPrint.UsePrintStyles = true;
            gv.AppearancePrint.Row.Options.UseTextOptions = true;
            gv.AppearancePrint.Row.TextOptions.WordWrap = WordWrap.Wrap;
            gv.OptionsView.RowAutoHeight = true;
        }
        using var ps = new PrintingSystem();
        using var link = new PrintableComponentLink(ps)
        {
            Component = grid,
            Landscape = true,
            PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4,
            Margins = new System.Drawing.Printing.Margins(25, 25, 45, 45)
        };
        link.PageHeaderFooter = new PageHeaderFooter(
            new PageHeaderArea(new[] { raporBasligi, string.Empty, DateTime.Now.ToString("dd.MM.yyyy HH:mm") }, new Font("Segoe UI Semibold", 10f), BrickAlignment.Near),
            new PageFooterArea(new[] { "Siber Varlık ve Zafiyet Yönetim Sistemi", string.Empty, "[Page # of Pages #]" }, new Font("Segoe UI", 8.5f), BrickAlignment.Near));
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

    private void VeritabaniYedektenGeriYukle()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Geri Yüklenecek SQLite Yedeğini Seç",
            Filter = "SQLite Veritabanı (*.db;*.sqlite)|*.db;*.sqlite"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        if (XtraMessageBox.Show(
            "Mevcut veritabanı seçtiğiniz yedek ile değiştirilecektir. Devam etmek istiyor musunuz?",
            "Geri Yükleme Onayı",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            VeritabaniYedeklemeYardimcisi.YedektenGeriYukle(dialog.FileName, _dbFactory.VeritabaniYolu);
            _denetimService.KayitEkle(DenetimOlayTipi.Yedekleme, "Veritabani", null, $"SQLite yedekten geri yüklendi: {Path.GetFileName(dialog.FileName)}");
            TumVerileriYenile();
            XtraMessageBox.Show("Veritabanı seçilen yedekten başarıyla geri yüklendi.", "Geri Yükleme", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Geri Yükleme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OrnekJsonSablonKaydet()
    {
        using var dialog = new SaveFileDialog
        {
            FileName = "ornek_tarama_raporu.json",
            Filter = "JSON Dosyası (*.json)|*.json"
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _iceAktarimServisi.OrnekJsonSablonOlustur(dialog.FileName);
            XtraMessageBox.Show($"Örnek JSON şablonu kaydedildi:\n{dialog.FileName}\n\nZafiyet Yönetimi -> 'Toplu İçe Aktar' ile deneyebilirsiniz.", "Şablon Hazır", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void OrnekCsvSablonKaydet()
    {
        using var dialog = new SaveFileDialog
        {
            FileName = "ornek_tarama_raporu.csv",
            Filter = "CSV Dosyası (*.csv)|*.csv"
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _iceAktarimServisi.OrnekCsvSablonOlustur(dialog.FileName);
            XtraMessageBox.Show($"Örnek CSV şablonu kaydedildi:\n{dialog.FileName}\n\nZafiyet Yönetimi -> 'Toplu İçe Aktar' ile deneyebilirsiniz.", "Şablon Hazır", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
