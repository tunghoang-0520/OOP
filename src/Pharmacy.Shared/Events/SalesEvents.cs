using Pharmacy.Shared.Domain;

namespace Pharmacy.Shared.Events;

/// <summary>
/// Các sự kiện miền bổ sung thuộc phân hệ Bán thuốc, Đơn thuốc Rx và Khách hàng (TV2).
/// (InvoiceCompletedEvent và InvoiceCancelledEvent được định nghĩa riêng cùng namespace Pharmacy.Shared.Events.)
/// </summary>

/// <summary>
/// Sự kiện đơn thuốc bác sĩ (Rx) đã được cấp phát hoàn tất gắn với một hóa đơn bán lẻ.
/// </summary>
public sealed record PrescriptionFulfilledEvent(
    int DonThuocId,
    string MaDonThuoc,
    int HoaDonId,
    int KhachHangId,
    DateTime FulfilledAt);

/// <summary>
/// Sự kiện khách hàng thay đổi hạng thành viên sau khi tích điểm hoặc hoàn điểm do hủy hóa đơn (BR10).
/// </summary>
public sealed record CustomerTierChangedEvent(
    int KhachHangId,
    string MaKhachHang,
    string HoTen,
    CustomerTier PreviousTier,
    CustomerTier NewTier,
    int CurrentPoints,
    DateTime ChangedAt);

/// <summary>
/// Sự kiện hoàn tất phiếu đổi trả thuốc (BFD 4.3, BR15).
/// </summary>
public sealed record ReturnExchangeCompletedEvent(
    int PhieuDoiTraId,
    string MaPhieuDoiTra,
    int HoaDonGocId,
    int? KhachHangId,
    decimal TongTienHoan,
    bool HasRestoredStock,
    DateTime CompletedAt);

/// <summary>
/// Sự kiện hủy phiếu đổi trả thuốc (Admin — BR15).
/// </summary>
public sealed record ReturnExchangeCancelledEvent(
    int PhieuDoiTraId,
    string MaPhieuDoiTra,
    int HoaDonGocId,
    decimal TongTienHoan,
    DateTime CancelledAt);
