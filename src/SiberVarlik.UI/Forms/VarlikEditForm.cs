using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;

namespace SiberVarlik.UI.Forms;

public class VarlikEditForm : XtraForm
{
    private readonly Core.Entities.SiberVarlik? _mevcutVarlik;

    private ComboBoxEdit _cmbTip = null!;
    private TextEdit _txtAd = null!;
    private TextEdit _txtIp = null!;
    private TextEdit _txtLokasyon = null!;
    private ComboBoxEdit _cmbKritiklik = null!;
    private ComboBoxEdit _cmbDurum = null!;

    // Alt sınıfa özel alanlar
    private LabelControl _lblOzel1 = null!;
    private TextEdit _txtOzel1 = null!;
    private LabelControl _lblOzel2 = null!;
    private TextEdit _txtOzel2 = null!;
    private SpinEdit _spnPort = null!;
    private CheckEdit _chkBayrak = null!;
    private LabelControl _lblOzel3 = null!;
    private CheckEdit _chkSifreleme = null!;

    public Core.Entities.SiberVarlik? SonucVarlik { get; private set; }

    public VarlikEditForm(Core.Entities.SiberVarlik? mevcutVarlik = null)
    {
        _mevcutVarlik = mevcutVarlik;
        Text = mevcutVarlik == null ? "Yeni Siber Varlık Ekle" : "Siber Varlık Düzenle";
        Size = new Size(520, 520);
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
        int inputX = 185;
        int inputW = 290;

        void EkleSatir(string baslik, Control kontrol)
        {
            panel.Controls.Add(new LabelControl { Text = baslik, Location = new Point(labelX, y + 5) });
            kontrol.Location = new Point(inputX, y);
            kontrol.Width = inputW;
            panel.Controls.Add(kontrol);
            y += 38;
        }

        _cmbTip = new ComboBoxEdit();
        _cmbTip.Properties.Items.AddRange(new object[] { "Sunucu", "Ağ Cihazı", "Web Uygulaması", "Veritabanı" });
        _cmbTip.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbTip.SelectedIndexChanged += (_, _) => AltSinifAlanlariniGuncelle();
        EkleSatir("Varlık Tipi:", _cmbTip);

        _txtAd = new TextEdit();
        _txtAd.Properties.NullValuePrompt = "Örn: PRD-APP-02";
        EkleSatir("Varlık Adı:", _txtAd);

        _txtIp = new TextEdit();
        _txtIp.Properties.NullValuePrompt = "Örn: 10.20.1.50";
        EkleSatir("IP Adresi (IPv4/IPv6):", _txtIp);

        _txtLokasyon = new TextEdit { Text = "Merkez Veri Merkezi" };
        EkleSatir("Lokasyon / VLAN:", _txtLokasyon);

        _cmbKritiklik = new ComboBoxEdit();
        _cmbKritiklik.Properties.Items.AddRange(Enum.GetValues(typeof(KritiklikSeviyesi)));
        _cmbKritiklik.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        EkleSatir("Kritiklik Seviyesi:", _cmbKritiklik);

        _cmbDurum = new ComboBoxEdit();
        _cmbDurum.Properties.Items.AddRange(Enum.GetValues(typeof(VarlikDurumu)));
        _cmbDurum.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        EkleSatir("Varlık Durumu:", _cmbDurum);

        // Alt sınıf alanları
        _lblOzel1 = new LabelControl { Location = new Point(labelX, y + 5) };
        _txtOzel1 = new TextEdit { Location = new Point(inputX, y), Width = inputW };
        panel.Controls.Add(_lblOzel1);
        panel.Controls.Add(_txtOzel1);
        y += 38;

        _lblOzel2 = new LabelControl { Location = new Point(labelX, y + 5) };
        _txtOzel2 = new TextEdit { Location = new Point(inputX, y), Width = inputW };
        _spnPort = new SpinEdit { Location = new Point(inputX, y), Width = inputW };
        _spnPort.Properties.IsFloatValue = false;
        _spnPort.Properties.MinValue = 0;
        _spnPort.Properties.MaxValue = 65535;
        _chkBayrak = new CheckEdit { Text = "İnternete Doğrudan Erişimi Var", Location = new Point(inputX, y + 3), Width = inputW };

        panel.Controls.Add(_lblOzel2);
        panel.Controls.Add(_txtOzel2);
        panel.Controls.Add(_spnPort);
        panel.Controls.Add(_chkBayrak);
        y += 38;

        _lblOzel3 = new LabelControl { Text = "Veri Şifreleme:", Location = new Point(labelX, y + 5), Visible = false };
        _chkSifreleme = new CheckEdit { Text = "TDE / TLS Şifrelemesi Aktif", Location = new Point(inputX, y + 3), Width = inputW, Checked = true, Visible = false };
        panel.Controls.Add(_lblOzel3);
        panel.Controls.Add(_chkSifreleme);
        y += 48;

        var btnKaydet = new SimpleButton { Text = "Kaydet", Location = new Point(275, y), Width = 95, Height = 34 };
        btnKaydet.Click += (_, _) => Kaydet();

        var btnIptal = new SimpleButton { Text = "İptal", Location = new Point(380, y), Width = 95, Height = 34 };
        btnIptal.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        AcceptButton = btnKaydet;
        CancelButton = btnIptal;

        panel.Controls.Add(btnKaydet);
        panel.Controls.Add(btnIptal);
    }

    private void VerileriDoldur()
    {
        if (_mevcutVarlik == null)
        {
            _cmbTip.SelectedIndex = 0;
            _cmbKritiklik.SelectedItem = KritiklikSeviyesi.Orta;
            _cmbDurum.SelectedItem = VarlikDurumu.Aktif;
            AltSinifAlanlariniGuncelle();
            return;
        }

        _cmbTip.Enabled = false;
        _cmbTip.SelectedItem = _mevcutVarlik.VarlikTipiAdi;
        _txtAd.Text = _mevcutVarlik.Ad;
        _txtIp.Text = _mevcutVarlik.IpAdresi;
        _txtLokasyon.Text = _mevcutVarlik.Lokasyon;
        _cmbKritiklik.SelectedItem = _mevcutVarlik.Kritiklik;
        _cmbDurum.SelectedItem = _mevcutVarlik.Durum;

        AltSinifAlanlariniGuncelle();

        if (_mevcutVarlik is SunucuVarlik s)
        {
            _txtOzel1.Text = s.IsletimSistemi;
            _spnPort.Value = s.AcikPortSayisi;
        }
        else if (_mevcutVarlik is AgCihaziVarlik a)
        {
            _txtOzel1.Text = a.FirmwareSurumu;
            _chkBayrak.Checked = a.InternetErisimiVarMi;
        }
        else if (_mevcutVarlik is WebUygulamaVarlik w)
        {
            _txtOzel1.Text = w.Url;
            _txtOzel2.Text = w.KimlikDogrulamaTipi;
        }
        else if (_mevcutVarlik is VeritabaniVarlik db)
        {
            _txtOzel1.Text = db.VeritabaniMotoru;
            _spnPort.Value = db.Port;
            _chkSifreleme.Checked = db.SifrelemeAktifMi;
        }
    }

    private void AltSinifAlanlariniGuncelle()
    {
        string tip = _cmbTip.SelectedItem?.ToString() ?? "Sunucu";
        _txtOzel2.Visible = false;
        _spnPort.Visible = false;
        _chkBayrak.Visible = false;
        _lblOzel3.Visible = false;
        _chkSifreleme.Visible = false;

        if (tip == "Sunucu")
        {
            _lblOzel1.Text = "İşletim Sistemi:";
            _lblOzel2.Text = "Açık Port Sayısı:";
            _spnPort.Properties.MinValue = 0;
            _spnPort.Visible = true;
            if (_mevcutVarlik == null) _txtOzel1.Text = "Ubuntu Server 24.04 LTS";
        }
        else if (tip == "Ağ Cihazı")
        {
            _lblOzel1.Text = "Firmware Sürümü:";
            _lblOzel2.Text = "Ağ Erişimi:";
            _chkBayrak.Visible = true;
            if (_mevcutVarlik == null) _txtOzel1.Text = "FortiOS 7.4.3";
        }
        else if (tip == "Web Uygulaması")
        {
            _lblOzel1.Text = "Uygulama URL:";
            _lblOzel2.Text = "Kimlik Doğrulama:";
            _txtOzel2.Visible = true;
            if (_mevcutVarlik == null)
            {
                _txtOzel1.Text = "https://portal.kurum.local";
                _txtOzel2.Text = "OAuth2 / MFA";
            }
        }
        else
        {
            _lblOzel1.Text = "Veritabanı Motoru:";
            _lblOzel2.Text = "Servis Portu:";
            _spnPort.Properties.MinValue = 1;
            _spnPort.Visible = true;
            _lblOzel3.Visible = true;
            _chkSifreleme.Visible = true;
            if (_mevcutVarlik == null)
            {
                _txtOzel1.Text = "PostgreSQL 16";
                _spnPort.Value = 5432;
            }
        }
    }

    private void Kaydet()
    {
        try
        {
            string tip = _cmbTip.SelectedItem?.ToString() ?? "Sunucu";

            Core.Entities.SiberVarlik varlik = tip switch
            {
                "Sunucu" => new SunucuVarlik
                {
                    IsletimSistemi = _txtOzel1.Text,
                    AcikPortSayisi = Convert.ToInt32(_spnPort.Value)
                },
                "Ağ Cihazı" => new AgCihaziVarlik
                {
                    FirmwareSurumu = _txtOzel1.Text,
                    InternetErisimiVarMi = _chkBayrak.Checked
                },
                "Web Uygulaması" => new WebUygulamaVarlik
                {
                    Url = _txtOzel1.Text,
                    KimlikDogrulamaTipi = _txtOzel2.Text
                },
                _ => new VeritabaniVarlik
                {
                    VeritabaniMotoru = _txtOzel1.Text,
                    Port = Convert.ToInt32(_spnPort.Value),
                    SifrelemeAktifMi = _chkSifreleme.Checked
                }
            };

            if (_mevcutVarlik != null)
                varlik.Id = _mevcutVarlik.Id;

            varlik.Ad = _txtAd.Text;
            varlik.IpAdresi = _txtIp.Text;
            varlik.Lokasyon = _txtLokasyon.Text;
            varlik.Kritiklik = (KritiklikSeviyesi)(_cmbKritiklik.SelectedItem ?? KritiklikSeviyesi.Orta);
            varlik.Durum = (VarlikDurumu)(_cmbDurum.SelectedItem ?? VarlikDurumu.Aktif);

            SonucVarlik = varlik;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (DogrulamaException ex)
        {
            XtraMessageBox.Show(ex.Message, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Kayıt hazırlanırken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
