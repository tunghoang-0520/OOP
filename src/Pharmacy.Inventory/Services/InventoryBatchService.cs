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
    decimal StockValue);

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
    IReadOnlyList<BatchManagementItem> Items);

/// <summary>
/// Dịch vụ Quản lý Lô thuốc chuyên biệt (Mục 3.2 BFD.pdf):
/// tra cứu/lọc đa tiêu chí nguồn nhập – hạn sử dụng và quét chuyển lô quá hạn (Active -> Expired).
/// </summary>
public sealed class InventoryBatchService
{
    private readonly ILoThuocRepo _loThuocRepo;
    private readonly IThuocRepo _thuocRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _userContext;
    private readonly IPharmacyEventBus _eventBus;

    public InventoryBatchService(
        ILoThuocRepo loThuocRepo,
        IThuocRepo thuocRepo,
        IUnitOfWork uow,
        ICurrentUserContext userContext,
        IPharmacyEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(loThuocRepo);
        ArgumentNullException.ThrowIfNull(thuocRepo);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(userContext);
        ArgumentNullException.ThrowIfNull(eventBus);

        _loThuocRepo = loThuocRepo;
        _thuocRepo = thuocRepo;
        _uow = uow;
        _userContext = userContext;
        _eventBus = eventBus;
    }

    public BatchManagementResult SearchBatches(
        DateTime referenceDate,
        int warningDays = 30,
        string? keyword = null,
        int? thuocId = null,
        int? nhomThuocId = null,
        BatchStatus? trangThai = null,
        bool onlyInStock = false,
        bool onlyNearExpiryOrExpired = false)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (warningDays <= 0)
        {
            throw new ValidationDomainException("Ngưỡng ngày cảnh báo cận date phải lớn hơn 0.");
        }

        IReadOnlyList<BatchManagementRow> rawRows = _loThuocRepo.GetBatchManagementRows(
            keyword: keyword,
            thuocId: thuocId,
            nhomThuocId: nhomThuocId,
            trangThai: trangThai,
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

            int usedQty = Math.Max(0, row.SoLuongNhapBanDau - row.SoLuongTon);
            decimal stockValue = row.SoLuongTon * row.GiaNhapLichSu;
            items.Add(new BatchManagementItem(row, daysRemaining, usedQty, isNearExpiry, isExpired, stockValue));

            if (row.TrangThai == BatchStatus.Active)
            {
                activeCount++;
            }
            else if (row.TrangThai is BatchStatus.Disposed or BatchStatus.Depleted)
            {
                disposedOrDepleted++;
            }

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
            Items: items.AsReadOnly());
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
            IReadOnlyList<LoThuoc> overdueBatches = _loThuocRepo.GetActiveExpiredBatches(referenceDate, _uow);
            foreach (LoThuoc batch in overdueBatches)
            {
                batch.MarkExpired(referenceDate, effectiveNow);
                _loThuocRepo.Update(batch, _uow);
                touchedDrugIds.Add(batch.ThuocId);
                updatedCount++;
            }

            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        foreach (int thuocId in touchedDrugIds)
        {
            Thuoc? drug = _thuocRepo.GetById(thuocId);
            if (drug is null)
            {
                continue;
            }

            IReadOnlyList<LoThuoc> sellableBatches = _loThuocRepo.GetSellableBatchesByDrugId(thuocId, referenceDate, null);
            int remainingStock = sellableBatches.Sum(b => b.SoLuongTon);
            DateTime? nearestExpiry = sellableBatches.Select(b => (DateTime?)b.HanSuDung).Min();

            _eventBus.Publish(new StockChangedEvent(
                ThuocId: drug.Id,
                TenThuoc: drug.TenThuoc,
                SoLuongTonHienTai: remainingStock,
                DinhMucTonToiThieu: drug.DinhMucTonToiThieu,
                Reason: "Cập nhật lô hết hạn sử dụng",
                OccurredAt: effectiveNow,
                NearestExpiryDate: nearestExpiry));
        }

        return updatedCount;
    }
}
