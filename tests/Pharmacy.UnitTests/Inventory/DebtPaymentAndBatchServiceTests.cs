using Moq;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Inventory;

public sealed class DebtPaymentAndBatchServiceTests
{
    private static readonly DateTime FixedDate = new(2026, 12, 1, 10, 0, 0);

    private static ICurrentUserContext CreateUserContext(int userId, string username, UserRole role)
    {
        var ctx = new CurrentUserContext();
        ctx.SetCurrentUser(userId, username, $"User {username}", role);
        return ctx;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50000)]
    public void UT25_PaySupplierDebt_WhenAmountNonPositive_ShouldThrowValidationDomainException(decimal invalidAmount)
    {
        // Arrange (BR13: số tiền thanh toán phải > 0)
        var paymentRepo = new Mock<IPhieuThanhToanCongNoRepo>(MockBehavior.Strict);
        var nccRepo = new Mock<INhaCungCapRepo>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        ICurrentUserContext userCtx = CreateUserContext(2, "kho01", UserRole.WarehouseManager);

        paymentRepo.Setup(x => x.GetByCode("PCN-BAD-01", null)).Returns((PhieuThanhToanCongNo?)null);

        var service = new SupplierDebtPaymentService(paymentRepo.Object, nccRepo.Object, uow.Object, userCtx);

        // Act & Assert
        Assert.Throws<ValidationDomainException>(() =>
            service.PaySupplierDebt("PCN-BAD-01", nhaCungCapId: 1, soTienThanhToan: invalidAmount, paymentDate: FixedDate));
        uow.Verify(x => x.BeginTransaction(), Times.Never);
    }

    [Fact]
    public void UT25_PaySupplierDebt_BoundaryAtExactDebtAndExceedingDebt_ShouldEnforceBr13()
    {
        // Arrange (BVA: CongNoHienTai + 1 bị chặn + Rollback; == CongNoHienTai thành công)
        var supplier = new NhaCungCap("NCC01", "DHG Pharma", congNoHienTai: 1_500_000m, id: 1);
        var paymentRepo = new Mock<IPhieuThanhToanCongNoRepo>(MockBehavior.Strict);
        var nccRepo = new Mock<INhaCungCapRepo>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        ICurrentUserContext userCtx = CreateUserContext(2, "kho01", UserRole.WarehouseManager);

        uow.Setup(x => x.BeginTransaction());
        uow.Setup(x => x.Commit());
        uow.Setup(x => x.Rollback());
        paymentRepo.Setup(x => x.GetByCode(It.IsAny<string>(), null)).Returns((PhieuThanhToanCongNo?)null);
        nccRepo.Setup(x => x.GetById(1, uow.Object)).Returns(supplier);
        paymentRepo.Setup(x => x.Add(It.IsAny<PhieuThanhToanCongNo>(), uow.Object))
            .Callback<PhieuThanhToanCongNo, IUnitOfWork?>((p, _) => p.SetId(10))
            .Returns(10);
        nccRepo.Setup(x => x.Update(supplier, uow.Object));

        var service = new SupplierDebtPaymentService(paymentRepo.Object, nccRepo.Object, uow.Object, userCtx);

        // Act 1 & Assert: vượt công nợ 1 đồng -> BusinessRuleException (BR13) + Rollback
        BusinessRuleException ex = Assert.Throws<BusinessRuleException>(() =>
            service.PaySupplierDebt("PCN-OVER", nhaCungCapId: 1, soTienThanhToan: 1_500_001m, paymentDate: FixedDate));
        Assert.Contains("BR13", ex.Message);
        Assert.Equal(1_500_000m, supplier.CongNoHienTai);
        uow.Verify(x => x.Rollback(), Times.Once);

        // Act 2 & Assert: trả đúng bằng công nợ (1_500_000m) -> Completed & công nợ về 0
        PhieuThanhToanCongNo result = service.PaySupplierDebt(
            "PCN-EXACT",
            nhaCungCapId: 1,
            soTienThanhToan: 1_500_000m,
            phuongThucThanhToan: PaymentMethod.BankTransfer,
            soThamChieu: "UNC-001",
            paymentDate: FixedDate);

        Assert.Equal(DocumentStatus.Completed, result.TrangThai);
        Assert.Equal(1_500_000m, result.CalculateTotalAmount());
        Assert.Equal(0m, supplier.CongNoHienTai);
        uow.Verify(x => x.Commit(), Times.Once);
    }

    [Fact]
    public void UT26_CancelPayment_ShouldEnforceAdminRbac24HourWindowAndRestoreDebt()
    {
        // Arrange
        var supplier = new NhaCungCap("NCC01", "DHG Pharma", congNoHienTai: 5_000_000m, id: 1);
        var payment = new PhieuThanhToanCongNo(
            maPhieuChi: "PCN-UT26",
            ngayThanhToan: FixedDate,
            nhaCungCapId: 1,
            nguoiLapId: 2,
            soTienThanhToan: 2_000_000m,
            phuongThucThanhToan: PaymentMethod.BankTransfer,
            trangThai: DocumentStatus.Completed,
            id: 50);

        var paymentRepo = new Mock<IPhieuThanhToanCongNoRepo>(MockBehavior.Strict);
        var nccRepo = new Mock<INhaCungCapRepo>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var userCtx = new CurrentUserContext();

        uow.Setup(x => x.BeginTransaction());
        uow.Setup(x => x.Commit());
        uow.Setup(x => x.Rollback());
        paymentRepo.Setup(x => x.GetById(50, uow.Object)).Returns(payment);
        paymentRepo.Setup(x => x.Update(payment, uow.Object));
        nccRepo.Setup(x => x.GetById(1, uow.Object)).Returns(supplier);
        nccRepo.Setup(x => x.Update(supplier, uow.Object));

        var service = new SupplierDebtPaymentService(paymentRepo.Object, nccRepo.Object, uow.Object, userCtx);

        // Act 1: WarehouseManager không được hủy phiếu chi hoàn tất
        userCtx.SetCurrentUser(2, "kho01", "Thủ kho", UserRole.WarehouseManager);
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.CancelPayment(50, "Thử hủy trái quyền", FixedDate.AddHours(1)));

        // Act 2: Admin hủy quá 24h01m -> BusinessRuleException (BR13) + Rollback
        userCtx.SetCurrentUser(1, "admin", "Quản trị viên", UserRole.Admin);
        BusinessRuleException timeoutEx = Assert.Throws<BusinessRuleException>(() =>
            service.CancelPayment(50, "Quá hạn", FixedDate.AddHours(24).AddMinutes(1)));
        Assert.Contains("BR13", timeoutEx.Message);
        Assert.Equal(DocumentStatus.Completed, payment.TrangThai);

        // Act 3: Admin hủy đúng biên 24h00m -> Cancelled & công nợ hoàn lại 7_000_000m
        PhieuThanhToanCongNo cancelled = service.CancelPayment(50, "Sai số tài khoản", FixedDate.AddHours(24));
        Assert.Equal(DocumentStatus.Cancelled, cancelled.TrangThai);
        Assert.Equal(7_000_000m, supplier.CongNoHienTai);

        // Act 4: Hủy lần 2 -> InvalidStateTransitionException
        Assert.Throws<InvalidStateTransitionException>(() =>
            service.CancelPayment(50, "Hủy lặp", FixedDate.AddHours(24)));
    }

    [Fact]
    public void UT27_MarkExpiredBatches_ShouldTransitionOverdueActiveBatchesPublishEventAndEnforceRbac()
    {
        // Arrange
        DateTime refDate = new(2026, 12, 1);
        var drug = new Thuoc("TH003", "Aspirin 81mg", 1, "Aspirin", "Hộp", 35_000m, dinhMucTonToiThieu: 25, isPrescriptionOnly: false, id: 3);
        var overdueBatch = new LoThuoc(
            thuocId: 3,
            phieuNhapId: 1,
            soLo: "LOT-AS-EXP",
            ngaySanXuat: new DateTime(2025, 11, 1),
            hanSuDung: new DateTime(2026, 12, 1), // == refDate => đã hết hạn
            soLuongNhapBanDau: 40,
            soLuongTon: 15,
            giaNhapLichSu: 22_000m,
            trangThai: BatchStatus.Active,
            id: 3);
        var validBatch = new LoThuoc(
            thuocId: 3,
            phieuNhapId: 7,
            soLo: "LOT-AS-OK",
            ngaySanXuat: new DateTime(2026, 8, 1),
            hanSuDung: new DateTime(2028, 2, 28),
            soLuongNhapBanDau: 15,
            soLuongTon: 15,
            giaNhapLichSu: 23_000m,
            trangThai: BatchStatus.Active,
            id: 20);

        var loThuocRepo = new Mock<ILoThuocRepo>(MockBehavior.Strict);
        var thuocRepo = new Mock<IThuocRepo>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var eventBus = new Mock<IPharmacyEventBus>(MockBehavior.Strict);
        var userCtx = new CurrentUserContext();

        uow.Setup(x => x.BeginTransaction());
        uow.Setup(x => x.Commit());
        loThuocRepo.Setup(x => x.GetActiveExpiredBatches(refDate, uow.Object)).Returns([overdueBatch]);
        loThuocRepo.Setup(x => x.Update(overdueBatch, uow.Object));
        thuocRepo.Setup(x => x.GetById(3, null)).Returns(drug);
        loThuocRepo.Setup(x => x.GetSellableBatchesByDrugId(3, refDate, null)).Returns([validBatch]);
        eventBus.Setup(x => x.Publish(It.IsAny<StockChangedEvent>()));

        var service = new InventoryBatchService(loThuocRepo.Object, thuocRepo.Object, uow.Object, userCtx, eventBus.Object);

        // Act 1: Pharmacist bị chặn RBAC khi quét cập nhật trạng thái lô
        userCtx.SetCurrentUser(3, "banhang01", "Dược sĩ", UserRole.Pharmacist);
        Assert.Throws<UnauthorizedAccessDomainException>(() => service.MarkExpiredBatches(refDate));

        // Act 2: WarehouseManager chạy quét -> lô #3 chuyển Expired, phát StockChangedEvent tồn còn 15
        userCtx.SetCurrentUser(2, "kho01", "Thủ kho", UserRole.WarehouseManager);
        int updated = service.MarkExpiredBatches(refDate, refDate);

        Assert.Equal(1, updated);
        Assert.Equal(BatchStatus.Expired, overdueBatch.TrangThai);
        eventBus.Verify(x => x.Publish(It.Is<StockChangedEvent>(e =>
            e.ThuocId == 3
            && e.SoLuongTonHienTai == 15
            && e.NearestExpiryDate == new DateTime(2028, 2, 28))), Times.Once);
    }

    [Fact]
    public void UT28_DocumentAuditEngine_WithDebtPaymentImportAndSalesInvoice_ShouldSupportCrossModuleLsp()
    {
        // Arrange (Cross-Module LSP: PhieuThanhToanCongNo TV1 + PhieuNhap TV1 + HoaDon TV2 qua BaseDocument)
        var paymentDoc = new PhieuThanhToanCongNo(
            maPhieuChi: "PCN-LSP-01",
            ngayThanhToan: FixedDate,
            nhaCungCapId: 1,
            nguoiLapId: 2,
            soTienThanhToan: 2_500_000m,
            trangThai: DocumentStatus.Draft,
            id: 1);
        paymentDoc.Complete(currentSupplierDebt: 5_000_000m, now: FixedDate);

        var importDoc = new PhieuNhap("PN-LSP-01", FixedDate, nhaCungCapId: 1, nguoiLapId: 2, id: 2);
        importDoc.AddLineItem(1, "LOT-LSP", FixedDate.AddMonths(-2), FixedDate.AddYears(1), 10, 50_000m, FixedDate);
        importDoc.Approve(FixedDate); // 500,000 VNĐ

        var salesInvoice = new HoaDon("HD-LSP-01", FixedDate, nguoiLapId: 3, id: 3);
        salesInvoice.AddLineItem(1, 1, 2, 65_000m, 45_000m, FixedDate);
        salesInvoice.Complete(now: FixedDate); // 130,000 VNĐ

        var auditEngine = new DocumentAuditEngine();

        // Act
        DocumentAuditReport report = auditEngine.GenerateAuditSummary([paymentDoc, importDoc, salesInvoice]);

        // Assert
        Assert.Equal(3, report.TotalDocumentCount);
        Assert.Equal(3, report.CompletedCount);
        Assert.Equal(3_130_000m, report.CompletedTotalAmount);
        Assert.Equal(2_500_000m, Assert.Single(report.BreakdownByType, b => b.DocumentTypeCode == "PCN").TotalAmount);
        Assert.Equal(500_000m, Assert.Single(report.BreakdownByType, b => b.DocumentTypeCode == "PN").TotalAmount);
        Assert.Equal(130_000m, Assert.Single(report.BreakdownByType, b => b.DocumentTypeCode == "HD").TotalAmount);
    }
}
