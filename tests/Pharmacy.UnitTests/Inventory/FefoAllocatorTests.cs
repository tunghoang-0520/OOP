using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.UnitTests.Inventory;

public sealed class FefoAllocatorTests
{
    private static readonly DateTime FixedSaleDate = new(2026, 12, 1);

    private static LoThuoc CreateBatch(
        int id,
        int thuocId,
        string soLo,
        DateTime hsd,
        int initialQty,
        int currentStock,
        decimal unitCost,
        BatchStatus status = BatchStatus.Active)
    {
        return new LoThuoc(
            thuocId: thuocId,
            phieuNhapId: 1,
            soLo: soLo,
            ngaySanXuat: new DateTime(2026, 1, 1),
            hanSuDung: hsd,
            soLuongNhapBanDau: initialQty,
            soLuongTon: currentStock,
            giaNhapLichSu: unitCost,
            trangThai: status,
            id: id,
            createdAt: new DateTime(2026, 9, 1));
    }

    [Fact]
    public void UT04_Allocate_WhenSingleEarliestSellableBatchSuffices_ShouldSkipExpiredAndDeductEarliest()
    {
        // Arrange
        var allocator = new FefoAllocator();
        LoThuoc expiredBatch = CreateBatch(1, 1, "LOT-EXP", new DateTime(2026, 11, 20), 40, 20, 40_000m, BatchStatus.Active);
        LoThuoc laterBatch = CreateBatch(2, 1, "LOT-LATER", new DateTime(2027, 8, 15), 100, 80, 46_000m);
        LoThuoc earliestBatch = CreateBatch(3, 1, "LOT-EARLIEST", new DateTime(2026, 12, 20), 50, 30, 44_000m);
        LoThuoc otherDrugBatch = CreateBatch(4, 2, "LOT-OTHER", new DateTime(2026, 12, 10), 50, 50, 30_000m);

        // Act
        IReadOnlyList<BatchAllocationResult> result = allocator.Allocate(
            thuocId: 1,
            requestedQuantity: 15,
            saleDate: FixedSaleDate,
            candidateBatches: [laterBatch, expiredBatch, otherDrugBatch, earliestBatch],
            now: FixedSaleDate);

        // Assert
        BatchAllocationResult allocated = Assert.Single(result);
        Assert.Equal(3, allocated.LoThuocId);
        Assert.Equal("LOT-EARLIEST", allocated.SoLo);
        Assert.Equal(15, allocated.SoLuongXuat);
        Assert.Equal(44_000m, allocated.GiaNhapLichSu);

        Assert.Equal(15, earliestBatch.SoLuongTon);
        Assert.Equal(80, laterBatch.SoLuongTon);
        Assert.Equal(20, expiredBatch.SoLuongTon);
        Assert.Equal(50, otherDrugBatch.SoLuongTon);
    }

    [Fact]
    public void UT05_Allocate_WhenSplittingAcrossTwoBatchesAtExactTotalBoundary_ShouldFollowFefoAndDepleteBoth()
    {
        // Arrange
        var allocator = new FefoAllocator();
        LoThuoc firstExpiry = CreateBatch(10, 4, "LOT-FEFO-1", new DateTime(2026, 12, 22), 60, 18, 38_000m);
        LoThuoc secondExpiry = CreateBatch(11, 4, "LOT-FEFO-2", new DateTime(2027, 8, 15), 80, 22, 39_000m);

        // Act (requested == 18 + 22 == 40 exact total boundary to kill >= -> > mutation)
        IReadOnlyList<BatchAllocationResult> result = allocator.Allocate(
            thuocId: 4,
            requestedQuantity: 40,
            saleDate: FixedSaleDate,
            candidateBatches: [secondExpiry, firstExpiry],
            now: FixedSaleDate);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal(10, result[0].LoThuocId);
        Assert.Equal(18, result[0].SoLuongXuat);
        Assert.Equal(38_000m, result[0].GiaNhapLichSu);

        Assert.Equal(11, result[1].LoThuocId);
        Assert.Equal(22, result[1].SoLuongXuat);
        Assert.Equal(39_000m, result[1].GiaNhapLichSu);

        Assert.Equal(0, firstExpiry.SoLuongTon);
        Assert.Equal(BatchStatus.Depleted, firstExpiry.TrangThai);
        Assert.Equal(0, secondExpiry.SoLuongTon);
        Assert.Equal(BatchStatus.Depleted, secondExpiry.TrangThai);
    }

    [Fact]
    public void UT05_Allocate_WhenTotalAvailableIsShortByOne_ShouldThrowInsufficientStockWithoutMutatingAnyBatch()
    {
        // Arrange
        var allocator = new FefoAllocator();
        LoThuoc batchA = CreateBatch(20, 4, "LOT-A", new DateTime(2026, 12, 22), 60, 18, 38_000m);
        LoThuoc batchB = CreateBatch(21, 4, "LOT-B", new DateTime(2027, 8, 15), 80, 22, 39_000m);

        // Act
        InsufficientStockException ex = Assert.Throws<InsufficientStockException>(() =>
            allocator.Allocate(
                thuocId: 4,
                requestedQuantity: 41,
                saleDate: FixedSaleDate,
                candidateBatches: [batchA, batchB],
                now: FixedSaleDate));

        // Assert
        Assert.Equal(4, ex.ThuocId);
        Assert.Equal(41, ex.RequestedQuantity);
        Assert.Equal(40, ex.AvailableQuantity);
        Assert.Equal(18, batchA.SoLuongTon);
        Assert.Equal(22, batchB.SoLuongTon);
        Assert.Equal(BatchStatus.Active, batchA.TrangThai);
        Assert.Equal(BatchStatus.Active, batchB.TrangThai);
    }
}
