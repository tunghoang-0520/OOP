namespace Pharmacy.WinForms.Shell;

/// <summary>
/// Khung màn hình chính dùng chung cho toàn bộ phân hệ Kho (TV1) và Bán thuốc (TV2).
/// </summary>
public class frm000_MainShell : Form
{
    public frm000_MainShell()
    {
        Text = "Hệ thống Quản lý Nhà thuốc — MI4090";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1024, 680);
    }
}
