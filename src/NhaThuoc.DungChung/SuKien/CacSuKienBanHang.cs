using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.DungChung.SuKien;

/// <summary>
/// Các sự kiện miền bổ sung thuộc phân hệ Bán thuốc và Khách hàng (TV2).
/// </summary>

/// <summary>
/// Sự kiện hoàn tất phiếu đổi trả thuốc (BFD 4.3, BR15).
/// </summary>
public sealed record SuKienPhieuDoiTraHoanTat(
    int IdPhieuDoiTra,
    string MaPhieuDoiTra,
    int IdHoaDonGoc,
    int? IdKhachHang,
    decimal TongTienHoan,
    bool DaHoanTonKho,
    DateTime ThoiDiemHoanTat);

/// <summary>
/// Sự kiện hủy phiếu đổi trả thuốc (Quản trị viên — BR15).
/// </summary>
public sealed record SuKienPhieuDoiTraDaHuy(
    int IdPhieuDoiTra,
    string MaPhieuDoiTra,
    int IdHoaDonGoc,
    decimal TongTienHoan,
    DateTime ThoiDiemHuy,
    bool DaHoanTatTruocDo = true);
