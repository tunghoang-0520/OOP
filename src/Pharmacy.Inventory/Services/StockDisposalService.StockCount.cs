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
}
