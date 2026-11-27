using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dịch vụ Báo cáo phân hệ Bán hàng (BC03, BC04) và Báo cáo Tổng hợp Lợi nhuận gộp liên phân hệ TV1 ↔ TV2 (BC05).
/// RBAC tầng Service: BC03/BC04 cho Admin &amp; Pharmacist; BC05 CHỈ cho Admin.
/// </summary>
public sealed class ConsolidatedReportService
{
    private readonly IConsolidatedReportRepository _reportRepo;
    private readonly ICurrentUserContext _userContext;

    public ConsolidatedReportService(
        IConsolidatedReportRepository reportRepo,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(reportRepo);
        ArgumentNullException.ThrowIfNull(userContext);

        _reportRepo = reportRepo;
        _userContext = userContext;
    }

    /// <summary>
    /// BC03: Doanh thu theo kỳ, nhân viên và phân loại OTC vs Rx (đã loại trừ đơn Cancelled/Draft).
    /// </summary>
    public IReadOnlyList<RevenueReportRow> GetRevenueReport(
        DateTime fromDate,
        DateTime toDate,
        int? createdByUserId = null,
        bool? isPrescriptionOnly = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        ValidateDateRange(fromDate, toDate);

        return _reportRepo.GetRevenueReport(fromDate, toDate, createdByUserId, isPrescriptionOnly);
    }

    /// <summary>
    /// BC04: Thống kê Khách hàng &amp; tình hình tiêu thụ Đơn thuốc Rx.
    /// </summary>
    public IReadOnlyList<CustomerPrescriptionReportRow> GetCustomerPrescriptionReport(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CustomerTier? memberTier = null,
        string? keyword = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (fromDate.HasValue && toDate.HasValue)
        {
            ValidateDateRange(fromDate.Value, toDate.Value);
        }

        return _reportRepo.GetCustomerPrescriptionReport(fromDate, toDate, memberTier, keyword);
    }

    /// <summary>
    /// BC05 (Liên phân hệ TV1 ↔ TV2): Báo cáo Tổng hợp Nhập–Xuất–Tồn &amp; Lợi nhuận gộp — CHỈ Admin được xem.
    /// </summary>
    public ConsolidatedProfitSummaryDto GetGrossProfitReport(DateTime fromDate, DateTime toDate)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        ValidateDateRange(fromDate, toDate);

        return _reportRepo.GetConsolidatedProfitReport(fromDate, toDate);
    }

    public ReportExportRequest BuildBc03ExportRequest(
        DateTime fromDate,
        DateTime toDate,
        IReadOnlyList<RevenueReportRow> rows)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        ArgumentNullException.ThrowIfNull(rows);

        var headers = new[]
        {
            "Ngày", "Mã NV", "Nhân viên", "Phân loại", "Số HĐ",
            "Tạm tính (VNĐ)", "Giảm giá (VNĐ)", "Tiền hoàn đổi trả (VNĐ)",
            "Doanh thu thuần sau đổi trả (VNĐ)", "Giá vốn COGS (VNĐ)", "Lợi nhuận gộp (VNĐ)"
        };

        var tableRows = rows.Select(r => (IReadOnlyList<string>)new[]
        {
            r.Date.ToString("dd/MM/yyyy"),
            r.UserCode,
            r.StaffName,
            r.IsPrescriptionSale ? "Rx (Kê đơn)" : "OTC (Không kê đơn)",
            r.InvoiceCount.ToString("#,##0"),
            r.TotalSubtotal.ToString("#,##0"),
            r.TotalDiscount.ToString("#,##0"),
            r.TotalReturnRefund.ToString("#,##0"),
            r.NetRevenue.ToString("#,##0"),
            r.TotalCogs.ToString("#,##0"),
            r.GrossProfit.ToString("#,##0")
        }).ToList();

        var totals = new Dictionary<string, string>
        {
            ["Tổng số hóa đơn hoàn tất"] = rows.Sum(r => r.InvoiceCount).ToString("#,##0"),
            ["Tổng tiền hoàn đổi trả (BR15)"] = $"{rows.Sum(r => r.TotalReturnRefund):#,##0} VNĐ",
            ["Tổng doanh thu thuần sau đổi trả"] = $"{rows.Sum(r => r.NetRevenue):#,##0} VNĐ",
            ["Tổng giá vốn COGS"] = $"{rows.Sum(r => r.TotalCogs):#,##0} VNĐ",
            ["Tổng lợi nhuận gộp"] = $"{rows.Sum(r => r.GrossProfit):#,##0} VNĐ"
        };

        return new ReportExportRequest(
            ReportTitle: "BÁO CÁO DOANH THU THEO KỲ / NHÂN VIÊN / OTC-RX (BC03)",
            Subtitle: $"Giai đoạn: {fromDate:dd/MM/yyyy} – {toDate:dd/MM/yyyy} (Loại trừ 100% đơn Cancelled)",
            GeneratedAt: DateTime.Now,
            GeneratedBy: _userContext.FullName ?? _userContext.Username ?? "System",
            Headers: headers,
            Rows: tableRows,
            SummaryTotals: totals);
    }

    public ReportExportRequest BuildBc04ExportRequest(
        DateTime? fromDate,
        DateTime? toDate,
        IReadOnlyList<CustomerPrescriptionReportRow> rows)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        ArgumentNullException.ThrowIfNull(rows);

        var headers = new[]
        {
            "Mã KH", "Họ tên", "SĐT", "Hạng", "Điểm", "Tiền sử dị ứng",
            "Tổng đơn Rx", "Đã cấp phát", "Chờ cấp phát", "Hết hạn", "Số HĐ", "Tổng chi tiêu (VNĐ)"
        };

        var tableRows = rows.Select(r => (IReadOnlyList<string>)new[]
        {
            r.CustomerCode,
            r.FullName,
            r.PhoneNumber ?? string.Empty,
            r.MemberTier.ToString(),
            r.LoyaltyPoints.ToString("#,##0"),
            r.AllergyHistory ?? "Không",
            r.TotalPrescriptions.ToString("#,##0"),
            r.FulfilledPrescriptions.ToString("#,##0"),
            r.PendingPrescriptions.ToString("#,##0"),
            r.ExpiredPrescriptions.ToString("#,##0"),
            r.CompletedInvoices.ToString("#,##0"),
            r.TotalSpent.ToString("#,##0")
        }).ToList();

        string periodText = fromDate.HasValue && toDate.HasValue
            ? $"Giai đoạn: {fromDate.Value:dd/MM/yyyy} – {toDate.Value:dd/MM/yyyy}"
            : "Toàn bộ thời gian";

        var totals = new Dictionary<string, string>
        {
            ["Tổng số khách hàng"] = rows.Count.ToString("#,##0"),
            ["Tổng đơn thuốc Rx"] = rows.Sum(r => r.TotalPrescriptions).ToString("#,##0"),
            ["Tổng chi tiêu hoàn tất"] = $"{rows.Sum(r => r.TotalSpent):#,##0} VNĐ"
        };

        return new ReportExportRequest(
            ReportTitle: "BÁO CÁO KHÁCH HÀNG & TIÊU THỤ ĐƠN THUỐC RX (BC04)",
            Subtitle: periodText,
            GeneratedAt: DateTime.Now,
            GeneratedBy: _userContext.FullName ?? _userContext.Username ?? "System",
            Headers: headers,
            Rows: tableRows,
            SummaryTotals: totals);
    }

    public ReportExportRequest BuildBc05ExportRequest(ConsolidatedProfitSummaryDto summary)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        ArgumentNullException.ThrowIfNull(summary);

        var headers = new[]
        {
            "Mã thuốc", "Tên thuốc", "ĐVT", "Loại",
            "SL Nhập", "Giá trị Nhập (VNĐ)", "SL Bán", "Tiền bán trước giảm (VNĐ)",
            "Giá vốn COGS (VNĐ)", "SL Xuất hủy", "Thiệt hại hủy (VNĐ)", "Tồn hiện tại"
        };

        var tableRows = summary.DrugDetails.Select(r => (IReadOnlyList<string>)new[]
        {
            r.DrugCode,
            r.DrugName,
            r.Unit,
            r.IsPrescriptionOnly ? "Rx" : "OTC",
            r.TotalImportedQuantity.ToString("#,##0"),
            r.TotalImportValue.ToString("#,##0"),
            r.TotalSoldQuantity.ToString("#,##0"),
            r.TotalGrossSales.ToString("#,##0"),
            r.TotalSalesCogs.ToString("#,##0"),
            r.TotalDisposedQuantity.ToString("#,##0"),
            r.TotalDisposalLoss.ToString("#,##0"),
            r.CurrentStockQuantity.ToString("#,##0")
        }).ToList();

        var totals = new Dictionary<string, string>
        {
            ["Số hóa đơn hoàn tất / Đã hủy"] = $"{summary.CompletedInvoiceCount:#,##0} / {summary.CancelledInvoiceCount:#,##0}",
            ["Tổng giá trị nhập kho (TV1)"] = $"{summary.TotalImportValue:#,##0} VNĐ",
            ["Tiền hoàn đổi trả (Completed — BR15)"] = $"{summary.TotalReturnRefund:#,##0} VNĐ",
            ["Doanh thu thuần sau đổi trả"] = $"{summary.NetRevenue:#,##0} VNĐ",
            ["Tổng giá vốn COGS thuần"] = $"{summary.TotalCogs:#,##0} VNĐ",
            ["Thiệt hại xuất hủy (Approved TV1)"] = $"{summary.TotalDisposalLoss:#,##0} VNĐ",
            ["Lợi nhuận gộp liên phân hệ"] = $"{summary.GrossProfit:#,##0} VNĐ ({summary.GrossProfitMarginPercent:0.##}%)"
        };

        return new ReportExportRequest(
            ReportTitle: "BÁO CÁO TỔNG HỢP NHẬP–XUẤT–TỒN & LỢI NHUẬN GỘP TV1↔TV2 (BC05)",
            Subtitle: $"Giai đoạn: {summary.FromDate:dd/MM/yyyy} – {summary.ToDate:dd/MM/yyyy}",
            GeneratedAt: DateTime.Now,
            GeneratedBy: _userContext.FullName ?? _userContext.Username ?? "System",
            Headers: headers,
            Rows: tableRows,
            SummaryTotals: totals);
    }

    private static void ValidateDateRange(DateTime fromDate, DateTime toDate)
    {
        if (fromDate > toDate)
        {
            throw new ValidationDomainException(
                $"Từ ngày ({fromDate:dd/MM/yyyy}) không được lớn hơn đến ngày ({toDate:dd/MM/yyyy}).");
        }
    }
}
