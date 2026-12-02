using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

/// <summary>
/// Dịch vụ Nhập kho thuốc (UC02) cài đặt BR01, BR02, RBAC &amp; giao dịch ACID đa bảng.
/// </summary>
public sealed class ProcurementService
{
    private readonly IImportReceiptRepository _importReceiptRepo;
    private readonly IDrugBatchRepository _batchRepo;
    private readonly ISupplierRepository _supplierRepo;
    private readonly IDrugRepository _drugRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _userContext;
    private readonly IPharmacyEventBus _eventBus;
    private readonly IPurchaseOrderRepository? _purchaseOrderRepo;

    public ProcurementService(
        IImportReceiptRepository importReceiptRepo,
        IDrugBatchRepository batchRepo,
        ISupplierRepository supplierRepo,
        IDrugRepository drugRepo,
        IUnitOfWork uow,
        ICurrentUserContext userContext,
        IPharmacyEventBus eventBus,
        IPurchaseOrderRepository? purchaseOrderRepo = null)
    {
        ArgumentNullException.ThrowIfNull(importReceiptRepo);
        ArgumentNullException.ThrowIfNull(batchRepo);
        ArgumentNullException.ThrowIfNull(supplierRepo);
        ArgumentNullException.ThrowIfNull(drugRepo);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(userContext);
        ArgumentNullException.ThrowIfNull(eventBus);

        _importReceiptRepo = importReceiptRepo;
        _batchRepo = batchRepo;
        _supplierRepo = supplierRepo;
        _drugRepo = drugRepo;
        _uow = uow;
        _userContext = userContext;
        _eventBus = eventBus;
        _purchaseOrderRepo = purchaseOrderRepo;
    }

    public IReadOnlyList<ImportReceipt> GetImports(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? supplierId = null,
        DocumentStatus? status = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _importReceiptRepo.GetAll(fromDate, toDate, supplierId, status);
    }

    public ImportReceipt? GetImportById(int importReceiptId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _importReceiptRepo.GetById(importReceiptId);
    }

    public int CreateDraft(ImportReceipt importReceipt)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(importReceipt);

        if (importReceipt.Status != DocumentStatus.Draft)
        {
            throw new InvalidStateTransitionException(
                importReceipt.Status.ToString(),
                DocumentStatus.Draft.ToString(),
                "Chỉ được tạo mới phiếu nhập ở trạng thái Draft.");
        }

        importReceipt.ValidateBusinessInvariants();

        bool codeExists = _importReceiptRepo.GetAll().Any(r =>
            string.Equals(r.ImportReceiptCode, importReceipt.ImportReceiptCode, StringComparison.OrdinalIgnoreCase));
        if (codeExists)
        {
            throw new BusinessRuleException($"Mã phiếu nhập '{importReceipt.ImportReceiptCode}' đã tồn tại trong hệ thống.");
        }

        ValidateActiveSupplierAndDrugs(importReceipt);
        return _importReceiptRepo.Add(importReceipt);
    }

    public void UpdateDraft(ImportReceipt importReceipt)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(importReceipt);

        if (importReceipt.Id <= 0)
        {
            throw new ValidationDomainException("Mã phiếu nhập cần cập nhật phải lớn hơn 0.");
        }

        if (importReceipt.Status != DocumentStatus.Draft)
        {
            throw new InvalidStateTransitionException(
                importReceipt.Status.ToString(),
                DocumentStatus.Draft.ToString(),
                "Chỉ được chỉnh sửa phiếu nhập ở trạng thái Draft.");
        }

        ImportReceipt existing = _importReceiptRepo.GetById(importReceipt.Id)
            ?? throw new ValidationDomainException($"Không tìm thấy phiếu nhập #{importReceipt.Id}.");

        if (existing.Status != DocumentStatus.Draft)
        {
            throw new InvalidStateTransitionException(
                existing.Status.ToString(),
                DocumentStatus.Draft.ToString(),
                $"Chỉ được chỉnh sửa phiếu nhập ở trạng thái Draft (trạng thái hiện tại: {existing.Status}).");
        }

        importReceipt.ValidateBusinessInvariants();
        ValidateActiveSupplierAndDrugs(importReceipt);
        _importReceiptRepo.Update(importReceipt);
    }

    public IReadOnlyList<DrugBatch> ApproveImport(int importReceiptId, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (importReceiptId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu nhập cần duyệt phải lớn hơn 0.");
        }

        DateTime effectiveNow = now ?? DateTime.Now;
        IReadOnlyList<DrugBatch> createdBatches;
        ImportReceipt importDoc;

        _uow.BeginTransaction();
        try
        {
            importDoc = _importReceiptRepo.GetById(importReceiptId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy phiếu nhập #{importReceiptId}.");

            Supplier supplier = ValidateActiveSupplierAndDrugs(importDoc, _uow);

            createdBatches = importDoc.Approve(effectiveNow);
            _importReceiptRepo.Update(importDoc, _uow);

            foreach (var batch in createdBatches)
            {
                _batchRepo.Add(batch, _uow);
            }

            decimal debtDelta = importDoc.DebtIncreaseAmount;
            if (debtDelta > 0m)
            {
                supplier.IncreaseDebt(debtDelta, effectiveNow);
                _supplierRepo.Update(supplier, _uow);
            }

            if (importDoc.PurchaseOrderId is int poId && _purchaseOrderRepo is not null)
            {
                PurchaseOrder? po = _purchaseOrderRepo.GetById(poId, _uow);
                if (po is not null)
                {
                    var poDrugIds = po.Items.Select(i => i.DrugId).ToHashSet();
                    foreach (ImportReceiptItem item in importDoc.Items)
                    {
                        if (poDrugIds.Contains(item.DrugId))
                        {
                            po.RecordReceipt(item.DrugId, item.Quantity, effectiveNow);
                        }
                    }

                    _purchaseOrderRepo.Update(po, _uow);
                }
            }

            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        PublishStockEvents(createdBatches.Select(b => b.DrugId), $"Duyệt phiếu nhập {importDoc.ImportReceiptCode}", effectiveNow);
        return createdBatches;
    }

    public void CancelImport(int importReceiptId, string? reason = null, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (importReceiptId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu nhập cần hủy phải lớn hơn 0.");
        }

        DateTime effectiveNow = now ?? DateTime.Now;
        var touchedDrugIds = new HashSet<int>();
        string receiptCode;
        bool wasCompleted;

        _uow.BeginTransaction();
        try
        {
            ImportReceipt importDoc = _importReceiptRepo.GetById(importReceiptId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy phiếu nhập #{importReceiptId}.");

            receiptCode = importDoc.ImportReceiptCode;
            wasCompleted = importDoc.Status == DocumentStatus.Completed;

            if (wasCompleted)
            {
                IReadOnlyList<DrugBatch> batches = _batchRepo.GetByImportReceiptId(importReceiptId, _uow);
                bool hasUsedBatches = batches.Any(b => !b.CanCancelImport());
                importDoc.Cancel(hasUsedBatches, reason, effectiveNow);

                foreach (var batch in batches)
                {
                    batch.MarkCancelledByImport(effectiveNow);
                    _batchRepo.Update(batch, _uow);
                    touchedDrugIds.Add(batch.DrugId);
                }

                decimal debtDelta = importDoc.DebtIncreaseAmount;
                if (debtDelta > 0m)
                {
                    Supplier supplier = _supplierRepo.GetById(importDoc.SupplierId, _uow)
                        ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{importDoc.SupplierId}.");

                    supplier.DecreaseDebt(debtDelta, effectiveNow);
                    _supplierRepo.Update(supplier, _uow);
                }
            }
            else
            {
                importDoc.Cancel(false, reason, effectiveNow);
            }

            _importReceiptRepo.Update(importDoc, _uow);
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        if (wasCompleted && touchedDrugIds.Count > 0)
        {
            PublishStockEvents(touchedDrugIds, $"Hủy phiếu nhập {receiptCode}", effectiveNow);
        }
    }

    private Supplier ValidateActiveSupplierAndDrugs(ImportReceipt importReceipt, IUnitOfWork? uow = null)
    {
        Supplier supplier = _supplierRepo.GetById(importReceipt.SupplierId, uow)
            ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{importReceipt.SupplierId}.");

        if (!supplier.IsActive)
        {
            throw new BusinessRuleException($"Nhà cung cấp '{supplier.SupplierName}' đã ngừng hợp tác.");
        }

        foreach (int drugId in importReceipt.Items.Select(x => x.DrugId).Distinct())
        {
            Drug drug = _drugRepo.GetById(drugId, uow)
                ?? throw new ValidationDomainException($"Không tìm thấy thuốc #{drugId}.");

            if (!drug.IsActive)
            {
                throw new BusinessRuleException($"Thuốc '{drug.DrugName}' đã ngừng kinh doanh, không thể nhập kho.");
            }
        }

        return supplier;
    }

    private void PublishStockEvents(IEnumerable<int> drugIds, string reason, DateTime occurredAt)
    {
        foreach (int drugId in drugIds.Distinct())
        {
            Drug? drug = _drugRepo.GetById(drugId);
            if (drug is null)
            {
                continue;
            }

            IReadOnlyList<DrugBatch> batches = _batchRepo.GetSellableBatchesByDrugId(drugId, occurredAt);
            int totalStock = batches.Sum(b => b.QuantityOnHand);
            DateTime? nearestExpiry = batches.Select(b => (DateTime?)b.ExpiryDate).Min();

            _eventBus.Publish(new StockChangedEvent(
                DrugId: drug.Id,
                DrugName: drug.DrugName,
                CurrentStockQuantity: totalStock,
                MinimumStockLevel: drug.MinimumStockLevel,
                Reason: reason,
                OccurredAt: occurredAt,
                NearestExpiryDate: nearestExpiry));
        }
    }
}
