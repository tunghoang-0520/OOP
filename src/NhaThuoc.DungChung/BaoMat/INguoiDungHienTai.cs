using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.DungChung.BaoMat;

/// <summary>
/// Ngữ cảnh người dùng hiện tại đang đăng nhập để kiểm soát RBAC tại tầng Service.
/// </summary>
public interface INguoiDungHienTai
{
    int? IdNguoiDung { get; }
    string? TenDangNhap { get; }
    string? HoTen { get; }
    VaiTroNguoiDung? VaiTro { get; }
    bool DaDangNhap { get; }

    void DatNguoiDungHienTai(int idNguoiDung, string tenDangNhap, string hoTen, VaiTroNguoiDung vaiTro);
    void XoaPhien();
}
