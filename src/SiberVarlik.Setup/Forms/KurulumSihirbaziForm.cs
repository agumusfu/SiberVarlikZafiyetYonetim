using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using Microsoft.Win32;

namespace SiberVarlik.Setup.Forms;

/// <summary>
/// Siber Varlık ve Zafiyet Yönetim Sistemi için 4 adımlı Windows Kurulum Sihirbazı (Setup.exe).
/// Gömülü uygulama paketini hedef klasöre çıkarır, Masaüstü ve Başlat Menüsü kısayollarını
/// oluşturur ve Windows Program Ekle/Kaldır kaydını ekler.
/// </summary>
public class KurulumSihirbaziForm : Form
{
    private const string UygulamaAdi = "Siber Varlık ve Zafiyet Yönetim Sistemi";
    private const string Surum = "2.0.0";
    private const string ExeAdi = "SiberVarlik.UI.exe";
    private const string PayloadKaynakAdi = "SiberVarlik.Setup.AppPayload.zip";

    private int _adim;
    private readonly Panel[] _adimPanelleri = new Panel[4];

    // Adım başlık göstergeleri
    private readonly Label[] _adimEtiketleri = new Label[4];
    private Button _btnGeri = null!;
    private Button _btnIleri = null!;
    private Button _btnIptal = null!;

    // Adım 1
    private CheckBox _chkKosulKabul = null!;

    // Adım 2
    private TextBox _txtHedefDizin = null!;
    private CheckBox _chkMasaustu = null!;
    private CheckBox _chkBaslatMenusu = null!;

    // Adım 3
    private ProgressBar _prgKurulum = null!;
    private Label _lblKurulumDurum = null!;
    private TextBox _txtKurulumLog = null!;

    // Adım 4
    private Label _lblBitisOzet = null!;
    private CheckBox _chkHemenBaslat = null!;

    public KurulumSihirbaziForm()
    {
        Text = $"{UygulamaAdi} — Kurulum Sihirbazı v{Surum}";
        Size = new Size(840, 645);
        MinimumSize = new Size(800, 610);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        IkonYukle();
        ArayuzuOlustur();
        AdimaGit(0);
    }

    private void IkonYukle()
    {
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SiberVarlik.Setup.app_logo.ico");
            if (stream != null)
                Icon = new Icon(stream);
        }
        catch { }
    }

    private void ArayuzuOlustur()
    {
        // Sol kurulum adım çubuğu
        var solPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 215,
            BackColor = Color.FromArgb(15, 23, 42),
            Padding = new Padding(18, 22, 16, 18)
        };

        var lblUrun = new Label
        {
            Text = "SİBER VARLIK",
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 13f),
            AutoSize = true,
            Location = new Point(18, 22)
        };
        var lblAlt = new Label
        {
            Text = $"Kurulum Sihirbazı\nSürüm {Surum}",
            ForeColor = Color.FromArgb(148, 163, 184),
            Font = new Font("Segoe UI", 9f),
            AutoSize = true,
            Location = new Point(18, 50)
        };
        solPanel.Controls.Add(lblUrun);
        solPanel.Controls.Add(lblAlt);

        string[] adimAdlari = ["1. Hoş Geldiniz", "2. Kurulum Dizini", "3. Dosya Kurulumu", "4. Tamamlandı"];
        for (int i = 0; i < 4; i++)
        {
            var lbl = new Label
            {
                Text = adimAdlari[i],
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 9.5f),
                AutoSize = true,
                Location = new Point(18, 125 + i * 36)
            };
            _adimEtiketleri[i] = lbl;
            solPanel.Controls.Add(lbl);
        }

        // Alt buton barı
        var altPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 64,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(18, 13, 20, 13)
        };
        var ayirici = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(226, 232, 240) };
        altPanel.Controls.Add(ayirici);

        _btnIptal = new Button { Text = "İptal", Width = 96, Height = 36, Margin = new Padding(8, 0, 0, 0) };
        _btnIptal.Click += (_, _) => Close();

        _btnIleri = new Button
        {
            Text = "İleri >",
            Width = 142,
            Height = 36,
            BackColor = Color.FromArgb(30, 64, 175),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(8, 0, 0, 0)
        };
        _btnIleri.FlatAppearance.BorderSize = 0;
        _btnIleri.Click += async (_, _) => await IleriTiklandiAsync();

        _btnGeri = new Button { Text = "< Geri", Width = 96, Height = 36, Margin = new Padding(8, 0, 0, 0) };
        _btnGeri.Click += (_, _) => { if (_adim > 0 && _adim < 2) AdimaGit(_adim - 1); };

        var butonAkis = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 2, 0, 0)
        };
        butonAkis.Controls.Add(_btnIptal);
        butonAkis.Controls.Add(_btnIleri);
        butonAkis.Controls.Add(_btnGeri);
        altPanel.Controls.Add(butonAkis);

        // Sağ içerik alanı
        var icerikKapsayici = new Panel { Dock = DockStyle.Fill, Padding = new Padding(26, 24, 26, 16) };

        _adimPanelleri[0] = Adim1Olustur();
        _adimPanelleri[1] = Adim2Olustur();
        _adimPanelleri[2] = Adim3Olustur();
        _adimPanelleri[3] = Adim4Olustur();

        foreach (var p in _adimPanelleri)
        {
            p.Dock = DockStyle.Fill;
            p.Visible = false;
            icerikKapsayici.Controls.Add(p);
        }

        var sagKapsayici = new Panel { Dock = DockStyle.Fill };
        sagKapsayici.Controls.Add(icerikKapsayici);
        sagKapsayici.Controls.Add(altPanel);

        Controls.Add(sagKapsayici);
        Controls.Add(solPanel);
    }

    private Panel Adim1Olustur()
    {
        var p = new Panel();
        var akis = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = false
        };
        akis.Controls.Add(Baslik("Hoş Geldiniz"));
        akis.Controls.Add(Paragraf(
            "Bu sihirbaz, Siber Varlık ve Zafiyet Yönetim Sistemi masaüstü uygulamasını bilgisayarınıza kuracaktır.\n\n" +
            "Kurulum paketinin içeriği:\n" +
            "• DevExpress WinForms 26.1 tabanlı kurumsal yönetim arayüzü\n" +
            "• SQLite + Entity Framework Core 10 yerel veritabanı altyapısı\n" +
            "• Yerleşik ML.NET 6.0 sınıflandırıcı ve Google Gemini entegrasyonu\n" +
            "• NIST NVD 2.0 canlı CVE sorgulama ve Port / TLS yüzey denetçisi\n\n" +
            "Gereksinimler: Windows 10 / 11 (64-bit) ve .NET 10 Desktop Runtime."));

        _chkKosulKabul = new CheckBox
        {
            Text = "Kurulum koşullarını okudum ve kabul ediyorum.",
            AutoSize = true,
            Margin = new Padding(0, 12, 0, 0),
            Checked = true
        };
        _chkKosulKabul.CheckedChanged += (_, _) => _btnIleri.Enabled = _chkKosulKabul.Checked;
        akis.Controls.Add(_chkKosulKabul);
        p.Controls.Add(akis);
        return p;
    }

    private Panel Adim2Olustur()
    {
        var p = new Panel();
        var akis = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        akis.Controls.Add(Baslik("Kurulum Dizini ve Kısayollar"));
        akis.Controls.Add(Paragraf("Uygulamanın kurulacağı klasörü ve oluşturulacak kısayolları seçiniz:"));

        string varsayilanDizin = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            "SiberVarlikZafiyetYonetim");

        var lblDizin = new Label
        {
            Text = "Hedef Klasör:",
            AutoSize = true,
            Margin = new Padding(0, 14, 0, 6),
            Font = new Font("Segoe UI Semibold", 9.5f)
        };

        var dizinSatir = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 1,
            Width = 520,
            Height = 34,
            Margin = new Padding(0, 0, 0, 14)
        };
        dizinSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        dizinSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96f));

        _txtHedefDizin = new TextBox { Text = varsayilanDizin, Dock = DockStyle.Fill, Margin = new Padding(0, 3, 8, 0) };
        var btnGozat = new Button { Text = "Gözat...", Dock = DockStyle.Fill, Margin = new Padding(0) };
        btnGozat.Click += (_, _) =>
        {
            using var fbd = new FolderBrowserDialog { SelectedPath = _txtHedefDizin.Text };
            if (fbd.ShowDialog(this) == DialogResult.OK)
                _txtHedefDizin.Text = fbd.SelectedPath;
        };
        dizinSatir.Controls.Add(_txtHedefDizin, 0, 0);
        dizinSatir.Controls.Add(btnGozat, 1, 0);

        _chkMasaustu = new CheckBox { Text = "Masaüstüne uygulama kısayolu oluştur", AutoSize = true, Checked = true, Margin = new Padding(0, 4, 0, 6) };
        _chkBaslatMenusu = new CheckBox { Text = "Başlat Menüsüne kısayol ekle", AutoSize = true, Checked = true, Margin = new Padding(0, 2, 0, 0) };

        akis.Controls.AddRange([lblDizin, dizinSatir, _chkMasaustu, _chkBaslatMenusu]);
        p.Controls.Add(akis);
        return p;
    }

    private Panel Adim3Olustur()
    {
        var p = new Panel();
        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4
        };
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _lblKurulumDurum = new Label { Text = "Kurulum dosyaları hazırlanıyor...", AutoSize = true, Margin = new Padding(0, 8, 0, 8) };
        _prgKurulum = new ProgressBar { Dock = DockStyle.Fill, Minimum = 0, Maximum = 100, Margin = new Padding(0, 0, 0, 10) };
        _txtKurulumLog = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 8.5f),
            BackColor = Color.FromArgb(248, 250, 252)
        };

        tablo.Controls.Add(Baslik("Kurulum Gerçekleştiriliyor"), 0, 0);
        tablo.Controls.Add(_lblKurulumDurum, 0, 1);
        tablo.Controls.Add(_prgKurulum, 0, 2);
        tablo.Controls.Add(_txtKurulumLog, 0, 3);
        p.Controls.Add(tablo);
        return p;
    }

    private Panel Adim4Olustur()
    {
        var p = new Panel();
        var akis = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        akis.Controls.Add(Baslik("Kurulum Başarıyla Tamamlandı"));

        _lblBitisOzet = Paragraf(
            "Siber Varlık ve Zafiyet Yönetim Sistemi bilgisayarınıza başarıyla kuruldu.\n\n" +
            "Uygulamayı masaüstü kısayolundan veya Başlat Menüsünden başlatabilirsiniz. " +
            "İlk açılışta SQLite veritabanı ve örnek güvenlik envanteri otomatik olarak hazırlanacaktır.");

        _chkHemenBaslat = new CheckBox
        {
            Text = "Siber Varlık ve Zafiyet Yönetim Sistemini şimdi başlat",
            AutoSize = true,
            Checked = true,
            Margin = new Padding(0, 18, 0, 0)
        };

        akis.Controls.Add(_lblBitisOzet);
        akis.Controls.Add(_chkHemenBaslat);
        p.Controls.Add(akis);
        return p;
    }

    private static Label Baslik(string metin) => new()
    {
        Text = metin,
        Font = new Font("Segoe UI Semibold", 15f),
        ForeColor = Color.FromArgb(15, 23, 42),
        AutoSize = true,
        Margin = new Padding(0, 0, 0, 12)
    };

    private static Label Paragraf(string metin) => new()
    {
        Text = metin,
        ForeColor = Color.FromArgb(51, 65, 85),
        AutoSize = true,
        MaximumSize = new Size(515, 0),
        Margin = new Padding(0, 0, 0, 6)
    };

    public void AdimaGit(int yeniAdim)
    {
        _adim = yeniAdim;
        for (int i = 0; i < 4; i++)
        {
            _adimPanelleri[i].Visible = i == _adim;
            _adimEtiketleri[i].ForeColor = i == _adim ? Color.White : i < _adim ? Color.FromArgb(147, 197, 253) : Color.FromArgb(148, 163, 184);
            _adimEtiketleri[i].Font = new Font("Segoe UI", 9.5f, i == _adim ? FontStyle.Bold : FontStyle.Regular);
        }

        _btnGeri.Enabled = _adim == 1;
        _btnIptal.Enabled = _adim < 3;
        _btnIleri.Text = _adim switch
        {
            0 => "İleri >",
            1 => "Kur >",
            2 => "Kuruluyor...",
            _ => "Bitir"
        };
        _btnIleri.Enabled = _adim switch
        {
            0 => _chkKosulKabul.Checked,
            2 => false,
            _ => true
        };
    }

    private async Task IleriTiklandiAsync()
    {
        if (_adim == 0)
        {
            AdimaGit(1);
            return;
        }

        if (_adim == 1)
        {
            if (string.IsNullOrWhiteSpace(_txtHedefDizin.Text))
            {
                MessageBox.Show("Lütfen geçerli bir kurulum klasörü seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            AdimaGit(2);
            await KurulumuCalistirAsync();
            return;
        }

        if (_adim == 3)
        {
            if (_chkHemenBaslat.Checked)
            {
                string exeYolu = Path.Combine(_txtHedefDizin.Text.Trim(), ExeAdi);
                if (File.Exists(exeYolu))
                    Process.Start(new ProcessStartInfo(exeYolu) { UseShellExecute = true });
            }
            Close();
        }
    }

    private async Task KurulumuCalistirAsync()
    {
        string hedef = _txtHedefDizin.Text.Trim();
        try
        {
            LogEkle($"Hedef klasör hazırlanıyor: {hedef}");
            Directory.CreateDirectory(hedef);
            _prgKurulum.Value = 10;

            using var payloadStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(PayloadKaynakAdi);
            if (payloadStream == null)
                throw new InvalidOperationException("Gömülü kurulum paketi bulunamadı. Önce 'scripts/build_setup.ps1' ile paketi oluşturunuz.");

            await Task.Run(() =>
            {
                using var archive = new ZipArchive(payloadStream, ZipArchiveMode.Read);
                int toplam = Math.Max(1, archive.Entries.Count);
                int sayac = 0;

                foreach (var entry in archive.Entries)
                {
                    sayac++;
                    string tamYol = Path.GetFullPath(Path.Combine(hedef, entry.FullName));
                    if (!tamYol.StartsWith(Path.GetFullPath(hedef), StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Geçersiz arşiv yolu engellendi (Zip Slip koruması).");

                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        Directory.CreateDirectory(tamYol);
                    }
                    else
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(tamYol)!);
                        entry.ExtractToFile(tamYol, overwrite: true);
                    }

                    int yuzde = 10 + (int)(sayac * 75.0 / toplam);
                    Invoke(() =>
                    {
                        _prgKurulum.Value = Math.Min(85, yuzde);
                        _lblKurulumDurum.Text = $"Kopyalanıyor: {entry.Name}";
                        if (sayac <= 8 || sayac % 15 == 0 || sayac == toplam)
                            LogEkle($"[+] {entry.FullName}");
                    });
                }
            });

            string exeYolu = Path.Combine(hedef, ExeAdi);

            if (_chkMasaustu.Checked)
            {
                string masaustu = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                KisayolOlustur(Path.Combine(masaustu, $"{UygulamaAdi}.lnk"), exeYolu, hedef);
                LogEkle("[+] Masaüstü kısayolu oluşturuldu.");
            }
            _prgKurulum.Value = 92;

            if (_chkBaslatMenusu.Checked)
            {
                string baslat = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Siber Varlık Yönetimi");
                Directory.CreateDirectory(baslat);
                KisayolOlustur(Path.Combine(baslat, $"{UygulamaAdi}.lnk"), exeYolu, hedef);
                LogEkle("[+] Başlat Menüsü kısayolu oluşturuldu.");
            }

            KayitDefteriBilgisiEkle(hedef, exeYolu);
            LogEkle("[+] Windows uygulama kaydı tamamlandı.");
            _prgKurulum.Value = 100;
            _lblKurulumDurum.Text = "Kurulum tamamlandı!";

            _lblBitisOzet.Text =
                $"{UygulamaAdi} başarıyla kuruldu.\n\n" +
                $"Kurulum Dizini:\n{hedef}\n\n" +
                "Uygulamayı masaüstü kısayolundan veya Başlat Menüsünden başlatabilirsiniz.";

            AdimaGit(3);
        }
        catch (Exception ex)
        {
            LogEkle($"[HATA] {ex.Message}");
            MessageBox.Show($"Kurulum sırasında hata oluştu:\n{ex.Message}", "Kurulum Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AdimaGit(1);
        }
    }

    private void LogEkle(string satir)
    {
        _txtKurulumLog.AppendText(satir + Environment.NewLine);
    }

    private static void KisayolOlustur(string lnkYolu, string hedefExe, string calismaDizini)
    {
        Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null) return;
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(lnkYolu);
        shortcut.TargetPath = hedefExe;
        shortcut.WorkingDirectory = calismaDizini;
        shortcut.IconLocation = $"{hedefExe},0";
        shortcut.Description = UygulamaAdi;
        shortcut.Save();
    }

    private static void KayitDefteriBilgisiEkle(string hedefDizin, string exeYolu)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SiberVarlikZafiyetYonetim");
            key.SetValue("DisplayName", UygulamaAdi);
            key.SetValue("DisplayVersion", Surum);
            key.SetValue("Publisher", "Abdullah Gümüş — Fırat Üniversitesi");
            key.SetValue("InstallLocation", hedefDizin);
            key.SetValue("DisplayIcon", exeYolu);
            key.SetValue("UninstallString", $"cmd /c rmdir /s /q \"{hedefDizin}\"");
        }
        catch { }
    }
}
