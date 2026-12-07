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

    // 7. Ayarlar & Denetim Günlüğü
    private TextEdit _txtApiKey = null!;
    private TextEdit _txtAiModel = null!;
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
        Size = new Size(1380, 860);
        MinimumSize = new Size(1120, 700);
        StartPosition = FormStartPosition.CenterScreen;

        ArayuzuOlustur();
        TumVerileriYenile();
    }

    private void ArayuzuOlustur()
    {
        // Sol Gezinme Menüsü (DevExpress AccordionControl)
        _sidebar = new AccordionControl
        {
            Dock = DockStyle.Left,
            Width = 236,
            ScrollBarMode = ScrollBarMode.Auto,
            AllowItemSelection = true
        };

        var markaPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 64,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(16, 12, 12, 10)
        };
        var lblMarka = new LabelControl
        {
            Text = "SİBER VARLIK",
            Location = new Point(16, 12),
            Appearance = { Font = new Font("Segoe UI Semibold", 12f) }
        };
        var lblAltMarka = new LabelControl
        {
            Text = "Zafiyet & Risk Yönetimi",
            Location = new Point(16, 36),
            Appearance = { Font = new Font("Segoe UI", 8.5f), ForeColor = Color.Gray }
        };
        markaPanel.Controls.AddRange(new Control[] { lblMarka, lblAltMarka });

        var solKapsayici = new PanelControl { Dock = DockStyle.Left, Width = 236, BorderStyle = BorderStyles.Simple };
        solKapsayici.Controls.Add(_sidebar);
        solKapsayici.Controls.Add(markaPanel);

        // Sağ Ana Alan
        var sagAlan = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder };

        // Üst Başlık Çubuğu
        var ustBar = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 64,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(20, 10, 20, 10)
        };

        _lblSayfaBaslik = new LabelControl
        {
            Text = "Genel Bakış",
            Location = new Point(20, 10),
            Appearance = { Font = new Font("Segoe UI Semibold", 14f) }
        };
        _lblSayfaAltBaslik = new LabelControl
        {
            Text = "Kurumsal siber varlık, açık zafiyet ve SLA risk özeti",
            Location = new Point(20, 38),
            Appearance = { Font = new Font("Segoe UI", 8.75f), ForeColor = Color.Gray }
        };

        var sagAksiyonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 310,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 8, 0, 0),
            WrapContents = false
        };

        var btnYenile = new SimpleButton { Text = "Yenile", Width = 92, Height = 30 };
        btnYenile.Click += (_, _) => TumVerileriYenile();

        var tglTema = new ToggleSwitch { Width = 148, Height = 26 };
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

        ustBar.Controls.Add(_lblSayfaBaslik);
        ustBar.Controls.Add(_lblSayfaAltBaslik);
        ustBar.Controls.Add(sagAksiyonPanel);

        // Alt Durum Çubuğu
        var altBar = new PanelControl { Dock = DockStyle.Bottom, Height = 28, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(16, 4, 16, 4) };
        _lblDurumBilgisi = new LabelControl
        {
            Text = "Hazır",
            Dock = DockStyle.Left,
            Appearance = { Font = new Font("Segoe UI", 8.5f), ForeColor = Color.Gray }
        };
        var lblVeritabani = new LabelControl
        {
            Text = $"SQLite: {Path.GetFileName(_dbFactory.VeritabaniYolu)}",
            Dock = DockStyle.Right,
            Appearance = { Font = new Font("Segoe UI", 8.5f), ForeColor = Color.Gray }
        };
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
        var page = new NavigationPage { Caption = ad, Padding = new Padding(16, 6, 16, 12) };
        icerik.Dock = DockStyle.Fill;
        page.Controls.Add(icerik);
        return page;
    }

    private void MenuOgeleriniDoldur()
    {
        var grpYonetim = new AccordionControlElement { Text = "ENVANTER & RİSK", Style = ElementStyle.Group, Expanded = true };
        grpYonetim.Elements.Add(MenuOgesi("Genel Bakış", 0, "Kurumsal siber varlık, açık zafiyet ve SLA risk özeti"));
        grpYonetim.Elements.Add(MenuOgesi("Siber Varlıklar", 1, "Sunucu, ağ cihazı, web uygulaması ve veritabanı envanteri"));
        grpYonetim.Elements.Add(MenuOgesi("Zafiyet Yönetimi", 2, "CVE kayıtları, CVSS derecelendirmesi, SLA takibi ve aksiyon geçmişi"));
        grpYonetim.Elements.Add(MenuOgesi("Güvenlik Ekibi", 3, "Sorumlu personel yönetimi ve zafiyet iş yükü dağılımı"));

        var grpOperasyon = new AccordionControlElement { Text = "ANALİZ & SİSTEM", Style = ElementStyle.Group, Expanded = true };
        grpOperasyon.Elements.Add(MenuOgesi("Yapay Zeka Asistanı", 4, "Canlı envanter bağlamlı akıllı güvenlik analizi ve çözüm önerileri"));
        grpOperasyon.Elements.Add(MenuOgesi("Raporlar & Yedekleme", 5, "Yönetici HTML/PDF/CSV dışa aktarımı ve SQLite canlı yedekleme"));
        grpOperasyon.Elements.Add(MenuOgesi("Ayarlar & Denetim", 6, "Yapay zeka yapılandırması ve sistem denetim günlüğü (Audit Log)"));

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

        // Üst strateji seçici barı
        var ustSecim = new PanelControl { Dock = DockStyle.Top, Height = 40, BorderStyle = BorderStyles.NoBorder };
        ustSecim.Controls.Add(new LabelControl { Text = "Risk Hesaplama Stratejisi (Strategy Pattern):", Location = new Point(4, 10) });
        _cmbStrateji = new ComboBoxEdit { Location = new Point(265, 6), Width = 280 };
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
        ustSecim.Controls.Add(_cmbStrateji);

        // 5 sade metrik kartı
        var kpiPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 104,
            ColumnCount = 5,
            RowCount = 1,
            Padding = new Padding(0, 4, 0, 8)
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
            Height = 260,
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
        var grpRiskTablo = new GroupControl { Text = "Varlık Risk Sıralaması (Polimorfik Risk Çarpanı & SLA Etkisi)", Dock = DockStyle.Fill };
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
        var kart = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(col == 0 ? 0 : 6, 0, 0, 0), BorderStyle = BorderStyles.Simple };
        var serit = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = vurguRengi };
        var lblBaslik = new LabelControl
        {
            Text = baslik,
            Location = new Point(16, 12),
            Appearance = { Font = new Font("Segoe UI Semibold", 8f), ForeColor = Color.Gray }
        };
        var lblDeger = new LabelControl
        {
            Text = "0",
            Location = new Point(16, 36),
            Appearance = { Font = new Font("Segoe UI Semibold", 22f), ForeColor = vurguRengi }
        };

        kart.Controls.Add(lblBaslik);
        kart.Controls.Add(lblDeger);
        kart.Controls.Add(serit);
        parent.Controls.Add(kart, col, 0);
        return lblDeger;
    }

    // ==================== 2. SİBER VARLIKLAR ====================
    private Control VarliklarSayfasiOlustur()
    {
        var kok = new PanelControl { BorderStyle = BorderStyles.NoBorder };

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 4, 0, 6) };

        var btnEkle = new SimpleButton { Text = "Yeni Varlık", Width = 110, Height = 32 };
        btnEkle.Click += (_, _) => VarlikEkle();

        var btnDuzenle = new SimpleButton { Text = "Düzenle", Width = 92, Height = 32 };
        btnDuzenle.Click += (_, _) => VarlikDuzenle();

        var btnSil = new SimpleButton { Text = "Sil", Width = 72, Height = 32 };
        btnSil.Click += (_, _) => VarlikSil();

        var btnSaglik = new SimpleButton { Text = "Erişilebilirlik Testi (Ping/Port)", Width = 195, Height = 32 };
        btnSaglik.Click += async (_, _) => await SeciliVarlikSaglikKontroluAsync();

        var btnExcel = new SimpleButton { Text = "Excel (.xlsx)", Width = 105, Height = 32 };
        btnExcel.Click += (_, _) => GridDisaAktar(_viewVarliklar, "SiberVarliklar.xlsx", true);

        var btnOnizle = new SimpleButton { Text = "Baskı Önizleme", Width = 115, Height = 32 };
        btnOnizle.Click += (_, _) => GridBaskiOnizleme(_gridVarliklar, "Siber Varlık Envanteri");

        _cmbVarlikTipFiltre = new ComboBoxEdit { Width = 155, Height = 30, Margin = new Padding(12, 4, 0, 0) };
        _cmbVarlikTipFiltre.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbVarlikTipFiltre.Properties.Items.AddRange(new object[] { "Tümü", "Sunucu", "Ağ Cihazı", "Web Uygulaması", "Veritabanı" });
        _cmbVarlikTipFiltre.SelectedIndex = 0;
        _cmbVarlikTipFiltre.SelectedIndexChanged += (_, _) => VarlikTablosunuDoldur();

        toolbar.Controls.AddRange(new Control[] { btnEkle, btnDuzenle, btnSil, btnSaglik, btnExcel, btnOnizle, _cmbVarlikTipFiltre });

        (_gridVarliklar, _viewVarliklar) = GridOlustur();
        _viewVarliklar.DoubleClick += (_, _) => VarlikDuzenle();
        _viewVarliklar.FocusedRowChanged += (_, _) => SeciliVarlikDetayGuncelle();

        var detayPanel = new GroupControl { Text = "Seçili Varlık Polimorfik Teknik Özeti", Dock = DockStyle.Bottom, Height = 76, Padding = new Padding(10, 6, 10, 6) };
        _lblVarlikDetay = new LabelControl
        {
            Text = "Detayları görmek için listeden bir varlık seçiniz.",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Appearance = { Font = new Font("Segoe UI", 9.5f) }
        };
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

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 4, 0, 6) };

        var btnEkle = new SimpleButton { Text = "Yeni Zafiyet", Width = 110, Height = 32 };
        btnEkle.Click += (_, _) => ZafiyetEkle();

        var btnDuzenle = new SimpleButton { Text = "Düzenle", Width = 86, Height = 32 };
        btnDuzenle.Click += (_, _) => ZafiyetDuzenle();

        var btnCozuldu = new SimpleButton { Text = "Çözüldü İşaretle", Width = 126, Height = 32 };
        btnCozuldu.Click += (_, _) => ZafiyetCozulduIsaretle();

        var btnNot = new SimpleButton { Text = "Aksiyon Notu", Width = 108, Height = 32 };
        btnNot.Click += (_, _) => ZafiyetAksiyonNotuEkle();

        var btnSil = new SimpleButton { Text = "Sil", Width = 66, Height = 32 };
        btnSil.Click += (_, _) => ZafiyetSil();

        var btnAi = new SimpleButton { Text = "AI Çözüm Önerisi", Width = 136, Height = 32 };
        btnAi.Click += async (_, _) => await SeciliZafiyetIcinAiOnerisiAlAsync();

        var btnCsv = new SimpleButton { Text = "Güvenli CSV", Width = 104, Height = 32 };
        btnCsv.Click += (_, _) => GuvenliCsvDisaAktar();

        var btnPdf = new SimpleButton { Text = "PDF Rapor", Width = 96, Height = 32 };
        btnPdf.Click += (_, _) => GridDisaAktar(_viewZafiyetler, "ZafiyetRaporu.pdf", false);

        _cmbZafiyetDurumFiltre = new ComboBoxEdit { Width = 140, Height = 30, Margin = new Padding(10, 4, 0, 0) };
        _cmbZafiyetDurumFiltre.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbZafiyetDurumFiltre.Properties.Items.AddRange(new object[] { "Tümü", "Sadece Açıklar", "SLA İhlalleri", "Çözülenler" });
        _cmbZafiyetDurumFiltre.SelectedIndex = 0;
        _cmbZafiyetDurumFiltre.SelectedIndexChanged += (_, _) => ZafiyetTablosunuDoldur();

        toolbar.Controls.AddRange(new Control[] { btnEkle, btnDuzenle, btnCozuldu, btnNot, btnSil, btnAi, btnCsv, btnPdf, _cmbZafiyetDurumFiltre });

        var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 430 };

        (_gridZafiyetler, _viewZafiyetler) = GridOlustur();
        _viewZafiyetler.FocusedRowChanged += (_, _) => SeciliZafiyetAksiyonlariniYukle();
        _viewZafiyetler.DoubleClick += (_, _) => ZafiyetDuzenle();
        _viewZafiyetler.RowCellStyle += ZafiyetSatirRenklendir;

        var grpAksiyon = new GroupControl { Text = "Seçili Zafiyetin Aksiyon & İyileştirme Geçmişi", Dock = DockStyle.Fill };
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

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 4, 0, 6) };
        var btnEkle = new SimpleButton { Text = "Yeni Sorumlu", Width = 120, Height = 32 };
        btnEkle.Click += (_, _) => SorumluEkle();

        var btnDuzenle = new SimpleButton { Text = "Düzenle", Width = 95, Height = 32 };
        btnDuzenle.Click += (_, _) => SorumluDuzenle();

        var btnSil = new SimpleButton { Text = "Sil", Width = 75, Height = 32 };
        btnSil.Click += (_, _) => SorumluSil();

        toolbar.Controls.AddRange(new Control[] { btnEkle, btnDuzenle, btnSil });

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

        var ustPanel = new PanelControl { Dock = DockStyle.Top, Height = 112, BorderStyle = BorderStyles.Simple, Padding = new Padding(14) };

        _lblAiMod = new LabelControl
        {
            Text = $"Aktif Mod: {_yapayZekaServisi.AktifModAdi}",
            Location = new Point(14, 12),
            Appearance = { Font = new Font("Segoe UI Semibold", 9.5f), ForeColor = Color.FromArgb(30, 64, 175) }
        };

        _txtAiSoru = new TextEdit { Location = new Point(14, 40), Width = 760, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        _txtAiSoru.Properties.NullValuePrompt = "Doğal dilde soru yazın (Örn: SLA süresi aşan kritik zafiyetler için bugün ne yapmalıyız?)";
        _txtAiSoru.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await AiAsistanaSorAsync(_txtAiSoru.Text);
            }
        };

        _btnAiSor = new SimpleButton { Text = "Analiz Et", Location = new Point(784, 38), Width = 115, Height = 28, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        _btnAiSor.Click += async (_, _) => await AiAsistanaSorAsync(_txtAiSoru.Text);

        var btnTemizle = new SimpleButton { Text = "Temizle", Location = new Point(906, 38), Width = 86, Height = 28, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        btnTemizle.Click += (_, _) => _txtAiSohbet.Text = string.Empty;

        var hizliPanel = new FlowLayoutPanel { Location = new Point(10, 72), Size = new Size(980, 34), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        void HizliButon(string baslik, string soru)
        {
            var b = new SimpleButton { Text = baslik, Height = 26, AutoWidthInLayoutControl = true, Width = 170 };
            b.Click += async (_, _) => await AiAsistanaSorAsync(soru);
            hizliPanel.Controls.Add(b);
        }

        HizliButon("Kritik Risk Özeti", "Sistemdeki en kritik riskleri ve öncelik sırasını özetle.");
        HizliButon("SLA İhlal Analizi", "SLA süresini aşan açık zafiyetleri listele ve acil müdahale sırası oluştur.");
        HizliButon("Haftalık Yama Planı", "Açık zafiyetler için haftalık önceliklendirilmiş yama planı hazırla.");
        HizliButon("Yönetici Özeti", "Üst yönetim için mevcut siber güvenlik duruşunu 5 maddede özetle.");

        ustPanel.Controls.AddRange(new Control[] { _lblAiMod, _txtAiSoru, _btnAiSor, btnTemizle, hizliPanel });

        _txtAiSohbet = new MemoEdit
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Properties = { Appearance = { Font = new Font("Consolas", 9.75f) }, ScrollBars = ScrollBars.Vertical }
        };
        _txtAiSohbet.Text = "Yapay Zeka Güvenlik Asistanı hazır.\r\nCanlı veritabanı özetini kullanarak yukarıdaki hızlı analiz şablonlarını çalıştırabilir veya kendi sorunuzu sorabilirsiniz.\r\n";

        kok.Controls.Add(_txtAiSohbet);
        kok.Controls.Add(ustPanel);
        return kok;
    }

    // ==================== 6. RAPORLAR & YEDEKLEME ====================
    private Control RaporlarSayfasiOlustur()
    {
        var kok = new PanelControl { BorderStyle = BorderStyles.NoBorder };

        var kartlar = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(6), AutoScroll = true };

        void RaporKartiEkle(string baslik, string aciklama, string butonMetni, Action islem)
        {
            var grp = new GroupControl { Text = baslik, Size = new Size(340, 155), Margin = new Padding(8) };
            var lbl = new LabelControl
            {
                Text = aciklama,
                Location = new Point(14, 34),
                Width = 310,
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Appearance = { ForeColor = Color.DimGray }
            };
            var btn = new SimpleButton { Text = butonMetni, Location = new Point(14, 106), Width = 200, Height = 32 };
            btn.Click += (_, _) => islem();
            grp.Controls.Add(lbl);
            grp.Controls.Add(btn);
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
            "DevExpress Baskı & PDF Önizleme",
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

    // ==================== 7. AYARLAR & DENETİM GÜNLÜĞÜ ====================
    private Control AyarlarSayfasiOlustur()
    {
        var kok = new PanelControl { BorderStyle = BorderStyles.NoBorder };

        var grpAi = new GroupControl { Text = "Yapay Zeka (Google Gemini) Yerel Yapılandırması", Dock = DockStyle.Top, Height = 152, Padding = new Padding(14) };

        var (_, mevcutModel) = YerelAyarYoneticisi.YapayZekaAyarlariniOku();

        grpAi.Controls.Add(new LabelControl { Text = "Gemini API Anahtarı:", Location = new Point(16, 38) });
        _txtApiKey = new TextEdit { Location = new Point(165, 34), Width = 420 };
        _txtApiKey.Properties.UseSystemPasswordChar = true;
        _txtApiKey.Properties.NullValuePrompt = _yapayZekaServisi.BulutApiAktifMi
            ? "Kayıtlı anahtar mevcut (değiştirmek için yenisini girin)"
            : "Anahtar yalnızca yerel %LocalAppData% klasörüne kaydedilir (Git'e eklenmez)";

        grpAi.Controls.Add(new LabelControl { Text = "Model Adı:", Location = new Point(16, 74) });
        _txtAiModel = new TextEdit { Location = new Point(165, 70), Width = 240, Text = mevcutModel };

        var btnKaydet = new SimpleButton { Text = "Ayarları Kaydet ve Etkinleştir", Location = new Point(165, 108), Width = 210, Height = 30 };
        btnKaydet.Click += (_, _) =>
        {
            try
            {
                YerelAyarYoneticisi.YapayZekaAyarlariniKaydet(_txtApiKey.Text, _txtAiModel.Text);
                _yapayZekaServisi.YapilandirmayiYenile();
                _lblAiMod.Text = $"Aktif Mod: {_yapayZekaServisi.AktifModAdi}";
                _denetimService.KayitEkle(DenetimOlayTipi.Guncelleme, "Ayarlar", null, "Yapay zeka yapılandırması güncellendi.");
                DenetimGunlugunuYenile();
                XtraMessageBox.Show($"Yapılandırma kaydedildi.\nAktif Mod: {_yapayZekaServisi.AktifModAdi}", "Ayarlar", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        var btnTemizle = new SimpleButton { Text = "Yerel Anahtarı Temizle", Location = new Point(385, 108), Width = 175, Height = 30 };
        btnTemizle.Click += (_, _) =>
        {
            _txtApiKey.Text = string.Empty;
            YerelAyarYoneticisi.YapayZekaAyarlariniKaydet(string.Empty, _txtAiModel.Text);
            _yapayZekaServisi.YapilandirmayiYenile();
            _lblAiMod.Text = $"Aktif Mod: {_yapayZekaServisi.AktifModAdi}";
            XtraMessageBox.Show("Yerel API anahtarı temizlendi; yerel analiz moduna geçildi.", "Ayarlar", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };

        grpAi.Controls.AddRange(new Control[] { _txtApiKey, _txtAiModel, btnKaydet, btnTemizle });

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
        view.OptionsFind.AlwaysVisible = aramaPaneliGoster;
        view.OptionsView.ShowAutoFilterRow = aramaPaneliGoster;
        view.RowHeight = 28;
        return (grid, view);
    }

    // ==================== VERİ YENİLEME & GRAFİKLER ====================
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
            _viewRiskliVarliklar.BestFitColumns();

            VarlikTablosunuDoldur();
            ZafiyetTablosunuDoldur();

            _gridSorumlular.DataSource = _sonSorumluOzetleri;
            _viewSorumlular.BestFitColumns();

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
        _viewVarliklar.BestFitColumns();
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
        _viewZafiyetler.BestFitColumns();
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
        _viewDenetim.BestFitColumns();
    }

    private static int? SeciliIdGetir(GridView view)
    {
        if (view.FocusedRowHandle < 0) return null;
        object? val = view.GetFocusedRowCellValue("Id");
        return val != null ? Convert.ToInt32(val) : null;
    }

    // ==================== CRUD & OPERASYON İŞLEMLERİ ====================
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
        _viewAksiyonlar.BestFitColumns();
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

    // ==================== YAPAY ZEKA & DIŞA AKTARMA ====================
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
