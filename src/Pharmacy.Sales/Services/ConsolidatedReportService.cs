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
    /// BC03: Doanh thu theo kỳ và nhân viên (đã loại trừ đơn Cancelled/Draft).
    /// </summary>
    public IReadOnlyList<RevenueReportRow> GetRevenueReport(
        DateTime fromDate,
        DateTime toDate,
        int? createdByUserId = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        ValidateDateRange(fromDate, toDate);

        return _reportRepo.GetRevenueReport(fromDate, toDate, createdByUserId);
    }

    /// <summary>
    /// BC04: Báo cáo Đơn thuốc (thống kê hóa đơn &amp; thuốc kê đơn Rx / OTC đã bán).
    /// </summary>
    public PrescriptionSalesReportResult GetPrescriptionSalesReport(
        DateTime fromDate,
        DateTime toDate,
        string? rxFilter = "RX",
        string? keyword = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        ValidateDateRange(fromDate, toDate);

        string normalizedFilter = string.IsNullOrWhiteSpace(rxFilter)
            ? "RX"
            : rxFilter.Trim().ToUpperInvariant();

        if (normalizedFilter is not ("RX" or "OTC" or "ALL"))
        {
            throw new ValidationDomainException(
                $"Bộ lọc loại đơn thuốc '{rxFilter}' không hợp lệ. Chỉ chấp nhận: RX, OTC hoặc ALL.");
        }

        return _reportRepo.GetPrescriptionSalesReport(fromDate, toDate, normalizedFilter, keyword);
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
            "Ngày", "Mã NV", "Nhân viên", "Số HĐ",
            "Tạm tính (VNĐ)", "Giảm giá (VNĐ)", "Tiền hoàn đổi trả (VNĐ)",
            "Doanh thu thuần sau đổi trả (VNĐ)", "Giá vốn COGS (VNĐ)", "Lợi nhuận gộp (VNĐ)"
        };

        var tableRows = rows.Select(r => (IReadOnlyList<string>)new[]
        {
            r.Date.ToString("dd/MM/yyyy"),
            r.UserCode,
            r.StaffName,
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
            ReportTitle: "BÁO CÁO DOANH THU",
            Subtitle: $"Giai đoạn: {fromDate:dd/MM/yyyy} – {toDate:dd/MM/yyyy} (Loại trừ 100% đơn Cancelled)",
            GeneratedAt: DateTime.Now,
            GeneratedBy: _userContext.FullName ?? _userContext.Username ?? "System",
            Headers: headers,
            Rows: tableRows,
            SummaryTotals: totals);
    }

    public ReportExportRequest BuildBc04ExportRequest(PrescriptionSalesReportResult report)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        ArgumentNullException.ThrowIfNull(report);

        var headers = new[]
        {
            "Ngày bán", "Mã HĐ", "Khách hàng", "Dược sĩ", "Mã thuốc",
            "Tên thuốc", "Hoạt chất", "Số lô", "Phân loại", "SL", "ĐVT",
            "Đơn giá (VNĐ)", "Thành tiền (VNĐ)"
        };

        var tableRows = report.Items.Select(r => (IReadOnlyList<string>)new[]
        {
            r.DocumentDate.ToString("dd/MM/yyyy HH:mm"),
            r.InvoiceCode,
            r.CustomerName,
            r.StaffName,
            r.DrugCode,
            r.DrugName,
            r.ActiveIngredient,
            r.BatchNumber,
            r.IsPrescriptionDrug ? "Kê đơn (Rx)" : "Không kê đơn (OTC)",
            r.Quantity.ToString("#,##0"),
            r.Unit,
            r.HistoricalUnitPrice.ToString("#,##0"),
            r.LineTotal.ToString("#,##0")
        }).ToList();

        var totals = new Dictionary<string, string>
        {
            ["Số HĐ có thuốc kê đơn (Rx) / Tổng HĐ"] = $"{report.PrescriptionInvoiceCount:#,##0} / {report.TotalInvoiceCount:#,##0}",
            ["Tổng SL thuốc kê đơn (Rx) đã bán"] = $"{report.TotalPrescriptionUnits:#,##0}",
            ["Doanh thu thuốc kê đơn (Rx)"] = $"{report.PrescriptionRevenue:#,##0} VNĐ",
            ["Doanh thu thuốc không kê đơn (OTC)"] = $"{report.OtcRevenue:#,##0} VNĐ",
            ["Tỷ trọng doanh thu Rx"] = $"{report.PrescriptionRevenueSharePercent:0.##}%"
        };

        string filterLabel = report.FilterMode switch
        {
            "RX" => "Chỉ thuốc kê đơn (Rx)",
            "OTC" => "Không kê đơn (OTC)",
            _ => "Tất cả Rx & OTC"
        };

        return new ReportExportRequest(
            ReportTitle: "BÁO CÁO ĐƠN THUỐC",
            Subtitle: $"Giai đoạn: {report.FromDate:dd/MM/yyyy} – {report.ToDate:dd/MM/yyyy} | Bộ lọc: {filterLabel}",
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
            "Mã thuốc", "Tên thuốc", "ĐVT",
            "SL Nhập", "Giá trị Nhập (VNĐ)", "SL Bán", "Tiền bán trước giảm (VNĐ)",
            "Giá vốn COGS (VNĐ)", "SL Xuất hủy", "Thiệt hại hủy (VNĐ)", "Tồn hiện tại"
        };

        var tableRows = summary.DrugDetails.Select(r => (IReadOnlyList<string>)new[]
        {
            r.DrugCode,
            r.DrugName,
            r.Unit,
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
            ReportTitle: "BÁO CÁO LỢI NHUẬN",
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
