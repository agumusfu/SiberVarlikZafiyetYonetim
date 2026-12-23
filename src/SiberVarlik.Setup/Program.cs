using SiberVarlik.Setup.Forms;

namespace SiberVarlik.Setup;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new KurulumSihirbaziForm());
    }
}
