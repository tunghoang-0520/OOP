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
    int ThuocId,
    string MaThuoc,
    string TenThuoc,
    string DonViTinh,
    bool IsPrescriptionOnly,
    int TonKhoHienTai,
    int DinhMucTonToiThieu,
    int TongSoLuongBanTrongKy,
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

        var minStockByDrugId = activeDrugs.ToDictionary(d => d.ThuocId, d => d.DinhMucTonToiThieu);
        var activeDrugIds = activeDrugs.Select(d => d.ThuocId).ToHashSet();

        return CalculateForecast(
            fromDate,
            toDate,
            periodDays,
            targetCoverDays,
            consolidated.ChiTietTheoThuoc.Where(r => activeDrugIds.Contains(r.ThuocId)).ToList(),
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
            int minStock = minStockByDrugId.GetValueOrDefault(row.ThuocId, 0);
            decimal avgDailySales = row.TongSoLuongBan > 0
                ? Math.Round(row.TongSoLuongBan / periodDaysDec, 2, MidpointRounding.AwayFromZero)
                : 0m;

            decimal daysOfSupply = avgDailySales > 0m
                ? Math.Min(MaxDisplayDaysOfSupply, Math.Round(row.TonKhoHienTai / avgDailySales, 1, MidpointRounding.AwayFromZero))
                : MaxDisplayDaysOfSupply;

            int demandForTargetPeriod = avgDailySales > 0m
                ? (int)Math.Ceiling(avgDailySales * targetCoverDays)
                : 0;

            // Tồn mục tiêu tối thiểu đảm bảo đủ bán targetCoverDays VÀ vượt định mức an toàn
            int desiredStock = Math.Max(minStock * 2, demandForTargetPeriod);
            int suggestedQty = Math.Max(0, desiredStock - row.TonKhoHienTai);

            ReorderPriority priority;
            string reason;

            if (row.TonKhoHienTai <= minStock)
            {
                priority = ReorderPriority.Urgent;
                reason = $"Tồn khả dụng ({row.TonKhoHienTai}) ≤ định mức tối thiểu ({minStock}); cần bổ sung ngay.";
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
                ThuocId: row.ThuocId,
                MaThuoc: row.MaThuoc,
                TenThuoc: row.TenThuoc,
                DonViTinh: row.DonViTinh,
                IsPrescriptionOnly: row.IsPrescriptionOnly,
                TonKhoHienTai: row.TonKhoHienTai,
                DinhMucTonToiThieu: minStock,
                TongSoLuongBanTrongKy: row.TongSoLuongBan,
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
            .ThenBy(s => s.MaThuoc, StringComparer.OrdinalIgnoreCase)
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
}
