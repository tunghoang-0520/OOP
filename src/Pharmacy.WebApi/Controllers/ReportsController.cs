using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Security;
using Pharmacy.WebApi.Services;

using Pharmacy.WebApi.Middleware;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/reports")]
public sealed class ReportsController : ControllerBase
{
    public sealed record ClearanceBatchItemDto(
        string DrugCode,
        string DrugName,
        string BatchNumber,
        DateTime ExpiryDate,
        int DaysRemaining,
        int QuantityOnHand,
        decimal HistoricalCostPrice,
        decimal ListPrice,
        decimal ClearancePrice,
        decimal AtRiskCapital,
        decimal ProjectedRevenue,
        string Recommendation);

    public sealed record ClearanceReportDto(
        DateTime ReferenceDate,
        int WarningDays,
        int BatchCount,
        decimal TotalAtRiskCapital,
        decimal TotalProjectedRevenue,
        decimal ProjectedRecoveryRatePercent,
        IReadOnlyList<ClearanceBatchItemDto> Items);

    private readonly ISystemConfigProvider _systemConfigProvider;
    private readonly ICurrentUserContext _userContext;
    private readonly InventoryReportService _inventoryReportService;
    private readonly ConsolidatedReportService _consolidatedReportService;
    private readonly SmartReorderForecastService _forecastService;
    private readonly ReportExporterFactory _exporterFactory;
    private readonly DocumentAuditEngine _auditEngine;
    private readonly ProcurementService _procurementService;
    private readonly StockDisposalService _disposalService;
    private readonly SupplierDebtPaymentService _debtPaymentService;
    private readonly SalesService _salesService;
    private readonly ReturnExchangeService _returnService;

    public ReportsController(
        ISystemConfigProvider systemConfigProvider,
        ICurrentUserContext userContext,
        InventoryReportService inventoryReportService,
        ConsolidatedReportService consolidatedReportService,
        SmartReorderForecastService forecastService,
        ReportExporterFactory exporterFactory,
        DocumentAuditEngine auditEngine,
        ProcurementService procurementService,
        StockDisposalService disposalService,
        SupplierDebtPaymentService debtPaymentService,
        SalesService salesService,
        ReturnExchangeService returnService)
    {
        _systemConfigProvider = systemConfigProvider;
        _userContext = userContext;
        _inventoryReportService = inventoryReportService;
        _consolidatedReportService = consolidatedReportService;
        _forecastService = forecastService;
        _exporterFactory = exporterFactory;
        _auditEngine = auditEngine;
        _procurementService = procurementService;
        _disposalService = disposalService;
        _debtPaymentService = debtPaymentService;
        _salesService = salesService;
        _returnService = returnService;
    }

    [HttpGet("export-formats")]
    public ActionResult<IReadOnlyList<ReportFormatOption>> GetExportFormats()
    {
        return Ok(_exporterFactory.GetSupportedFormats());
    }

    [RbacFeature("reports-inventory")]
    [HttpGet("bc01")]
    public ActionResult<StockExpiryReportResult> GetBc01(
        [FromQuery] DateTime? referenceDate = null,
        [FromQuery] int? warningDays = null,
        [FromQuery] int? drugId = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] BatchStatus? status = null,
        [FromQuery] bool onlyNearOrExpired = false)
    {
        return Ok(_inventoryReportService.GetStockAndNearExpiryReport(
            referenceDate: referenceDate ?? DateTime.Today,
            warningDays: warningDays ?? _systemConfigProvider.Current.NearExpiryWarningDays,
            drugId: drugId,
            drugGroupId: categoryId,
            status: status,
            onlyNearExpiryOrExpired: onlyNearOrExpired));
    }

    [RbacFeature("reports-procurement")]
    [HttpGet("bc02")]
    public ActionResult<ProcurementDebtReportResult> GetBc02(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int? supplierId = null)
    {
        DateTime to = (toDate ?? DateTime.Today).Date;
        DateTime from = (fromDate ?? to.AddMonths(-3)).Date;
        return Ok(_inventoryReportService.GetProcurementAndDebtReport(from, to, supplierId));
    }

    [RbacFeature("reports-revenue")]
    [HttpGet("bc03")]
    public ActionResult<IReadOnlyList<RevenueReportRow>> GetBc03(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int? staffUserId = null)
    {
        DateTime to = (toDate ?? DateTime.Today).Date;
        DateTime from = (fromDate ?? new DateTime(to.Year, to.Month, 1).AddMonths(-2)).Date;
        return Ok(_consolidatedReportService.GetRevenueReport(from, to, staffUserId));
    }

    [RbacFeature("reports-revenue")]
    [HttpGet("bc04")]
    public ActionResult<IReadOnlyList<CustomerPrescriptionReportRow>> GetBc04(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] CustomerTier? tier = null,
        [FromQuery] string? keyword = null)
    {
        DateTime to = (toDate ?? DateTime.Today).Date;
        DateTime from = (fromDate ?? new DateTime(to.Year, to.Month, 1).AddMonths(-2)).Date;
        return Ok(_consolidatedReportService.GetCustomerPrescriptionReport(from, to, tier, keyword));
    }

    [HttpGet("bc05")]
    public ActionResult<ConsolidatedProfitSummaryDto> GetBc05(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        DateTime to = (toDate ?? DateTime.Today).Date;
        DateTime from = (fromDate ?? new DateTime(to.Year, to.Month, 1).AddMonths(-2)).Date;
        return Ok(_consolidatedReportService.GetGrossProfitReport(from, to));
    }

    [HttpGet("audit-documents")]
    public ActionResult<DocumentAuditReport> AuditDocuments(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        DateTime to = (toDate ?? DateTime.Today).Date.AddDays(1).AddSeconds(-1);
        DateTime from = (fromDate ?? DateTime.Today.AddMonths(-6)).Date;

        var documents = new List<BaseDocument>();
        documents.AddRange(_procurementService.GetImports(from, to));
        documents.AddRange(_disposalService.GetDisposals(from, to));
        documents.AddRange(_debtPaymentService.GetPayments(from, to));
        documents.AddRange(_salesService.SearchInvoices(from, to));
        documents.AddRange(_returnService.Search(from, to));

        return Ok(_auditEngine.GenerateAuditSummary(documents));
    }

    [RbacFeature("reports-forecast")]
    [HttpGet("forecast")]
    public ActionResult<SmartForecastSummary> GetForecast(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int targetCoverDays = 30)
    {
        DateTime to = (toDate ?? DateTime.Today).Date;
        DateTime from = (fromDate ?? to.AddDays(-90)).Date;
        return Ok(_forecastService.GenerateReorderForecast(from, to, targetCoverDays));
    }

    [RbacFeature("reports-forecast")]
    [HttpGet("clearance")]
    public ActionResult<ClearanceReportDto> GetClearance(
        [FromQuery] DateTime? referenceDate = null,
        [FromQuery] int? warningDays = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        DateTime refDate = (referenceDate ?? DateTime.Today).Date;
        int warnDays = warningDays ?? _systemConfigProvider.Current.NearExpiryWarningDays;

        return Ok(BuildClearanceReport(refDate, warnDays));
    }

    [HttpGet("export/{reportType}")]
    public IActionResult ExportReport(
        string reportType,
        [FromQuery] string format = "EXCEL",
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] DateTime? referenceDate = null,
        [FromQuery] int? warningDays = null,
        [FromQuery] int? supplierId = null,
        [FromQuery] int? staffUserId = null,
        [FromQuery] CustomerTier? tier = null,
        [FromQuery] string? keyword = null,
        [FromQuery] int? drugId = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] BatchStatus? status = null,
        [FromQuery] bool onlyNearOrExpired = false,
        [FromQuery] int targetCoverDays = 30)
    {
        DateTime to = (toDate ?? DateTime.Today).Date;
        DateTime from = (fromDate ?? to.AddMonths(-3)).Date;
        DateTime refDate = (referenceDate ?? DateTime.Today).Date;
        int warnDays = warningDays ?? _systemConfigProvider.Current.NearExpiryWarningDays;
        string generatedBy = _userContext.FullName ?? _userContext.Username ?? "System";

        ReportExportRequest exportRequest;
        string prefix;

        switch (reportType.ToLowerInvariant())
        {
            case "bc01":
            {
                StockExpiryReportResult stock = _inventoryReportService.GetStockAndNearExpiryReport(
                    refDate, warnDays, drugId, categoryId, status, onlyNearOrExpired);
                exportRequest = new ReportExportRequest(
                    ReportTitle: "BÁO CÁO TỒN KHO THEO LÔ & CẢNH BÁO CẬN DATE (BC01)",
                    Subtitle: $"Mốc kiểm tra: {refDate:dd/MM/yyyy} | Ngưỡng cận date: {warnDays} ngày",
                    GeneratedAt: DateTime.Now,
                    GeneratedBy: generatedBy,
                    Headers:
                    [
                        "Mã thuốc", "Tên thuốc", "Nhóm", "ĐVT", "Số lô",
                        "NSX", "HSD", "Còn lại (ngày)", "SL Tồn", "Giá vốn", "Giá trị tồn", "Trạng thái"
                    ],
                    Rows: stock.Items.Select(i => (IReadOnlyList<string>)
                    [
                        i.Row.DrugCode,
                        i.Row.DrugName,
                        i.Row.GroupName,
                        i.Row.Unit,
                        i.Row.BatchNumber,
                        i.Row.ManufactureDate.ToString("dd/MM/yyyy"),
                        i.Row.ExpiryDate.ToString("dd/MM/yyyy"),
                        i.DaysRemaining.ToString(),
                        $"{i.Row.QuantityOnHand:#,##0}",
                        $"{i.Row.HistoricalCostPrice:#,##0}",
                        $"{i.StockValue:#,##0}",
                        i.IsExpired ? "Hết hạn" : i.IsNearExpiry ? "Cận date" : "An toàn"
                    ]).ToList(),
                    SummaryTotals: new Dictionary<string, string>
                    {
                        ["Tổng số lô"] = $"{stock.TotalBatches:#,##0}",
                        ["Số lô cận date / hết hạn"] = $"{stock.NearExpiryBatchCount:#,##0} / {stock.ExpiredBatchCount:#,##0}",
                        ["Tổng ĐVT tồn kho"] = $"{stock.TotalUnitsInStock:#,##0}",
                        ["Tổng giá trị tồn kho"] = $"{stock.TotalStockCostValue:#,##0} đ"
                    });
                prefix = "BC01_TonKho_CanDate";
                break;
            }
            case "bc02":
            {
                ProcurementDebtReportResult debt = _inventoryReportService.GetProcurementAndDebtReport(from, to, supplierId);
                exportRequest = new ReportExportRequest(
                    ReportTitle: "BÁO CÁO NHẬP HÀNG THEO KỲ & CÔNG NỢ NHÀ CUNG CẤP (BC02)",
                    Subtitle: $"Từ ngày {from:dd/MM/yyyy} đến ngày {to:dd/MM/yyyy}",
                    GeneratedAt: DateTime.Now,
                    GeneratedBy: generatedBy,
                    Headers:
                    [
                        "Mã NCC", "Tên nhà cung cấp", "Số phiếu nhập", "Tổng tiền nhập kỳ", "Đã thanh toán kỳ", "Công nợ hiện tại"
                    ],
                    Rows: debt.SupplierSummaries.Select(s => (IReadOnlyList<string>)
                    [
                        s.SupplierCode,
                        s.SupplierName,
                        $"{s.CompletedImportsInPeriod:#,##0}",
                        $"{s.TotalImportAmountInPeriod:#,##0}",
                        $"{s.TotalPaidInPeriod:#,##0}",
                        $"{s.CurrentDebt:#,##0}"
                    ]).ToList(),
                    SummaryTotals: new Dictionary<string, string>
                    {
                        ["Tổng số phiếu nhập hoàn tất"] = $"{debt.TotalCompletedImports:#,##0}",
                        ["Tổng giá trị nhập kỳ"] = $"{debt.TotalImportAmount:#,##0} đ",
                        ["Tổng đã thanh toán kỳ"] = $"{debt.TotalDebtPaidInPeriod:#,##0} đ",
                        ["Tổng công nợ phải trả"] = $"{debt.TotalOutstandingDebt:#,##0} đ"
                    });
                prefix = "BC02_NhapHang_CongNoNCC";
                break;
            }
            case "bc03":
            {
                IReadOnlyList<RevenueReportRow> rows = _consolidatedReportService.GetRevenueReport(from, to, staffUserId);
                exportRequest = _consolidatedReportService.BuildBc03ExportRequest(from, to, rows);
                prefix = "BC03_DoanhThu";
                break;
            }
            case "bc04":
            {
                IReadOnlyList<CustomerPrescriptionReportRow> rows = _consolidatedReportService.GetCustomerPrescriptionReport(from, to, tier, keyword);
                exportRequest = _consolidatedReportService.BuildBc04ExportRequest(from, to, rows);
                prefix = "BC04_KhachHang";
                break;
            }
            case "bc05":
            {
                ConsolidatedProfitSummaryDto summary = _consolidatedReportService.GetGrossProfitReport(from, to);
                exportRequest = _consolidatedReportService.BuildBc05ExportRequest(summary);
                prefix = "BC05_TongHop_LoiNhuan";
                break;
            }
            case "forecast":
            {
                SmartForecastSummary summary = _forecastService.GenerateReorderForecast(from, to, targetCoverDays);
                exportRequest = _forecastService.BuildForecastExportRequest(summary);
                prefix = "DuBao_NhapHang";
                break;
            }
            case "clearance":
            {
                RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
                ClearanceReportDto clearance = BuildClearanceReport(refDate, warnDays);
                var exportItems = clearance.Items.Select(x => new NearExpiryClearanceExportItem(
                    x.DrugCode,
                    x.DrugName,
                    x.BatchNumber,
                    x.ExpiryDate,
                    x.DaysRemaining,
                    x.QuantityOnHand,
                    x.HistoricalCostPrice,
                    x.ListPrice,
                    x.ClearancePrice,
                    x.AtRiskCapital,
                    x.ProjectedRevenue,
                    x.Recommendation)).ToList();
                exportRequest = _forecastService.BuildNearExpiryClearanceExportRequest(refDate, warnDays, exportItems);
                prefix = "XaKho_CanDate_BR12";
                break;
            }
            default:
                return BadRequest(new { errorCode = "INVALID_REPORT_TYPE", message = $"Loại báo cáo '{reportType}' không được hỗ trợ." });
        }

        (byte[] bytes, string contentType, string fileName) = ReportExportStreamHelper.ExportToBytes(
            _exporterFactory,
            format,
            exportRequest,
            prefix);

        return File(bytes, contentType, fileName);
    }

    private ClearanceReportDto BuildClearanceReport(DateTime refDate, int warnDays)
    {
        StockExpiryReportResult stockReport = _inventoryReportService.GetStockAndNearExpiryReport(
            referenceDate: refDate,
            warningDays: warnDays,
            onlyNearExpiryOrExpired: true);

        var items = new List<ClearanceBatchItemDto>();
        foreach (StockBatchReportItem item in stockReport.Items.Where(i => i.Row.QuantityOnHand > 0))
        {
            decimal listPrice = item.Row.ListPrice;
            decimal clearancePrice = decimal.Round(listPrice * 0.90m, 0, MidpointRounding.AwayFromZero);
            decimal atRiskCapital = item.Row.QuantityOnHand * item.Row.HistoricalCostPrice;
            decimal projectedRevenue = item.IsExpired ? 0m : item.Row.QuantityOnHand * clearancePrice;

            string recommendation = item.IsExpired
                ? "ĐÃ HẾT HẠN — Chuyển lập biên bản xuất hủy (BR04), cấm bán"
                : item.DaysRemaining <= 15
                    ? "CẬN DATE KHẨN — Áp dụng ngay BR12 (-10%) + ưu tiên xuất FEFO"
                    : "SẮP HẾT HẠN — Kích hoạt chiến lược NEAR_EXPIRY_10 (-10%) tại quầy POS";

            items.Add(new ClearanceBatchItemDto(
                item.Row.DrugCode,
                item.Row.DrugName,
                item.Row.BatchNumber,
                item.Row.ExpiryDate,
                item.DaysRemaining,
                item.Row.QuantityOnHand,
                item.Row.HistoricalCostPrice,
                listPrice,
                clearancePrice,
                atRiskCapital,
                projectedRevenue,
                recommendation));
        }

        decimal totalAtRisk = items.Sum(i => i.AtRiskCapital);
        decimal totalProjected = items.Sum(i => i.ProjectedRevenue);
        decimal marginPct = totalAtRisk > 0m
            ? decimal.Round((totalProjected / totalAtRisk) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        return new ClearanceReportDto(
            ReferenceDate: refDate,
            WarningDays: warnDays,
            BatchCount: items.Count,
            TotalAtRiskCapital: totalAtRisk,
            TotalProjectedRevenue: totalProjected,
            ProjectedRecoveryRatePercent: marginPct,
            Items: items);
    }
}
