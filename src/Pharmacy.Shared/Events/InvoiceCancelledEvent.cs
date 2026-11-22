namespace Pharmacy.Shared.Events;

/// <summary>
/// Sự kiện hủy hóa đơn và hoàn tồn kho thành công.
/// </summary>
public sealed record InvoiceCancelledEvent(
    int HoaDonId,
    string MaHoaDon,
    int? KhachHangId,
    decimal TongThanhToan,
    DateTime CancelledAt,
    string Reason);
