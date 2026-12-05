using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using SiberVarlik.Core.DTOs;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Interfaces;

namespace SiberVarlik.UI.Forms;

public class MainForm : XtraForm
{
    private readonly IVarlikService _varlikService;
    private readonly IZafiyetService _zafiyetService;
    private readonly ISorumluService _sorumluService;
    private readonly IYapayZekaServisi _yapayZekaServisi;

    // Dashboard KPI etiketleri
    private LabelControl _lblToplamVarlik = null!;
    private LabelControl _lblAcikZafiyet = null!;
    private LabelControl _lblKritikZafiyet = null!;
    private LabelControl _lblOrtalamaCvss = null!;
    private GridControl _gridRiskliVarliklar = null!;
    private GridView _viewRiskliVarliklar = null!;

    // Varlıklar sekmesi
    private GridControl _gridVarliklar = null!;
    private GridView _viewVarliklar = null!;

    // Zafiyetler sekmesi
    private GridControl _gridZafiyetler = null!;
    private GridView _viewZafiyetler = null!;
    private GridControl _gridAksiyonlar = null!;
    private GridView _viewAksiyonlar = null!;

    // Yapay Zeka sekmesi
    private LabelControl _lblAiMod = null!;
    private TextEdit _txtAiSoru = null!;
    private MemoEdit _txtAiCevap = null!;
    private SimpleButton _btnAiSor = null!;

    private List<Core.Entities.SiberVarlik> _sonVarliklar = new();
    private List<Zafiyet> _sonZafiyetler = new();
    private DashboardOzetDto _sonOzet = new();

    public MainForm(
        IVarlikService varlikService,
        IZafiyetService zafiyetService,
        ISorumluService sorumluService,
        IYapayZekaServisi yapayZekaServisi)
    {
        _varlikService = varlikService;
        _zafiyetService = zafiyetService;
        _sorumluService = sorumluService;
        _yapayZekaServisi = yapayZekaServisi;

        Text = "Siber Varlık ve Zafiyet Yönetim Sistemi — Prototip v1.0";
        Size = new Size(1240, 780);
        StartPosition = FormStartPosition.CenterScreen;

        ArayuzuOlustur();
        TumVerileriYenile();
    }

    private void ArayuzuOlustur()
    {
        // Üst başlık çubuğu
        var ustPanel = new PanelControl { Dock = DockStyle.Top, Height = 58, Padding = new Padding(14, 10, 14, 10) };
        var lblBaslik = new LabelControl
        {
            Text = "SİBER VARLIK VE ZAFİYET YÖNETİM SİSTEMİ",
            Dock = DockStyle.Left,
            Appearance = { Font = new Font("Segoe UI Semibold", 13.5f) }
        };
        var btnYenile = new SimpleButton { Text = "Tümünü Yenile", Dock = DockStyle.Right, Width = 130 };
        btnYenile.Click += (_, _) => TumVerileriYenile();

        ustPanel.Controls.Add(lblBaslik);
        ustPanel.Controls.Add(btnYenile);
        Controls.Add(ustPanel);

        // Sekmeli Ana Yapı (DevExpress XtraTabControl)
        var tabControl = new XtraTabControl { Dock = DockStyle.Fill };
        tabControl.TabPages.Add(OzetPanoSekmesiOlustur());
        tabControl.TabPages.Add(VarliklarSekmesiOlustur());
        tabControl.TabPages.Add(ZafiyetlerSekmesiOlustur());
        tabControl.TabPages.Add(YapayZekaSekmesiOlustur());
        Controls.Add(tabControl);
        tabControl.BringToFront();
    }

    private XtraTabPage OzetPanoSekmesiOlustur()
    {
        var page = new XtraTabPage { Text = "Özet Pano (Dashboard)" };

        var kpiPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 120,
            ColumnCount = 4,
            RowCount = 1,
            Padding = new Padding(12)
        };
        for (int i = 0; i < 4; i++)
            kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

        _lblToplamVarlik = KpiKartiOlustur(kpiPanel, 0, "Toplam Siber Varlık", Color.SteelBlue);
        _lblAcikZafiyet = KpiKartiOlustur(kpiPanel, 1, "Açık Zafiyet Sayısı", Color.DarkOrange);
        _lblKritikZafiyet = KpiKartiOlustur(kpiPanel, 2, "Kritik Açık Zafiyet", Color.Crimson);
        _lblOrtalamaCvss = KpiKartiOlustur(kpiPanel, 3, "Ortalama CVSS Skoru", Color.Teal);

        var grpRisk = new GroupControl
        {
            Text = "Varlık Bazlı Polimorfik Risk Sıralaması (CVSS Toplamı × Varlık Risk Çarpanı)",
            Dock = DockStyle.Fill,
            Padding = new Padding(10)
        };

        (_gridRiskliVarliklar, _viewRiskliVarliklar) = GridOlustur();
        grpRisk.Controls.Add(_gridRiskliVarliklar);

        page.Controls.Add(grpRisk);
        page.Controls.Add(kpiPanel);
        return page;
    }

    private static LabelControl KpiKartiOlustur(TableLayoutPanel parent, int col, string baslik, Color renk)
    {
        var grp = new GroupControl { Text = baslik, Dock = DockStyle.Fill, Margin = new Padding(6) };
        var lbl = new LabelControl
        {
            Text = "0",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Appearance =
            {
                Font = new Font("Segoe UI Bold", 24f),
                ForeColor = renk,
                TextOptions = { HAlignment = DevExpress.Utils.HorzAlignment.Center, VAlignment = DevExpress.Utils.VertAlignment.Center }
            }
        };
        grp.Controls.Add(lbl);
        parent.Controls.Add(grp, col, 0);
        return lbl;
    }

    private XtraTabPage VarliklarSekmesiOlustur()
    {
        var page = new XtraTabPage { Text = "Siber Varlıklar" };

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(10, 8, 10, 6)
        };

        var btnEkle = new SimpleButton { Text = "Yeni Varlık Ekle", Width = 135, Height = 32 };
        btnEkle.Click += (_, _) => VarlikEkle();

        var btnDuzenle = new SimpleButton { Text = "Seçili Varlığı Düzenle", Width = 155, Height = 32 };
        btnDuzenle.Click += (_, _) => VarlikDuzenle();

        var btnSil = new SimpleButton { Text = "Seçili Varlığı Sil", Width = 130, Height = 32 };
        btnSil.Click += (_, _) => VarlikSil();

        var btnExcel = new SimpleButton { Text = "Excel'e Aktar (.xlsx)", Width = 145, Height = 32 };
        btnExcel.Click += (_, _) => GridDisaAktar(_viewVarliklar, "SiberVarliklar.xlsx", true);

        toolbar.Controls.AddRange(new Control[] { btnEkle, btnDuzenle, btnSil, btnExcel });

        (_gridVarliklar, _viewVarliklar) = GridOlustur();
        _viewVarliklar.DoubleClick += (_, _) => VarlikDuzenle();

        page.Controls.Add(_gridVarliklar);
        page.Controls.Add(toolbar);
        return page;
    }

    private XtraTabPage ZafiyetlerSekmesiOlustur()
    {
        var page = new XtraTabPage { Text = "Zafiyet Yönetimi" };

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(10, 8, 10, 6)
        };

        var btnEkle = new SimpleButton { Text = "Yeni Zafiyet Ekle", Width = 135, Height = 32 };
        btnEkle.Click += (_, _) => ZafiyetEkle();

        var btnDuzenle = new SimpleButton { Text = "Düzenle", Width = 100, Height = 32 };
        btnDuzenle.Click += (_, _) => ZafiyetDuzenle();

        var btnCozuldu = new SimpleButton { Text = "Çözüldü İşaretle", Width = 130, Height = 32 };
        btnCozuldu.Click += (_, _) => ZafiyetCozulduIsaretle();

        var btnSil = new SimpleButton { Text = "Sil", Width = 80, Height = 32 };
        btnSil.Click += (_, _) => ZafiyetSil();

        var btnAiOneri = new SimpleButton { Text = "AI Çözüm Önerisi Al", Width = 160, Height = 32 };
        btnAiOneri.Click += async (_, _) => await SeciliZafiyetIcinAiOnerisiAlAsync();

        var btnPdf = new SimpleButton { Text = "PDF Raporu", Width = 115, Height = 32 };
        btnPdf.Click += (_, _) => GridDisaAktar(_viewZafiyetler, "ZafiyetRaporu.pdf", false);

        toolbar.Controls.AddRange(new Control[] { btnEkle, btnDuzenle, btnCozuldu, btnSil, btnAiOneri, btnPdf });

        var split = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            Horizontal = false,
            SplitterPosition = 400
        };

        (_gridZafiyetler, _viewZafiyetler) = GridOlustur();
        _viewZafiyetler.FocusedRowChanged += (_, _) => SeciliZafiyetAksiyonlariniYukle();
        _viewZafiyetler.DoubleClick += (_, _) => ZafiyetDuzenle();

        var grpAksiyon = new GroupControl { Text = "Seçili Zafiyetin Aksiyon / Denetim Geçmişi", Dock = DockStyle.Fill };
        (_gridAksiyonlar, _viewAksiyonlar) = GridOlustur();
        grpAksiyon.Controls.Add(_gridAksiyonlar);

        split.Panel1.Controls.Add(_gridZafiyetler);
        split.Panel2.Controls.Add(grpAksiyon);

        page.Controls.Add(split);
        page.Controls.Add(toolbar);
        return page;
    }

    private XtraTabPage YapayZekaSekmesiOlustur()
    {
        var page = new XtraTabPage { Text = "Yapay Zeka Güvenlik Asistanı" };

        var ustPanel = new PanelControl { Dock = DockStyle.Top, Height = 120, Padding = new Padding(14) };

        _lblAiMod = new LabelControl
        {
            Text = $"Aktif Yapay Zeka Modu: {_yapayZekaServisi.AktifModAdi}",
            Location = new Point(16, 12),
            Appearance = { Font = new Font("Segoe UI Semibold", 9.5f), ForeColor = Color.DarkSlateBlue }
        };

        _txtAiSoru = new TextEdit { Location = new Point(16, 42), Width = 860 };
        _txtAiSoru.Properties.NullValuePrompt = "Örn: En yüksek riskli varlığımız hangisi ve bugün ilk hangi zafiyeti kapatmalıyız?";

        _btnAiSor = new SimpleButton { Text = "Asistana Sor", Location = new Point(888, 40), Width = 140, Height = 28 };
        _btnAiSor.Click += async (_, _) => await AiAsistanaSorAsync(_txtAiSoru.Text);

        var btnHizli1 = new SimpleButton { Text = "Kritik Risk Özeti", Location = new Point(16, 78), Width = 150, Height = 28 };
        btnHizli1.Click += async (_, _) => await AiAsistanaSorAsync("Sistemdeki en kritik riskleri ve öncelik sırasını özetle.");

        var btnHizli2 = new SimpleButton { Text = "Haftalık Yama Planı", Location = new Point(176, 78), Width = 165, Height = 28 };
        btnHizli2.Click += async (_, _) => await AiAsistanaSorAsync("Açık zafiyetler için haftalık önceliklendirilmiş yama planı oluştur.");

        ustPanel.Controls.AddRange(new Control[] { _lblAiMod, _txtAiSoru, _btnAiSor, btnHizli1, btnHizli2 });

        _txtAiCevap = new MemoEdit
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Properties = { Appearance = { Font = new Font("Consolas", 10f) } }
        };
        _txtAiCevap.Text = "Yapay Zeka Güvenlik Asistanı hazır.\r\nYukarıdaki alandan doğal dilde soru sorabilir veya 'Zafiyet Yönetimi' sekmesinden bir zafiyet seçip 'AI Çözüm Önerisi Al' butonunu kullanabilirsiniz.";

        page.Controls.Add(_txtAiCevap);
        page.Controls.Add(ustPanel);
        return page;
    }

    private static (GridControl Grid, GridView View) GridOlustur()
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        var view = new GridView(grid);
        grid.MainView = view;
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsFind.AlwaysVisible = true;
        view.OptionsView.ShowAutoFilterRow = true;
        return (grid, view);
    }

    private void TumVerileriYenile()
    {
        try
        {
            _sonVarliklar = _varlikService.TumVarliklariGetir();
            _sonZafiyetler = _zafiyetService.TumZafiyetleriGetir();
            _sonOzet = _zafiyetService.DashboardOzetiGetir();

            // Dashboard
            _lblToplamVarlik.Text = _sonOzet.ToplamVarlikSayisi.ToString();
            _lblAcikZafiyet.Text = _sonOzet.AcikZafiyetSayisi.ToString();
            _lblKritikZafiyet.Text = _sonOzet.KritikAcikZafiyetSayisi.ToString();
            _lblOrtalamaCvss.Text = _sonOzet.OrtalamaCvss.ToString("0.00");

            _gridRiskliVarliklar.DataSource = _sonOzet.EnRiskliVarliklar;
            _viewRiskliVarliklar.BestFitColumns();

            // Varlıklar
            _gridVarliklar.DataSource = _sonVarliklar.Select(v => new
            {
                v.Id,
                Tip = v.VarlikTipiAdi,
                v.Ad,
                v.IpAdresi,
                v.Lokasyon,
                v.Kritiklik,
                v.Durum,
                RiskCarpani = v.RiskCarpaniHesapla(),
                TeknikOzet = v.TeknikOzetGetir()
            }).ToList();
            _viewVarliklar.BestFitColumns();

            // Zafiyetler
            _gridZafiyetler.DataSource = _sonZafiyetler.Select(z => new
            {
                z.Id,
                z.CveKodu,
                z.Baslik,
                CVSS = z.CvssSkoru,
                Seviye = z.HesaplananSeviye,
                z.Durum,
                Varlik = z.SiberVarlik?.Ad ?? "-",
                Sorumlu = z.Sorumlu?.AdSoyad ?? "Atanmadı",
                Tespit = z.TespitTarihi.ToString("dd.MM.yyyy")
            }).ToList();
            _viewZafiyetler.BestFitColumns();

            SeciliZafiyetAksiyonlariniYukle();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Veriler yüklenirken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private int? SeciliIdGetir(GridView view)
    {
        if (view.FocusedRowHandle < 0) return null;
        object? val = view.GetFocusedRowCellValue("Id");
        return val != null ? Convert.ToInt32(val) : null;
    }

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

        if (XtraMessageBox.Show("Seçili siber varlığı ve bağlı zafiyetleri silmek istediğinize emin misiniz?",
            "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            _varlikService.VarlikSil(id.Value);
            TumVerileriYenile();
        }
    }

    private void ZafiyetEkle()
    {
        var sorumlular = _sorumluService.TumSorumlulariGetir();
        using var form = new ZafiyetEditForm(_sonVarliklar, sorumlular);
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
        using var form = new ZafiyetEditForm(_sonVarliklar, sorumlular, zafiyet);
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
            _txtAiCevap.Text = "Yapay zeka analizi hazırlanıyor, lütfen bekleyiniz...";
            var aciklar = _sonZafiyetler
                .Where(z => z.Durum != ZafiyetDurumu.Cozuldu && z.Durum != ZafiyetDurumu.RiskKabulEdildi)
                .ToList();

            string yanit = await _yapayZekaServisi.GuvenlikAsistaniSorAsync(soru, _sonOzet, aciklar);
            _txtAiCevap.Text = yanit.Replace("\n", Environment.NewLine);
        }
        finally
        {
            _btnAiSor.Enabled = true;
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
                view.ExportToXlsx(dialog.FileName);
            else
                view.ExportToPdf(dialog.FileName);

            XtraMessageBox.Show($"Rapor başarıyla kaydedildi:\n{dialog.FileName}", "Dışa Aktarma", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
