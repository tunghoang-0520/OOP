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

    public InventoryService(
        IDrugRepository drugRepo,
        IDrugBatchRepository batchRepo,
        FefoAllocator fefoAllocator,
        IPharmacyEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(drugRepo);
        ArgumentNullException.ThrowIfNull(batchRepo);
        ArgumentNullException.ThrowIfNull(fefoAllocator);
        ArgumentNullException.ThrowIfNull(eventBus);

        _drugRepo = drugRepo;
        _batchRepo = batchRepo;
        _fefoAllocator = fefoAllocator;
        _eventBus = eventBus;
    }

    public IReadOnlyList<BatchAllocationResult> AllocateAndDeductFefo(
        int drugId,
        int quantity,
        DateTime saleDate,
        IUnitOfWork uow)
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

        IReadOnlyList<DrugBatch> sellableBatches = _batchRepo.GetSellableBatchesByDrugId(drugId, saleDate, uow);
        IReadOnlyList<BatchAllocationResult> allocations = _fefoAllocator.Allocate(
            drugId,
            quantity,
            saleDate,
            sellableBatches,
            saleDate);

        var allocatedIds = allocations.Select(a => a.BatchId).ToHashSet();
        foreach (var batch in sellableBatches.Where(b => allocatedIds.Contains(b.Id)))
        {
            _batchRepo.Update(batch, uow);
        }

        PublishStockSnapshot(drug, sellableBatches, "Xuất bán theo FEFO", saleDate);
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
        var touchedDrugIds = new HashSet<int>();

        foreach (var item in items)
        {
            if (item.BatchId <= 0)
            {
                throw new ValidationDomainException("Mã lô hoàn kho phải lớn hơn 0.");
            }

            DrugBatch batch = _batchRepo.GetById(item.BatchId, uow)
                ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{item.BatchId} để hoàn kho.");

            batch.RestoreStock(item.Quantity, now);
            _batchRepo.Update(batch, uow);
            touchedDrugIds.Add(batch.DrugId);
        }

        foreach (int drugId in touchedDrugIds)
        {
            Drug? drug = _drugRepo.GetById(drugId, uow);
            if (drug is null)
            {
                continue;
            }

            IReadOnlyList<DrugBatch> sellableBatches = _batchRepo.GetSellableBatchesByDrugId(drugId, now, uow);
            PublishStockSnapshot(drug, sellableBatches, "Hoàn tồn kho do hủy hóa đơn / đổi trả", now);
        }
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

        var touchedDrugIds = new HashSet<int>();

        foreach (BatchDeductRequest item in items)
        {
            if (item.BatchId <= 0)
            {
                throw new ValidationDomainException("Mã lô cần trừ ngược tồn kho phải lớn hơn 0.");
            }

            DrugBatch batch = _batchRepo.GetById(item.BatchId, uow)
                ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{item.BatchId} để trừ ngược tồn kho.");

            batch.ReverseRestoredStock(item.Quantity, referenceDate);
            _batchRepo.Update(batch, uow);
            touchedDrugIds.Add(batch.DrugId);
        }

        foreach (int drugId in touchedDrugIds)
        {
            Drug? drug = _drugRepo.GetById(drugId, uow);
            if (drug is null)
            {
                continue;
            }

            IReadOnlyList<DrugBatch> sellableBatches = _batchRepo.GetSellableBatchesByDrugId(drugId, referenceDate, uow);
            PublishStockSnapshot(drug, sellableBatches, "Trừ ngược tồn kho do hủy phiếu đổi trả", referenceDate);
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

    public IReadOnlyList<DrugSummaryDto> SearchAvailableDrugs(
        string? keyword = null,
        int? drugGroupId = null,
        bool? isPrescriptionOnly = null)
    {
        return _drugRepo.Search(
            keyword: keyword,
            drugGroupId: drugGroupId,
            isPrescriptionOnly: isPrescriptionOnly,
            onlyBelowMinimum: false,
            includeInactive: false);
    }

    private void PublishStockSnapshot(
        Drug drug,
        IReadOnlyList<DrugBatch> batches,
        string reason,
        DateTime occurredAt)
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

        _eventBus.Publish(new StockChangedEvent(
            DrugId: drug.Id,
            DrugName: drug.DrugName,
            CurrentStockQuantity: remainingStock,
            MinimumStockLevel: drug.MinimumStockLevel,
            Reason: reason,
            OccurredAt: occurredAt,
            NearestExpiryDate: nearestExpiry));
    }
}
