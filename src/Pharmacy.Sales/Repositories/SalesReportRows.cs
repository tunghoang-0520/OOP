using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Dữ liệu báo cáo BC03: Doanh thu theo ngày và nhân viên
/// (đã loại trừ đơn Cancelled/Draft và trừ phần tiền hoàn đổi trả Completed — BR15).
/// </summary>
public sealed record RevenueReportRow(
    DateTime Date,
    int CreatedByUserId,
    string UserCode,
    string StaffName,
    int InvoiceCount,
    decimal TotalSubtotal,
    decimal TotalDiscount,
    decimal NetRevenue,
    decimal TotalCogs,
    decimal GrossProfit,
    decimal TotalReturnRefund = 0m);

/// <summary>
/// Dữ liệu chi tiết báo cáo BC04: Báo cáo Đơn thuốc (lọc theo thuốc kê đơn Rx / OTC trên hóa đơn Completed).
/// </summary>
public sealed record PrescriptionSalesReportRow(
    int InvoiceId,
    string InvoiceCode,
    DateTime DocumentDate,
    string? CustomerCode,
    string CustomerName,
    string StaffCode,
    string StaffName,
    int DrugId,
    string DrugCode,
    string DrugName,
    string ActiveIngredient,
    string Unit,
    string BatchNumber,
    bool IsPrescriptionDrug,
    int Quantity,
    decimal HistoricalUnitPrice,
    decimal LineTotal);

/// <summary>
/// Kết quả tổng hợp &amp; chi tiết báo cáo BC04: Báo cáo Đơn thuốc.
/// </summary>
public sealed record PrescriptionSalesReportResult(
    DateTime FromDate,
    DateTime ToDate,
    string FilterMode,
    int TotalInvoiceCount,
    int PrescriptionInvoiceCount,
    int OtcOnlyInvoiceCount,
    int TotalPrescriptionUnits,
    decimal PrescriptionRevenue,
    decimal OtcRevenue,
    decimal PrescriptionRevenueSharePercent,
    IReadOnlyList<PrescriptionSalesReportRow> Items);

/// <summary>
/// Chi tiết Nhập – Xuất – Tồn &amp; Xuất hủy theo từng thuốc trong báo cáo tổng hợp BC05 (liên phân hệ TV1 ↔ TV2).
/// </summary>
public sealed record ConsolidatedInventoryProfitRow(
    int DrugId,
    string DrugCode,
    string DrugName,
    string Unit,
    int TotalImportedQuantity,
    decimal TotalImportValue,
    int TotalSoldQuantity,
    decimal TotalGrossSales,
    decimal TotalSalesCogs,
    int TotalDisposedQuantity,
    decimal TotalDisposalLoss,
    int CurrentStockQuantity);

/// <summary>
/// Tổng hợp Lợi nhuận gộp &amp; Nhập – Xuất – Tồn toàn nhà thuốc (BC05 liên phân hệ TV1 ↔ TV2).
/// Công thức: NetRevenue (thuần sau đổi trả) = TotalAmount(Completed) - TotalReturnRefund(Completed);
/// GrossProfit = NetRevenue - TotalCogs (đã trừ COGS hàng hoàn kho) - TotalDisposalLoss (Approved TV1).
/// </summary>
public sealed record ConsolidatedProfitSummaryDto(
    DateTime FromDate,
    DateTime ToDate,
    int CompletedInvoiceCount,
    int CancelledInvoiceCount,
    decimal TotalSubtotal,
    decimal TotalDiscount,
    decimal NetRevenue,
    decimal TotalCogs,
    decimal TotalDisposalLoss,
    decimal TotalImportValue,
    decimal GrossProfit,
    decimal GrossProfitMarginPercent,
    IReadOnlyList<ConsolidatedInventoryProfitRow> DrugDetails,
    decimal TotalReturnRefund = 0m);

/// <summary>
/// Tóm tắt hóa đơn phục vụ màn hình Quản lý hóa đơn (1 query SQL JOIN, không N+1).
/// </summary>
public sealed record InvoiceManagementSummaryDto(
    int Id,
    string InvoiceCode,
    DateTime DocumentDate,
    int? CustomerId,
    string CustomerName,
    string? CustomerPhone,
    int? ShiftId,
    string? ShiftCode,
    int CreatedByUserId,
    string CreatedByUserName,
    PaymentMethod PaymentMethod,
    string DiscountStrategyCode,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TotalAmount,
    int EarnedPoints,
    DocumentStatus Status,
    string? CancelReason,
    string? CancelledByUserName,
    DateTime? CancelledAt,
    string? Notes,
    int ItemCount);

/// <summary>
/// Dòng chi tiết hóa đơn phục vụ màn hình Quản lý hóa đơn.
/// </summary>
public sealed record InvoiceManagementLineDto(
    int DrugId,
    string DrugCode,
    string DrugName,
    string Unit,
    int BatchId,
    int Quantity,
    decimal HistoricalUnitPrice,
    decimal HistoricalCostPrice,
    decimal LineTotal);

/// <summary>
/// Chi tiết đầy đủ hóa đơn phục vụ màn hình Quản lý hóa đơn.
/// </summary>
public sealed record InvoiceManagementDetailDto(
    InvoiceManagementSummaryDto Header,
    IReadOnlyList<InvoiceManagementLineDto> Items);
