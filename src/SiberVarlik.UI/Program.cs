using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using SiberVarlik.Business.Services;
using SiberVarlik.Data.Context;
using SiberVarlik.Data.Seed;
using SiberVarlik.UI.Forms;

namespace SiberVarlik.UI;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        WindowsFormsSettings.SetPerMonitorDpiAware();
        ApplicationConfiguration.Initialize();

        // Modern Windows 11 / Fluent tarzı DevExpress WXI teması ve tutarlı varsayılan yazı tipi
        WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.5f);
        UserLookAndFeel.Default.SetSkinStyle("WXI");

        // Global istisna yakalayıcıları: beklenmeyen hatalarda uygulamanın çökmesini önler
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            XtraMessageBox.Show(
                $"İşlem sırasında beklenmeyen bir hata oluştu:\n{e.Exception.Message}",
                "Uygulama Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                XtraMessageBox.Show(
                    $"Kritik sistem hatası:\n{ex.Message}",
                    "Kritik Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        };

        try
        {
            var dbFactory = new AppDbContextFactory();
            DatabaseSeeder.BaslatVeOrnekVeriEkle(dbFactory);

            var denetimService = new DenetimService(dbFactory);
            var varlikService = new VarlikService(dbFactory, denetimService);
            var zafiyetService = new ZafiyetService(dbFactory, denetimService);
            var sorumluService = new SorumluService(dbFactory, denetimService);
            var yapayZekaService = new YapayZekaAsistanService(denetimService: denetimService);
            var nvdService = new NvdCveIstihbaratService(denetimService: denetimService);
            var iceAktarimService = new ZafiyetIceAktarimServisi(varlikService, zafiyetService, denetimService);
            var agDenetciService = new AgGuvenlikDenetciService(varlikService, denetimService);

            Application.Run(new MainForm(
                dbFactory,
                varlikService,
                zafiyetService,
                sorumluService,
                denetimService,
                yapayZekaService,
                nvdService,
                iceAktarimService,
                agDenetciService));
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(
                $"Uygulama başlatılırken hata oluştu:\n{ex.Message}",
                "Başlatma Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
