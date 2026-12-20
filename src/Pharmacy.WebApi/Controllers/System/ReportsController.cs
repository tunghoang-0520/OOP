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
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WebApi.Middleware;
using Pharmacy.WebApi.Services;


namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/reports")]
public sealed class ReportsController : ControllerBase
{
    private readonly ISystemConfigProvider _systemConfigProvider;
    private readonly IRbacMatrixProvider _rbacMatrixProvider;
    private readonly ICurrentUserContext _userContext;
    private readonly InventoryReportService _inventoryReportService;
    private readonly ConsolidatedReportService _consolidatedReportService;
    private readonly ReportExporterFactory _exporterFactory;
    private readonly DocumentAuditEngine _auditEngine;
    private readonly ProcurementService _procurementService;
    private readonly StockDisposalService _disposalService;
    private readonly SupplierDebtPaymentService _debtPaymentService;
    private readonly SalesService _salesService;
    private readonly ReturnExchangeService _returnService;

    public ReportsController(
        ISystemConfigProvider systemConfigProvider,
        IRbacMatrixProvider rbacMatrixProvider,
        ICurrentUserContext userContext,
        InventoryReportService inventoryReportService,
        ConsolidatedReportService consolidatedReportService,
        ReportExporterFactory exporterFactory,
        DocumentAuditEngine auditEngine,
        ProcurementService procurementService,
        StockDisposalService disposalService,
        SupplierDebtPaymentService debtPaymentService,
        SalesService salesService,
        ReturnExchangeService returnService)
    {
        _systemConfigProvider = systemConfigProvider;
        _rbacMatrixProvider = rbacMatrixProvider;
        _userContext = userContext;
        _inventoryReportService = inventoryReportService;
        _consolidatedReportService = consolidatedReportService;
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
        [FromQuery] BatchStatus? status = null,
        [FromQuery] bool onlyNearOrExpired = false)
    {
        return Ok(_inventoryReportService.GetStockAndNearExpiryReport(
            referenceDate: referenceDate ?? DateTime.Today,
            warningDays: warningDays ?? _systemConfigProvider.Current.NearExpiryWarningDays,
            drugId: drugId,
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
        DateTime to = (toDate ?? DateTime.Today).Date.AddDays(1).AddSeconds(-1);
        DateTime from = (fromDate ?? to.Date.AddMonths(-3)).Date;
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

    [RbacFeature("reports-prescriptions")]
    [HttpGet("bc04")]
    public ActionResult<PrescriptionSalesReportResult> GetBc04(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string? rxFilter = "RX",
        [FromQuery] string? keyword = null)
    {
        DateTime to = (toDate ?? DateTime.Today).Date;
        DateTime from = (fromDate ?? new DateTime(to.Year, to.Month, 1).AddMonths(-2)).Date;
        return Ok(_consolidatedReportService.GetPrescriptionSalesReport(from, to, rxFilter, keyword));
    }

    [RbacFeature("reports-profit")]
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
        [FromQuery] string? rxFilter = "RX",
        [FromQuery] string? keyword = null,
        [FromQuery] int? drugId = null,
        [FromQuery] BatchStatus? status = null,
        [FromQuery] bool onlyNearOrExpired = false)
    {
        string normalizedType = reportType.ToLowerInvariant();
        string? featureKey = normalizedType switch
        {
            "bc01" => "reports-inventory",
            "bc02" => "reports-procurement",
            "bc03" => "reports-revenue",
            "bc04" => "reports-prescriptions",
            "bc05" => "reports-profit",
            _ => null
        };

        if (featureKey is null)
        {
            return BadRequest(new { errorCode = "INVALID_REPORT_TYPE", message = $"Loại báo cáo '{reportType}' không được hỗ trợ." });
        }

        IReadOnlyList<UserRole> allowedRoles = _rbacMatrixProvider.GetAllowedRoles(featureKey);
        if (_userContext.Role is null || !allowedRoles.Contains(_userContext.Role.Value))
        {
            throw new UnauthorizedAccessDomainException(
                allowedRoles,
                _userContext.Role,
                $"Vai trò '{_userContext.Role?.ToString() ?? "Anonymous"}' không có quyền xuất báo cáo '{reportType}' theo ma trận phân quyền hiện tại.");
        }

        using var _ = RoleGuard.BeginDynamicFeatureScope(allowedRoles);

        DateTime to = (toDate ?? DateTime.Today).Date;
        DateTime from = (fromDate ?? to.AddMonths(-3)).Date;
        DateTime refDate = (referenceDate ?? DateTime.Today).Date;
        int warnDays = warningDays ?? _systemConfigProvider.Current.NearExpiryWarningDays;
        string generatedBy = _userContext.FullName ?? _userContext.Username ?? "System";

        ReportExportRequest exportRequest;
        string prefix;

        switch (normalizedType)
        {
            case "bc01":
            {
                StockExpiryReportResult stock = _inventoryReportService.GetStockAndNearExpiryReport(
                    refDate, warnDays, drugId, status, onlyNearOrExpired);
                exportRequest = new ReportExportRequest(
                    ReportTitle: "BÁO CÁO TỒN KHO",
                    Subtitle: $"Mốc kiểm tra: {refDate:dd/MM/yyyy} | Ngưỡng cận date: {warnDays} ngày",
                    GeneratedAt: DateTime.Now,
                    GeneratedBy: generatedBy,
                    Headers:
                    [
                        "Mã thuốc", "Tên thuốc", "ĐVT", "Số lô",
                        "NSX", "HSD", "Còn lại (ngày)", "SL Tồn", "Giá vốn", "Giá trị tồn", "Trạng thái"
                    ],
                    Rows: stock.Items.Select(i => (IReadOnlyList<string>)
                    [
                        i.Row.DrugCode,
                        i.Row.DrugName,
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
                prefix = "BC01_TonKho";
                break;
            }
            case "bc02":
            {
                ProcurementDebtReportResult debt = _inventoryReportService.GetProcurementAndDebtReport(from, to.Date.AddDays(1).AddSeconds(-1), supplierId);
                exportRequest = new ReportExportRequest(
                    ReportTitle: "BÁO CÁO NHẬP HÀNG",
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
                prefix = "BC02_NhapHang";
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
                PrescriptionSalesReportResult report = _consolidatedReportService.GetPrescriptionSalesReport(from, to, rxFilter, keyword);
                exportRequest = _consolidatedReportService.BuildBc04ExportRequest(report);
                prefix = "BC04_DonThuoc";
                break;
            }
            case "bc05":
            {
                ConsolidatedProfitSummaryDto summary = _consolidatedReportService.GetGrossProfitReport(from, to);
                exportRequest = _consolidatedReportService.BuildBc05ExportRequest(summary);
                prefix = "BC05_LoiNhuan";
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
}
