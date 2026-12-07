using DevExpress.Utils;
using DevExpress.XtraEditors;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Exceptions;
using SiberVarlik.UI.Helpers;

namespace SiberVarlik.UI.Forms;

public class SorumluEditForm : XtraForm
{
    private readonly Sorumlu? _mevcut;

    private TextEdit _txtAdSoyad = null!;
    private TextEdit _txtEposta = null!;
    private TextEdit _txtDepartman = null!;
    private TextEdit _txtUnvan = null!;
    private CheckEdit _chkAktif = null!;

    public Sorumlu? SonucSorumlu { get; private set; }

    public SorumluEditForm(Sorumlu? mevcut = null)
    {
        _mevcut = mevcut;
        Text = mevcut == null ? "Yeni Güvenlik Sorumlusu Ekle" : "Güvenlik Sorumlusunu Düzenle";
        Icon = LogoUretici.UygulamaIkonuOlustur();
        Size = new Size(530, 355);
        MinimumSize = new Size(500, 340);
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
            RowCount = 6,
            Padding = new Padding(20, 18, 20, 12)
        };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        for (int i = 0; i < 5; i++)
            duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        int r = 0;
        void SatirEkle(string baslik, Control kontrol)
        {
            kontrol.Dock = DockStyle.Fill;
            kontrol.Margin = new Padding(0, 0, 0, 10);
            duzen.Controls.Add(Etiket(baslik), 0, r);
            duzen.Controls.Add(kontrol, 1, r);
            r++;
        }

        _txtAdSoyad = new TextEdit();
        SatirEkle("Ad Soyad:", _txtAdSoyad);

        _txtEposta = new TextEdit();
        _txtEposta.Properties.NullValuePrompt = "ornek@kurum.edu.tr";
        SatirEkle("E-posta:", _txtEposta);

        _txtDepartman = new TextEdit { Text = "Siber Güvenlik Operasyon Merkezi (SOC)" };
        SatirEkle("Departman:", _txtDepartman);

        _txtUnvan = new TextEdit { Text = "Güvenlik Analisti" };
        SatirEkle("Ünvan:", _txtUnvan);

        _chkAktif = new CheckEdit { Text = "Aktif Görevde", Checked = true, Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 10) };
        duzen.Controls.Add(_chkAktif, 1, r);

        var altPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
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
        if (_mevcut == null) return;

        _txtAdSoyad.Text = _mevcut.AdSoyad;
        _txtEposta.Text = _mevcut.Eposta;
        _txtDepartman.Text = _mevcut.Departman;
        _txtUnvan.Text = _mevcut.Unvan;
        _chkAktif.Checked = _mevcut.AktifMi;
    }

    private void Kaydet()
    {
        try
        {
            SonucSorumlu = new Sorumlu
            {
                Id = _mevcut?.Id ?? 0,
                AdSoyad = _txtAdSoyad.Text,
                Eposta = _txtEposta.Text,
                Departman = _txtDepartman.Text,
                Unvan = _txtUnvan.Text,
                AktifMi = _chkAktif.Checked
            };

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (DogrulamaException ex)
        {
            XtraMessageBox.Show(ex.Message, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
