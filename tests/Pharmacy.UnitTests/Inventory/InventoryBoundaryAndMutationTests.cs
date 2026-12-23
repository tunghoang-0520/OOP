using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.UnitTests.Inventory;

public sealed class InventoryBoundaryAndMutationTests
{
    private static readonly DateTime FixedMfgDate = new(2026, 1, 1);
    private static readonly DateTime FixedSaleDate = new(2026, 12, 1);

    private static DrugBatch CreateBatch(
        int id,
        int drugId = 1,
        string batchNumber = "LOT-BVA",
        DateTime? manufactureDate = null,
        DateTime? expiryDate = null,
        int initialQuantity = 100,
        int quantityOnHand = 50,
        decimal historicalCostPrice = 10_000m,
        BatchStatus status = BatchStatus.Active,
        DateTime? createdAt = null)
    {
        return new DrugBatch(
            drugId: drugId,
            importReceiptId: 1,
            batchNumber: batchNumber,
            manufactureDate: manufactureDate ?? FixedMfgDate,
            expiryDate: expiryDate ?? new DateTime(2027, 6, 30),
            initialQuantity: initialQuantity,
            quantityOnHand: quantityOnHand,
            historicalCostPrice: historicalCostPrice,
            status: status,
            id: id,
            createdAt: createdAt ?? new DateTime(2026, 9, 1));
    }

    [Fact]
    public void FefoAllocator_ThreeBatchSequentialSplit_ShouldPreserveCostOrderAndStatuses()
    {
        // Arrange
        var allocator = new FefoAllocator();
        DrugBatch b1 = CreateBatch(1, batchNumber: "LOT-01", expiryDate: new DateTime(2026, 12, 15), initialQuantity: 20, quantityOnHand: 10, historicalCostPrice: 12_000m);
        DrugBatch b2 = CreateBatch(2, batchNumber: "LOT-02", expiryDate: new DateTime(2027, 1, 10), initialQuantity: 30, quantityOnHand: 15, historicalCostPrice: 14_000m);
        DrugBatch b3 = CreateBatch(3, batchNumber: "LOT-03", expiryDate: new DateTime(2027, 5, 20), initialQuantity: 40, quantityOnHand: 25, historicalCostPrice: 16_000m);

        // Act
        IReadOnlyList<BatchAllocationResult> allocations = allocator.Allocate(
            drugId: 1,
            requestedQuantity: 30,
            saleDate: FixedSaleDate,
            candidateBatches: [b3, b1, b2],
            now: FixedSaleDate);

        // Assert
        Assert.Equal(3, allocations.Count);
        Assert.Equal(("LOT-01", 10, 12_000m), (allocations[0].BatchNumber, allocations[0].AllocatedQuantity, allocations[0].HistoricalCostPrice));
        Assert.Equal(("LOT-02", 15, 14_000m), (allocations[1].BatchNumber, allocations[1].AllocatedQuantity, allocations[1].HistoricalCostPrice));
        Assert.Equal(("LOT-03", 5, 16_000m), (allocations[2].BatchNumber, allocations[2].AllocatedQuantity, allocations[2].HistoricalCostPrice));

        Assert.Equal((0, BatchStatus.Depleted), (b1.QuantityOnHand, b1.Status));
        Assert.Equal((0, BatchStatus.Depleted), (b2.QuantityOnHand, b2.Status));
        Assert.Equal((20, BatchStatus.Active), (b3.QuantityOnHand, b3.Status));
    }

    [Fact]
    public void FefoAllocator_ExpiryBoundary_ShouldSkipSameDayExpiryAndPickNextDay()
    {
        // Arrange
        var allocator = new FefoAllocator();
        DrugBatch expiresToday = CreateBatch(1, batchNumber: "LOT-TODAY", expiryDate: FixedSaleDate, quantityOnHand: 20);
        DrugBatch expiresTomorrow = CreateBatch(2, batchNumber: "LOT-TOMORROW", expiryDate: FixedSaleDate.AddDays(1), quantityOnHand: 20);

        // Act
        IReadOnlyList<BatchAllocationResult> result = allocator.Allocate(
            drugId: 1,
            requestedQuantity: 5,
            saleDate: FixedSaleDate,
            candidateBatches: [expiresToday, expiresTomorrow],
            now: FixedSaleDate);

        // Assert
        BatchAllocationResult single = Assert.Single(result);
        Assert.Equal(2, single.BatchId);
        Assert.Equal("LOT-TOMORROW", single.BatchNumber);
        Assert.Equal(20, expiresToday.QuantityOnHand);
        Assert.Equal(15, expiresTomorrow.QuantityOnHand);
    }

    [Fact]
    public void FefoAllocator_SameExpiryDate_ShouldBreakTieByBatchIdAscending()
    {
        // Arrange
        var allocator = new FefoAllocator();
        DateTime sameExpiry = new(2027, 4, 1);
        DrugBatch higherId = CreateBatch(25, batchNumber: "LOT-25", expiryDate: sameExpiry, quantityOnHand: 15);
        DrugBatch lowerId = CreateBatch(12, batchNumber: "LOT-12", expiryDate: sameExpiry, quantityOnHand: 15);

        // Act
        IReadOnlyList<BatchAllocationResult> result = allocator.Allocate(
            drugId: 1,
            requestedQuantity: 10,
            saleDate: FixedSaleDate,
            candidateBatches: [higherId, lowerId],
            now: FixedSaleDate);

        // Assert
        BatchAllocationResult single = Assert.Single(result);
        Assert.Equal(12, single.BatchId);
        Assert.Equal(5, lowerId.QuantityOnHand);
        Assert.Equal(15, higherId.QuantityOnHand);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void FefoAllocator_NonPositiveQuantity_ShouldThrowValidationWithoutMutation(int invalidQty)
    {
        // Arrange
        var allocator = new FefoAllocator();
        DrugBatch batch = CreateBatch(1, quantityOnHand: 30);

        // Act & Assert
        Assert.Throws<ValidationDomainException>(() =>
            allocator.Allocate(1, invalidQty, FixedSaleDate, [batch], FixedSaleDate));
        Assert.Equal(30, batch.QuantityOnHand);
    }

    [Fact]
    public void FefoAllocator_NonSellableStatuses_ShouldBeExcludedEvenWithFutureExpiry()
    {
        // Arrange
        var allocator = new FefoAllocator();
        DateTime futureExpiry = new(2028, 12, 31);
        DrugBatch expiredFlag = CreateBatch(1, expiryDate: futureExpiry, quantityOnHand: 30, status: BatchStatus.Expired);
        DrugBatch disposedFlag = CreateBatch(2, expiryDate: futureExpiry, quantityOnHand: 30, status: BatchStatus.Disposed);
        DrugBatch depletedFlag = CreateBatch(3, expiryDate: futureExpiry, quantityOnHand: 0, status: BatchStatus.Depleted);
        DrugBatch activeBatch = CreateBatch(4, batchNumber: "LOT-OK", expiryDate: futureExpiry, quantityOnHand: 10, status: BatchStatus.Active);

        // Act
        IReadOnlyList<BatchAllocationResult> result = allocator.Allocate(
            drugId: 1,
            requestedQuantity: 10,
            saleDate: FixedSaleDate,
            candidateBatches: [expiredFlag, disposedFlag, depletedFlag, activeBatch],
            now: FixedSaleDate);

        // Assert
        BatchAllocationResult allocated = Assert.Single(result);
        Assert.Equal(4, allocated.BatchId);
        Assert.Equal(BatchStatus.Depleted, activeBatch.Status);
    }

    [Fact]
    public void FefoAllocator_FifoStrategy_ShouldAllocateByCreatedAtThenId()
    {
        // Arrange
        var allocator = new FefoAllocator();
        DrugBatch olderImportLaterExpiry = CreateBatch(1, batchNumber: "LOT-OLD-IMP", expiryDate: new DateTime(2028, 1, 1), quantityOnHand: 10, createdAt: new DateTime(2026, 8, 1));
        DrugBatch newerImportEarlierExpiry = CreateBatch(2, batchNumber: "LOT-NEW-IMP", expiryDate: new DateTime(2027, 1, 1), quantityOnHand: 10, createdAt: new DateTime(2026, 10, 1));

        // Act
        IReadOnlyList<BatchAllocationResult> result = allocator.Allocate(
            drugId: 1,
            requestedQuantity: 8,
            saleDate: FixedSaleDate,
            candidateBatches: [newerImportEarlierExpiry, olderImportLaterExpiry],
            now: FixedSaleDate,
            stockOutStrategy: "FIFO");

        // Assert
        BatchAllocationResult allocated = Assert.Single(result);
        Assert.Equal("LOT-OLD-IMP", allocated.BatchNumber);
        Assert.Equal(2, olderImportLaterExpiry.QuantityOnHand);
        Assert.Equal(10, newerImportEarlierExpiry.QuantityOnHand);
    }

    [Fact]
    public void FefoAllocator_NearExpiryLockDays_ShouldThrowBusinessRuleWhenOnlyLockedBatchesCanFulfill()
    {
        // Arrange
        var allocator = new FefoAllocator();
        DrugBatch lockedNearBatch = CreateBatch(1, expiryDate: FixedSaleDate.AddDays(15), quantityOnHand: 20);
        DrugBatch unlockedBatch = CreateBatch(2, expiryDate: FixedSaleDate.AddDays(60), quantityOnHand: 5);

        // Act & Assert (total before lock = 25 >= 20, unlocked = 5 < 20)
        Assert.Throws<BusinessRuleException>(() =>
            allocator.Allocate(
                drugId: 1,
                requestedQuantity: 20,
                saleDate: FixedSaleDate,
                candidateBatches: [lockedNearBatch, unlockedBatch],
                now: FixedSaleDate,
                nearExpiryLockDays: 30));
        Assert.Equal(20, lockedNearBatch.QuantityOnHand);
        Assert.Equal(5, unlockedBatch.QuantityOnHand);
    }

    [Fact]
    public void DrugBatch_ConstructorInvariants_ShouldRejectInvalidValues()
    {
        // Act & Assert
        Assert.Throws<ValidationDomainException>(() => CreateBatch(1, drugId: 0));
        Assert.Throws<ValidationDomainException>(() => CreateBatch(1, batchNumber: "   "));
        Assert.Throws<ValidationDomainException>(() => CreateBatch(1, manufactureDate: FixedSaleDate, expiryDate: FixedSaleDate));
        Assert.Throws<ValidationDomainException>(() => CreateBatch(1, initialQuantity: 0, quantityOnHand: 0));
        Assert.Throws<ValidationDomainException>(() => CreateBatch(1, initialQuantity: 10, quantityOnHand: -1));
        Assert.Throws<ValidationDomainException>(() => CreateBatch(1, initialQuantity: 10, quantityOnHand: 11));
        Assert.Throws<ValidationDomainException>(() => CreateBatch(1, historicalCostPrice: 0m));
    }

    [Fact]
    public void DrugBatch_DeductStock_OneDayBeforeExpiry_ShouldSucceed()
    {
        // Arrange (kills <= vs < mutation on ExpiryDate)
        DrugBatch batch = CreateBatch(1, expiryDate: FixedSaleDate.AddDays(1), initialQuantity: 10, quantityOnHand: 10);

        // Act
        batch.DeductStock(4, FixedSaleDate, FixedSaleDate);

        // Assert
        Assert.Equal(6, batch.QuantityOnHand);
        Assert.Equal(BatchStatus.Active, batch.Status);
    }

    [Fact]
    public void DrugBatch_DisposeStock_PartialFullAndOverLimit_ShouldFollowBr04()
    {
        // Arrange
        DrugBatch batch = CreateBatch(1, initialQuantity: 30, quantityOnHand: 20);

        // Act — partial dispose leaves batch active
        batch.DisposeStock(8, FixedSaleDate);
        Assert.Equal(12, batch.QuantityOnHand);
        Assert.Equal(BatchStatus.Active, batch.Status);

        // Act & Assert — over-dispose throws without mutation
        Assert.Throws<InsufficientStockException>(() => batch.DisposeStock(13, FixedSaleDate));
        Assert.Equal(12, batch.QuantityOnHand);

        // Act — exact remaining dispose transitions to Disposed
        batch.DisposeStock(12, FixedSaleDate);
        Assert.Equal(0, batch.QuantityOnHand);
        Assert.Equal(BatchStatus.Disposed, batch.Status);

        // Act & Assert — disposing an already Disposed batch throws InvalidStateTransitionException
        Assert.Throws<InvalidStateTransitionException>(() => batch.DisposeStock(1, FixedSaleDate));
    }

    [Fact]
    public void DrugBatch_MarkExpired_ShouldRespectExactReferenceDateBoundary()
    {
        // Arrange
        DrugBatch notYetExpired = CreateBatch(1, expiryDate: FixedSaleDate.AddDays(1), quantityOnHand: 10);
        DrugBatch expiresOnRefDate = CreateBatch(2, expiryDate: FixedSaleDate, quantityOnHand: 10);
        DrugBatch disposedBatch = CreateBatch(3, expiryDate: FixedSaleDate.AddDays(-1), quantityOnHand: 0, status: BatchStatus.Disposed);

        // Act & Assert
        Assert.Throws<BusinessRuleException>(() => notYetExpired.MarkExpired(FixedSaleDate, FixedSaleDate));
        Assert.Equal(BatchStatus.Active, notYetExpired.Status);

        expiresOnRefDate.MarkExpired(FixedSaleDate, FixedSaleDate);
        Assert.Equal(BatchStatus.Expired, expiresOnRefDate.Status);

        Assert.Throws<InvalidStateTransitionException>(() => disposedBatch.MarkExpired(FixedSaleDate, FixedSaleDate));
    }

    [Fact]
    public void DrugBatch_IsNearExpiryAt_ExactWarningDaysBoundaries()
    {
        // Arrange
        DrugBatch atUpperBoundary = CreateBatch(1, expiryDate: FixedSaleDate.AddDays(30), quantityOnHand: 5);
        DrugBatch beyondBoundary = CreateBatch(2, expiryDate: FixedSaleDate.AddDays(31), quantityOnHand: 5);
        DrugBatch alreadyExpired = CreateBatch(3, expiryDate: FixedSaleDate, quantityOnHand: 5);

        // Assert
        Assert.True(atUpperBoundary.IsNearExpiryAt(FixedSaleDate, warningDays: 30));
        Assert.False(beyondBoundary.IsNearExpiryAt(FixedSaleDate, warningDays: 30));
        Assert.False(alreadyExpired.IsNearExpiryAt(FixedSaleDate, warningDays: 30));
        Assert.Throws<ValidationDomainException>(() => atUpperBoundary.IsNearExpiryAt(FixedSaleDate, warningDays: 0));
    }

    [Fact]
    public void DrugBatch_AdjustStockQuantity_ShouldPreserveExpiredAndRejectDisposed()
    {
        // Arrange
        DrugBatch active = CreateBatch(1, initialQuantity: 50, quantityOnHand: 20, status: BatchStatus.Active);
        DrugBatch expired = CreateBatch(2, expiryDate: FixedSaleDate.AddDays(-5), initialQuantity: 50, quantityOnHand: 20, status: BatchStatus.Expired);
        DrugBatch disposed = CreateBatch(3, initialQuantity: 50, quantityOnHand: 0, status: BatchStatus.Disposed);

        // Act
        active.AdjustStockQuantity(0, FixedSaleDate);
        expired.AdjustStockQuantity(12, FixedSaleDate);

        // Assert
        Assert.Equal((0, BatchStatus.Depleted), (active.QuantityOnHand, active.Status));
        Assert.Equal((12, BatchStatus.Expired), (expired.QuantityOnHand, expired.Status));
        Assert.Throws<ValidationDomainException>(() => active.AdjustStockQuantity(-1, FixedSaleDate));
        Assert.Throws<InvalidStateTransitionException>(() => disposed.AdjustStockQuantity(5, FixedSaleDate));
    }

    [Fact]
    public void Supplier_ConstructorAndUpdateProfile_ShouldValidateDebtAndPaymentTerms()
    {
        // Act & Assert
        Assert.Throws<ValidationDomainException>(() => new Supplier("", "DHG Pharma"));
        Assert.Throws<ValidationDomainException>(() => new Supplier("NCC01", "   "));
        Assert.Throws<ValidationDomainException>(() => new Supplier("NCC01", "DHG", currentDebt: -1m));
        Assert.Throws<ValidationDomainException>(() => new Supplier("NCC01", "DHG", paymentTermDays: -5));

        var supplier = new Supplier("NCC01", "DHG Pharma", taxCode: "1800156801", paymentTermDays: 30);
        Assert.Throws<ValidationDomainException>(() =>
            supplier.UpdateProfile("DHG Pharma", "1800156801", "0901234567", null, null, paymentTermDays: -1));

        supplier.UpdateProfile("DHG Updated", " 1800156802 ", "0909999999", "a@dhg.vn", "Can Tho", "Mr. A", 45, FixedSaleDate);
        Assert.Equal("DHG Updated", supplier.SupplierName);
        Assert.Equal("1800156802", supplier.TaxCode);
        Assert.Equal("Mr. A", supplier.ContactPerson);
        Assert.Equal(45, supplier.PaymentTermDays);
    }

    [Fact]
    public void Supplier_DebtIncreaseAndDecreaseBoundaries_ShouldEnforceBr02()
    {
        // Arrange
        var supplier = new Supplier("NCC01", "Traphaco", currentDebt: 500_000m, id: 2);

        // Act & Assert — non-positive values rejected
        Assert.Throws<ValidationDomainException>(() => supplier.IncreaseDebt(0m));
        Assert.Throws<ValidationDomainException>(() => supplier.DecreaseDebt(-100m));

        // Act — increase then verify exact upper boundary rejection
        supplier.IncreaseDebt(250_000m, FixedSaleDate);
        Assert.Equal(750_000m, supplier.CurrentDebt);

        Assert.Throws<BusinessRuleException>(() => supplier.DecreaseDebt(750_000.01m, FixedSaleDate));
        Assert.Equal(750_000m, supplier.CurrentDebt);

        // Act — decrease exact balance leaves zero debt
        supplier.DecreaseDebt(750_000m, FixedSaleDate);
        Assert.Equal(0m, supplier.CurrentDebt);
    }
}
