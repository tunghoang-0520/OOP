using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

public sealed record BatchManagementItem(
    BatchManagementRow Row,
    int DaysRemaining,
    int SoldOrUsedQuantity,
    bool IsNearExpiry,
    bool IsExpired,
    decimal StockValue,
    bool IsLockedForSale = false);

public sealed record BatchManagementResult(
    DateTime ReferenceDate,
    int WarningDays,
    int TotalBatches,
    int ActiveBatches,
    int NearExpiryBatchCount,
    int ExpiredBatchCount,
    int DisposedOrDepletedCount,
    int TotalUnitsInStock,
    decimal TotalStockCostValue,
    IReadOnlyList<BatchManagementItem> Items,
    int LockDays = 0);

/// <summary>
/// Dịch vụ Quản lý Lô thuốc chuyên biệt (Mục 3.2 BFD.pdf):
/// tra cứu/lọc đa tiêu chí nguồn nhập – hạn sử dụng và quét chuyển lô quá hạn (Active -> Expired).
/// </summary>
public sealed class InventoryBatchService
{
    private readonly IDrugBatchRepository _batchRepo;
    private readonly IDrugRepository _drugRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _userContext;
    private readonly IPharmacyEventBus _eventBus;

    public InventoryBatchService(
        IDrugBatchRepository batchRepo,
        IDrugRepository drugRepo,
        IUnitOfWork uow,
        ICurrentUserContext userContext,
        IPharmacyEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(batchRepo);
        ArgumentNullException.ThrowIfNull(drugRepo);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(userContext);
        ArgumentNullException.ThrowIfNull(eventBus);

        _batchRepo = batchRepo;
        _drugRepo = drugRepo;
        _uow = uow;
        _userContext = userContext;
        _eventBus = eventBus;
    }

    public BatchManagementResult SearchBatches(
        DateTime referenceDate,
        int warningDays = 30,
        string? keyword = null,
        int? drugId = null,
        int? drugGroupId = null,
        BatchStatus? status = null,
        bool onlyInStock = false,
        bool onlyNearExpiryOrExpired = false,
        int lockDays = 0)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (warningDays <= 0)
        {
            throw new ValidationDomainException("Ngưỡng ngày cảnh báo cận date phải lớn hơn 0.");
        }

        if (lockDays < 0)
        {
            throw new ValidationDomainException("Ngưỡng khóa xuất bán cận hạn không được âm.");
        }

        IReadOnlyList<BatchManagementRow> rawRows = _batchRepo.GetBatchManagementRows(
            keyword: keyword,
            drugId: drugId,
            drugGroupId: drugGroupId,
            status: status,
            onlyInStock: onlyInStock);

        DateTime refDay = referenceDate.Date;
        var items = new List<BatchManagementItem>(rawRows.Count);
        int activeCount = 0;
        int nearExpiryCount = 0;
        int expiredCount = 0;
        int disposedOrDepleted = 0;
        int totalUnits = 0;
        decimal totalValue = 0m;

        foreach (BatchManagementRow row in rawRows)
        {
            int daysRemaining = (row.ExpiryDate.Date - refDay).Days;
            bool isExpired = row.Status != BatchStatus.Disposed && row.ExpiryDate.Date <= refDay;
            bool isNearExpiry = row.Status == BatchStatus.Active
                && row.QuantityOnHand > 0
                && !isExpired
                && daysRemaining <= warningDays;
            bool isLockedForSale = row.Status == BatchStatus.Active
                && row.QuantityOnHand > 0
                && !isExpired
                && lockDays > 0
                && daysRemaining <= lockDays;

            if (onlyNearExpiryOrExpired
                && (row.Status == BatchStatus.Depleted || row.QuantityOnHand <= 0 || (!isNearExpiry && !isExpired)))
            {
                continue;
            }

            int usedQty = Math.Max(0, row.InitialQuantity - row.QuantityOnHand);
            decimal stockValue = row.QuantityOnHand * row.HistoricalCostPrice;
            items.Add(new BatchManagementItem(row, daysRemaining, usedQty, isNearExpiry, isExpired, stockValue, isLockedForSale));

            if (row.Status == BatchStatus.Active)
            {
                activeCount++;
            }
            else if (row.Status is BatchStatus.Disposed or BatchStatus.Depleted)
            {
                disposedOrDepleted++;
            }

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

        return new BatchManagementResult(
            ReferenceDate: refDay,
            WarningDays: warningDays,
            TotalBatches: items.Count,
            ActiveBatches: activeCount,
            NearExpiryBatchCount: nearExpiryCount,
            ExpiredBatchCount: expiredCount,
            DisposedOrDepletedCount: disposedOrDepleted,
            TotalUnitsInStock: totalUnits,
            TotalStockCostValue: totalValue,
            Items: items.AsReadOnly(),
            LockDays: lockDays);
    }

    /// <summary>
    /// Quét toàn bộ lô đang Active nhưng đã quá hạn tại referenceDate và chuyển sang Expired trong 1 ACID Transaction.
    /// </summary>
    public int MarkExpiredBatches(DateTime referenceDate, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        DateTime effectiveNow = now ?? DateTime.Now;
        var touchedDrugIds = new HashSet<int>();
        int updatedCount = 0;

        _uow.BeginTransaction();
        try
        {
            IReadOnlyList<DrugBatch> overdueBatches = _batchRepo.GetActiveExpiredBatches(referenceDate, _uow);
            foreach (DrugBatch batch in overdueBatches)
            {
                batch.MarkExpired(referenceDate, effectiveNow);
                _batchRepo.Update(batch, _uow);
                touchedDrugIds.Add(batch.DrugId);
                updatedCount++;
            }

            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        foreach (int drugId in touchedDrugIds)
        {
            Drug? drug = _drugRepo.GetById(drugId);
            if (drug is null)
            {
                continue;
            }

            IReadOnlyList<DrugBatch> sellableBatches = _batchRepo.GetSellableBatchesByDrugId(drugId, referenceDate, null);
            int remainingStock = sellableBatches.Sum(b => b.QuantityOnHand);
            DateTime? nearestExpiry = sellableBatches.Select(b => (DateTime?)b.ExpiryDate).Min();

            _eventBus.Publish(new StockChangedEvent(
                DrugId: drug.Id,
                DrugName: drug.DrugName,
                CurrentStockQuantity: remainingStock,
                MinimumStockLevel: drug.MinimumStockLevel,
                Reason: "Cập nhật lô hết hạn sử dụng",
                OccurredAt: effectiveNow,
                NearestExpiryDate: nearestExpiry));
        }

        return updatedCount;
    }
}
