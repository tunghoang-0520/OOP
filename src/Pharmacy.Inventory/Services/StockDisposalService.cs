using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

// Kiểm kê & xuất hủy lô thuốc hết hạn/hỏng (UC03, BR04: chỉ Admin được duyệt)
public sealed partial class StockDisposalService
{
    private readonly IDisposalReceiptRepository _disposalReceiptRepo;
    private readonly IDrugBatchRepository _batchRepo;
    private readonly IDrugRepository _drugRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _userContext;
    private readonly IPharmacyEventBus _eventBus;

    public StockDisposalService(
        IDisposalReceiptRepository disposalReceiptRepo,
        IDrugBatchRepository batchRepo,
        IDrugRepository drugRepo,
        IUnitOfWork uow,
        ICurrentUserContext userContext,
        IPharmacyEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(disposalReceiptRepo);
        ArgumentNullException.ThrowIfNull(batchRepo);
        ArgumentNullException.ThrowIfNull(drugRepo);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(userContext);
        ArgumentNullException.ThrowIfNull(eventBus);

        _disposalReceiptRepo = disposalReceiptRepo;
        _batchRepo = batchRepo;
        _drugRepo = drugRepo;
        _uow = uow;
        _userContext = userContext;
        _eventBus = eventBus;
    }

    public IReadOnlyList<DisposalReceipt> GetDisposals(DateTime? fromDate = null, DateTime? toDate = null, DocumentStatus? status = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _disposalReceiptRepo.GetAll(fromDate, toDate, status);
    }

    public DisposalReceipt? GetDisposalById(int disposalReceiptId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _disposalReceiptRepo.GetById(disposalReceiptId);
    }

    public decimal ResolveBatchHistoricalCost(int batchId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        if (batchId <= 0) throw new ValidationDomainException("Mã lô thuốc phải lớn hơn 0.");
        DrugBatch batch = _batchRepo.GetById(batchId)
            ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{batchId}.");
        return batch.HistoricalCostPrice;
    }

    public int CreateDraft(DisposalReceipt disposalReceipt)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(disposalReceipt);

        if (disposalReceipt.Status != DocumentStatus.Draft)
        {
            throw new InvalidStateTransitionException(disposalReceipt.Status.ToString(), DocumentStatus.Draft.ToString(), "Chỉ được tạo phiếu xuất hủy mới ở trạng thái Draft.");
        }

        disposalReceipt.ValidateBusinessInvariants();

        _uow.BeginTransaction();
        try
        {
            ValidateDraftLines(disposalReceipt, _uow);
            int id = _disposalReceiptRepo.Add(disposalReceipt, _uow);
            _uow.Commit();
            return id;
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    public void UpdateDraft(DisposalReceipt disposalReceipt)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(disposalReceipt);

        if (disposalReceipt.Id <= 0) throw new ValidationDomainException("Mã phiếu xuất hủy cần cập nhật phải lớn hơn 0.");
        if (disposalReceipt.Status != DocumentStatus.Draft)
        {
            throw new InvalidStateTransitionException(disposalReceipt.Status.ToString(), DocumentStatus.Draft.ToString(), "Chỉ được chỉnh sửa phiếu xuất hủy ở trạng thái Draft.");
        }

        disposalReceipt.ValidateBusinessInvariants();

        _uow.BeginTransaction();
        try
        {
            DisposalReceipt existing = _disposalReceiptRepo.GetById(disposalReceipt.Id, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy phiếu xuất hủy #{disposalReceipt.Id}.");

            if (existing.Status != DocumentStatus.Draft)
            {
                throw new InvalidStateTransitionException(existing.Status.ToString(), DocumentStatus.Draft.ToString(), $"Chỉ được chỉnh sửa phiếu xuất hủy ở trạng thái Draft (trạng thái hiện tại: {existing.Status}).");
            }

            ValidateDraftLines(disposalReceipt, _uow);
            _disposalReceiptRepo.Update(disposalReceipt, _uow);
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    public IReadOnlyList<StockBatchReportRow> GetDisposableBatches()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _batchRepo.GetStockReportRows()
            .Where(r => r.Status != BatchStatus.Disposed && r.QuantityOnHand > 0)
            .OrderBy(r => r.ExpiryDate)
            .ThenBy(r => r.DrugCode)
            .ToList()
            .AsReadOnly();
    }

    public void CancelDraft(int disposalReceiptId, string? reason = null, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        DisposalReceipt doc = _disposalReceiptRepo.GetById(disposalReceiptId)
            ?? throw new ValidationDomainException($"Không tìm thấy phiếu xuất hủy #{disposalReceiptId}.");

        doc.Cancel(reason, now);
        _disposalReceiptRepo.Update(doc);
    }

    // BR04: chỉ Admin được duyệt phiếu xuất hủy trong ACID Transaction
    public void ApproveDisposal(int disposalReceiptId, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        if (disposalReceiptId <= 0) throw new ValidationDomainException("Mã phiếu xuất hủy cần duyệt phải lớn hơn 0.");

        int adminId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        DateTime effectiveNow = now ?? DateTime.Now;
        var touchedDrugIds = new HashSet<int>();
        string receiptCode;

        _uow.BeginTransaction();
        try
        {
            DisposalReceipt doc = _disposalReceiptRepo.GetById(disposalReceiptId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy phiếu xuất hủy #{disposalReceiptId}.");

            receiptCode = doc.DisposalReceiptCode;
            doc.Approve(adminId, effectiveNow);

            foreach (var line in doc.Items)
            {
                DrugBatch batch = _batchRepo.GetById(line.BatchId, _uow)
                    ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{line.BatchId}.");

                if (!doc.IsFromDefectiveReturn)
                {
                    batch.DisposeStock(line.DisposedQuantity, effectiveNow);
                    _batchRepo.Update(batch, _uow);
                    touchedDrugIds.Add(batch.DrugId);
                }
            }

            _disposalReceiptRepo.Update(doc, _uow);
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        if (touchedDrugIds.Count > 0)
        {
            PublishStockChangedEvents(touchedDrugIds, $"Duyệt xuất hủy {receiptCode}", effectiveNow);
        }
    }

    private void ValidateDraftLines(DisposalReceipt disposalReceipt, IUnitOfWork? uow = null)
    {
        foreach (var line in disposalReceipt.Items)
        {
            DrugBatch batch = _batchRepo.GetById(line.BatchId, uow)
                ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{line.BatchId}.");

            if (!disposalReceipt.IsFromDefectiveReturn &&
                (batch.Status == BatchStatus.Disposed || batch.QuantityOnHand < line.DisposedQuantity))
            {
                throw new BusinessRuleException($"Lô thuốc '{batch.BatchNumber}' không đủ tồn kho ({batch.QuantityOnHand}) hoặc đã xuất hủy.");
            }
        }
    }

    private void PublishStockChangedEvents(IEnumerable<int> drugIds, string reason, DateTime occurredAt)
    {
        foreach (int drugId in drugIds)
        {
            Drug? drug = _drugRepo.GetById(drugId);
            if (drug is null) continue;

            IReadOnlyList<DrugBatch> sellable = _batchRepo.GetSellableBatchesByDrugId(drugId, occurredAt);
            int remainingStock = sellable.Sum(b => b.QuantityOnHand);
            DateTime? nearestExpiry = sellable.Select(b => (DateTime?)b.ExpiryDate).Min();

            _eventBus.Publish(new StockChangedEvent(drug.Id, drug.DrugName, remainingStock, drug.MinimumStockLevel, reason, occurredAt, nearestExpiry));
        }
    }
}
