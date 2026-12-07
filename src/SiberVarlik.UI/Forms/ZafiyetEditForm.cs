using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;
using SiberVarlik.Core.Interfaces;

namespace SiberVarlik.UI.Forms;

public class ZafiyetEditForm : XtraForm
{
    private readonly Zafiyet? _mevcutZafiyet;
    private readonly List<Core.Entities.SiberVarlik> _varliklar;
    private readonly List<Sorumlu> _sorumlular;
    private readonly IYapayZekaServisi? _yapayZekaServisi;

    private TextEdit _txtCve = null!;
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
        IYapayZekaServisi? yapayZekaServisi = null)
    {
        _varliklar = varliklar;
        _sorumlular = sorumlular;
        _mevcutZafiyet = mevcutZafiyet;
        _yapayZekaServisi = yapayZekaServisi;

        Text = mevcutZafiyet == null ? "Yeni Zafiyet Kaydı Ekle" : "Zafiyet Kaydını Düzenle";
        Size = new Size(570, 610);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        BilesenleriOlustur();
        VerileriDoldur();
    }

    private void BilesenleriOlustur()
    {
        var panel = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(18) };
        Controls.Add(panel);

        int y = 20;
        int labelX = 22;
        int inputX = 175;
        int inputW = 350;

        void EkleSatir(string baslik, Control kontrol, int yukseklik = 36)
        {
            panel.Controls.Add(new LabelControl { Text = baslik, Location = new Point(labelX, y + 5) });
            kontrol.Location = new Point(inputX, y);
            kontrol.Width = inputW;
            panel.Controls.Add(kontrol);
            y += yukseklik;
        }

        _txtCve = new TextEdit();
        _txtCve.Properties.NullValuePrompt = "Örn: CVE-2026-4410 veya ZAF-2026-001";
        EkleSatir("CVE / Zafiyet Kodu:", _txtCve);

        _txtBaslik = new TextEdit();
        EkleSatir("Zafiyet Başlığı:", _txtBaslik);

        _cmbKategori = new ComboBoxEdit();
        _cmbKategori.Properties.Items.AddRange(Enum.GetValues(typeof(ZafiyetKategorisi)));
        _cmbKategori.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        EkleSatir("Kategori:", _cmbKategori);

        _spnCvss = new SpinEdit();
        _spnCvss.Properties.MinValue = 0;
        _spnCvss.Properties.MaxValue = 10;
        _spnCvss.Properties.Increment = 0.1m;
        _spnCvss.Properties.DisplayFormat.FormatString = "0.0";
        _spnCvss.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        EkleSatir("CVSS Skoru (0-10):", _spnCvss);

        _cmbDurum = new ComboBoxEdit();
        _cmbDurum.Properties.Items.AddRange(Enum.GetValues(typeof(ZafiyetDurumu)));
        _cmbDurum.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        EkleSatir("Durum:", _cmbDurum);

        _lkpVarlik = new LookUpEdit();
        _lkpVarlik.Properties.DataSource = _varliklar;
        _lkpVarlik.Properties.DisplayMember = "Ad";
        _lkpVarlik.Properties.ValueMember = "Id";
        _lkpVarlik.Properties.NullText = "Varlık seçiniz...";
        _lkpVarlik.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Varlık Adı"));
        _lkpVarlik.Properties.Columns.Add(new LookUpColumnInfo("IpAdresi", "IP Adresi"));
        EkleSatir("Etkilenen Varlık:", _lkpVarlik);

        _lkpSorumlu = new LookUpEdit();
        _lkpSorumlu.Properties.DataSource = _sorumlular;
        _lkpSorumlu.Properties.DisplayMember = "AdSoyad";
        _lkpSorumlu.Properties.ValueMember = "Id";
        _lkpSorumlu.Properties.NullText = "Sorumlu seçiniz (opsiyonel)...";
        _lkpSorumlu.Properties.Columns.Add(new LookUpColumnInfo("AdSoyad", "Ad Soyad"));
        _lkpSorumlu.Properties.Columns.Add(new LookUpColumnInfo("Unvan", "Ünvan"));
        EkleSatir("Atanan Sorumlu:", _lkpSorumlu);

        _txtAciklama = new MemoEdit { Height = 86 };
        EkleSatir("Teknik Açıklama:", _txtAciklama, 96);

        var btnAiTahmin = new SimpleButton
        {
            Text = "Akıllı Kategori & CVSS Öner",
            Location = new Point(inputX, y),
            Width = 200,
            Height = 28,
            Visible = _yapayZekaServisi != null
        };
        btnAiTahmin.Click += async (_, _) => await AiOtomatikAnalizCalistirAsync();
        panel.Controls.Add(btnAiTahmin);

        _lblAiTahmin = new LabelControl
        {
            Text = string.Empty,
            Location = new Point(labelX, y + 32),
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Width = 505,
            Appearance = { ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5f) }
        };
        panel.Controls.Add(_lblAiTahmin);
        y += 62;

        _txtAksiyonNotu = new TextEdit();
        _txtAksiyonNotu.Properties.NullValuePrompt = "İsteğe bağlı işlem / yama notu...";
        EkleSatir("Aksiyon Notu:", _txtAksiyonNotu, 44);

        var btnKaydet = new SimpleButton { Text = "Kaydet", Location = new Point(325, y), Width = 95, Height = 34 };
        btnKaydet.Click += (_, _) => Kaydet();

        var btnIptal = new SimpleButton { Text = "İptal", Location = new Point(430, y), Width = 95, Height = 34 };
        btnIptal.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        AcceptButton = btnKaydet;
        CancelButton = btnIptal;

        panel.Controls.Add(btnKaydet);
        panel.Controls.Add(btnIptal);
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

    private async Task AiOtomatikAnalizCalistirAsync()
    {
        if (_yapayZekaServisi == null) return;
        if (string.IsNullOrWhiteSpace(_txtBaslik.Text) && string.IsNullOrWhiteSpace(_txtAciklama.Text))
        {
            XtraMessageBox.Show("Otomatik analiz için önce başlık veya açıklama giriniz.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var (kategori, cvss, gerekce) = await _yapayZekaServisi.ZafiyetOtomatikAnalizEtAsync(_txtBaslik.Text, _txtAciklama.Text);
        _cmbKategori.SelectedItem = kategori;
        _spnCvss.Value = Convert.ToDecimal(cvss);
        _lblAiTahmin.Text = $"Öneri uygulandı ({kategori}, CVSS {cvss:0.0}): {gerekce}";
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
