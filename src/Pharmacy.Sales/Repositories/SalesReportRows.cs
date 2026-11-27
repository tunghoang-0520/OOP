using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Dữ liệu báo cáo BC03: Doanh thu theo ngày, nhân viên và phân loại OTC vs Rx
/// (đã loại trừ đơn Cancelled/Draft và trừ phần tiền hoàn đổi trả Completed — BR15).
/// </summary>
public sealed record RevenueReportRow(
    DateTime Date,
    int CreatedByUserId,
    string UserCode,
    string StaffName,
    bool IsPrescriptionSale,
    int InvoiceCount,
    decimal TotalSubtotal,
    decimal TotalDiscount,
    decimal NetRevenue,
    decimal TotalCogs,
    decimal GrossProfit,
    decimal TotalReturnRefund = 0m);

/// <summary>
/// Dữ liệu báo cáo BC04: Thống kê Khách hàng &amp; tình hình tiêu thụ Đơn thuốc bác sĩ (Rx).
/// </summary>
public sealed record CustomerPrescriptionReportRow(
    int CustomerId,
    string CustomerCode,
    string FullName,
    string? PhoneNumber,
    CustomerTier MemberTier,
    int LoyaltyPoints,
    string? AllergyHistory,
    int TotalPrescriptions,
    int FulfilledPrescriptions,
    int PendingPrescriptions,
    int ExpiredPrescriptions,
    int CompletedInvoices,
    decimal TotalSpent);

/// <summary>
/// Chi tiết Nhập – Xuất – Tồn &amp; Xuất hủy theo từng thuốc trong báo cáo tổng hợp BC05 (liên phân hệ TV1 ↔ TV2).
/// </summary>
public sealed record ConsolidatedInventoryProfitRow(
    int DrugId,
    string DrugCode,
    string DrugName,
    string Unit,
    bool IsPrescriptionOnly,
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
