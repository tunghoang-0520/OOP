using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Services;

/// <summary>
/// Thuật toán phân bổ xuất kho FEFO (First-Expired-First-Out) cho lô thuốc (BR03).
/// </summary>
public sealed class FefoAllocator
{
    public IReadOnlyList<BatchAllocationResult> Allocate(
        int thuocId,
        int requestedQuantity,
        DateTime saleDate,
        IEnumerable<LoThuoc> candidateBatches,
        DateTime? now = null)
    {
        if (thuocId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc phân bổ FEFO phải lớn hơn 0.");
        }

        if (requestedQuantity <= 0)
        {
            throw new ValidationDomainException("Số lượng yêu cầu phân bổ FEFO phải lớn hơn 0.");
        }

        ArgumentNullException.ThrowIfNull(candidateBatches);

        var eligibleBatches = candidateBatches
            .Where(b => b.ThuocId == thuocId && b.IsSellableAt(saleDate))
            .OrderBy(b => b.HanSuDung.Date)
            .ThenBy(b => b.Id)
            .ToList();

        int totalAvailable = eligibleBatches.Sum(b => b.SoLuongTon);
        bool hasEnoughStock = totalAvailable >= requestedQuantity;
        if (!hasEnoughStock)
        {
            throw new InsufficientStockException(thuocId, requestedQuantity, totalAvailable);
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

            int take = Math.Min(remaining, batch.SoLuongTon);
            batch.DeductStock(take, saleDate, effectiveNow);

            allocations.Add(new BatchAllocationResult(
                LoThuocId: batch.Id,
                ThuocId: batch.ThuocId,
                SoLo: batch.SoLo,
                HanSuDung: batch.HanSuDung,
                SoLuongXuat: take,
                GiaNhapLichSu: batch.GiaNhapLichSu));

            remaining -= take;
        }

        return allocations.AsReadOnly();
    }
}
