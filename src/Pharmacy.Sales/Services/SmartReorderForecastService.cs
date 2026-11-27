using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

public enum ReorderPriority
{
    Stable = 1,
    ReorderSoon = 2,
    Urgent = 3
}

public sealed record DrugReorderSuggestion(
    int DrugId,
    string DrugCode,
    string DrugName,
    string Unit,
    bool IsPrescriptionOnly,
    int CurrentStockQuantity,
    int MinimumStockLevel,
    int PeriodSoldQuantity,
    decimal AvgDailySales,
    decimal DaysOfSupply,
    int SuggestedReorderQty,
    ReorderPriority Priority,
    string Reason);

public sealed record SmartForecastSummary(
    DateTime FromDate,
    DateTime ToDate,
    int PeriodDays,
    int TargetCoverDays,
    int UrgentCount,
    int ReorderSoonCount,
    int StableCount,
    int TotalSuggestedUnits,
    IReadOnlyList<DrugReorderSuggestion> Suggestions);

public sealed record NearExpiryClearanceExportItem(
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

/// <summary>
/// Dịch vụ Dự báo Nhập hàng Thông minh theo tốc độ tiêu thụ thực tế (F2.4.2 — Khác biệt so với POS phổ thông):
/// Kết hợp lịch sử xuất bán từ BC05 (IConsolidatedReportRepository) và định mức kho (IInventoryQueryService)
/// để tính tốc độ bán/ngày (AvgDailySales), số ngày còn đủ bán (DaysOfSupply) và đề xuất SL nhập tối ưu.
/// </summary>
public sealed class SmartReorderForecastService
{
    private const decimal MaxDisplayDaysOfSupply = 999m;

    private readonly IConsolidatedReportRepository _reportRepo;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly ICurrentUserContext _userContext;

    public SmartReorderForecastService(
        IConsolidatedReportRepository reportRepo,
        IInventoryQueryService inventoryQueryService,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(reportRepo);
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        ArgumentNullException.ThrowIfNull(userContext);

        _reportRepo = reportRepo;
        _inventoryQueryService = inventoryQueryService;
        _userContext = userContext;
    }

    public SmartForecastSummary GenerateReorderForecast(
        DateTime fromDate,
        DateTime toDate,
        int targetCoverDays = 30)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (fromDate.Date > toDate.Date)
        {
            throw new ValidationDomainException("Từ ngày dự báo không được lớn hơn đến ngày.");
        }

        if (targetCoverDays <= 0 || targetCoverDays > 365)
        {
            throw new ValidationDomainException("Số ngày phủ tồn kho mục tiêu phải nằm trong khoảng 1–365 ngày.");
        }

        int periodDays = Math.Max(1, (toDate.Date - fromDate.Date).Days + 1);
        ConsolidatedProfitSummaryDto consolidated = _reportRepo.GetConsolidatedProfitReport(fromDate, toDate);
        IReadOnlyList<ThuocSummaryDto> activeDrugs = _inventoryQueryService.SearchAvailableDrugs();

        var minStockByDrugId = activeDrugs.ToDictionary(d => d.DrugId, d => d.MinimumStockLevel);
        var activeDrugIds = activeDrugs.Select(d => d.DrugId).ToHashSet();

        return CalculateForecast(
            fromDate,
            toDate,
            periodDays,
            targetCoverDays,
            consolidated.DrugDetails.Where(r => activeDrugIds.Contains(r.DrugId)).ToList(),
            minStockByDrugId);
    }

    /// <summary>
    /// Hàm tính toán thuần nghiệp vụ (tách độc lập DB để kiểm thử Unit Test chính xác tuyệt đối kiểu decimal).
    /// </summary>
    public static SmartForecastSummary CalculateForecast(
        DateTime fromDate,
        DateTime toDate,
        int periodDays,
        int targetCoverDays,
        IReadOnlyList<ConsolidatedInventoryProfitRow> drugRows,
        IReadOnlyDictionary<int, int> minStockByDrugId)
    {
        ArgumentNullException.ThrowIfNull(drugRows);
        ArgumentNullException.ThrowIfNull(minStockByDrugId);

        if (periodDays <= 0)
        {
            throw new ValidationDomainException("Số ngày kỳ phân tích phải lớn hơn 0.");
        }

        if (targetCoverDays <= 0)
        {
            throw new ValidationDomainException("Số ngày phủ tồn kho mục tiêu phải lớn hơn 0.");
        }

        var suggestions = new List<DrugReorderSuggestion>(drugRows.Count);
        decimal periodDaysDec = periodDays;

        foreach (ConsolidatedInventoryProfitRow row in drugRows)
        {
            int minStock = minStockByDrugId.GetValueOrDefault(row.DrugId, 0);
            decimal avgDailySales = row.TotalSoldQuantity > 0
                ? Math.Round(row.TotalSoldQuantity / periodDaysDec, 2, MidpointRounding.AwayFromZero)
                : 0m;

            decimal daysOfSupply = avgDailySales > 0m
                ? Math.Min(MaxDisplayDaysOfSupply, Math.Round(row.CurrentStockQuantity / avgDailySales, 1, MidpointRounding.AwayFromZero))
                : MaxDisplayDaysOfSupply;

            int demandForTargetPeriod = avgDailySales > 0m
                ? (int)Math.Ceiling(avgDailySales * targetCoverDays)
                : 0;

            // Tồn mục tiêu tối thiểu đảm bảo đủ bán targetCoverDays VÀ vượt định mức an toàn
            int desiredStock = Math.Max(minStock * 2, demandForTargetPeriod);
            int suggestedQty = Math.Max(0, desiredStock - row.CurrentStockQuantity);

            ReorderPriority priority;
            string reason;

            if (row.CurrentStockQuantity <= minStock)
            {
                priority = ReorderPriority.Urgent;
                reason = $"Tồn khả dụng ({row.CurrentStockQuantity}) ≤ định mức tối thiểu ({minStock}); cần bổ sung ngay.";
            }
            else if (avgDailySales > 0m && daysOfSupply < 14m)
            {
                priority = ReorderPriority.Urgent;
                reason = $"Tốc độ bán {avgDailySales:0.##}/ngày — chỉ còn đủ bán {daysOfSupply:0.#} ngày (< 14 ngày).";
            }
            else if (avgDailySales > 0m && daysOfSupply < targetCoverDays)
            {
                priority = ReorderPriority.ReorderSoon;
                reason = $"Còn đủ bán {daysOfSupply:0.#} ngày (< mục tiêu {targetCoverDays} ngày); nên lên kế hoạch nhập sớm.";
            }
            else
            {
                priority = ReorderPriority.Stable;
                suggestedQty = 0;
                reason = avgDailySales > 0m
                    ? $"Tồn kho ổn định (~{daysOfSupply:0.#} ngày bán)."
                    : "Chưa phát sinh bán trong kỳ, tồn kho đang trên định mức.";
            }

            suggestions.Add(new DrugReorderSuggestion(
                DrugId: row.DrugId,
                DrugCode: row.DrugCode,
                DrugName: row.DrugName,
                Unit: row.Unit,
                IsPrescriptionOnly: row.IsPrescriptionOnly,
                CurrentStockQuantity: row.CurrentStockQuantity,
                MinimumStockLevel: minStock,
                PeriodSoldQuantity: row.TotalSoldQuantity,
                AvgDailySales: avgDailySales,
                DaysOfSupply: daysOfSupply,
                SuggestedReorderQty: suggestedQty,
                Priority: priority,
                Reason: reason));
        }

        List<DrugReorderSuggestion> ordered = suggestions
            .OrderByDescending(s => s.Priority)
            .ThenBy(s => s.DaysOfSupply)
            .ThenByDescending(s => s.SuggestedReorderQty)
            .ThenBy(s => s.DrugCode, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new SmartForecastSummary(
            FromDate: fromDate.Date,
            ToDate: toDate.Date,
            PeriodDays: periodDays,
            TargetCoverDays: targetCoverDays,
            UrgentCount: ordered.Count(s => s.Priority == ReorderPriority.Urgent),
            ReorderSoonCount: ordered.Count(s => s.Priority == ReorderPriority.ReorderSoon),
            StableCount: ordered.Count(s => s.Priority == ReorderPriority.Stable),
            TotalSuggestedUnits: ordered.Sum(s => s.SuggestedReorderQty),
            Suggestions: ordered.AsReadOnly());
    }

    /// <summary>
    /// Đóng gói yêu cầu xuất Excel/PDF cho Bảng Dự báo Nhập hàng Thông minh (BFD 5.4).
    /// </summary>
    public ReportExportRequest BuildForecastExportRequest(SmartForecastSummary summary)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(summary);

        var headers = new[]
        {
            "Mã thuốc", "Tên thuốc", "Loại", "Tồn hiện tại", "Định mức Min",
            "Đã bán trong kỳ", "Bán/ngày", "Đủ bán (ngày)", "Đề xuất nhập", "Ưu tiên", "Lý do phân tích"
        };

        var rows = summary.Suggestions.Select(s => (IReadOnlyList<string>)new[]
        {
            s.DrugCode,
            s.DrugName,
            s.IsPrescriptionOnly ? "Rx" : "OTC",
            s.CurrentStockQuantity.ToString("#,##0"),
            s.MinimumStockLevel.ToString("#,##0"),
            s.PeriodSoldQuantity.ToString("#,##0"),
            s.AvgDailySales.ToString("0.00"),
            s.DaysOfSupply.ToString("0.0"),
            s.SuggestedReorderQty.ToString("#,##0"),
            s.Priority switch
            {
                ReorderPriority.Urgent => "KHẨN CẤP",
                ReorderPriority.ReorderSoon => "Nhập sớm",
                _ => "Ổn định"
            },
            s.Reason
        }).ToList();

        var totals = new Dictionary<string, string>
        {
            ["Kỳ phân tích / Mục tiêu phủ kho"] = $"{summary.PeriodDays} ngày / {summary.TargetCoverDays} ngày",
            ["Số thuốc Khẩn cấp (Urgent)"] = $"{summary.UrgentCount:#,##0} thuốc",
            ["Số thuốc Cần nhập sớm"] = $"{summary.ReorderSoonCount:#,##0} thuốc",
            ["Số thuốc Tồn kho ổn định"] = $"{summary.StableCount:#,##0} thuốc",
            ["Tổng số lượng đề xuất nhập"] = $"{summary.TotalSuggestedUnits:#,##0} ĐV"
        };

        return new ReportExportRequest(
            ReportTitle: "BÁO CÁO DỰ BÁO NHẬP HÀNG THÔNG MINH (DAYS OF SUPPLY)",
            Subtitle: $"Kỳ bán tham chiếu: {summary.FromDate:dd/MM/yyyy} – {summary.ToDate:dd/MM/yyyy} | Mục tiêu phủ tồn: {summary.TargetCoverDays} ngày",
            GeneratedAt: DateTime.Now,
            GeneratedBy: _userContext.FullName ?? _userContext.Username ?? "System",
            Headers: headers,
            Rows: rows,
            SummaryTotals: totals);
    }

    /// <summary>
    /// Đóng gói yêu cầu xuất Excel/PDF cho Kịch bản Xả kho Cứu vốn Lô cận date (BFD 5.4, BR12).
    /// </summary>
    public ReportExportRequest BuildNearExpiryClearanceExportRequest(
        DateTime referenceDate,
        int warningDays,
        IReadOnlyList<NearExpiryClearanceExportItem> items)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(items);

        var headers = new[]
        {
            "Mã thuốc", "Tên thuốc", "Số lô FEFO", "Hạn SD", "Còn (ngày)",
            "SL tồn", "Giá vốn (VNĐ)", "Giá niêm yết (VNĐ)", "Giá xả -10% (VNĐ)",
            "Vốn nguy cơ (VNĐ)", "Thu hồi dự kiến (VNĐ)", "Đề xuất hành động"
        };

        var rows = items.Select(r => (IReadOnlyList<string>)new[]
        {
            r.DrugCode,
            r.DrugName,
            r.BatchNumber,
            r.ExpiryDate.ToString("dd/MM/yyyy"),
            r.DaysRemaining.ToString("#,##0"),
            r.QuantityOnHand.ToString("#,##0"),
            r.HistoricalCostPrice.ToString("#,##0"),
            r.ListPrice.ToString("#,##0"),
            r.ClearancePrice.ToString("#,##0"),
            r.AtRiskCapital.ToString("#,##0"),
            r.ProjectedRevenue.ToString("#,##0"),
            r.Recommendation
        }).ToList();

        decimal totalRisk = items.Sum(x => x.AtRiskCapital);
        decimal totalRev = items.Sum(x => x.ProjectedRevenue);
        decimal totalMargin = totalRev - totalRisk;

        var totals = new Dictionary<string, string>
        {
            ["Số lô cận date cần xử lý"] = $"{items.Count:#,##0} lô",
            ["Tổng vốn nguy cơ mất trắng"] = $"{totalRisk:#,##0} VNĐ",
            ["Doanh thu dự kiến sau xả (-10% BR12)"] = $"{totalRev:#,##0} VNĐ",
            ["Lãi / Vốn giữ lại dự kiến"] = $"{totalMargin:#,##0} VNĐ"
        };

        return new ReportExportRequest(
            ReportTitle: "KỊCH BẢN XẢ KHO CỨU VỐN LÔ CẬN DATE (BR12 — NEAR_EXPIRY_10)",
            Subtitle: $"Ngày tham chiếu: {referenceDate:dd/MM/yyyy} | Ngưỡng cảnh báo: ≤ {warningDays} ngày",
            GeneratedAt: DateTime.Now,
            GeneratedBy: _userContext.FullName ?? _userContext.Username ?? "System",
            Headers: headers,
            Rows: rows,
            SummaryTotals: totals);
    }
}
