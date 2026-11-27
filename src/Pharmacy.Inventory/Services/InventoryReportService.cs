using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

public sealed record StockBatchReportItem(
    StockBatchReportRow Row,
    int DaysRemaining,
    bool IsNearExpiry,
    bool IsExpired,
    decimal StockValue);

public sealed record StockExpiryReportResult(
    DateTime ReferenceDate,
    int WarningDays,
    int TotalBatches,
    int NearExpiryBatchCount,
    int ExpiredBatchCount,
    int TotalUnitsInStock,
    decimal TotalStockCostValue,
    IReadOnlyList<StockBatchReportItem> Items);

public sealed record SupplierDebtSummary(
    int NhaCungCapId,
    string MaNCC,
    string TenNCC,
    int CompletedImportsInPeriod,
    decimal TotalImportAmountInPeriod,
    decimal CurrentDebt,
    decimal TotalPaidInPeriod = 0m);

public sealed record ProcurementDebtReportResult(
    DateTime FromDate,
    DateTime ToDate,
    int TotalCompletedImports,
    decimal TotalImportAmount,
    decimal TotalOutstandingDebt,
    IReadOnlyList<SupplierProcurementReportRow> ImportRows,
    IReadOnlyList<SupplierDebtSummary> SupplierSummaries,
    decimal TotalDebtPaidInPeriod = 0m);

/// <summary>
/// Dịch vụ tổng hợp Báo cáo Kho BC01 (Tồn theo Lô &amp; Cận date) và BC02 (Nhập hàng &amp; Công nợ NCC).
/// </summary>
public sealed class InventoryReportService
{
    private readonly ILoThuocRepo _loThuocRepo;
    private readonly IPhieuNhapRepo _phieuNhapRepo;
    private readonly INhaCungCapRepo _nhaCungCapRepo;
    private readonly IPhieuThanhToanCongNoRepo? _debtPaymentRepo;
    private readonly ICurrentUserContext _userContext;

    public InventoryReportService(
        ILoThuocRepo loThuocRepo,
        IPhieuNhapRepo phieuNhapRepo,
        INhaCungCapRepo nhaCungCapRepo,
        ICurrentUserContext userContext,
        IPhieuThanhToanCongNoRepo? debtPaymentRepo = null)
    {
        ArgumentNullException.ThrowIfNull(loThuocRepo);
        ArgumentNullException.ThrowIfNull(phieuNhapRepo);
        ArgumentNullException.ThrowIfNull(nhaCungCapRepo);
        ArgumentNullException.ThrowIfNull(userContext);

        _loThuocRepo = loThuocRepo;
        _phieuNhapRepo = phieuNhapRepo;
        _nhaCungCapRepo = nhaCungCapRepo;
        _userContext = userContext;
        _debtPaymentRepo = debtPaymentRepo;
    }

    public StockExpiryReportResult GetStockAndNearExpiryReport(
        DateTime referenceDate,
        int warningDays = 30,
        int? thuocId = null,
        int? nhomThuocId = null,
        BatchStatus? trangThai = null,
        bool onlyNearExpiryOrExpired = false)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (warningDays <= 0)
        {
            throw new ValidationDomainException("Ngưỡng ngày cảnh báo cận date phải lớn hơn 0.");
        }

        IReadOnlyList<StockBatchReportRow> rawRows = _loThuocRepo.GetStockReportRows(thuocId, nhomThuocId, trangThai);
        DateTime refDay = referenceDate.Date;

        var items = new List<StockBatchReportItem>(rawRows.Count);
        int nearExpiryCount = 0;
        int expiredCount = 0;
        int totalUnits = 0;
        decimal totalValue = 0m;

        foreach (var row in rawRows)
        {
            int daysRemaining = (row.HanSuDung.Date - refDay).Days;
            bool isExpired = row.TrangThai != BatchStatus.Disposed && row.HanSuDung.Date <= refDay;
            bool isNearExpiry = row.TrangThai == BatchStatus.Active
                && row.SoLuongTon > 0
                && !isExpired
                && daysRemaining <= warningDays;

            if (onlyNearExpiryOrExpired && !isNearExpiry && !isExpired)
            {
                continue;
            }

            decimal stockValue = row.SoLuongTon * row.GiaNhapLichSu;
            items.Add(new StockBatchReportItem(row, daysRemaining, isNearExpiry, isExpired, stockValue));

            if (isNearExpiry)
            {
                nearExpiryCount++;
            }

            if (isExpired && row.SoLuongTon > 0)
            {
                expiredCount++;
            }

            if (row.TrangThai != BatchStatus.Disposed && row.SoLuongTon > 0)
            {
                totalUnits += row.SoLuongTon;
                totalValue += stockValue;
            }
        }

        return new StockExpiryReportResult(
            ReferenceDate: refDay,
            WarningDays: warningDays,
            TotalBatches: items.Count,
            NearExpiryBatchCount: nearExpiryCount,
            ExpiredBatchCount: expiredCount,
            TotalUnitsInStock: totalUnits,
            TotalStockCostValue: totalValue,
            Items: items.AsReadOnly());
    }

    public ProcurementDebtReportResult GetProcurementAndDebtReport(
        DateTime fromDate,
        DateTime toDate,
        int? nhaCungCapId = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (toDate < fromDate)
        {
            throw new ValidationDomainException("Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.");
        }

        IReadOnlyList<SupplierProcurementReportRow> rows = _phieuNhapRepo.GetProcurementReportRows(fromDate, toDate, nhaCungCapId);
        var suppliers = _nhaCungCapRepo.GetAll(includeInactive: true)
            .Where(s => nhaCungCapId is null || s.Id == nhaCungCapId.Value)
            .ToList();

        var completedGrouped = rows
            .Where(r => r.TrangThai == DocumentStatus.Completed)
            .GroupBy(r => r.NhaCungCapId)
            .ToDictionary(
                g => g.Key,
                g => (Count: g.Count(), Total: g.Sum(x => x.TongTienNhap)));

        IReadOnlyDictionary<int, decimal>? paidBySupplier = _debtPaymentRepo?
            .GetCompletedPaidTotalsBySupplier(fromDate, toDate, nhaCungCapId);

        var summaries = new List<SupplierDebtSummary>(suppliers.Count);
        foreach (var supplier in suppliers)
        {
            completedGrouped.TryGetValue(supplier.Id, out var stat);
            decimal paidInPeriod = paidBySupplier is not null && paidBySupplier.TryGetValue(supplier.Id, out decimal paid)
                ? paid
                : 0m;

            summaries.Add(new SupplierDebtSummary(
                NhaCungCapId: supplier.Id,
                MaNCC: supplier.MaNCC,
                TenNCC: supplier.TenNCC,
                CompletedImportsInPeriod: stat.Count,
                TotalImportAmountInPeriod: stat.Total,
                CurrentDebt: supplier.CongNoHienTai,
                TotalPaidInPeriod: paidInPeriod));
        }

        int totalCompletedImports = rows.Count(r => r.TrangThai == DocumentStatus.Completed);
        decimal totalImportAmount = rows
            .Where(r => r.TrangThai == DocumentStatus.Completed)
            .Sum(r => r.TongTienNhap);
        decimal totalOutstandingDebt = summaries.Sum(s => s.CurrentDebt);
        decimal totalDebtPaidInPeriod = summaries.Sum(s => s.TotalPaidInPeriod);

        return new ProcurementDebtReportResult(
            FromDate: fromDate,
            ToDate: toDate,
            TotalCompletedImports: totalCompletedImports,
            TotalImportAmount: totalImportAmount,
            TotalOutstandingDebt: totalOutstandingDebt,
            ImportRows: rows,
            SupplierSummaries: summaries.AsReadOnly(),
            TotalDebtPaidInPeriod: totalDebtPaidInPeriod);
    }
}
