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
    int SupplierId,
    string SupplierCode,
    string SupplierName,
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
/// Dịch vụ tổng hợp Báo cáo Kho BC01 (Báo cáo Tồn kho) và BC02 (Nhập hàng &amp; Công nợ NCC).
/// </summary>
public sealed class InventoryReportService
{
    private readonly IDrugBatchRepository _batchRepo;
    private readonly IImportReceiptRepository _importReceiptRepo;
    private readonly ISupplierRepository _supplierRepo;
    private readonly ISupplierDebtPaymentRepository? _debtPaymentRepo;
    private readonly ICurrentUserContext _userContext;

    public InventoryReportService(
        IDrugBatchRepository batchRepo,
        IImportReceiptRepository importReceiptRepo,
        ISupplierRepository supplierRepo,
        ICurrentUserContext userContext,
        ISupplierDebtPaymentRepository? debtPaymentRepo = null)
    {
        ArgumentNullException.ThrowIfNull(batchRepo);
        ArgumentNullException.ThrowIfNull(importReceiptRepo);
        ArgumentNullException.ThrowIfNull(supplierRepo);
        ArgumentNullException.ThrowIfNull(userContext);

        _batchRepo = batchRepo;
        _importReceiptRepo = importReceiptRepo;
        _supplierRepo = supplierRepo;
        _userContext = userContext;
        _debtPaymentRepo = debtPaymentRepo;
    }

    public StockExpiryReportResult GetStockAndNearExpiryReport(
        DateTime referenceDate,
        int warningDays = 30,
        int? drugId = null,
        BatchStatus? status = null,
        bool onlyNearExpiryOrExpired = false)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (warningDays <= 0)
        {
            throw new ValidationDomainException("Ngưỡng ngày cảnh báo cận date phải lớn hơn 0.");
        }

        IReadOnlyList<StockBatchReportRow> rawRows = _batchRepo.GetStockReportRows(drugId, status);
        DateTime refDay = referenceDate.Date;

        var items = new List<StockBatchReportItem>(rawRows.Count);
        int nearExpiryCount = 0;
        int expiredCount = 0;
        int totalUnits = 0;
        decimal totalValue = 0m;

        foreach (var row in rawRows)
        {
            int daysRemaining = (row.ExpiryDate.Date - refDay).Days;
            bool isExpired = row.Status != BatchStatus.Disposed && row.ExpiryDate.Date <= refDay;
            bool isNearExpiry = row.Status == BatchStatus.Active
                && row.QuantityOnHand > 0
                && !isExpired
                && daysRemaining <= warningDays;

            if (onlyNearExpiryOrExpired && !isNearExpiry && !isExpired)
            {
                continue;
            }

            decimal stockValue = row.QuantityOnHand * row.HistoricalCostPrice;
            items.Add(new StockBatchReportItem(row, daysRemaining, isNearExpiry, isExpired, stockValue));

            if (isNearExpiry)
            {
                nearExpiryCount++;
            }

            if (isExpired && row.QuantityOnHand > 0)
            {
                expiredCount++;
            }

            if (row.Status != BatchStatus.Disposed && row.QuantityOnHand > 0)
            {
                totalUnits += row.QuantityOnHand;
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
        int? supplierId = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (toDate < fromDate)
        {
            throw new ValidationDomainException("Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.");
        }

        IReadOnlyList<SupplierProcurementReportRow> rows = _importReceiptRepo.GetProcurementReportRows(fromDate, toDate, supplierId);
        var suppliers = _supplierRepo.GetAll(includeInactive: true)
            .Where(s => supplierId is null || s.Id == supplierId.Value)
            .ToList();

        var completedGrouped = rows
            .Where(r => r.Status == DocumentStatus.Completed)
            .GroupBy(r => r.SupplierId)
            .ToDictionary(
                g => g.Key,
                g => (Count: g.Count(), Total: g.Sum(x => x.TotalImportAmount), UpfrontPaid: g.Sum(x => x.PaidAmount)));

        IReadOnlyDictionary<int, decimal>? paidBySupplier = _debtPaymentRepo?
            .GetCompletedPaidTotalsBySupplier(fromDate, toDate, supplierId);

        var summaries = new List<SupplierDebtSummary>(suppliers.Count);
        foreach (var supplier in suppliers)
        {
            completedGrouped.TryGetValue(supplier.Id, out var stat);
            decimal debtPaymentPaid = paidBySupplier is not null && paidBySupplier.TryGetValue(supplier.Id, out decimal paid)
                ? paid
                : 0m;
            decimal paidInPeriod = debtPaymentPaid + stat.UpfrontPaid;

            summaries.Add(new SupplierDebtSummary(
                SupplierId: supplier.Id,
                SupplierCode: supplier.SupplierCode,
                SupplierName: supplier.SupplierName,
                CompletedImportsInPeriod: stat.Count,
                TotalImportAmountInPeriod: stat.Total,
                CurrentDebt: supplier.CurrentDebt,
                TotalPaidInPeriod: paidInPeriod));
        }

        int totalCompletedImports = rows.Count(r => r.Status == DocumentStatus.Completed);
        decimal totalImportAmount = rows
            .Where(r => r.Status == DocumentStatus.Completed)
            .Sum(r => r.TotalImportAmount);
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
