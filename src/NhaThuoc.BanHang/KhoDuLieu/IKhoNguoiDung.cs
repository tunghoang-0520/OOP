using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.BanHang.KhoDuLieu;

/// <summary>
/// Hợp đồng truy xuất dữ liệu tài khoản Người dùng &amp; phân quyền RBAC (TV2 sở hữu).
/// </summary>
public interface IKhoNguoiDung
{
    NguoiDung? LayTheoId(int idNguoiDung, IDonViCongViec? donViCongViec = null);
    NguoiDung? LayTheoTenDangNhap(string tenDangNhap, IDonViCongViec? donViCongViec = null);
    NguoiDung? LayTheoMa(string maNguoiDung, IDonViCongViec? donViCongViec = null);

    IReadOnlyList<NguoiDung> TimKiem(
        string? tuKhoa = null,
        VaiTroNguoiDung? vaiTro = null,
        bool? dangHoatDong = null,
        IDonViCongViec? donViCongViec = null);

    int ThemMoi(NguoiDung nguoiDung, IDonViCongViec? donViCongViec = null);
    void CapNhat(NguoiDung nguoiDung, IDonViCongViec? donViCongViec = null);
    void Xoa(int idNguoiDung, IDonViCongViec? donViCongViec = null);
}
