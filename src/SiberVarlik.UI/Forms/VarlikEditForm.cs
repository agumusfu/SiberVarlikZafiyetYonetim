using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Exceptions;
using SiberVarlik.UI.Helpers;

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

    private LabelControl _lblOzel1 = null!;
    private TextEdit _txtOzel1 = null!;
    private LabelControl _lblOzel2 = null!;
    private PanelControl _pnlOzel2 = null!;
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
        Icon = LogoUretici.UygulamaIkonuOlustur();
        Size = new Size(580, 520);
        MinimumSize = new Size(540, 490);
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
            RowCount = 10,
            Padding = new Padding(20, 18, 20, 14)
        };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        for (int i = 0; i < 9; i++)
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

        _cmbTip = new ComboBoxEdit();
        _cmbTip.Properties.Items.AddRange(new object[] { "Sunucu", "Ağ Cihazı", "Web Uygulaması", "Veritabanı" });
        _cmbTip.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbTip.SelectedIndexChanged += (_, _) => AltSinifAlanlariniGuncelle();
        SatirEkle("Varlık Tipi:", _cmbTip);

        _txtAd = new TextEdit();
        _txtAd.Properties.NullValuePrompt = "Örn: PRD-APP-02";
        SatirEkle("Varlık Adı:", _txtAd);

        _txtIp = new TextEdit();
        _txtIp.Properties.NullValuePrompt = "Örn: 10.20.1.50";
        SatirEkle("IP Adresi (IPv4/IPv6):", _txtIp);

        _txtLokasyon = new TextEdit { Text = "Merkez Veri Merkezi" };
        SatirEkle("Lokasyon / VLAN:", _txtLokasyon);

        _cmbKritiklik = new ComboBoxEdit();
        _cmbKritiklik.Properties.Items.AddRange(Enum.GetValues(typeof(KritiklikSeviyesi)));
        _cmbKritiklik.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        SatirEkle("Kritiklik Seviyesi:", _cmbKritiklik);

        _cmbDurum = new ComboBoxEdit();
        _cmbDurum.Properties.Items.AddRange(Enum.GetValues(typeof(VarlikDurumu)));
        _cmbDurum.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        SatirEkle("Varlık Durumu:", _cmbDurum);

        _lblOzel1 = Etiket("İşletim Sistemi:");
        _txtOzel1 = new TextEdit { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10) };
        duzen.Controls.Add(_lblOzel1, 0, r);
        duzen.Controls.Add(_txtOzel1, 1, r);
        r++;

        _lblOzel2 = Etiket("Açık Port Sayısı:");
        _pnlOzel2 = new PanelControl { Dock = DockStyle.Fill, Height = 30, BorderStyle = BorderStyles.NoBorder, Margin = new Padding(0, 0, 0, 10) };
        _txtOzel2 = new TextEdit { Dock = DockStyle.Fill };
        _spnPort = new SpinEdit { Dock = DockStyle.Fill };
        _spnPort.Properties.IsFloatValue = false;
        _spnPort.Properties.MinValue = 0;
        _spnPort.Properties.MaxValue = 65535;
        _chkBayrak = new CheckEdit { Text = "İnternete Doğrudan Erişimi Var", Dock = DockStyle.Fill };
        _pnlOzel2.Controls.AddRange(new Control[] { _txtOzel2, _spnPort, _chkBayrak });
        duzen.Controls.Add(_lblOzel2, 0, r);
        duzen.Controls.Add(_pnlOzel2, 1, r);
        r++;

        _lblOzel3 = Etiket("Veri Şifreleme:");
        _lblOzel3.Visible = false;
        _chkSifreleme = new CheckEdit { Text = "TDE / TLS Şifrelemesi Aktif", Dock = DockStyle.Fill, Checked = true, Visible = false, Margin = new Padding(0, 0, 0, 10) };
        duzen.Controls.Add(_lblOzel3, 0, r);
        duzen.Controls.Add(_chkSifreleme, 1, r);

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
