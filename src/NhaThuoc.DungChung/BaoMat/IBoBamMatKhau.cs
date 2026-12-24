namespace NhaThuoc.DungChung.BaoMat;

/// <summary>
/// Hợp đồng băm và xác thực mật khẩu an toàn (PBKDF2 + Salt).
/// </summary>
public interface IBoBamMatKhau
{
    string BamMatKhau(string matKhauThuan);
    bool XacThucMatKhau(string matKhauThuan, string chuoiBamLuuTru);
}
