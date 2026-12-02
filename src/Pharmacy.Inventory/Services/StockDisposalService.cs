using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

public sealed record StockCountLineInput(
    int BatchId,
    int ActualQuantity,
    string? Note = null);

public sealed record StockAdjustmentLineInput(
    int BatchId,
    int ActualQuantity);

public sealed record CreateStockAdjustmentCommand(
    string? AdjustmentCode,
    DateTime? DocumentDate,
    string Reason,
    string? Notes,
    IReadOnlyList<StockAdjustmentLineInput> Items);

public sealed record StockCountDiscrepancyItem(
    int BatchId,
    string DrugCode,
    string DrugName,
    string BatchNumber,
    DateTime ExpiryDate,
    int BookQuantity,
    int ActualQuantity,
    int VarianceQuantity,
    decimal HistoricalCostPrice,
    decimal ShortageLossValue,
    bool IsExpired,
    int SuggestedDisposalQuantity,
    string StatusLabel,
    string? Note);

public sealed record StockCountEvaluationResult(
    DateTime ReferenceDate,
    int TotalCountedBatches,
    int MatchedBatchCount,
    int ShortageBatchCount,
    int SurplusBatchCount,
    int ExpiredBatchCount,
    int TotalShortageUnits,
    decimal TotalShortageLossValue,
    IReadOnlyList<StockCountDiscrepancyItem> Items);

/// <summary>
/// Dịch vụ Kiểm kê &amp; Xuất hủy lô thuốc hết hạn/hỏng (UC03, BFD 3.3, BR04 — chỉ Admin được duyệt).
/// </summary>
public sealed class StockDisposalService
{
    private readonly IDisposalReceiptRepository _disposalReceiptRepo;
    private readonly IDrugBatchRepository _batchRepo;
    private readonly IDrugRepository _drugRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _userContext;
    private readonly IPharmacyEventBus _eventBus;
    private readonly IStockAdjustmentRepository? _stockAdjustmentRepo;

    public StockDisposalService(
        IDisposalReceiptRepository disposalReceiptRepo,
        IDrugBatchRepository batchRepo,
        IDrugRepository drugRepo,
        IUnitOfWork uow,
        ICurrentUserContext userContext,
        IPharmacyEventBus eventBus,
        IStockAdjustmentRepository? stockAdjustmentRepo = null)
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
        _stockAdjustmentRepo = stockAdjustmentRepo;
    }

    public IReadOnlyList<DisposalReceipt> GetDisposals(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _disposalReceiptRepo.GetAll(fromDate, toDate, status);
    }

    public DisposalReceipt? GetDisposalById(int disposalReceiptId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _disposalReceiptRepo.GetById(disposalReceiptId);
    }

    public int CreateDraft(DisposalReceipt disposalReceipt)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(disposalReceipt);

        if (disposalReceipt.Status != DocumentStatus.Draft)
        {
            throw new InvalidStateTransitionException(
                disposalReceipt.Status.ToString(),
                DocumentStatus.Draft.ToString(),
                "Chỉ được tạo phiếu xuất hủy mới ở trạng thái Draft.");
        }

        disposalReceipt.ValidateBusinessInvariants();
        ValidateDraftLines(disposalReceipt);

        return _disposalReceiptRepo.Add(disposalReceipt);
    }

    public void UpdateDraft(DisposalReceipt disposalReceipt)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(disposalReceipt);

        if (disposalReceipt.Id <= 0)
        {
            throw new ValidationDomainException("Mã phiếu xuất hủy cần cập nhật phải lớn hơn 0.");
        }

        if (disposalReceipt.Status != DocumentStatus.Draft)
        {
            throw new InvalidStateTransitionException(
                disposalReceipt.Status.ToString(),
                DocumentStatus.Draft.ToString(),
                "Chỉ được chỉnh sửa phiếu xuất hủy ở trạng thái Draft.");
        }

        DisposalReceipt existing = _disposalReceiptRepo.GetById(disposalReceipt.Id)
            ?? throw new ValidationDomainException($"Không tìm thấy phiếu xuất hủy #{disposalReceipt.Id}.");

        if (existing.Status != DocumentStatus.Draft)
        {
            throw new InvalidStateTransitionException(
                existing.Status.ToString(),
                DocumentStatus.Draft.ToString(),
                $"Chỉ được chỉnh sửa phiếu xuất hủy ở trạng thái Draft (trạng thái hiện tại: {existing.Status}).");
        }

        disposalReceipt.ValidateBusinessInvariants();
        ValidateDraftLines(disposalReceipt);
        _disposalReceiptRepo.Update(disposalReceipt);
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

    /// <summary>
    /// Đối chiếu kiểm kê tồn kho thực tế theo từng lô so với tồn sổ sách (BFD 3.3).
    /// Tự động tính chênh lệch (Thực tế - Sổ sách), phân loại lô hết hạn/thiếu/thừa và đề xuất số lượng xuất hủy.
    /// </summary>
    public StockCountEvaluationResult EvaluateStockCount(
        IReadOnlyList<StockCountLineInput> countInputs,
        DateTime? referenceDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(countInputs);

        if (countInputs.Count == 0)
        {
            throw new ValidationDomainException("Danh sách lô kiểm kê không được để trống.");
        }

        DateTime effectiveRefDate = (referenceDate ?? DateTime.Today).Date;
        Dictionary<int, StockBatchReportRow> bookById = GetDisposableBatches().ToDictionary(b => b.BatchId);
        var seenBatchIds = new HashSet<int>();
        var items = new List<StockCountDiscrepancyItem>(countInputs.Count);

        int matchedCount = 0;
        int shortageCount = 0;
        int surplusCount = 0;
        int expiredCount = 0;
        int totalShortageUnits = 0;
        decimal totalShortageLoss = 0m;

        foreach (StockCountLineInput input in countInputs)
        {
            if (input.BatchId <= 0)
            {
                throw new ValidationDomainException("Mã lô kiểm kê phải lớn hơn 0.");
            }

            if (input.ActualQuantity < 0)
            {
                throw new ValidationDomainException($"Tồn thực tế của lô #{input.BatchId} không được âm.");
            }

            if (!seenBatchIds.Add(input.BatchId))
            {
                throw new ValidationDomainException($"Lô thuốc #{input.BatchId} bị trùng lặp trong bảng kiểm kê.");
            }

            if (!bookById.TryGetValue(input.BatchId, out StockBatchReportRow? bookRow))
            {
                throw new BusinessRuleException($"Không tìm thấy lô thuốc khả dụng #{input.BatchId} để kiểm kê.");
            }

            int variance = input.ActualQuantity - bookRow.QuantityOnHand;
            bool isExpired = bookRow.ExpiryDate.Date <= effectiveRefDate;
            int suggestedDisposalQty = isExpired
                ? bookRow.QuantityOnHand
                : (variance < 0 ? -variance : 0);
            decimal shortageLoss = suggestedDisposalQty * bookRow.HistoricalCostPrice;

            string statusLabel;
            if (isExpired)
            {
                statusLabel = "Hết hạn (cần hủy)";
                expiredCount++;
            }
            else if (variance < 0)
            {
                statusLabel = "Thiếu hụt / hỏng";
                shortageCount++;
            }
            else if (variance > 0)
            {
                statusLabel = "Thừa kiểm kê";
                surplusCount++;
            }
            else
            {
                statusLabel = "Khớp sổ sách";
                matchedCount++;
            }

            if (variance < 0)
            {
                totalShortageUnits += -variance;
            }

            totalShortageLoss += shortageLoss;

            items.Add(new StockCountDiscrepancyItem(
                BatchId: bookRow.BatchId,
                DrugCode: bookRow.DrugCode,
                DrugName: bookRow.DrugName,
                BatchNumber: bookRow.BatchNumber,
                ExpiryDate: bookRow.ExpiryDate,
                BookQuantity: bookRow.QuantityOnHand,
                ActualQuantity: input.ActualQuantity,
                VarianceQuantity: variance,
                HistoricalCostPrice: bookRow.HistoricalCostPrice,
                ShortageLossValue: shortageLoss,
                IsExpired: isExpired,
                SuggestedDisposalQuantity: suggestedDisposalQty,
                StatusLabel: statusLabel,
                Note: string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim()));
        }

        return new StockCountEvaluationResult(
            ReferenceDate: effectiveRefDate,
            TotalCountedBatches: items.Count,
            MatchedBatchCount: matchedCount,
            ShortageBatchCount: shortageCount,
            SurplusBatchCount: surplusCount,
            ExpiredBatchCount: expiredCount,
            TotalShortageUnits: totalShortageUnits,
            TotalShortageLossValue: totalShortageLoss,
            Items: items.AsReadOnly());
    }

    private void ValidateDraftLines(DisposalReceipt disposalReceipt)
    {
        foreach (var line in disposalReceipt.Items)
        {
            DrugBatch batch = _batchRepo.GetById(line.BatchId)
                ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{line.BatchId}.");

            if (batch.Status == BatchStatus.Disposed || batch.QuantityOnHand < line.DisposedQuantity)
            {
                throw new BusinessRuleException(
                    $"Lô thuốc '{batch.BatchNumber}' không đủ tồn kho ({batch.QuantityOnHand}) hoặc đã xuất hủy.");
            }
        }
    }

    public void CancelDraft(int disposalReceiptId, string? reason = null, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        DisposalReceipt doc = _disposalReceiptRepo.GetById(disposalReceiptId)
            ?? throw new ValidationDomainException($"Không tìm thấy phiếu xuất hủy #{disposalReceiptId}.");

        doc.Cancel(reason, now);
        _disposalReceiptRepo.Update(doc);
    }

    /// <summary>
    /// Duyệt phiếu xuất hủy (BR04): chỉ vai trò Admin được phép thực thi.
    /// </summary>
    public void ApproveDisposal(int disposalReceiptId, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (disposalReceiptId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu xuất hủy cần duyệt phải lớn hơn 0.");
        }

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

                batch.DisposeStock(line.DisposedQuantity, effectiveNow);
                _batchRepo.Update(batch, _uow);
                touchedDrugIds.Add(batch.DrugId);
            }

            _disposalReceiptRepo.Update(doc, _uow);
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

            IReadOnlyList<DrugBatch> sellable = _batchRepo.GetSellableBatchesByDrugId(drugId, effectiveNow);
            int remainingStock = sellable.Sum(b => b.QuantityOnHand);
            DateTime? nearestExpiry = sellable.Select(b => (DateTime?)b.ExpiryDate).Min();

            _eventBus.Publish(new StockChangedEvent(
                DrugId: drug.Id,
                DrugName: drug.DrugName,
                CurrentStockQuantity: remainingStock,
                MinimumStockLevel: drug.MinimumStockLevel,
                Reason: $"Duyệt xuất hủy {receiptCode}",
                OccurredAt: effectiveNow,
                NearestExpiryDate: nearestExpiry));
        }
    }

    public IReadOnlyList<StockAdjustmentReceipt> GetStockAdjustments(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        if (_stockAdjustmentRepo is null)
        {
            throw new InvalidOperationException("IStockAdjustmentRepository chưa được cấu hình.");
        }

        return _stockAdjustmentRepo.GetAll(fromDate, toDate, status);
    }

    /// <summary>
    /// Cân bằng kho theo số liệu kiểm kê thực tế (BFD 3.3).
    /// Cho phép Admin hoặc WarehouseManager thực hiện trong 1 ACID Transaction.
    /// </summary>
    public StockAdjustmentReceipt BalanceStockCount(
        CreateStockAdjustmentCommand command,
        DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(command);

        if (_stockAdjustmentRepo is null)
        {
            throw new InvalidOperationException("IStockAdjustmentRepository chưa được cấu hình.");
        }

        if (command.Items is null || command.Items.Count == 0)
        {
            throw new ValidationDomainException("Danh sách lô cân bằng kho không được để trống.");
        }

        int userId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        DateTime effectiveNow = now ?? DateTime.Now;
        string code = string.IsNullOrWhiteSpace(command.AdjustmentCode)
            ? $"KKDC-{effectiveNow:yyyyMMddHHmmss}"
            : command.AdjustmentCode.Trim();

        var receipt = new StockAdjustmentReceipt(
            adjustmentCode: code,
            documentDate: command.DocumentDate ?? effectiveNow,
            createdByUserId: userId,
            reason: command.Reason,
            status: DocumentStatus.Draft,
            notes: command.Notes,
            createdAt: effectiveNow);

        var seenBatchIds = new HashSet<int>();
        var touchedDrugIds = new HashSet<int>();

        _uow.BeginTransaction();
        try
        {
            foreach (StockAdjustmentLineInput item in command.Items)
            {
                if (item.BatchId <= 0)
                {
                    throw new ValidationDomainException("Mã lô thuốc cân bằng kho phải lớn hơn 0.");
                }

                if (item.ActualQuantity < 0)
                {
                    throw new ValidationDomainException($"Số lượng thực tế của lô #{item.BatchId} không được âm.");
                }

                if (!seenBatchIds.Add(item.BatchId))
                {
                    throw new ValidationDomainException($"Lô thuốc #{item.BatchId} bị trùng lặp trong phiếu cân bằng kho.");
                }

                DrugBatch batch = _batchRepo.GetById(item.BatchId, _uow)
                    ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{item.BatchId}.");

                if (item.ActualQuantity == batch.QuantityOnHand)
                {
                    throw new BusinessRuleException(
                        $"Lô thuốc '{batch.BatchNumber}' không có chênh lệch tồn kho ({batch.QuantityOnHand}), không cần cân bằng.");
                }

                receipt.AddLineItem(
                    drugId: batch.DrugId,
                    drugBatchId: batch.Id,
                    systemQuantity: batch.QuantityOnHand,
                    actualQuantity: item.ActualQuantity,
                    unitCostPrice: batch.HistoricalCostPrice,
                    now: effectiveNow);

                batch.AdjustStockQuantity(item.ActualQuantity, effectiveNow);
                _batchRepo.Update(batch, _uow);
                touchedDrugIds.Add(batch.DrugId);
            }

            receipt.Complete(effectiveNow);
            _stockAdjustmentRepo.Add(receipt, _uow);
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

            IReadOnlyList<DrugBatch> sellable = _batchRepo.GetSellableBatchesByDrugId(drugId, effectiveNow);
            int remainingStock = sellable.Sum(b => b.QuantityOnHand);
            DateTime? nearestExpiry = sellable.Select(b => (DateTime?)b.ExpiryDate).Min();

            _eventBus.Publish(new StockChangedEvent(
                DrugId: drug.Id,
                DrugName: drug.DrugName,
                CurrentStockQuantity: remainingStock,
                MinimumStockLevel: drug.MinimumStockLevel,
                Reason: $"Cân bằng kiểm kê {receipt.AdjustmentCode}",
                OccurredAt: effectiveNow,
                NearestExpiryDate: nearestExpiry));
        }

        return receipt;
    }
}
