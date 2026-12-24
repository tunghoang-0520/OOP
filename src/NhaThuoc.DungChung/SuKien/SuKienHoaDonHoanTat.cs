namespace NhaThuoc.DungChung.SuKien;

/// <summary>
/// Sự kiện hoàn tất thanh toán hóa đơn bán thuốc.
/// </summary>
public sealed record SuKienHoaDonHoanTat(
    int IdHoaDon,
    string MaHoaDon,
    int? IdKhachHang,
    decimal TongThanhToan,
    DateTime ThoiDiemHoanTat);
