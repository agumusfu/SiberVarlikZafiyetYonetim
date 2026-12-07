using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Exceptions;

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
        Size = new Size(490, 340);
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
        int inputX = 155;
        int inputW = 290;

        void EkleSatir(string baslik, Control kontrol)
        {
            panel.Controls.Add(new LabelControl { Text = baslik, Location = new Point(labelX, y + 5) });
            kontrol.Location = new Point(inputX, y);
            kontrol.Width = inputW;
            panel.Controls.Add(kontrol);
            y += 40;
        }

        _txtAdSoyad = new TextEdit();
        EkleSatir("Ad Soyad:", _txtAdSoyad);

        _txtEposta = new TextEdit();
        _txtEposta.Properties.NullValuePrompt = "ornek@kurum.edu.tr";
        EkleSatir("E-posta:", _txtEposta);

        _txtDepartman = new TextEdit { Text = "Siber Güvenlik Operasyon Merkezi (SOC)" };
        EkleSatir("Departman:", _txtDepartman);

        _txtUnvan = new TextEdit { Text = "Güvenlik Analisti" };
        EkleSatir("Ünvan:", _txtUnvan);

        _chkAktif = new CheckEdit { Text = "Aktif Görevde", Location = new Point(inputX, y), Width = inputW, Checked = true };
        panel.Controls.Add(_chkAktif);
        y += 44;

        var btnKaydet = new SimpleButton { Text = "Kaydet", Location = new Point(245, y), Width = 95, Height = 34 };
        btnKaydet.Click += (_, _) => Kaydet();

        var btnIptal = new SimpleButton { Text = "İptal", Location = new Point(350, y), Width = 95, Height = 34 };
        btnIptal.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        AcceptButton = btnKaydet;
        CancelButton = btnIptal;

        panel.Controls.Add(btnKaydet);
        panel.Controls.Add(btnIptal);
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
