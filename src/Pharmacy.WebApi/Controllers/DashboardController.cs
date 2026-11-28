using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Security;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController : ControllerBase
{
    public sealed record DashboardKpiDto(
        string Title,
        string ValueText,
        string UnitText,
        string BadgeText,
        string SubText,
        string Tone,
        double ProgressRatio,
        string TargetRoute);

    public sealed record DashboardBatchRowDto(
        int BatchId,
        string BatchNumber,
        string DrugName,
        string Subtitle,
        string SupplierName,
        int QuantityOnHand,
        string Unit,
        DateTime ManufactureDate,
        DateTime ExpiryDate,
        int DaysRemaining,
        decimal HistoricalCostPrice,
        decimal ListPrice,
        string StatusBadge,
        string Severity);

    public sealed record DashboardRecentDocDto(
        string Code,
        string StatusText,
        string Subtitle,
        string MetaText,
        string AmountText,
        string ActionLabel,
        string TargetRoute);

    public sealed record DashboardScheduleItemDto(
        string Title,
        string Subtitle,
        string AmountText,
        string ActionLabel,
        bool IsUrgent,
        string TargetRoute);

    public sealed record DashboardResponseDto(
        string BannerTitle,
        string BannerSubtitle,
        string UpdatedAtText,
        IReadOnlyList<DashboardKpiDto> Kpis,
        string GridTitle,
        string GridCountBadge,
        IReadOnlyList<DashboardBatchRowDto> Batches,
        string LeftFeedTitle,
        string LeftFeedActionLabel,
        string LeftFeedRoute,
        IReadOnlyList<DashboardRecentDocDto> RecentDocs,
        string RightFeedTitle,
        string RightFeedBadge,
        IReadOnlyList<DashboardScheduleItemDto> ScheduleItems,
        string RightFooterLabel,
        string RightFooterValue);

    private readonly PharmacyAppConfig _config;
    private readonly ICurrentUserContext _userContext;
    private readonly InventoryBatchService _batchService;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly InventoryReportService _inventoryReportService;
    private readonly CatalogService _catalogService;
    private readonly ProcurementService _procurementService;
    private readonly SalesService _salesService;
    private readonly PrescriptionService _prescriptionService;
    private readonly DashboardMetricsObserver _dashboardObserver;

    public DashboardController(
        PharmacyAppConfig config,
        ICurrentUserContext userContext,
        InventoryBatchService batchService,
        IInventoryQueryService inventoryQueryService,
        InventoryReportService inventoryReportService,
        CatalogService catalogService,
        ProcurementService procurementService,
        SalesService salesService,
        PrescriptionService prescriptionService,
        DashboardMetricsObserver dashboardObserver)
    {
        _config = config;
        _userContext = userContext;
        _batchService = batchService;
        _inventoryQueryService = inventoryQueryService;
        _inventoryReportService = inventoryReportService;
        _catalogService = catalogService;
        _procurementService = procurementService;
        _salesService = salesService;
        _prescriptionService = prescriptionService;
        _dashboardObserver = dashboardObserver;
    }

    [HttpGet]
    public ActionResult<DashboardResponseDto> Get()
    {
        DateTime today = DateTime.Today;
        UserRole? role = _userContext.Role;
        bool canReadInventoryReports = role is UserRole.Admin or UserRole.WarehouseManager;
        bool canReadSales = role is UserRole.Admin or UserRole.Pharmacist;

        BatchManagementResult batchResult = _batchService.SearchBatches(
            referenceDate: today,
            warningDays: _config.NearExpiryWarningDays,
            onlyInStock: false);

        IReadOnlyList<DrugSummaryDto> drugs = _inventoryQueryService.SearchAvailableDrugs();
        int lowStockCount = drugs.Count(d => d.IsActive && d.TotalAvailableStock < d.MinimumStockLevel);

        var batchRows = batchResult.Items
            .OrderByDescending(b => b.Row.Status == BatchStatus.Active && b.Row.QuantityOnHand > 0)
            .ThenBy(b => b.Row.ExpiryDate)
            .Take(8)
            .Select(item =>
            {
                string statusBadge;
                string severity;
                if (item.Row.Status == BatchStatus.Disposed)
                {
                    statusBadge = "Đã xuất hủy";
                    severity = "neutral";
                }
                else if (item.IsExpired)
                {
                    statusBadge = "Hết hạn";
                    severity = "danger";
                }
                else if (item.IsNearExpiry)
                {
                    statusBadge = $"Cận date ({Math.Max(0, item.DaysRemaining)} ngày)";
                    severity = "warning";
                }
                else if (item.Row.QuantityOnHand == 0)
                {
                    statusBadge = "Hết tồn";
                    severity = "neutral";
                }
                else
                {
                    statusBadge = "An toàn";
                    severity = "safe";
                }

                return new DashboardBatchRowDto(
                    item.Row.BatchId,
                    item.Row.BatchNumber,
                    item.Row.DrugName,
                    $"{item.Row.ActiveIngredient} • {item.Row.GroupName}",
                    item.Row.SupplierName,
                    item.Row.QuantityOnHand,
                    item.Row.Unit,
                    item.Row.ManufactureDate,
                    item.Row.ExpiryDate,
                    item.DaysRemaining,
                    item.Row.HistoricalCostPrice,
                    item.Row.ListPrice,
                    statusBadge,
                    severity);
            })
            .ToList();

        var kpis = new List<DashboardKpiDto>
        {
            new(
                "Tổng giá trị tồn kho",
                $"{batchResult.TotalStockCostValue:#,##0}",
                "đ",
                $"{batchResult.TotalUnitsInStock:#,##0} ĐVT",
                "Giá vốn tồn kho khả dụng",
                "primary",
                0.78,
                canReadInventoryReports ? "/reports/inventory" : "/batches"),
            new(
                "Mặt hàng tồn kho",
                $"{drugs.Count(d => d.IsActive):#,##0}",
                "loại thuốc",
                $"{lowStockCount} dưới ĐM",
                lowStockCount > 0 ? "cần nhập bổ sung" : "đạt định mức an toàn",
                lowStockCount > 0 ? "warning" : "success",
                0.90,
                "/drugs"),
            new(
                "Lô thuốc sắp hết hạn",
                $"{batchResult.NearExpiryBatchCount + batchResult.ExpiredBatchCount:#,##0}",
                "lô thuốc",
                $"≤ {_config.NearExpiryWarningDays} ngày",
                "ưu tiên xuất FEFO / hủy",
                batchResult.NearExpiryBatchCount + batchResult.ExpiredBatchCount > 0 ? "danger" : "success",
                Math.Clamp((batchResult.NearExpiryBatchCount + batchResult.ExpiredBatchCount) / 10.0, 0.15, 0.9),
                "/batches")
        };

        var recentDocs = new List<DashboardRecentDocDto>();
        var scheduleItems = new List<DashboardScheduleItemDto>();
        string leftTitle;
        string leftActionLabel;
        string leftRoute;
        string rightTitle;
        string rightBadge;
        string rightFooterLabel;
        string rightFooterValue;

        if (canReadInventoryReports)
        {
            ProcurementDebtReportResult debtReport = _inventoryReportService.GetProcurementAndDebtReport(
                today.AddMonths(-6),
                today);

            int debtPartnerCount = debtReport.SupplierSummaries.Count(s => s.CurrentDebt > 0m);
            kpis.Add(new(
                "Công nợ NCC hiện tại",
                $"{debtReport.TotalOutstandingDebt:#,##0}",
                "đ",
                $"{debtPartnerCount} đối tác",
                $"Đã trả {debtReport.TotalDebtPaidInPeriod:#,##0} đ",
                "primaryDark",
                0.65,
                "/debt-payments"));

            var supplierMap = _catalogService.GetSuppliers(includeInactive: true)
                .ToDictionary(s => s.Id, s => s.SupplierName);

            IReadOnlyList<ImportReceipt> recentImports = _procurementService.GetImports(today.AddMonths(-6), today);
            foreach (ImportReceipt pn in recentImports.OrderByDescending(p => p.DocumentDate).Take(2))
            {
                string supName = supplierMap.TryGetValue(pn.SupplierId, out string? name) ? name : $"NCC #{pn.SupplierId}";
                string statusText = pn.Status == DocumentStatus.Completed
                    ? "Đã nhập kho"
                    : pn.Status == DocumentStatus.Draft
                        ? "Đang kiểm nhận"
                        : "Đã hủy";

                recentDocs.Add(new(
                    pn.ImportReceiptCode,
                    statusText,
                    $"Nhà cung cấp: {supName} ({pn.Items.Count} mặt hàng)",
                    $"Ngày lập: {pn.DocumentDate:dd/MM/yyyy HH:mm}",
                    $"{pn.CalculateTotalAmount():#,##0} đ",
                    pn.Status == DocumentStatus.Completed ? "Chi tiết phiếu" : "Đối soát lô",
                    "/imports"));
            }

            foreach (SupplierDebtSummary sup in debtReport.SupplierSummaries
                         .Where(s => s.CurrentDebt > 0m)
                         .OrderByDescending(s => s.CurrentDebt)
                         .Take(3))
            {
                bool urgent = sup.CurrentDebt >= 10_000_000m;
                scheduleItems.Add(new(
                    sup.SupplierName,
                    $"{sup.SupplierCode} • Nhập kỳ: {sup.TotalImportAmountInPeriod:#,##0} đ",
                    $"{sup.CurrentDebt:#,##0} đ",
                    urgent ? "Chi trả" : "Xem nợ",
                    urgent,
                    "/debt-payments"));
            }

            leftTitle = "Phiếu Nhập Kho Gần Nhất";
            leftActionLabel = "Xem tất cả phiếu nhập";
            leftRoute = "/imports";
            rightTitle = "Lịch Trả Công Nợ NCC";
            rightBadge = debtPartnerCount > 0 ? $"{debtPartnerCount} NCC còn nợ" : "Không có nợ";
            rightFooterLabel = "Tổng dư nợ cần thanh toán:";
            rightFooterValue = $"{debtReport.TotalOutstandingDebt:#,##0} đ";
        }
        else if (canReadSales)
        {
            IReadOnlyList<Invoice> recentInvoices = _salesService.SearchInvoices(today.AddMonths(-6), today);
            decimal completedRevenue = recentInvoices
                .Where(i => i.Status == DocumentStatus.Completed)
                .Sum(i => i.TotalAmount);
            int completedCount = recentInvoices.Count(i => i.Status == DocumentStatus.Completed);

            kpis.Add(new(
                "Doanh thu POS kỳ gần nhất",
                $"{completedRevenue:#,##0}",
                "đ",
                $"{completedCount} hóa đơn",
                "bán hàng OTC & đơn Rx",
                "primaryDark",
                0.72,
                "/reports/revenue"));

            foreach (Invoice hd in recentInvoices.OrderByDescending(i => i.DocumentDate).Take(2))
            {
                string statusText = hd.Status == DocumentStatus.Completed
                    ? "Hoàn tất"
                    : hd.Status == DocumentStatus.Draft
                        ? "Nháp"
                        : "Đã hủy";

                recentDocs.Add(new(
                    hd.InvoiceCode,
                    statusText,
                    $"{(hd.PrescriptionId.HasValue ? "Bán theo đơn Rx" : "Bán lẻ OTC")} • {hd.Items.Count} mặt hàng",
                    $"Ngày lập: {hd.DocumentDate:dd/MM/yyyy HH:mm}",
                    $"{hd.TotalAmount:#,##0} đ",
                    "Mở POS",
                    "/pos"));
            }

            IReadOnlyList<Prescription> pendingRx = _prescriptionService.Search(status: PrescriptionStatus.Pending);
            foreach (Prescription rx in pendingRx.OrderBy(r => r.PrescriptionDate).Take(3))
            {
                bool urgent = (today - rx.PrescriptionDate.Date).TotalDays >= _config.PrescriptionValidityDays - 1;
                scheduleItems.Add(new(
                    $"{rx.PrescriptionCode} — BS. {rx.PrescribingDoctor}",
                    $"Ngày kê: {rx.PrescriptionDate:dd/MM/yyyy} • {rx.Items.Count} thuốc",
                    $"{rx.Items.Sum(i => i.PrescribedQuantity)} ĐVT",
                    "Cấp đơn",
                    urgent,
                    "/prescriptions"));
            }

            leftTitle = "Hóa Đơn POS Gần Nhất";
            leftActionLabel = "Mở màn hình POS";
            leftRoute = "/pos";
            rightTitle = "Đơn Thuốc Rx Chờ Cấp";
            rightBadge = pendingRx.Count > 0 ? $"{pendingRx.Count} đơn chờ" : "Đã cấp hết";
            rightFooterLabel = "Doanh thu phiên hiện tại:";
            rightFooterValue = $"{_dashboardObserver.GetSnapshot().NetSessionRevenue:#,##0} đ";
        }
        else
        {
            kpis.Add(new(
                "Tổng lô đang lưu trữ",
                $"{batchResult.TotalBatches:#,##0}",
                "lô thuốc",
                $"{batchResult.ActiveBatches} Active",
                "sẵn sàng kiểm tra",
                "primaryDark",
                0.70,
                "/batches"));

            leftTitle = "Hoạt Động Gần Nhất";
            leftActionLabel = "Xem danh mục";
            leftRoute = "/drugs";
            rightTitle = "Lịch Theo Dõi";
            rightBadge = "Sẵn sàng";
            rightFooterLabel = "Trạng thái phiên:";
            rightFooterValue = "Đang hoạt động";
        }

        return Ok(new DashboardResponseDto(
            BannerTitle: "Kho Dược Trung Tâm - Đạt Chuẩn Thực Hành Tốt Bảo Quản Thuốc (GSP)",
            BannerSubtitle: "Đồng bộ dữ liệu thời gian thực cùng cảnh báo Lô FEFO, Dị ứng hoạt chất & Công nợ nhà cung cấp",
            UpdatedAtText: $"Cập nhật: {DateTime.Now:HH:mm} Hôm nay",
            Kpis: kpis,
            GridTitle: "Danh Mục Lô Thuốc Hiện Hành (FEFO)",
            GridCountBadge: $"{batchResult.TotalBatches:#,##0} Lô thực tế",
            Batches: batchRows,
            LeftFeedTitle: leftTitle,
            LeftFeedActionLabel: leftActionLabel,
            LeftFeedRoute: leftRoute,
            RecentDocs: recentDocs,
            RightFeedTitle: rightTitle,
            RightFeedBadge: rightBadge,
            ScheduleItems: scheduleItems,
            RightFooterLabel: rightFooterLabel,
            RightFooterValue: rightFooterValue));
    }
}
