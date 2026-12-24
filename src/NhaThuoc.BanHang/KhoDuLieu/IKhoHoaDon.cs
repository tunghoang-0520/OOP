using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.BanHang.KhoDuLieu;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Hóa đơn bán thuốc &amp; Chi tiết hóa đơn (hỗ trợ BR08, BR09, ACID xuyên PH).
/// </summary>
public interface IKhoHoaDon
{
    HoaDon? LayTheoId(int idHoaDon, IDonViCongViec? donViCongViec = null);
    HoaDon? LayTheoMa(string maHoaDon, IDonViCongViec? donViCongViec = null);

    IReadOnlyList<HoaDon> TimKiem(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        int? idKhachHang = null,
        int? idNguoiLap = null,
        TrangThaiChungTu? trangThai = null,
        string? tuKhoa = null,
        IDonViCongViec? donViCongViec = null);

    IReadOnlyList<TomTatQuanLyHoaDonDto> TimKiemTomTatQuanLy(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        TrangThaiChungTu? trangThai = null,
        PhuongThucThanhToan? phuongThucThanhToan = null,
        string? tuKhoa = null,
        IDonViCongViec? donViCongViec = null);

    ChiTietQuanLyHoaDonDto? LayChiTietQuanLy(int idHoaDon, IDonViCongViec? donViCongViec = null);

    int ThemMoi(HoaDon hoaDon, IDonViCongViec? donViCongViec = null);
    void CapNhatTrangThaiVaHuy(HoaDon hoaDon, IDonViCongViec? donViCongViec = null);
}
