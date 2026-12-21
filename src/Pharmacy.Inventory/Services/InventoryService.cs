using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Services;

/// <summary>
/// Dịch vụ Kho cung cấp hợp đồng ghi (IInventoryService) và đọc (IInventoryQueryService) cho phân hệ Bán thuốc.
/// </summary>
public sealed class InventoryService : IInventoryService, IInventoryQueryService
{
    private readonly IDrugRepository _drugRepo;
    private readonly IDrugBatchRepository _batchRepo;
    private readonly FefoAllocator _fefoAllocator;
    private readonly IPharmacyEventBus _eventBus;
    private readonly IDisposalReceiptRepository? _disposalRepo;
    private readonly ISystemConfigProvider? _systemConfigProvider;
    private readonly IDrugUnitConversionRepository? _unitConversionRepo;

    public InventoryService(
        IDrugRepository drugRepo,
        IDrugBatchRepository batchRepo,
        FefoAllocator fefoAllocator,
        IPharmacyEventBus eventBus,
        IDisposalReceiptRepository? disposalRepo = null,
        ISystemConfigProvider? systemConfigProvider = null,
        IDrugUnitConversionRepository? unitConversionRepo = null)
    {
        ArgumentNullException.ThrowIfNull(drugRepo);
        ArgumentNullException.ThrowIfNull(batchRepo);
        ArgumentNullException.ThrowIfNull(fefoAllocator);
        ArgumentNullException.ThrowIfNull(eventBus);

        _drugRepo = drugRepo;
        _batchRepo = batchRepo;
        _fefoAllocator = fefoAllocator;
        _eventBus = eventBus;
        _disposalRepo = disposalRepo;
        _systemConfigProvider = systemConfigProvider;
        _unitConversionRepo = unitConversionRepo;
    }

    public IReadOnlyList<BatchAllocationResult> AllocateAndDeductFefo(
        int drugId,
        int quantity,
        DateTime saleDate,
        IUnitOfWork uow)
        => AllocateAndDeductFefo(drugId, quantity, saleDate, uow, overrideNearExpiryLock: false);

    public IReadOnlyList<BatchAllocationResult> AllocateAndDeductFefo(
        int drugId,
        int quantity,
        DateTime saleDate,
        IUnitOfWork uow,
        bool overrideNearExpiryLock)
    {
        ArgumentNullException.ThrowIfNull(uow);

        if (!uow.HasActiveTransaction)
        {
            throw new BusinessRuleException("Phân bổ trừ kho FEFO phải chạy bên trong một giao dịch IUnitOfWork đang mở.");
        }

        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc cần xuất kho phải lớn hơn 0.");
        }

        if (quantity <= 0)
        {
            throw new ValidationDomainException("Số lượng xuất kho phải lớn hơn 0.");
        }

        Drug drug = _drugRepo.GetById(drugId, uow)
            ?? throw new BusinessRuleException($"Không tìm thấy thuốc #{drugId}.");

        if (!drug.IsActive)
        {
            throw new BusinessRuleException($"Thuốc '{drug.DrugName}' đã ngừng kinh doanh, không thể xuất bán.");
        }

        SystemBusinessConfig? cfg = _systemConfigProvider?.Current;
        string strategy = cfg?.DefaultStockOutStrategy ?? SystemBusinessConfig.DefaultStockOutStrategyValue;
        int lockDays = overrideNearExpiryLock ? 0 : (cfg?.NearExpiryLockDays ?? 0);

        IReadOnlyList<DrugBatch> sellableBatches = _batchRepo.GetSellableBatchesByDrugId(drugId, saleDate, uow);
        IReadOnlyList<BatchAllocationResult> allocations = _fefoAllocator.Allocate(
            drugId,
            quantity,
            saleDate,
            sellableBatches,
            saleDate,
            stockOutStrategy: strategy,
            nearExpiryLockDays: lockDays);

        var allocatedIds = allocations.Select(a => a.BatchId).ToHashSet();
        foreach (var batch in sellableBatches.Where(b => allocatedIds.Contains(b.Id)))
        {
            _batchRepo.Update(batch, uow);
        }

        PublishStockSnapshot(drug, sellableBatches, $"Xuất bán theo {strategy}", saleDate, uow);
        return allocations;
    }

    public void RestoreBatchStock(IReadOnlyList<BatchRestoreRequest> items, IUnitOfWork uow)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(uow);

        if (!uow.HasActiveTransaction)
        {
            throw new BusinessRuleException("Hoàn tồn kho phải chạy bên trong một giao dịch IUnitOfWork đang mở.");
        }

        if (items.Count == 0)
        {
            throw new ValidationDomainException("Danh sách lô thuốc hoàn kho không được để trống.");
        }

        DateTime now = DateTime.Now;
        Dictionary<int, int> quantitiesByBatch = AggregateQuantitiesByBatchId(
            items,
            item => item.BatchId,
            item => item.Quantity,
            "Mã lô hoàn kho phải lớn hơn 0.",
            "Số lượng hoàn kho phải lớn hơn 0.");

        var touchedDrugIds = new HashSet<int>();

        foreach ((int batchId, int totalQuantity) in quantitiesByBatch)
        {
            DrugBatch batch = _batchRepo.GetById(batchId, uow)
                ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{batchId} để hoàn kho.");

            batch.RestoreStock(totalQuantity, now);
            _batchRepo.Update(batch, uow);
            touchedDrugIds.Add(batch.DrugId);
        }

        PublishStockSnapshotsForDrugs(touchedDrugIds, "Hoàn tồn kho do hủy hóa đơn / đổi trả", now, uow);
    }

    public void DeductSpecificBatchStock(IReadOnlyList<BatchDeductRequest> items, DateTime referenceDate, IUnitOfWork uow)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(uow);

        if (!uow.HasActiveTransaction)
        {
            throw new BusinessRuleException("Trừ ngược tồn kho theo lô phải chạy bên trong một giao dịch IUnitOfWork đang mở.");
        }

        if (items.Count == 0)
        {
            throw new ValidationDomainException("Danh sách lô thuốc cần trừ ngược tồn kho không được để trống.");
        }

        Dictionary<int, int> quantitiesByBatch = AggregateQuantitiesByBatchId(
            items,
            item => item.BatchId,
            item => item.Quantity,
            "Mã lô cần trừ ngược tồn kho phải lớn hơn 0.",
            "Số lượng trừ ngược tồn kho phải lớn hơn 0.");

        var touchedDrugIds = new HashSet<int>();

        foreach ((int batchId, int totalQuantity) in quantitiesByBatch)
        {
            DrugBatch batch = _batchRepo.GetById(batchId, uow)
                ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{batchId} để trừ ngược tồn kho.");

            batch.ReverseRestoredStock(totalQuantity, referenceDate);
            _batchRepo.Update(batch, uow);
            touchedDrugIds.Add(batch.DrugId);
        }

        PublishStockSnapshotsForDrugs(touchedDrugIds, "Trừ ngược tồn kho do hủy phiếu đổi trả", referenceDate, uow);
    }

    private static Dictionary<int, int> AggregateQuantitiesByBatchId<T>(
        IReadOnlyList<T> items,
        Func<T, int> batchIdSelector,
        Func<T, int> quantitySelector,
        string invalidBatchIdMessage,
        string invalidQuantityMessage)
    {
        var quantitiesByBatch = new Dictionary<int, int>();

        foreach (T item in items)
        {
            int batchId = batchIdSelector(item);
            if (batchId <= 0)
            {
                throw new ValidationDomainException(invalidBatchIdMessage);
            }

            int quantity = quantitySelector(item);
            if (quantity <= 0)
            {
                throw new ValidationDomainException(invalidQuantityMessage);
            }

            quantitiesByBatch[batchId] = quantitiesByBatch.TryGetValue(batchId, out int existing)
                ? checked(existing + quantity)
                : quantity;
        }

        return quantitiesByBatch;
    }

    private void PublishStockSnapshotsForDrugs(
        IEnumerable<int> drugIds,
        string reason,
        DateTime referenceDate,
        IUnitOfWork uow)
    {
        foreach (int drugId in drugIds)
        {
            Drug? drug = _drugRepo.GetById(drugId, uow);
            if (drug is null)
            {
                continue;
            }

            IReadOnlyList<DrugBatch> sellableBatches = _batchRepo.GetSellableBatchesByDrugId(drugId, referenceDate, uow);
            PublishStockSnapshot(drug, sellableBatches, reason, referenceDate, uow);
        }
    }

    public DrugSummaryDto? GetDrugInfo(int drugId)
    {
        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc tra cứu phải lớn hơn 0.");
        }

        return _drugRepo.GetSummaryById(drugId);
    }

    public void RecordDefectiveReturnForDisposal(
        string returnDocumentCode,
        IReadOnlyList<BatchRestoreRequest> defectiveItems,
        int actorUserId,
        DateTime returnDate,
        IUnitOfWork uow)
    {
        ArgumentNullException.ThrowIfNull(defectiveItems);
        ArgumentNullException.ThrowIfNull(uow);

        if (!uow.HasActiveTransaction)
        {
            throw new BusinessRuleException("Ghi nhận hàng lỗi chờ xuất hủy phải chạy bên trong một giao dịch IUnitOfWork đang mở.");
        }

        if (string.IsNullOrWhiteSpace(returnDocumentCode))
        {
            throw new ValidationDomainException("Mã phiếu đổi trả không được để trống.");
        }

        if (defectiveItems.Count == 0)
        {
            return;
        }

        if (_disposalRepo is null)
        {
            throw new InvalidOperationException("IDisposalReceiptRepository chưa được cấu hình cho InventoryService.");
        }

        Dictionary<int, int> quantitiesByBatch = AggregateQuantitiesByBatchId(
            defectiveItems,
            item => item.BatchId,
            item => item.Quantity,
            "Mã lô hàng lỗi phải lớn hơn 0.",
            "Số lượng hàng lỗi phải lớn hơn 0.");

        string trimmedCode = returnDocumentCode.Trim();
        string rawCode = $"PXH-RT-{trimmedCode}";
        string disposalCode = rawCode.Length <= 30 ? rawCode : $"PXH-RT-{trimmedCode[^23..]}";
        var disposal = new DisposalReceipt(
            disposalReceiptCode: disposalCode,
            documentDate: returnDate,
            createdByUserId: actorUserId,
            disposalReason: $"Hàng lỗi/hư hỏng từ phiếu đổi trả {returnDocumentCode.Trim()}",
            status: DocumentStatus.Draft,
            notes: "Tự động tạo từ luồng đổi trả hàng lỗi (không cộng lại tồn kho bán lẻ).",
            createdAt: returnDate);

        foreach ((int batchId, int qty) in quantitiesByBatch)
        {
            DrugBatch batch = _batchRepo.GetById(batchId, uow)
                ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{batchId} để ghi nhận hàng lỗi.");
            disposal.AddLineItem(batchId, qty, batch.HistoricalCostPrice, returnDate);
        }

        _disposalRepo.Add(disposal, uow);
    }

    public IReadOnlyList<DrugSummaryDto> SearchAvailableDrugs(string? keyword = null)
    {
        return _drugRepo.Search(
            keyword: keyword,
            onlyBelowMinimum: false,
            includeInactive: false);
    }

    public IReadOnlyList<DrugUnitConversionInfoDto> GetDrugUnitConversions(int drugId)
    {
        if (drugId <= 0 || _unitConversionRepo is null)
        {
            return Array.Empty<DrugUnitConversionInfoDto>();
        }

        return _unitConversionRepo.GetByDrugId(drugId)
            .Select(c => new DrugUnitConversionInfoDto(
                c.Id,
                c.DrugId,
                c.UnitName,
                c.ConversionFactor,
                c.SellingPrice,
                c.IsBaseUnit))
            .ToList()
            .AsReadOnly();
    }

    private void PublishStockSnapshot(
        Drug drug,
        IReadOnlyList<DrugBatch> batches,
        string reason,
        DateTime occurredAt,
        IUnitOfWork? uow = null)
    {
        int remainingStock = 0;
        DateTime? nearestExpiry = null;

        foreach (var batch in batches)
        {
            if (!batch.IsSellableAt(occurredAt))
            {
                continue;
            }

            remainingStock += batch.QuantityOnHand;
            if (nearestExpiry is null || batch.ExpiryDate < nearestExpiry.Value)
            {
                nearestExpiry = batch.ExpiryDate;
            }
        }

        var stockEvent = new StockChangedEvent(
            DrugId: drug.Id,
            DrugName: drug.DrugName,
            CurrentStockQuantity: remainingStock,
            MinimumStockLevel: drug.MinimumStockLevel,
            Reason: reason,
            OccurredAt: occurredAt,
            NearestExpiryDate: nearestExpiry);

        if (uow is IPostCommitHookRegistrar postCommitRegistrar && uow.HasActiveTransaction)
        {
            postCommitRegistrar.RegisterAfterCommit(() => _eventBus.Publish(stockEvent));
        }
        else
        {
            _eventBus.Publish(stockEvent);
        }
    }
}
