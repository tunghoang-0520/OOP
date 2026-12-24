namespace NhaThuoc.DungChung.SuKien;

/// <summary>
/// Sự kiện hủy hóa đơn và hoàn tồn kho thành công.
/// </summary>
public sealed record SuKienHoaDonDaHuy(
    int IdHoaDon,
    string MaHoaDon,
    int? IdKhachHang,
    decimal TongThanhToan,
    DateTime ThoiDiemHuy,
    string LyDo,
    bool DaHoanTatTruocDo = true);
