using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.UnitTests.Inventory;

public sealed class FefoAllocatorTests
{
    private static readonly DateTime FixedSaleDate = new(2026, 12, 1);

    private static DrugBatch CreateBatch(
        int id,
        int drugId,
        string batchNumber,
        DateTime expiryDate,
        int initialQty,
        int currentStock,
        decimal unitCost,
        BatchStatus status = BatchStatus.Active)
    {
        return new DrugBatch(
            drugId: drugId,
            importReceiptId: 1,
            batchNumber: batchNumber,
            manufactureDate: new DateTime(2026, 1, 1),
            expiryDate: expiryDate,
            initialQuantity: initialQty,
            quantityOnHand: currentStock,
            historicalCostPrice: unitCost,
            status: status,
            id: id,
            createdAt: new DateTime(2026, 9, 1));
    }

    [Fact]
    public void UT04_Allocate_WhenSingleEarliestSellableBatchSuffices_ShouldSkipExpiredAndDeductEarliest()
    {
        // Arrange
        var allocator = new FefoAllocator();
        DrugBatch expiredBatch = CreateBatch(1, 1, "LOT-EXP", new DateTime(2026, 11, 20), 40, 20, 40_000m, BatchStatus.Active);
        DrugBatch laterBatch = CreateBatch(2, 1, "LOT-LATER", new DateTime(2027, 8, 15), 100, 80, 46_000m);
        DrugBatch earliestBatch = CreateBatch(3, 1, "LOT-EARLIEST", new DateTime(2026, 12, 20), 50, 30, 44_000m);
        DrugBatch otherDrugBatch = CreateBatch(4, 2, "LOT-OTHER", new DateTime(2026, 12, 10), 50, 50, 30_000m);

        // Act
        IReadOnlyList<BatchAllocationResult> result = allocator.Allocate(
            drugId: 1,
            requestedQuantity: 15,
            saleDate: FixedSaleDate,
            candidateBatches: [laterBatch, expiredBatch, otherDrugBatch, earliestBatch],
            now: FixedSaleDate);

        // Assert
        BatchAllocationResult allocated = Assert.Single(result);
        Assert.Equal(3, allocated.BatchId);
        Assert.Equal("LOT-EARLIEST", allocated.BatchNumber);
        Assert.Equal(15, allocated.AllocatedQuantity);
        Assert.Equal(44_000m, allocated.HistoricalCostPrice);

        Assert.Equal(15, earliestBatch.QuantityOnHand);
        Assert.Equal(80, laterBatch.QuantityOnHand);
        Assert.Equal(20, expiredBatch.QuantityOnHand);
        Assert.Equal(50, otherDrugBatch.QuantityOnHand);
    }

    [Fact]
    public void UT05_Allocate_WhenSplittingAcrossTwoBatchesAtExactTotalBoundary_ShouldFollowFefoAndDepleteBoth()
    {
        // Arrange
        var allocator = new FefoAllocator();
        DrugBatch firstExpiry = CreateBatch(10, 4, "LOT-FEFO-1", new DateTime(2026, 12, 22), 60, 18, 38_000m);
        DrugBatch secondExpiry = CreateBatch(11, 4, "LOT-FEFO-2", new DateTime(2027, 8, 15), 80, 22, 39_000m);

        // Act (requested == 18 + 22 == 40 exact total boundary to kill >= -> > mutation)
        IReadOnlyList<BatchAllocationResult> result = allocator.Allocate(
            drugId: 4,
            requestedQuantity: 40,
            saleDate: FixedSaleDate,
            candidateBatches: [secondExpiry, firstExpiry],
            now: FixedSaleDate);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal(10, result[0].BatchId);
        Assert.Equal(18, result[0].AllocatedQuantity);
        Assert.Equal(38_000m, result[0].HistoricalCostPrice);

        Assert.Equal(11, result[1].BatchId);
        Assert.Equal(22, result[1].AllocatedQuantity);
        Assert.Equal(39_000m, result[1].HistoricalCostPrice);

        Assert.Equal(0, firstExpiry.QuantityOnHand);
        Assert.Equal(BatchStatus.Depleted, firstExpiry.Status);
        Assert.Equal(0, secondExpiry.QuantityOnHand);
        Assert.Equal(BatchStatus.Depleted, secondExpiry.Status);
    }

    [Fact]
    public void UT05_Allocate_WhenTotalAvailableIsShortByOne_ShouldThrowInsufficientStockWithoutMutatingAnyBatch()
    {
        // Arrange
        var allocator = new FefoAllocator();
        DrugBatch batchA = CreateBatch(20, 4, "LOT-A", new DateTime(2026, 12, 22), 60, 18, 38_000m);
        DrugBatch batchB = CreateBatch(21, 4, "LOT-B", new DateTime(2027, 8, 15), 80, 22, 39_000m);

        // Act
        InsufficientStockException ex = Assert.Throws<InsufficientStockException>(() =>
            allocator.Allocate(
                drugId: 4,
                requestedQuantity: 41,
                saleDate: FixedSaleDate,
                candidateBatches: [batchA, batchB],
                now: FixedSaleDate));

        // Assert
        Assert.Equal(4, ex.DrugId);
        Assert.Equal(41, ex.RequestedQuantity);
        Assert.Equal(40, ex.AvailableQuantity);
        Assert.Equal(18, batchA.QuantityOnHand);
        Assert.Equal(22, batchB.QuantityOnHand);
        Assert.Equal(BatchStatus.Active, batchA.Status);
        Assert.Equal(BatchStatus.Active, batchB.Status);
    }
}
