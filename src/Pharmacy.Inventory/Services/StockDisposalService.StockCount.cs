using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

public sealed partial class StockDisposalService
{
    public StockCountEvaluationResult EvaluateStockCount(
        IReadOnlyList<StockCountLineInput> countInputs,
        DateTime? referenceDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(countInputs);

        if (countInputs.Count == 0) throw new ValidationDomainException("Danh sách lô kiểm kê không được để trống.");

        DateTime effectiveRefDate = (referenceDate ?? DateTime.Today).Date;
        Dictionary<int, StockBatchReportRow> bookById = GetDisposableBatches().ToDictionary(b => b.BatchId);
        var seenBatchIds = new HashSet<int>();
        var items = new List<StockCountDiscrepancyItem>(countInputs.Count);

        int matchedCount = 0, shortageCount = 0, surplusCount = 0, expiredCount = 0, totalShortageUnits = 0;
        decimal totalShortageLoss = 0m;

        foreach (StockCountLineInput input in countInputs)
        {
            if (input.BatchId <= 0) throw new ValidationDomainException("Mã lô kiểm kê phải lớn hơn 0.");
            if (input.ActualQuantity < 0) throw new ValidationDomainException($"Tồn thực tế của lô #{input.BatchId} không được âm.");
            if (!seenBatchIds.Add(input.BatchId)) throw new ValidationDomainException($"Lô thuốc #{input.BatchId} bị trùng lặp trong bảng kiểm kê.");

            if (!bookById.TryGetValue(input.BatchId, out StockBatchReportRow? bookRow))
            {
                throw new BusinessRuleException($"Không tìm thấy lô thuốc khả dụng #{input.BatchId} để kiểm kê.");
            }

            int variance = input.ActualQuantity - bookRow.QuantityOnHand;
            bool isExpired = bookRow.ExpiryDate.Date <= effectiveRefDate;
            int suggestedDisposalQty = isExpired ? bookRow.QuantityOnHand : (variance < 0 ? -variance : 0);
            decimal shortageLoss = suggestedDisposalQty * bookRow.HistoricalCostPrice;

            string statusLabel;
            if (isExpired) { statusLabel = "Hết hạn (cần hủy)"; expiredCount++; }
            else if (variance < 0) { statusLabel = "Thiếu hụt / hỏng"; shortageCount++; }
            else if (variance > 0) { statusLabel = "Thừa kiểm kê"; surplusCount++; }
            else { statusLabel = "Khớp sổ sách"; matchedCount++; }

            if (variance < 0) totalShortageUnits += -variance;
            totalShortageLoss += shortageLoss;

            items.Add(new StockCountDiscrepancyItem(
                bookRow.BatchId, bookRow.DrugCode, bookRow.DrugName, bookRow.BatchNumber, bookRow.ExpiryDate,
                bookRow.QuantityOnHand, input.ActualQuantity, variance, bookRow.HistoricalCostPrice,
                shortageLoss, isExpired, suggestedDisposalQty, statusLabel,
                string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim()));
        }

        return new StockCountEvaluationResult(
            effectiveRefDate, items.Count, matchedCount, shortageCount, surplusCount, expiredCount,
            totalShortageUnits, totalShortageLoss, items.AsReadOnly());
    }

    public IReadOnlyList<StockAdjustmentReceipt> GetStockAdjustments(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        if (_stockAdjustmentRepo is null) throw new InvalidOperationException("IStockAdjustmentRepository chưa được cấu hình.");
        return _stockAdjustmentRepo.GetAll(fromDate, toDate, status);
    }

    public StockAdjustmentReceipt BalanceStockCount(CreateStockAdjustmentCommand command, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(command);

        if (_stockAdjustmentRepo is null) throw new InvalidOperationException("IStockAdjustmentRepository chưa được cấu hình.");
        if (command.Items is null || command.Items.Count == 0) throw new ValidationDomainException("Danh sách lô cân bằng kho không được để trống.");

        int userId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        DateTime effectiveNow = now ?? DateTime.Now;
        string code = string.IsNullOrWhiteSpace(command.AdjustmentCode) ? $"KKDC-{effectiveNow:yyyyMMddHHmmss}" : command.AdjustmentCode.Trim();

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
                if (item.BatchId <= 0) throw new ValidationDomainException("Mã lô thuốc cân bằng kho phải lớn hơn 0.");
                if (item.ActualQuantity < 0) throw new ValidationDomainException($"Số lượng thực tế của lô #{item.BatchId} không được âm.");
                if (!seenBatchIds.Add(item.BatchId)) throw new ValidationDomainException($"Lô thuốc #{item.BatchId} bị trùng lặp trong phiếu cân bằng kho.");

                DrugBatch batch = _batchRepo.GetById(item.BatchId, _uow)
                    ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{item.BatchId}.");

                if (item.ActualQuantity == batch.QuantityOnHand)
                {
                    throw new BusinessRuleException($"Lô thuốc '{batch.BatchNumber}' không có chênh lệch tồn kho ({batch.QuantityOnHand}), không cần cân bằng.");
                }

                receipt.AddLineItem(batch.DrugId, batch.Id, batch.QuantityOnHand, item.ActualQuantity, batch.HistoricalCostPrice, effectiveNow);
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

        PublishStockChangedEvents(touchedDrugIds, $"Cân bằng kiểm kê {receipt.AdjustmentCode}", effectiveNow);
        return receipt;
    }
}
