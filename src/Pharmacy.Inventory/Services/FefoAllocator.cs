using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Services;

/// <summary>
/// Thuật toán phân bổ xuất kho FEFO (First-Expired-First-Out) hoặc FIFO (First-In-First-Out) cho lô thuốc (BR03),
/// hỗ trợ khóa xuất bán lô cận hạn theo cấu hình kho.
/// </summary>
public sealed class FefoAllocator
{
    public IReadOnlyList<BatchAllocationResult> Allocate(
        int drugId,
        int requestedQuantity,
        DateTime saleDate,
        IEnumerable<DrugBatch> candidateBatches,
        DateTime? now = null,
        string stockOutStrategy = "FEFO",
        int nearExpiryLockDays = 0)
    {
        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc phân bổ FEFO phải lớn hơn 0.");
        }

        if (requestedQuantity <= 0)
        {
            throw new ValidationDomainException("Số lượng yêu cầu phân bổ FEFO phải lớn hơn 0.");
        }

        ArgumentNullException.ThrowIfNull(candidateBatches);

        List<DrugBatch> sellableBatches = candidateBatches
            .Where(b => b.DrugId == drugId && b.IsSellableAt(saleDate))
            .ToList();

        int totalBeforeLock = sellableBatches.Sum(b => b.QuantityOnHand);

        IEnumerable<DrugBatch> unlockedBatches = nearExpiryLockDays > 0
            ? sellableBatches.Where(b => (b.ExpiryDate.Date - saleDate.Date).Days > nearExpiryLockDays)
            : sellableBatches;

        bool useFifo = string.Equals(stockOutStrategy?.Trim(), "FIFO", StringComparison.OrdinalIgnoreCase);
        var eligibleBatches = (useFifo
            ? unlockedBatches
                .OrderBy(b => b.CreatedAt)
                .ThenBy(b => b.ImportReceiptId)
                .ThenBy(b => b.Id)
            : unlockedBatches
                .OrderBy(b => b.ExpiryDate.Date)
                .ThenBy(b => b.Id))
            .ToList();

        int totalAvailable = eligibleBatches.Sum(b => b.QuantityOnHand);
        if (totalAvailable < requestedQuantity)
        {
            if (nearExpiryLockDays > 0 && totalBeforeLock >= requestedQuantity)
            {
                throw new BusinessRuleException(
                    $"Thuốc #{drugId} chỉ còn lô cận hạn trong vòng {nearExpiryLockDays} ngày nên đã bị khóa xuất bán theo cấu hình kho.");
            }

            throw new InsufficientStockException(drugId, requestedQuantity, totalAvailable);
        }

        var effectiveNow = now ?? saleDate;
        var allocations = new List<BatchAllocationResult>();
        int remaining = requestedQuantity;

        foreach (var batch in eligibleBatches)
        {
            if (remaining == 0)
            {
                break;
            }

            int take = Math.Min(remaining, batch.QuantityOnHand);
            batch.DeductStock(take, saleDate, effectiveNow);

            allocations.Add(new BatchAllocationResult(
                BatchId: batch.Id,
                DrugId: batch.DrugId,
                BatchNumber: batch.BatchNumber,
                ExpiryDate: batch.ExpiryDate,
                AllocatedQuantity: take,
                HistoricalCostPrice: batch.HistoricalCostPrice));

            remaining -= take;
        }

        return allocations.AsReadOnly();
    }
}
