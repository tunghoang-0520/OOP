using Moq;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Bộ Unit Tests AAA Mock chéo hợp đồng TV1 (IInventoryService &amp; IInventoryQueryService) cho PharmacyCheckoutFacade (UT19–UT20).
/// Chứng minh TV2 kiểm thử độc lập 100% không cần SQL Server và không cần mã nguồn thực thi của TV1.
/// </summary>
public sealed class PharmacyCheckoutFacadeTests
{
    private static readonly DateTime SaleTime = new(2026, 11, 22, 14, 30, 0);

    [Fact]
    public void UT19_CompleteSale_WithMockedTwoFefoBatches_SavesTwoLinesComputesExactGrossProfitAndPublishesEvent()
    {
        // Arrange — Mock IInventoryService (hợp đồng TV1) trả về 2 lô FEFO có giá vốn khác nhau:
        //   Lô #1:  10 hộp * giá vốn 15,000 = 150,000
        //   Lô #17: 10 hộp * giá vốn 16,500 = 165,000  => Tổng COGS = 315,000
        // Giá bán niêm yết = 25,000 => Tạm tính = 20 * 25,000 = 500,000
        // KH Silver (150đ) áp MemberTier 3% => Giảm giá = 15,000 => Tổng thanh toán = 485,000
        // Lợi nhuận gộp = 485,000 - 315,000 = 170,000; Điểm cộng = 48 => Điểm mới = 198 (Silver)
        var inventoryServiceMock = new Mock<IInventoryService>();
        var inventoryQueryMock = new Mock<IInventoryQueryService>();
        var hoaDonRepoMock = new Mock<IHoaDonRepository>();
        var donThuocRepoMock = new Mock<IDonThuocRepository>();
        var khachHangRepoMock = new Mock<IKhachHangRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var eventBusMock = new Mock<IPharmacyEventBus>();

        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "banhang01", "Lê Dược Sĩ Hoa", UserRole.Pharmacist);

        var customer = new KhachHang("KH002", "Trần Quốc Bảo", diemTichLuy: 150, id: 2);
        khachHangRepoMock.Setup(r => r.GetById(2, null)).Returns(customer);

        inventoryQueryMock
            .Setup(q => q.GetDrugInfo(1))
            .Returns(new ThuocSummaryDto(
                ThuocId: 1,
                MaThuoc: "TH001",
                TenThuoc: "Hapacol 500mg",
                NhomThuocId: 2,
                HoatChat: "Paracetamol 500mg",
                DonViTinh: "Hộp",
                GiaBanNiemYet: 25_000m,
                DinhMucTonToiThieu: 20,
                IsPrescriptionOnly: false,
                TongTonKhaDung: 80,
                IsActive: true));

        IReadOnlyList<BatchAllocationResult> mockedFefoResult =
        [
            new BatchAllocationResult(LoThuocId: 1, ThuocId: 1, SoLo: "LO2609-TH01A", HanSuDung: new DateTime(2026, 12, 5), SoLuongXuat: 10, GiaNhapLichSu: 15_000m),
            new BatchAllocationResult(LoThuocId: 17, ThuocId: 1, SoLo: "LO2610-TH01B", HanSuDung: new DateTime(2028, 6, 1), SoLuongXuat: 10, GiaNhapLichSu: 16_500m)
        ];

        inventoryServiceMock
            .Setup(s => s.AllocateAndDeductFefo(1, 20, SaleTime, uowMock.Object))
            .Returns(mockedFefoResult);

        HoaDon? capturedInvoice = null;
        hoaDonRepoMock
            .Setup(r => r.Insert(It.IsAny<HoaDon>(), uowMock.Object))
            .Callback<HoaDon, IUnitOfWork?>((hd, _) =>
            {
                hd.SetId(101);
                capturedInvoice = hd;
            })
            .Returns(101);

        var resolver = new DiscountStrategyResolver(
        [
            new NoDiscountStrategy(),
            new MemberTierDiscountStrategy(),
            new BulkOrderDiscountStrategy()
        ]);

        var facade = new PharmacyCheckoutFacade(
            inventoryServiceMock.Object,
            inventoryQueryMock.Object,
            hoaDonRepoMock.Object,
            donThuocRepoMock.Object,
            khachHangRepoMock.Object,
            resolver,
            uowMock.Object,
            eventBusMock.Object,
            userContext);

        // Act
        CompleteSaleResult result = facade.CompleteSale(new CompleteSaleRequest(
            MaHoaDon: "HD-UT19-FEFO2",
            Items: [new SaleItemRequest(ThuocId: 1, Quantity: 20)],
            KhachHangId: 2,
            DiscountStrategyCode: MemberTierDiscountStrategy.StrategyCode,
            PaymentMethod: PaymentMethod.Cash,
            SaleDate: SaleTime));

        // Assert — đối chiếu chính xác từng dòng FEFO & từng đồng tính tay
        Assert.Same(capturedInvoice, result.Invoice);
        Assert.Equal(101, result.Invoice.Id);
        Assert.Equal(2, result.Invoice.ChiTiet.Count);
        Assert.Equal(1, result.Invoice.ChiTiet[0].LoThuocId);
        Assert.Equal(15_000m, result.Invoice.ChiTiet[0].DonGiaVonLichSu);
        Assert.Equal(17, result.Invoice.ChiTiet[1].LoThuocId);
        Assert.Equal(16_500m, result.Invoice.ChiTiet[1].DonGiaVonLichSu);

        Assert.Equal(500_000m, result.Invoice.TamTinh);
        Assert.Equal(15_000m, result.Invoice.TienGiamGia);
        Assert.Equal(485_000m, result.Invoice.TongThanhToan);
        Assert.Equal(315_000m, result.Invoice.CalculateTotalCostOfGoods());
        Assert.Equal(170_000m, result.Invoice.CalculateGrossProfit());
        Assert.Equal(DocumentStatus.Completed, result.Invoice.TrangThai);

        Assert.Equal(48, result.PointsEarned);
        Assert.Equal(198, customer.DiemTichLuy);
        Assert.Equal(CustomerTier.Silver, result.CurrentTier);

        // Verify ACID & Observer interaction
        uowMock.Verify(u => u.BeginTransaction(), Times.Once);
        uowMock.Verify(u => u.Commit(), Times.Once);
        uowMock.Verify(u => u.Rollback(), Times.Never);
        hoaDonRepoMock.Verify(r => r.Insert(It.IsAny<HoaDon>(), uowMock.Object), Times.Once);
        khachHangRepoMock.Verify(r => r.UpdateLoyalty(2, 198, CustomerTier.Silver, SaleTime, uowMock.Object), Times.Once);
        eventBusMock.Verify(
            b => b.Publish(It.Is<InvoiceCompletedEvent>(e =>
                e.HoaDonId == 101 && e.MaHoaDon == "HD-UT19-FEFO2" && e.TongThanhToan == 485_000m)),
            Times.Once);
    }

    [Fact]
    public void UT20_CompleteSale_WhenMockedInventoryThrowsInsufficientStock_NeverSavesInvoiceAndRollsBack()
    {
        // Arrange — Mock IInventoryService (TV1) ném InsufficientStockException khi thiếu hàng
        var inventoryServiceMock = new Mock<IInventoryService>();
        var inventoryQueryMock = new Mock<IInventoryQueryService>();
        var hoaDonRepoMock = new Mock<IHoaDonRepository>();
        var donThuocRepoMock = new Mock<IDonThuocRepository>();
        var khachHangRepoMock = new Mock<IKhachHangRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var eventBusMock = new Mock<IPharmacyEventBus>();

        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "banhang01", "Lê Dược Sĩ Hoa", UserRole.Pharmacist);

        var customer = new KhachHang("KH001", "Nguyễn Minh Anh", diemTichLuy: 45, id: 1);
        khachHangRepoMock.Setup(r => r.GetById(1, null)).Returns(customer);

        inventoryQueryMock
            .Setup(q => q.GetDrugInfo(1))
            .Returns(new ThuocSummaryDto(
                ThuocId: 1,
                MaThuoc: "TH001",
                TenThuoc: "Hapacol 500mg",
                NhomThuocId: 2,
                HoatChat: "Paracetamol 500mg",
                DonViTinh: "Hộp",
                GiaBanNiemYet: 25_000m,
                DinhMucTonToiThieu: 20,
                IsPrescriptionOnly: false,
                TongTonKhaDung: 12,
                IsActive: true));

        inventoryServiceMock
            .Setup(s => s.AllocateAndDeductFefo(1, 50, SaleTime, uowMock.Object))
            .Throws(new InsufficientStockException(thuocId: 1, requestedQuantity: 50, availableQuantity: 12));

        var facade = new PharmacyCheckoutFacade(
            inventoryServiceMock.Object,
            inventoryQueryMock.Object,
            hoaDonRepoMock.Object,
            donThuocRepoMock.Object,
            khachHangRepoMock.Object,
            new DiscountStrategyResolver([new NoDiscountStrategy()]),
            uowMock.Object,
            eventBusMock.Object,
            userContext);

        // Act & Assert
        InsufficientStockException ex = Assert.Throws<InsufficientStockException>(() =>
            facade.CompleteSale(new CompleteSaleRequest(
                MaHoaDon: "HD-UT20-OUTOFSTOCK",
                Items: [new SaleItemRequest(ThuocId: 1, Quantity: 50)],
                KhachHangId: 1,
                SaleDate: SaleTime)));

        Assert.Equal(1, ex.ThuocId);
        Assert.Equal(50, ex.RequestedQuantity);
        Assert.Equal(12, ex.AvailableQuantity);
        Assert.Equal(45, customer.DiemTichLuy); // Điểm khách hàng không bị thay đổi

        // Verify: KHÔNG BAO GIỜ lưu HoaDon, KHÔNG cập nhật điểm KH, KHÔNG Commit, KHÔNG Publish Event, VÀ BẮT BUỘC Rollback!
        uowMock.Verify(u => u.BeginTransaction(), Times.Once);
        uowMock.Verify(u => u.Rollback(), Times.Once);
        uowMock.Verify(u => u.Commit(), Times.Never);
        hoaDonRepoMock.Verify(r => r.Insert(It.IsAny<HoaDon>(), It.IsAny<IUnitOfWork?>()), Times.Never);
        khachHangRepoMock.Verify(r => r.UpdateLoyalty(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CustomerTier>(), It.IsAny<DateTime>(), It.IsAny<IUnitOfWork?>()), Times.Never);
        eventBusMock.Verify(b => b.Publish(It.IsAny<InvoiceCompletedEvent>()), Times.Never);
    }
}
