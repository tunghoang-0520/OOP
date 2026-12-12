using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

public sealed record SupplierReturnItemInput(
    int DrugBatchId,
    int Quantity,
    decimal UnitReturnPrice);

/// <summary>
/// Dịch vụ Xuất trả hàng Nhà cung cấp (THNCC).
/// Bảo đảm giao dịch ACID qua IUnitOfWork (trừ tồn kho lô + giảm công nợ NCC, hoặc hoàn lại khi hủy)
/// và chỉ phát sự kiện StockChangedEvent sau khi Commit thành công.
/// </summary>
public sealed class SupplierReturnService
{
    private readonly ISupplierReturnRepository _returnRepo;
    private readonly ISupplierRepository _supplierRepo;
    private readonly IDrugBatchRepository _batchRepo;
    private readonly IImportReceiptRepository? _importReceiptRepo;
    private readonly IDrugRepository? _drugRepo;
    private readonly IPharmacyEventBus? _eventBus;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _userContext;

    public SupplierReturnService(
        ISupplierReturnRepository returnRepo,
        ISupplierRepository supplierRepo,
        IDrugBatchRepository batchRepo,
        IUnitOfWork uow,
        ICurrentUserContext userContext,
        IImportReceiptRepository? importReceiptRepo = null,
        IDrugRepository? drugRepo = null,
        IPharmacyEventBus? eventBus = null)
    {
        ArgumentNullException.ThrowIfNull(returnRepo);
        ArgumentNullException.ThrowIfNull(supplierRepo);
        ArgumentNullException.ThrowIfNull(batchRepo);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(userContext);

        _returnRepo = returnRepo;
        _supplierRepo = supplierRepo;
        _batchRepo = batchRepo;
        _importReceiptRepo = importReceiptRepo;
        _drugRepo = drugRepo;
        _eventBus = eventBus;
        _uow = uow;
        _userContext = userContext;
    }

    public IReadOnlyList<SupplierReturnReceipt> Search(
        int? supplierId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (fromDate.HasValue && toDate.HasValue && toDate.Value < fromDate.Value)
        {
            throw new ValidationDomainException("Ngày kết thúc không được nhỏ hơn ngày bắt đầu.");
        }

        return _returnRepo.Search(supplierId, fromDate, toDate, status);
    }

    public SupplierReturnReceipt? GetById(int id)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (id <= 0)
        {
            throw new ValidationDomainException("Mã phiếu xuất trả nhà cung cấp phải lớn hơn 0.");
        }

        return _returnRepo.GetById(id);
    }

    public SupplierReturnReceipt CreateAndComplete(
        string returnCode,
        int supplierId,
        string reason,
        IReadOnlyList<SupplierReturnItemInput> items,
        string? notes = null,
        DateTime? documentDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (string.IsNullOrWhiteSpace(returnCode))
        {
            throw new ValidationDomainException("Mã phiếu xuất trả nhà cung cấp không được để trống.");
        }

        if (supplierId <= 0)
        {
            throw new ValidationDomainException("Vui lòng chọn nhà cung cấp cần xuất trả.");
        }

        if (items is null || items.Count == 0)
        {
            throw new ValidationDomainException("Phiếu xuất trả nhà cung cấp phải có ít nhất một dòng lô thuốc.");
        }

        string normalizedCode = returnCode.Trim();
        if (_returnRepo.GetByCode(normalizedCode) is not null)
        {
            throw new BusinessRuleException($"Mã phiếu xuất trả '{normalizedCode}' đã tồn tại trong hệ thống.");
        }

        DateTime effectiveNow = documentDate ?? DateTime.Now;
        var receipt = new SupplierReturnReceipt(
            returnCode: normalizedCode,
            documentDate: effectiveNow,
            supplierId: supplierId,
            createdByUserId: actorUserId,
            reason: reason,
            status: DocumentStatus.Draft,
            notes: notes,
            createdAt: effectiveNow);
        var touchedDrugIds = new HashSet<int>();

        _uow.BeginTransaction();
        try
        {
            Supplier supplier = _supplierRepo.GetById(supplierId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{supplierId}.");

            if (!supplier.IsActive)
            {
                throw new BusinessRuleException($"Nhà cung cấp '{supplier.SupplierName}' đã ngừng hợp tác.");
            }

            foreach (SupplierReturnItemInput item in items)
            {
                if (item.DrugBatchId <= 0)
                {
                    throw new ValidationDomainException("Mã lô thuốc xuất trả phải lớn hơn 0.");
                }

                DrugBatch batch = _batchRepo.GetById(item.DrugBatchId, _uow)
                    ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{item.DrugBatchId}.");

                if (_importReceiptRepo is not null && batch.ImportReceiptId > 0)
                {
                    ImportReceipt? importReceipt = _importReceiptRepo.GetById(batch.ImportReceiptId, _uow);
                    if (importReceipt is not null && importReceipt.SupplierId != supplierId)
                    {
                        throw new BusinessRuleException(
                            $"Lô thuốc {batch.BatchNumber} không thuộc nhà cung cấp '{supplier.SupplierName}' đã chọn.");
                    }
                }

                if (batch.QuantityOnHand < item.Quantity)
                {
                    throw new InsufficientStockException(
                        batch.DrugId,
                        item.Quantity,
                        batch.QuantityOnHand,
                        $"Lô thuốc {batch.BatchNumber} chỉ còn tồn {batch.QuantityOnHand}, không đủ để xuất trả {item.Quantity}.");
                }

                receipt.AddLineItem(batch.DrugId, batch.Id, item.Quantity, item.UnitReturnPrice, effectiveNow);

                batch.AdjustStockQuantity(batch.QuantityOnHand - item.Quantity, effectiveNow);
                _batchRepo.Update(batch, _uow);
                touchedDrugIds.Add(batch.DrugId);
            }

            receipt.Complete(effectiveNow);

            if (receipt.TotalReturnAmount > supplier.CurrentDebt)
            {
                throw new BusinessRuleException(
                    $"Tổng tiền xuất trả ({receipt.TotalReturnAmount:#,##0} VNĐ) vượt quá công nợ hiện tại ({supplier.CurrentDebt:#,##0} VNĐ) của nhà cung cấp '{supplier.SupplierName}'.");
            }

            supplier.DecreaseDebt(receipt.TotalReturnAmount, effectiveNow);
            _supplierRepo.Update(supplier, _uow);

            _returnRepo.Insert(receipt, _uow);
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        PublishStockChangedEvents(touchedDrugIds, $"Xuất trả NCC {receipt.ReturnCode}", effectiveNow);
        return receipt;
    }

    public SupplierReturnReceipt CompleteDraft(int id, DateTime? completeTime = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (id <= 0)
        {
            throw new ValidationDomainException("Mã phiếu xuất trả cần hoàn tất phải lớn hơn 0.");
        }

        DateTime effectiveNow = completeTime ?? DateTime.Now;
        var touchedDrugIds = new HashSet<int>();
        SupplierReturnReceipt receipt;

        _uow.BeginTransaction();
        try
        {
            receipt = _returnRepo.GetById(id, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy phiếu xuất trả nhà cung cấp #{id}.");

            if (receipt.Status != DocumentStatus.Draft)
            {
                throw new BusinessRuleException($"Phiếu xuất trả '{receipt.ReturnCode}' không ở trạng thái Nháp.");
            }

            Supplier supplier = _supplierRepo.GetById(receipt.SupplierId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{receipt.SupplierId}.");

            if (!supplier.IsActive)
            {
                throw new BusinessRuleException($"Nhà cung cấp '{supplier.SupplierName}' đã ngừng hợp tác.");
            }

            foreach (SupplierReturnReceiptItem item in receipt.Items)
            {
                DrugBatch batch = _batchRepo.GetById(item.DrugBatchId, _uow)
                    ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{item.DrugBatchId}.");

                if (_importReceiptRepo is not null && batch.ImportReceiptId > 0)
                {
                    ImportReceipt? importReceipt = _importReceiptRepo.GetById(batch.ImportReceiptId, _uow);
                    if (importReceipt is not null && importReceipt.SupplierId != receipt.SupplierId)
                    {
                        throw new BusinessRuleException(
                            $"Lô thuốc {batch.BatchNumber} không thuộc nhà cung cấp '{supplier.SupplierName}'.");
                    }
                }

                if (batch.QuantityOnHand < item.Quantity)
                {
                    throw new InsufficientStockException(
                        batch.DrugId,
                        item.Quantity,
                        batch.QuantityOnHand,
                        $"Lô thuốc {batch.BatchNumber} chỉ còn tồn {batch.QuantityOnHand}, không đủ để xuất trả {item.Quantity}.");
                }

                batch.AdjustStockQuantity(batch.QuantityOnHand - item.Quantity, effectiveNow);
                _batchRepo.Update(batch, _uow);
                touchedDrugIds.Add(batch.DrugId);
            }

            receipt.Complete(effectiveNow);

            if (receipt.TotalReturnAmount > supplier.CurrentDebt)
            {
                throw new BusinessRuleException(
                    $"Tổng tiền xuất trả ({receipt.TotalReturnAmount:#,##0} VNĐ) vượt quá công nợ hiện tại ({supplier.CurrentDebt:#,##0} VNĐ) của nhà cung cấp '{supplier.SupplierName}'.");
            }

            supplier.DecreaseDebt(receipt.TotalReturnAmount, effectiveNow);
            _supplierRepo.Update(supplier, _uow);

            _returnRepo.Update(receipt, _uow);
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        PublishStockChangedEvents(touchedDrugIds, $"Hoàn tất xuất trả NCC {receipt.ReturnCode}", effectiveNow);
        return receipt;
    }

    public SupplierReturnReceipt Cancel(int id, string reason, DateTime? cancelTime = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (id <= 0)
        {
            throw new ValidationDomainException("Mã phiếu xuất trả cần hủy phải lớn hơn 0.");
        }

        DateTime effectiveNow = cancelTime ?? DateTime.Now;
        var touchedDrugIds = new HashSet<int>();
        bool wasCompleted;
        SupplierReturnReceipt receipt;

        _uow.BeginTransaction();
        try
        {
            receipt = _returnRepo.GetById(id, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy phiếu xuất trả nhà cung cấp #{id}.");

            wasCompleted = receipt.Status == DocumentStatus.Completed;
            receipt.Cancel(UserRole.Admin, actorUserId, effectiveNow, reason);

            if (wasCompleted)
            {
                foreach (SupplierReturnReceiptItem item in receipt.Items)
                {
                    DrugBatch batch = _batchRepo.GetById(item.DrugBatchId, _uow)
                        ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{item.DrugBatchId} để hoàn kho.");

                    batch.RestoreStock(item.Quantity, effectiveNow);
                    _batchRepo.Update(batch, _uow);
                    touchedDrugIds.Add(batch.DrugId);
                }

                Supplier supplier = _supplierRepo.GetById(receipt.SupplierId, _uow)
                    ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{receipt.SupplierId}.");

                supplier.IncreaseDebt(receipt.TotalReturnAmount, effectiveNow);
                _supplierRepo.Update(supplier, _uow);
            }

            _returnRepo.Update(receipt, _uow);
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        if (wasCompleted && touchedDrugIds.Count > 0)
        {
            PublishStockChangedEvents(touchedDrugIds, $"Hủy phiếu xuất trả NCC {receipt.ReturnCode}", effectiveNow);
        }

        return receipt;
    }

    private void PublishStockChangedEvents(IEnumerable<int> drugIds, string reason, DateTime occurredAt)
    {
        if (_eventBus is null || _drugRepo is null)
        {
            return;
        }

        foreach (int drugId in drugIds.Distinct())
        {
            Drug? drug = _drugRepo.GetById(drugId);
            if (drug is null)
            {
                continue;
            }

            IReadOnlyList<DrugBatch> sellable = _batchRepo.GetSellableBatchesByDrugId(drugId, occurredAt);
            int remainingStock = sellable.Sum(b => b.QuantityOnHand);
            DateTime? nearestExpiry = sellable.Select(b => (DateTime?)b.ExpiryDate).Min();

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
}
