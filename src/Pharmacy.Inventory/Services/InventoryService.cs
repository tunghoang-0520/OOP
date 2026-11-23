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
    private readonly IThuocRepo _thuocRepo;
    private readonly ILoThuocRepo _loThuocRepo;
    private readonly FefoAllocator _fefoAllocator;
    private readonly IPharmacyEventBus _eventBus;

    public InventoryService(
        IThuocRepo thuocRepo,
        ILoThuocRepo loThuocRepo,
        FefoAllocator fefoAllocator,
        IPharmacyEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(thuocRepo);
        ArgumentNullException.ThrowIfNull(loThuocRepo);
        ArgumentNullException.ThrowIfNull(fefoAllocator);
        ArgumentNullException.ThrowIfNull(eventBus);

        _thuocRepo = thuocRepo;
        _loThuocRepo = loThuocRepo;
        _fefoAllocator = fefoAllocator;
        _eventBus = eventBus;
    }

    public IReadOnlyList<BatchAllocationResult> AllocateAndDeductFefo(
        int thuocId,
        int quantity,
        DateTime saleDate,
        IUnitOfWork uow)
    {
        ArgumentNullException.ThrowIfNull(uow);

        if (!uow.HasActiveTransaction)
        {
            throw new BusinessRuleException("Phân bổ trừ kho FEFO phải chạy bên trong một giao dịch IUnitOfWork đang mở.");
        }

        if (thuocId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc cần xuất kho phải lớn hơn 0.");
        }

        if (quantity <= 0)
        {
            throw new ValidationDomainException("Số lượng xuất kho phải lớn hơn 0.");
        }

        Thuoc drug = _thuocRepo.GetById(thuocId, uow)
            ?? throw new BusinessRuleException($"Không tìm thấy thuốc #{thuocId}.");

        if (!drug.IsActive)
        {
            throw new BusinessRuleException($"Thuốc '{drug.TenThuoc}' đã ngừng kinh doanh, không thể xuất bán.");
        }

        IReadOnlyList<LoThuoc> sellableBatches = _loThuocRepo.GetSellableBatchesByDrugId(thuocId, saleDate, uow);
        IReadOnlyList<BatchAllocationResult> allocations = _fefoAllocator.Allocate(
            thuocId,
            quantity,
            saleDate,
            sellableBatches,
            saleDate);

        var allocatedIds = allocations.Select(a => a.LoThuocId).ToHashSet();
        foreach (var batch in sellableBatches.Where(b => allocatedIds.Contains(b.Id)))
        {
            _loThuocRepo.Update(batch, uow);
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
            if (item.LoThuocId <= 0)
            {
                throw new ValidationDomainException("Mã lô hoàn kho phải lớn hơn 0.");
            }

            LoThuoc batch = _loThuocRepo.GetById(item.LoThuocId, uow)
                ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{item.LoThuocId} để hoàn kho.");

            batch.RestoreStock(item.SoLuongHoan, now);
            _loThuocRepo.Update(batch, uow);
            touchedDrugIds.Add(batch.ThuocId);
        }

        foreach (int thuocId in touchedDrugIds)
        {
            Thuoc? drug = _thuocRepo.GetById(thuocId, uow);
            if (drug is null)
            {
                continue;
            }

            IReadOnlyList<LoThuoc> sellableBatches = _loThuocRepo.GetSellableBatchesByDrugId(thuocId, now, uow);
            PublishStockSnapshot(drug, sellableBatches, "Hoàn tồn kho do hủy hóa đơn", now);
        }
    }

    public ThuocSummaryDto? GetDrugInfo(int thuocId)
    {
        if (thuocId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc tra cứu phải lớn hơn 0.");
        }

        return _thuocRepo.GetSummaryById(thuocId);
    }

    public IReadOnlyList<ThuocSummaryDto> SearchAvailableDrugs(
        string? keyword = null,
        int? nhomThuocId = null,
        bool? isPrescriptionOnly = null)
    {
        return _thuocRepo.Search(
            keyword: keyword,
            nhomThuocId: nhomThuocId,
            isPrescriptionOnly: isPrescriptionOnly,
            onlyBelowMinimum: false,
            includeInactive: false);
    }

    private void PublishStockSnapshot(
        Thuoc drug,
        IReadOnlyList<LoThuoc> batches,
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

            remainingStock += batch.SoLuongTon;
            if (nearestExpiry is null || batch.HanSuDung < nearestExpiry.Value)
            {
                nearestExpiry = batch.HanSuDung;
            }
        }

        _eventBus.Publish(new StockChangedEvent(
            ThuocId: drug.Id,
            TenThuoc: drug.TenThuoc,
            SoLuongTonHienTai: remainingStock,
            DinhMucTonToiThieu: drug.DinhMucTonToiThieu,
            Reason: reason,
            OccurredAt: occurredAt,
            NearestExpiryDate: nearestExpiry));
    }
}
