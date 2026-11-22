using Pharmacy.WinForms.Shell;

namespace Pharmacy.WinForms;

static class Program
{
    /// <summary>
    /// Điểm vào chính của ứng dụng WinForms.
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new frm000_MainShell());
    }
}