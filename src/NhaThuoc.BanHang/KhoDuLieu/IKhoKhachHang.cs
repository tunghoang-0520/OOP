using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.BanHang.KhoDuLieu;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Khách hàng (hỗ trợ BR10 tích điểm/thăng hạng).
/// </summary>
public interface IKhoKhachHang
{
    KhachHang? LayTheoId(int idKhachHang, IDonViCongViec? donViCongViec = null);
    KhachHang? LayTheoMa(string maKhachHang, IDonViCongViec? donViCongViec = null);
    KhachHang? LayTheoSoDienThoai(string soDienThoai, IDonViCongViec? donViCongViec = null);

    IReadOnlyList<KhachHang> TimKiem(
        string? tuKhoa = null,
        HangKhachHang? hangKhachHang = null,
        bool? dangHoatDong = null,
        IDonViCongViec? donViCongViec = null);

    int ThemMoi(KhachHang khachHang, IDonViCongViec? donViCongViec = null);
    void CapNhat(KhachHang khachHang, IDonViCongViec? donViCongViec = null);

    /// <summary>
    /// Cập nhật nguyên tử điểm tích lũy và hạng thành viên trong cùng IDonViCongViec Transaction với hóa đơn &amp; tồn kho TV1.
    /// </summary>
    void CapNhatDiemVaHang(
        int idKhachHang,
        int diemTichLuy,
        HangKhachHang hangKhachHang,
        DateTime ngayCapNhat,
        IDonViCongViec? donViCongViec = null);
}
