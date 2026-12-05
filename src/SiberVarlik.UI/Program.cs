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
        ApplicationConfiguration.Initialize();

        // Modern DevExpress teması
        UserLookAndFeel.Default.SetSkinStyle("WXI");

        try
        {
            using var dbContext = new AppDbContext();
            DatabaseSeeder.BaslatVeOrnekVeriEkle(dbContext);

            var varlikService = new VarlikService(dbContext);
            var zafiyetService = new ZafiyetService(dbContext);
            var sorumluService = new SorumluService(dbContext);
            var yapayZekaService = new YapayZekaAsistanService();

            Application.Run(new MainForm(varlikService, zafiyetService, sorumluService, yapayZekaService));
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(
                $"Uygulama başlatılırken beklenmeyen bir hata oluştu:\n{ex.Message}",
                "Başlatma Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
