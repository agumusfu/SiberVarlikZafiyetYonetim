using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;
using SiberVarlik.Core.Interfaces;
using SiberVarlik.UI.Helpers;

namespace SiberVarlik.UI.Forms;

public class ZafiyetEditForm : XtraForm
{
    private readonly Zafiyet? _mevcutZafiyet;
    private readonly List<Core.Entities.SiberVarlik> _varliklar;
    private readonly List<Sorumlu> _sorumlular;
    private readonly IYapayZekaServisi? _yapayZekaServisi;
    private readonly INvdIstihbaratServisi? _nvdServisi;

    private TextEdit _txtCve = null!;
    private SimpleButton _btnNvdCek = null!;
    private TextEdit _txtBaslik = null!;
    private ComboBoxEdit _cmbKategori = null!;
    private SpinEdit _spnCvss = null!;
    private ComboBoxEdit _cmbDurum = null!;
    private LookUpEdit _lkpVarlik = null!;
    private LookUpEdit _lkpSorumlu = null!;
    private MemoEdit _txtAciklama = null!;
    private TextEdit _txtAksiyonNotu = null!;
    private LabelControl _lblAiTahmin = null!;

    public Zafiyet? SonucZafiyet { get; private set; }
    public string AksiyonNotu => _txtAksiyonNotu.Text.Trim();

    public ZafiyetEditForm(
        List<Core.Entities.SiberVarlik> varliklar,
        List<Sorumlu> sorumlular,
        Zafiyet? mevcutZafiyet = null,
        IYapayZekaServisi? yapayZekaServisi = null,
        INvdIstihbaratServisi? nvdServisi = null)
    {
        _varliklar = varliklar;
        _sorumlular = sorumlular;
        _mevcutZafiyet = mevcutZafiyet;
        _yapayZekaServisi = yapayZekaServisi;
        _nvdServisi = nvdServisi;

        Text = mevcutZafiyet == null ? "Yeni Zafiyet Kaydı Ekle" : "Zafiyet Kaydını Düzenle";
        Icon = LogoUretici.UygulamaIkonuOlustur();
        Size = new Size(680, 670);
        MinimumSize = new Size(630, 620);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        BilesenleriOlustur();
        VerileriDoldur();
    }

    private static LabelControl Etiket(string metin)
    {
        int yukseklik = TextRenderer.MeasureText("AyĞİŞÖÜçğ", WindowsFormsSettings.DefaultFont).Height + 8;
        var l = new LabelControl { Text = metin, MinimumSize = new Size(0, yukseklik), Margin = new Padding(0, 4, 12, 8) };
        l.Appearance.Options.UseTextOptions = true;
        l.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        l.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        return l;
    }

    private void BilesenleriOlustur()
    {
        var duzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 11,
            Padding = new Padding(20, 16, 20, 10)
        };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        for (int i = 0; i < 10; i++)
            duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        int r = 0;
        void SatirEkle(string baslik, Control kontrol)
        {
            kontrol.Dock = DockStyle.Fill;
            kontrol.Margin = new Padding(0, 0, 0, 9);
            duzen.Controls.Add(Etiket(baslik), 0, r);
            duzen.Controls.Add(kontrol, 1, r);
            r++;
        }

        // CVE Kodu + NIST NVD 2.0 Canlı Çekme Butonu
        var cveSatiri = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 9) };
        cveSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        cveSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _txtCve = new TextEdit { Dock = DockStyle.Fill, Margin = new Padding(0, 2, 8, 0) };
        _txtCve.Properties.NullValuePrompt = "Örn: CVE-2024-6387 veya ZAF-2026-001";

        _btnNvdCek = new SimpleButton
        {
            Text = "NIST NVD'den Çek",
            Width = 155,
            Height = 30,
            Visible = _nvdServisi != null
        };
        _btnNvdCek.Click += async (_, _) => await NvdCveSorgulaAsync();

        cveSatiri.Controls.Add(_txtCve, 0, 0);
        cveSatiri.Controls.Add(_btnNvdCek, 1, 0);
        duzen.Controls.Add(Etiket("CVE / Zafiyet Kodu:"), 0, r);
        duzen.Controls.Add(cveSatiri, 1, r);
        r++;

        _txtBaslik = new TextEdit();
        SatirEkle("Zafiyet Başlığı:", _txtBaslik);

        _cmbKategori = new ComboBoxEdit();
        _cmbKategori.Properties.Items.AddRange(Enum.GetValues(typeof(ZafiyetKategorisi)));
        _cmbKategori.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        SatirEkle("Kategori:", _cmbKategori);

        _spnCvss = new SpinEdit();
        _spnCvss.Properties.MinValue = 0;
        _spnCvss.Properties.MaxValue = 10;
        _spnCvss.Properties.Increment = 0.1m;
        _spnCvss.Properties.DisplayFormat.FormatString = "0.0";
        _spnCvss.Properties.DisplayFormat.FormatType = FormatType.Numeric;
        SatirEkle("CVSS Skoru (0-10):", _spnCvss);

        _cmbDurum = new ComboBoxEdit();
        _cmbDurum.Properties.Items.AddRange(Enum.GetValues(typeof(ZafiyetDurumu)));
        _cmbDurum.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        SatirEkle("Durum:", _cmbDurum);

        _lkpVarlik = new LookUpEdit();
        _lkpVarlik.Properties.DataSource = _varliklar;
        _lkpVarlik.Properties.DisplayMember = "Ad";
        _lkpVarlik.Properties.ValueMember = "Id";
        _lkpVarlik.Properties.NullText = "Varlık seçiniz...";
        _lkpVarlik.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Varlık Adı"));
        _lkpVarlik.Properties.Columns.Add(new LookUpColumnInfo("IpAdresi", "IP Adresi"));
        SatirEkle("Etkilenen Varlık:", _lkpVarlik);

        _lkpSorumlu = new LookUpEdit();
        _lkpSorumlu.Properties.DataSource = _sorumlular;
        _lkpSorumlu.Properties.DisplayMember = "AdSoyad";
        _lkpSorumlu.Properties.ValueMember = "Id";
        _lkpSorumlu.Properties.NullText = "Sorumlu seçiniz (opsiyonel)...";
        _lkpSorumlu.Properties.Columns.Add(new LookUpColumnInfo("AdSoyad", "Ad Soyad"));
        _lkpSorumlu.Properties.Columns.Add(new LookUpColumnInfo("Unvan", "Ünvan"));
        SatirEkle("Atanan Sorumlu:", _lkpSorumlu);

        _txtAciklama = new MemoEdit { Height = 92 };
        SatirEkle("Teknik Açıklama:", _txtAciklama);

        var btnAiTahmin = new SimpleButton
        {
            Text = "ML.NET ile Kategori ve CVSS Tahmin Et",
            Height = 32,
            Width = 290,
            Visible = _yapayZekaServisi != null,
            Margin = new Padding(0, 0, 0, 6)
        };
        btnAiTahmin.Click += async (_, _) => await AiOtomatikAnalizCalistirAsync();
        duzen.Controls.Add(btnAiTahmin, 1, r);
        r++;

        _lblAiTahmin = new LabelControl
        {
            Text = string.Empty,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 8),
            Appearance = { ForeColor = Color.Gray, Font = new Font("Segoe UI", 8.5f) }
        };
        _lblAiTahmin.Appearance.Options.UseFont = true;
        _lblAiTahmin.Appearance.Options.UseTextOptions = true;
        _lblAiTahmin.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        duzen.Controls.Add(_lblAiTahmin, 1, r);
        r++;

        _txtAksiyonNotu = new TextEdit();
        _txtAksiyonNotu.Properties.NullValuePrompt = "İsteğe bağlı işlem / yama notu...";
        SatirEkle("Aksiyon Notu:", _txtAksiyonNotu);

        var altPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 8, 20, 8)
        };

        var btnIptal = new SimpleButton { Text = "İptal", Width = 100, Height = 34 };
        btnIptal.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        var btnKaydet = new SimpleButton { Text = "Kaydet", Width = 110, Height = 34, Margin = new Padding(0, 0, 10, 0) };
        btnKaydet.Click += (_, _) => Kaydet();

        AcceptButton = btnKaydet;
        CancelButton = btnIptal;

        altPanel.Controls.Add(btnIptal);
        altPanel.Controls.Add(btnKaydet);

        Controls.Add(duzen);
        Controls.Add(altPanel);
    }

    private void VerileriDoldur()
    {
        if (_mevcutZafiyet == null)
        {
            _spnCvss.Value = 7.5m;
            _cmbKategori.SelectedItem = ZafiyetKategorisi.WebUygulama;
            _cmbDurum.SelectedItem = ZafiyetDurumu.Acik;
            if (_varliklar.Count > 0) _lkpVarlik.EditValue = _varliklar[0].Id;
            if (_sorumlular.Count > 0) _lkpSorumlu.EditValue = _sorumlular[0].Id;
            return;
        }

        _txtCve.Text = _mevcutZafiyet.CveKodu;
        _txtBaslik.Text = _mevcutZafiyet.Baslik;
        _cmbKategori.SelectedItem = _mevcutZafiyet.Kategori;
        _spnCvss.Value = Convert.ToDecimal(_mevcutZafiyet.CvssSkoru);
        _cmbDurum.SelectedItem = _mevcutZafiyet.Durum;
        _lkpVarlik.EditValue = _mevcutZafiyet.SiberVarlikId;
        _lkpSorumlu.EditValue = _mevcutZafiyet.SorumluId;
        _txtAciklama.Text = _mevcutZafiyet.Aciklama;
    }

    private async Task NvdCveSorgulaAsync()
    {
        if (_nvdServisi == null) return;

        try
        {
            _btnNvdCek.Enabled = false;
            Cursor = Cursors.WaitCursor;
            _lblAiTahmin.Text = "NIST NVD 2.0 veritabanından canlı CVE verisi çekiliyor...";

            var bilgi = await _nvdServisi.CveSorgulaAsync(_txtCve.Text);
            _txtCve.Text = bilgi.CveKodu;
            _txtBaslik.Text = bilgi.OzetBaslik;
            _txtAciklama.Text = bilgi.Aciklama;
            _spnCvss.Value = Convert.ToDecimal(bilgi.CvssSkoru);
            _cmbKategori.SelectedItem = bilgi.OnerilenKategori;
            _lblAiTahmin.Text = $"NIST NVD 2.0 verisi dolduruldu · CWE: {bilgi.CweKodu} · Yayın: {bilgi.YayinTarihi:dd.MM.yyyy} · Vektör: {bilgi.CvssVektoru}";
        }
        catch (Exception ex)
        {
            _lblAiTahmin.Text = string.Empty;
            XtraMessageBox.Show(ex.Message, "NIST NVD Sorgu Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _btnNvdCek.Enabled = true;
            Cursor = Cursors.Default;
        }
    }

    private async Task AiOtomatikAnalizCalistirAsync()
    {
        if (_yapayZekaServisi == null) return;
        if (string.IsNullOrWhiteSpace(_txtBaslik.Text) && string.IsNullOrWhiteSpace(_txtAciklama.Text))
        {
            XtraMessageBox.Show("Otomatik ML.NET analizi için önce başlık veya açıklama giriniz.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            Cursor = Cursors.WaitCursor;
            var (kategori, cvss, gerekce) = await _yapayZekaServisi.ZafiyetOtomatikAnalizEtAsync(_txtBaslik.Text, _txtAciklama.Text);
            _cmbKategori.SelectedItem = kategori;
            _spnCvss.Value = Convert.ToDecimal(cvss);
            _lblAiTahmin.Text = gerekce;
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Analiz sırasında hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void Kaydet()
    {
        try
        {
            if (_lkpVarlik.EditValue == null)
                throw new DogrulamaException("Lütfen etkilenen siber varlığı seçiniz.");

            var zafiyet = new Zafiyet
            {
                Id = _mevcutZafiyet?.Id ?? 0,
                CveKodu = _txtCve.Text,
                Baslik = _txtBaslik.Text,
                Aciklama = _txtAciklama.Text,
                Kategori = (ZafiyetKategorisi)(_cmbKategori.SelectedItem ?? ZafiyetKategorisi.Diger),
                CvssSkoru = Convert.ToDouble(_spnCvss.Value),
                Durum = (ZafiyetDurumu)(_cmbDurum.SelectedItem ?? ZafiyetDurumu.Acik),
                SiberVarlikId = Convert.ToInt32(_lkpVarlik.EditValue),
                SorumluId = _lkpSorumlu.EditValue != null ? Convert.ToInt32(_lkpSorumlu.EditValue) : null,
                TespitTarihi = _mevcutZafiyet?.TespitTarihi ?? DateTime.Now
            };

            SonucZafiyet = zafiyet;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (DogrulamaException ex)
        {
            XtraMessageBox.Show(ex.Message, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Zafiyet kaydedilirken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
