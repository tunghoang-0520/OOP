namespace Pharmacy.Shared.Events;

/// <summary>
/// Sự kiện hoàn tất thanh toán hóa đơn bán thuốc.
/// </summary>
public sealed record InvoiceCompletedEvent(
    int HoaDonId,
    string MaHoaDon,
    int? KhachHangId,
    decimal TongThanhToan,
    DateTime CompletedAt);
