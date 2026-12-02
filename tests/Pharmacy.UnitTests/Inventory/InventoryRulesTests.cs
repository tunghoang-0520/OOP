using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.UnitTests.Inventory;

public sealed class InventoryRulesTests
{
    [Fact]
    public void FefoAllocator_UsesFifoOrder_WhenStrategyIsFifo()
    {
        var allocator = new FefoAllocator();
        var saleDate = new DateTime(2026, 6, 1);

        // Batch 1: created earlier (Jan), expires later (2028)
        var olderImportLongerExpiry = new DrugBatch(
            drugId: 10,
            importReceiptId: 1,
            batchNumber: "LOT-OLD-IMPORT",
            manufactureDate: new DateTime(2025, 1, 1),
            expiryDate: new DateTime(2028, 1, 1),
            initialQuantity: 50,
            quantityOnHand: 50,
            historicalCostPrice: 1000m,
            id: 1,
            createdAt: new DateTime(2026, 1, 10));

        // Batch 2: created later (Mar), expires sooner (2027)
        var newerImportShorterExpiry = new DrugBatch(
            drugId: 10,
            importReceiptId: 2,
            batchNumber: "LOT-NEW-IMPORT",
            manufactureDate: new DateTime(2025, 6, 1),
            expiryDate: new DateTime(2027, 1, 1),
            initialQuantity: 50,
            quantityOnHand: 50,
            historicalCostPrice: 1000m,
            id: 2,
            createdAt: new DateTime(2026, 3, 10));

        var fefo = allocator.Allocate(
            10, 10, saleDate,
            [new DrugBatch(10, 1, "LOT-OLD-IMPORT", new DateTime(2025, 1, 1), new DateTime(2028, 1, 1), 50, 50, 1000m, id: 1, createdAt: new DateTime(2026, 1, 10)),
             new DrugBatch(10, 2, "LOT-NEW-IMPORT", new DateTime(2025, 6, 1), new DateTime(2027, 1, 1), 50, 50, 1000m, id: 2, createdAt: new DateTime(2026, 3, 10))],
            stockOutStrategy: "FEFO");
        Assert.Equal("LOT-NEW-IMPORT", fefo[0].BatchNumber);

        var fifo = allocator.Allocate(
            10, 10, saleDate,
            [olderImportLongerExpiry, newerImportShorterExpiry],
            stockOutStrategy: "FIFO");
        Assert.Equal("LOT-OLD-IMPORT", fifo[0].BatchNumber);
    }

    [Fact]
    public void FefoAllocator_BlocksNearExpiryLockedBatches_WhenOnlyLockedStockAvailable()
    {
        var allocator = new FefoAllocator();
        var saleDate = new DateTime(2026, 6, 1);

        var lockedBatch = new DrugBatch(
            drugId: 5,
            importReceiptId: 1,
            batchNumber: "LOT-LOCKED",
            manufactureDate: new DateTime(2025, 1, 1),
            expiryDate: saleDate.AddDays(15), // within 30-day lock window
            initialQuantity: 20,
            quantityOnHand: 20,
            historicalCostPrice: 1000m,
            id: 1);

        Assert.Throws<BusinessRuleException>(() =>
            allocator.Allocate(5, 5, saleDate, [lockedBatch], nearExpiryLockDays: 30));
    }

    [Theory]
    [InlineData(1.2, "ROUND_UP", 2)]
    [InlineData(1.2, "ROUND_NEAREST", 1)]
    [InlineData(1.5, "ROUND_NEAREST", 2)]
    [InlineData(2.0, "NONE", 2)]
    public void DoseRoundingHelper_RoundsAccordingToMode(decimal raw, string mode, int expected)
    {
        Assert.Equal(expected, DoseRoundingHelper.RoundBaseQuantity(raw, mode));
    }

    [Fact]
    public void DoseRoundingHelper_ThrowsWhenNoneAndFractional()
    {
        Assert.Throws<ValidationDomainException>(() =>
            DoseRoundingHelper.RoundBaseQuantity(1.5m, "NONE"));
    }
}
