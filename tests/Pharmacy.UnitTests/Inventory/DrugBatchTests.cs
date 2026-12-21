using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.UnitTests.Inventory;

public sealed class DrugBatchTests
{
    private static readonly DateTime FixedImportDate = new(2026, 9, 10);
    private static readonly DateTime FixedSaleDate = new(2026, 12, 1);

    private static DrugBatch CreateBatch(
        int id = 1,
        int drugId = 1,
        string batchNumber = "LOT-TEST-01",
        DateTime? expiryDate = null,
        int initialQty = 50,
        int currentStock = 20,
        decimal unitCost = 45_000m,
        BatchStatus status = BatchStatus.Active)
    {
        return new DrugBatch(
            drugId: drugId,
            importReceiptId: 1,
            batchNumber: batchNumber,
            manufactureDate: FixedImportDate.AddMonths(-6),
            expiryDate: expiryDate ?? new DateTime(2027, 6, 30),
            initialQuantity: initialQty,
            quantityOnHand: currentStock,
            historicalCostPrice: unitCost,
            status: status,
            id: id,
            createdAt: FixedImportDate);
    }

    [Fact]
    public void UT01_DeductStock_WhenQuantityEqualsStock_ShouldDepleteBatchToZero()
    {
        // Arrange
        DrugBatch batch = CreateBatch(initialQty: 50, currentStock: 20);

        // Act
        batch.DeductStock(quantity: 20, saleDate: FixedSaleDate, now: FixedSaleDate);

        // Assert
        Assert.Equal(0, batch.QuantityOnHand);
        Assert.Equal(BatchStatus.Depleted, batch.Status);
        Assert.Equal(FixedSaleDate, batch.UpdatedAt);
    }

    [Fact]
    public void UT01_DeductStock_WhenQuantityExceedsStockByOne_ShouldThrowInsufficientStockException()
    {
        // Arrange
        DrugBatch batch = CreateBatch(drugId: 3, initialQty: 50, currentStock: 20);

        // Act
        InsufficientStockException ex = Assert.Throws<InsufficientStockException>(() =>
            batch.DeductStock(quantity: 21, saleDate: FixedSaleDate, now: FixedSaleDate));

        // Assert
        Assert.Equal(3, ex.DrugId);
        Assert.Equal(21, ex.RequestedQuantity);
        Assert.Equal(20, ex.AvailableQuantity);
        Assert.Equal(20, batch.QuantityOnHand);
        Assert.Equal(BatchStatus.Active, batch.Status);
    }

    [Theory]
    [InlineData("2026-12-01")]
    [InlineData("2026-11-30")]
    public void UT02_DeductStock_WhenBatchExpiredOnOrBeforeSaleDate_ShouldThrowBusinessRuleExceptionAndMarkExpired(string expiryIso)
    {
        // Arrange
        DateTime expiryDate = DateTime.ParseExact(expiryIso, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        DrugBatch batch = CreateBatch(expiryDate: expiryDate, initialQty: 40, currentStock: 15, status: BatchStatus.Active);

        // Act
        BusinessRuleException ex = Assert.Throws<BusinessRuleException>(() =>
            batch.DeductStock(quantity: 5, saleDate: FixedSaleDate, now: FixedSaleDate));

        // Assert
        Assert.Contains("BR03", ex.Message);
        Assert.Equal(BatchStatus.Expired, batch.Status);
        Assert.Equal(15, batch.QuantityOnHand);
    }

    [Theory]
    [InlineData(BatchStatus.Expired, 10)]
    [InlineData(BatchStatus.Disposed, 0)]
    public void UT02_DeductStock_WhenBatchIsDisposedOrExpired_ShouldThrowInvalidStateTransitionException(
        BatchStatus status,
        int currentStock)
    {
        // Arrange
        DrugBatch batch = CreateBatch(initialQty: 40, currentStock: currentStock, status: status);

        // Act & Assert
        Assert.Throws<InvalidStateTransitionException>(() =>
            batch.DeductStock(quantity: 1, saleDate: FixedSaleDate, now: FixedSaleDate));
    }

    [Fact]
    public void UT03_RestoreStock_WhenValidOnDepletedBatch_ShouldRestoreAndReactivate()
    {
        // Arrange
        DrugBatch batch = CreateBatch(initialQty: 30, currentStock: 0, status: BatchStatus.Depleted);
        DateTime restoreTime = FixedSaleDate.AddHours(2);

        // Act
        batch.RestoreStock(quantity: 12, now: restoreTime);

        // Assert
        Assert.Equal(12, batch.QuantityOnHand);
        Assert.Equal(BatchStatus.Active, batch.Status);
        Assert.Equal(restoreTime, batch.UpdatedAt);
    }

    [Fact]
    public void UT03_RestoreStock_WhenExceedingInitialQuantity_ShouldThrowBusinessRuleException()
    {
        // Arrange
        DrugBatch batch = CreateBatch(initialQty: 30, currentStock: 20, status: BatchStatus.Active);

        // Act
        BusinessRuleException ex = Assert.Throws<BusinessRuleException>(() =>
            batch.RestoreStock(quantity: 11, now: FixedSaleDate));

        // Assert
        Assert.Contains("BR05", ex.Message);
        Assert.Equal(20, batch.QuantityOnHand);
    }

    [Fact]
    public void UT03_RestoreStock_WhenBatchIsDisposed_ShouldThrowInvalidStateTransitionException()
    {
        // Arrange
        DrugBatch batch = CreateBatch(initialQty: 30, currentStock: 0, status: BatchStatus.Disposed);

        // Act & Assert
        Assert.Throws<InvalidStateTransitionException>(() =>
            batch.RestoreStock(quantity: 5, now: FixedSaleDate));
    }

    [Fact]
    public void ReverseRestoredStock_GuardsDisposedInsufficientStockAndDepletedBoundary()
    {
        // Arrange
        DateTime cancelTime = FixedSaleDate.AddHours(2);
        var disposedBatch = CreateBatch(id: 88, initialQty: 20, currentStock: 0, unitCost: 40_000m, status: BatchStatus.Disposed);
        var lowStockBatch = CreateBatch(id: 89, initialQty: 20, currentStock: 2, unitCost: 40_000m, status: BatchStatus.Active);

        // Act & Assert — Disposed batch rejected
        Assert.Throws<InvalidStateTransitionException>(() => disposedBatch.ReverseRestoredStock(1, cancelTime));

        // Act & Assert — Insufficient stock rejected without mutating QuantityOnHand
        Assert.Throws<InsufficientStockException>(() => lowStockBatch.ReverseRestoredStock(3, cancelTime));
        Assert.Equal(2, lowStockBatch.QuantityOnHand);

        // Act & Assert — Boundary equal to QuantityOnHand (2 == 2) transitions to 0 & Depleted
        lowStockBatch.ReverseRestoredStock(2, cancelTime);
        Assert.Equal(0, lowStockBatch.QuantityOnHand);
        Assert.Equal(BatchStatus.Depleted, lowStockBatch.Status);
    }
}
