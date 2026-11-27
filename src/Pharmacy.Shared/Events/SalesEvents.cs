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
    int PrescriptionId,
    string PrescriptionCode,
    int InvoiceId,
    int CustomerId,
    DateTime FulfilledAt);

/// <summary>
/// Sự kiện khách hàng thay đổi hạng thành viên sau khi tích điểm hoặc hoàn điểm do hủy hóa đơn (BR10).
/// </summary>
public sealed record CustomerTierChangedEvent(
    int CustomerId,
    string CustomerCode,
    string FullName,
    CustomerTier PreviousTier,
    CustomerTier NewTier,
    int CurrentPoints,
    DateTime ChangedAt);

/// <summary>
/// Sự kiện hoàn tất phiếu đổi trả thuốc (BFD 4.3, BR15).
/// </summary>
public sealed record ReturnExchangeCompletedEvent(
    int ReturnDocumentId,
    string ReturnDocumentCode,
    int OriginalInvoiceId,
    int? CustomerId,
    decimal TotalRefundAmount,
    bool HasRestoredStock,
    DateTime CompletedAt);

/// <summary>
/// Sự kiện hủy phiếu đổi trả thuốc (Admin — BR15).
/// </summary>
public sealed record ReturnExchangeCancelledEvent(
    int ReturnDocumentId,
    string ReturnDocumentCode,
    int OriginalInvoiceId,
    decimal TotalRefundAmount,
    DateTime CancelledAt);
