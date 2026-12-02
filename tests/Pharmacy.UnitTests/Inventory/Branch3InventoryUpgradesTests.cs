using Moq;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Inventory;

public sealed class Branch3InventoryUpgradesTests
{
    private static readonly DateTime FixedDate = new(2026, 12, 1, 10, 0, 0);

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public bool HasActiveTransaction { get; private set; }
        public int BeginCount { get; private set; }
        public int CommitCount { get; private set; }
        public int RollbackCount { get; private set; }

        public void BeginTransaction()
        {
            HasActiveTransaction = true;
            BeginCount++;
        }

        public void Commit()
        {
            HasActiveTransaction = false;
            CommitCount++;
        }

        public void Rollback()
        {
            HasActiveTransaction = false;
            RollbackCount++;
        }

        public void Dispose()
        {
            HasActiveTransaction = false;
        }
    }

    private sealed class FakeEventBus : IPharmacyEventBus
    {
        public List<object?> PublishedEvents { get; } = new();

        public void Subscribe<TEvent>(IPharmacyEventObserver<TEvent> observer)
        {
        }

        public void Unsubscribe<TEvent>(IPharmacyEventObserver<TEvent> observer)
        {
        }

        public void Publish<TEvent>(TEvent domainEvent)
        {
            PublishedEvents.Add(domainEvent);
        }
    }

    private sealed class InMemorySupplierReturnRepository : ISupplierReturnRepository
    {
        private readonly Dictionary<int, SupplierReturnReceipt> _store = new();
        private int _nextId = 1;

        public SupplierReturnReceipt? GetById(int id, IUnitOfWork? uow = null) =>
            _store.GetValueOrDefault(id);

        public SupplierReturnReceipt? GetByCode(string returnCode, IUnitOfWork? uow = null) =>
            _store.Values.FirstOrDefault(r =>
                string.Equals(r.ReturnCode, returnCode, StringComparison.OrdinalIgnoreCase));

        public IReadOnlyList<SupplierReturnReceipt> Search(
            int? supplierId = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            DocumentStatus? status = null,
            IUnitOfWork? uow = null)
        {
            return _store.Values
                .Where(r => !supplierId.HasValue || r.SupplierId == supplierId.Value)
                .Where(r => !fromDate.HasValue || r.DocumentDate >= fromDate.Value)
                .Where(r => !toDate.HasValue || r.DocumentDate <= toDate.Value)
                .Where(r => !status.HasValue || r.Status == status.Value)
                .ToList()
                .AsReadOnly();
        }

        public int Insert(SupplierReturnReceipt receipt, IUnitOfWork? uow = null)
        {
            int id = _nextId++;
            receipt.SetId(id);
            _store[id] = receipt;
            return id;
        }

        public void Update(SupplierReturnReceipt receipt, IUnitOfWork? uow = null)
        {
            _store[receipt.Id] = receipt;
        }
    }

    private sealed class InMemoryStockAdjustmentRepository : IStockAdjustmentRepository
    {
        private readonly Dictionary<int, StockAdjustmentReceipt> _store = new();
        private int _nextId = 1;

        public StockAdjustmentReceipt? GetById(int id, IUnitOfWork? uow = null) =>
            _store.GetValueOrDefault(id);

        public StockAdjustmentReceipt? GetByCode(string adjustmentCode, IUnitOfWork? uow = null) =>
            _store.Values.FirstOrDefault(r =>
                string.Equals(r.AdjustmentCode, adjustmentCode, StringComparison.OrdinalIgnoreCase));

        public IReadOnlyList<StockAdjustmentReceipt> GetAll(
            DateTime? fromDate = null,
            DateTime? toDate = null,
            DocumentStatus? status = null,
            IUnitOfWork? uow = null)
        {
            return _store.Values
                .Where(r => !fromDate.HasValue || r.DocumentDate >= fromDate.Value)
                .Where(r => !toDate.HasValue || r.DocumentDate <= toDate.Value)
                .Where(r => !status.HasValue || r.Status == status.Value)
                .ToList()
                .AsReadOnly();
        }

        public int Add(StockAdjustmentReceipt receipt, IUnitOfWork? uow = null)
        {
            int id = _nextId++;
            receipt.SetId(id);
            _store[id] = receipt;
            return id;
        }
    }

    private static ICurrentUserContext CreateUserContext(int userId, string username, UserRole role)
    {
        var context = new CurrentUserContext();
        context.SetCurrentUser(userId, username, $"User {username}", role);
        return context;
    }

    [Fact]
    public void ImportReceipt_SetFinancialTerms_ShouldComputeVatAwayFromZeroAndTotalImportAmount()
    {
        // Arrange: Subtotal = 10 * 1,011 = 10,110; Discount = 100 => afterDiscount = 10,010
        // VAT 5% of 10,010 = 500.5 -> MidpointRounding.AwayFromZero => 501
        var receipt = new ImportReceipt("PN-FIN-01", FixedDate, supplierId: 1, createdByUserId: 2, id: 1);
        receipt.AddLineItem(
            drugId: 1,
            batchNumber: "LOT-FIN-01",
            manufactureDate: FixedDate.AddMonths(-2),
            expiryDate: FixedDate.AddYears(1),
            quantity: 10,
            unitImportPrice: 1_011m,
            now: FixedDate);

        // Act
        receipt.SetFinancialTerms(discountAmount: 100m, vatPercent: 5m, paidAmount: 3_000m, now: FixedDate);

        // Assert
        Assert.Equal(10_110m, receipt.CalculateSubtotal());
        Assert.Equal(100m, receipt.DiscountAmount);
        Assert.Equal(5m, receipt.VatPercent);
        Assert.Equal(501m, receipt.VatAmount);
        Assert.Equal(10_511m, receipt.CalculateTotalAmount());
        Assert.Equal(3_000m, receipt.PaidAmount);
        Assert.Equal(7_511m, receipt.DebtIncreaseAmount);
    }

    [Theory]
    [InlineData(-1, 5, 0)]
    [InlineData(0, -0.5, 0)]
    [InlineData(0, 100.5, 0)]
    [InlineData(0, 5, -1)]
    public void ImportReceipt_SetFinancialTerms_WhenNegativeOrInvalidAmounts_ShouldThrowValidationDomainException(
        decimal discountAmount,
        decimal vatPercent,
        decimal paidAmount)
    {
        // Arrange
        var receipt = new ImportReceipt("PN-FIN-ERR", FixedDate, supplierId: 1, createdByUserId: 2);
        receipt.AddLineItem(1, "LOT-ERR", FixedDate.AddMonths(-2), FixedDate.AddYears(1), 10, 10_000m, FixedDate);

        // Act & Assert
        Assert.Throws<ValidationDomainException>(() =>
            receipt.SetFinancialTerms(discountAmount, vatPercent, paidAmount, FixedDate));
    }

    [Fact]
    public void ImportReceipt_WhenPaidAmountExceedsTotalImportAmount_ShouldThrowBusinessRuleException()
    {
        // Arrange: Subtotal = 500,000; Discount = 50,000; VAT 10% = 45,000 => Total = 495,000
        var receipt = new ImportReceipt("PN-OVERPAY", FixedDate, supplierId: 1, createdByUserId: 2);
        receipt.AddLineItem(1, "LOT-OP", FixedDate.AddMonths(-2), FixedDate.AddYears(1), 10, 50_000m, FixedDate);
        receipt.SetFinancialTerms(discountAmount: 50_000m, vatPercent: 10m, paidAmount: 495_001m, now: FixedDate);

        // Act & Assert
        Assert.Throws<BusinessRuleException>(() => receipt.ValidateBusinessInvariants());
        Assert.Throws<BusinessRuleException>(() => receipt.Approve(FixedDate));
    }

    [Fact]
    public void ProcurementService_ApproveImport_ShouldIncreaseSupplierDebtByTotalMinusPaidInTransaction()
    {
        // Arrange
        var supplier = new Supplier("NCC01", "DHG Pharma", currentDebt: 1_000_000m, id: 1);
        var drug = new Drug("TH001", "Paracetamol 500mg", 1, "Paracetamol", "Hộp", 65_000m, minimumStockLevel: 10, id: 1);
        var importReceipt = new ImportReceipt("PN-APPROVE-01", FixedDate, supplierId: 1, createdByUserId: 2, id: 10);
        importReceipt.AddLineItem(1, "LOT-APP-01", FixedDate.AddMonths(-3), FixedDate.AddYears(1), 20, 100_000m, FixedDate);
        // Subtotal = 2,000,000; Discount = 200,000; VAT 10% = 180,000 => Total = 1,980,000; Paid = 500,000 => Debt += 1,480,000
        importReceipt.SetFinancialTerms(discountAmount: 200_000m, vatPercent: 10m, paidAmount: 500_000m, now: FixedDate);

        var uow = new FakeUnitOfWork();
        var eventBus = new FakeEventBus();
        var importRepo = new Mock<IImportReceiptRepository>(MockBehavior.Strict);
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var supplierRepo = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var drugRepo = new Mock<IDrugRepository>(MockBehavior.Strict);
        ICurrentUserContext userContext = CreateUserContext(2, "kho01", UserRole.WarehouseManager);

        importRepo.Setup(x => x.GetById(10, uow)).Returns(importReceipt);
        importRepo.Setup(x => x.Update(importReceipt, uow));
        supplierRepo.Setup(x => x.GetById(1, uow)).Returns(supplier);
        supplierRepo.Setup(x => x.Update(supplier, uow));
        drugRepo.Setup(x => x.GetById(1, uow)).Returns(drug);
        drugRepo.Setup(x => x.GetById(1, null)).Returns(drug);
        batchRepo.Setup(x => x.Add(It.IsAny<DrugBatch>(), uow)).Returns(100);
        batchRepo.Setup(x => x.GetSellableBatchesByDrugId(1, FixedDate, null)).Returns([]);

        var service = new ProcurementService(
            importRepo.Object,
            batchRepo.Object,
            supplierRepo.Object,
            drugRepo.Object,
            uow,
            userContext,
            eventBus);

        // Act
        IReadOnlyList<DrugBatch> batches = service.ApproveImport(10, FixedDate);

        // Assert
        Assert.Single(batches);
        Assert.Equal(DocumentStatus.Completed, importReceipt.Status);
        Assert.Equal(2_480_000m, supplier.CurrentDebt);
        Assert.Equal(1, uow.BeginCount);
        Assert.Equal(1, uow.CommitCount);
        Assert.Equal(0, uow.RollbackCount);
        Assert.False(uow.HasActiveTransaction);
        supplierRepo.Verify(x => x.Update(supplier, uow), Times.Once);
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.WarehouseManager)]
    public void SupplierReturnService_CreateAndComplete_ShouldDeductBatchReduceDebtAndSaveCompleted(UserRole actorRole)
    {
        // Arrange
        var supplier = new Supplier("NCC01", "DHG Pharma", currentDebt: 2_000_000m, id: 1);
        var batch = new DrugBatch(
            drugId: 1,
            importReceiptId: 1,
            batchNumber: "LOT-RET-01",
            manufactureDate: FixedDate.AddMonths(-3),
            expiryDate: FixedDate.AddYears(1),
            initialQuantity: 50,
            quantityOnHand: 50,
            historicalCostPrice: 50_000m,
            id: 10);

        var returnRepo = new InMemorySupplierReturnRepository();
        var supplierRepo = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var uow = new FakeUnitOfWork();
        ICurrentUserContext userContext = CreateUserContext(2, "actor", actorRole);

        supplierRepo.Setup(x => x.GetById(1, uow)).Returns(supplier);
        supplierRepo.Setup(x => x.Update(supplier, uow));
        batchRepo.Setup(x => x.GetById(10, uow)).Returns(batch);
        batchRepo.Setup(x => x.Update(batch, uow));

        var service = new SupplierReturnService(returnRepo, supplierRepo.Object, batchRepo.Object, uow, userContext);

        // Act
        SupplierReturnReceipt receipt = service.CreateAndComplete(
            returnCode: "THNCC-01",
            supplierId: 1,
            reason: "Hàng cận date thỏa thuận trả lại",
            items: [new SupplierReturnItemInput(DrugBatchId: 10, Quantity: 12, UnitReturnPrice: 50_000m)],
            documentDate: FixedDate);

        // Assert
        Assert.Equal(DocumentStatus.Completed, receipt.Status);
        Assert.Equal(600_000m, receipt.TotalReturnAmount);
        Assert.Equal(38, batch.QuantityOnHand);
        Assert.Equal(1_400_000m, supplier.CurrentDebt);
        Assert.NotNull(returnRepo.GetById(receipt.Id));
        Assert.Equal(1, uow.BeginCount);
        Assert.Equal(1, uow.CommitCount);
        Assert.Equal(0, uow.RollbackCount);
    }

    [Fact]
    public void SupplierReturnService_CreateAndComplete_WhenQuantityExceedsStock_ShouldThrowAndRollback()
    {
        // Arrange
        var supplier = new Supplier("NCC01", "DHG Pharma", currentDebt: 1_000_000m, id: 1);
        var batch = new DrugBatch(
            drugId: 1,
            importReceiptId: 1,
            batchNumber: "LOT-RET-LOW",
            manufactureDate: FixedDate.AddMonths(-3),
            expiryDate: FixedDate.AddYears(1),
            initialQuantity: 20,
            quantityOnHand: 10,
            historicalCostPrice: 40_000m,
            id: 11);

        var returnRepo = new InMemorySupplierReturnRepository();
        var supplierRepo = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var uow = new FakeUnitOfWork();
        ICurrentUserContext userContext = CreateUserContext(2, "kho01", UserRole.WarehouseManager);

        supplierRepo.Setup(x => x.GetById(1, uow)).Returns(supplier);
        batchRepo.Setup(x => x.GetById(11, uow)).Returns(batch);

        var service = new SupplierReturnService(returnRepo, supplierRepo.Object, batchRepo.Object, uow, userContext);

        // Act & Assert
        Assert.Throws<InsufficientStockException>(() =>
            service.CreateAndComplete(
                returnCode: "THNCC-ERR",
                supplierId: 1,
                reason: "Trả vượt tồn kho",
                items: [new SupplierReturnItemInput(DrugBatchId: 11, Quantity: 11, UnitReturnPrice: 40_000m)],
                documentDate: FixedDate));

        Assert.Equal(10, batch.QuantityOnHand);
        Assert.Equal(1_000_000m, supplier.CurrentDebt);
        Assert.Empty(returnRepo.Search());
        Assert.Equal(1, uow.BeginCount);
        Assert.Equal(0, uow.CommitCount);
        Assert.Equal(1, uow.RollbackCount);
        Assert.False(uow.HasActiveTransaction);
    }

    [Fact]
    public void SupplierReturnService_Cancel_ByAdminWithin24Hours_ShouldRestoreStockAndSupplierDebtInTransaction()
    {
        // Arrange
        var supplier = new Supplier("NCC01", "DHG Pharma", currentDebt: 1_000_000m, id: 1);
        var batch = new DrugBatch(
            drugId: 1,
            importReceiptId: 1,
            batchNumber: "LOT-RET-CANCEL",
            manufactureDate: FixedDate.AddMonths(-3),
            expiryDate: FixedDate.AddYears(1),
            initialQuantity: 30,
            quantityOnHand: 30,
            historicalCostPrice: 40_000m,
            id: 12);

        var returnRepo = new InMemorySupplierReturnRepository();
        var supplierRepo = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var uow = new FakeUnitOfWork();
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(2, "kho01", "Thủ kho", UserRole.WarehouseManager);

        supplierRepo.Setup(x => x.GetById(1, uow)).Returns(supplier);
        supplierRepo.Setup(x => x.Update(supplier, uow));
        batchRepo.Setup(x => x.GetById(12, uow)).Returns(batch);
        batchRepo.Setup(x => x.Update(batch, uow));

        var service = new SupplierReturnService(returnRepo, supplierRepo.Object, batchRepo.Object, uow, userContext);
        SupplierReturnReceipt created = service.CreateAndComplete(
            returnCode: "THNCC-CAN",
            supplierId: 1,
            reason: "Xuất trả nhầm số lượng",
            items: [new SupplierReturnItemInput(DrugBatchId: 12, Quantity: 10, UnitReturnPrice: 40_000m)],
            documentDate: FixedDate);

        Assert.Equal(20, batch.QuantityOnHand);
        Assert.Equal(600_000m, supplier.CurrentDebt);

        // Act: Admin hủy đúng biên 24 giờ
        userContext.SetCurrentUser(1, "admin", "Quản trị viên", UserRole.Admin);
        SupplierReturnReceipt cancelled = service.Cancel(created.Id, "NCC không nhận lô này", FixedDate.AddHours(24));

        // Assert
        Assert.Equal(DocumentStatus.Cancelled, cancelled.Status);
        Assert.Equal(30, batch.QuantityOnHand);
        Assert.Equal(1_000_000m, supplier.CurrentDebt);
        Assert.Equal(2, uow.CommitCount);
        Assert.Equal(0, uow.RollbackCount);
    }

    [Fact]
    public void SupplierReturnService_Rbac_ShouldBlockPharmacistOnCreateAndWarehouseManagerOnCancel()
    {
        // Arrange
        var returnRepo = new InMemorySupplierReturnRepository();
        var supplierRepo = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var uow = new FakeUnitOfWork();
        var userContext = new CurrentUserContext();

        var service = new SupplierReturnService(returnRepo, supplierRepo.Object, batchRepo.Object, uow, userContext);

        // Act & Assert 1: Pharmacist bị chặn CreateAndComplete
        userContext.SetCurrentUser(3, "duocsi01", "Dược sĩ", UserRole.Pharmacist);
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.CreateAndComplete(
                "THNCC-RBAC",
                1,
                "Không có quyền",
                [new SupplierReturnItemInput(1, 1, 10_000m)],
                documentDate: FixedDate));

        // Act & Assert 2: WarehouseManager bị chặn Cancel (chỉ Admin)
        userContext.SetCurrentUser(2, "kho01", "Thủ kho", UserRole.WarehouseManager);
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.Cancel(1, "Không có quyền hủy", FixedDate.AddHours(1)));

        Assert.Equal(0, uow.BeginCount);
    }

    [Fact]
    public void DisposalReceipt_ShouldSupportDisposalTypesAndUpdateDisposalTypeInDraft()
    {
        // Arrange
        var expiredDoc = new DisposalReceipt("PXH-01", FixedDate, 2, "Hết hạn", disposalType: DisposalType.ExpiredOrDamaged);
        var recallDoc = new DisposalReceipt("PXH-02", FixedDate, 2, "Thu hồi Bộ Y tế", disposalType: DisposalType.MinistryRecall);
        var internalDoc = new DisposalReceipt("PXH-03", FixedDate, 2, "Xuất dùng nội bộ", disposalType: DisposalType.InternalUse);

        Assert.Equal(DisposalType.ExpiredOrDamaged, expiredDoc.DisposalType);
        Assert.Equal(DisposalType.MinistryRecall, recallDoc.DisposalType);
        Assert.Equal(DisposalType.InternalUse, internalDoc.DisposalType);

        // Act: UpdateDisposalType trong trạng thái Draft
        expiredDoc.UpdateDisposalType(DisposalType.MinistryRecall, FixedDate.AddMinutes(5));
        Assert.Equal(DisposalType.MinistryRecall, expiredDoc.DisposalType);

        expiredDoc.AddLineItem(batchId: 1, disposedQuantity: 5, historicalCostPrice: 20_000m, now: FixedDate);
        expiredDoc.Approve(approvedByUserId: 1, now: FixedDate.AddMinutes(10));

        // Assert: sau khi Completed không được sửa DisposalType
        Assert.Throws<InvalidStateTransitionException>(() =>
            expiredDoc.UpdateDisposalType(DisposalType.InternalUse, FixedDate.AddMinutes(15)));
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.WarehouseManager)]
    public void StockDisposalService_BalanceStockCount_ShouldHandlePositiveAndNegativeVarianceInTransaction(UserRole actorRole)
    {
        // Arrange
        var drug1 = new Drug("TH001", "Panadol Extra", 1, "Paracetamol", "Hộp", 65_000m, minimumStockLevel: 10, id: 1);
        var drug2 = new Drug("TH002", "Efferalgan", 1, "Paracetamol", "Hộp", 70_000m, minimumStockLevel: 10, id: 2);

        var batchPositive = new DrugBatch(1, 1, "LOT-POS", FixedDate.AddMonths(-2), FixedDate.AddYears(1), 30, 20, 40_000m, id: 101);
        var batchNegative = new DrugBatch(2, 1, "LOT-NEG", FixedDate.AddMonths(-2), FixedDate.AddYears(1), 30, 15, 50_000m, id: 102);

        var disposalRepo = new Mock<IDisposalReceiptRepository>(MockBehavior.Strict);
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var drugRepo = new Mock<IDrugRepository>(MockBehavior.Strict);
        var stockAdjustmentRepo = new InMemoryStockAdjustmentRepository();
        var uow = new FakeUnitOfWork();
        var eventBus = new FakeEventBus();
        ICurrentUserContext userContext = CreateUserContext(2, "actor", actorRole);

        batchRepo.Setup(x => x.GetById(101, uow)).Returns(batchPositive);
        batchRepo.Setup(x => x.GetById(102, uow)).Returns(batchNegative);
        batchRepo.Setup(x => x.Update(batchPositive, uow));
        batchRepo.Setup(x => x.Update(batchNegative, uow));
        drugRepo.Setup(x => x.GetById(1, null)).Returns(drug1);
        drugRepo.Setup(x => x.GetById(2, null)).Returns(drug2);
        batchRepo.Setup(x => x.GetSellableBatchesByDrugId(1, FixedDate, null)).Returns([batchPositive]);
        batchRepo.Setup(x => x.GetSellableBatchesByDrugId(2, FixedDate, null)).Returns([batchNegative]);

        var service = new StockDisposalService(
            disposalRepo.Object,
            batchRepo.Object,
            drugRepo.Object,
            uow,
            userContext,
            eventBus,
            stockAdjustmentRepo);

        var command = new CreateStockAdjustmentCommand(
            AdjustmentCode: "KKDC-TEST-01",
            DocumentDate: FixedDate,
            Reason: "Cân bằng kiểm kê cuối kỳ",
            Notes: "Lô 101 thừa 5, lô 102 thiếu 4",
            Items:
            [
                new StockAdjustmentLineInput(BatchId: 101, ActualQuantity: 25),
                new StockAdjustmentLineInput(BatchId: 102, ActualQuantity: 11)
            ]);

        // Act
        StockAdjustmentReceipt receipt = service.BalanceStockCount(command, FixedDate);

        // Assert
        Assert.Equal(DocumentStatus.Completed, receipt.Status);
        Assert.Equal(2, receipt.Items.Count);

        StockAdjustmentItem posItem = Assert.Single(receipt.Items, i => i.DrugBatchId == 101);
        Assert.Equal(20, posItem.SystemQuantity);
        Assert.Equal(25, posItem.ActualQuantity);
        Assert.Equal(5, posItem.QuantityDelta);

        StockAdjustmentItem negItem = Assert.Single(receipt.Items, i => i.DrugBatchId == 102);
        Assert.Equal(15, negItem.SystemQuantity);
        Assert.Equal(11, negItem.ActualQuantity);
        Assert.Equal(-4, negItem.QuantityDelta);

        Assert.Equal(25, batchPositive.QuantityOnHand);
        Assert.Equal(11, batchNegative.QuantityOnHand);
        Assert.NotNull(stockAdjustmentRepo.GetById(receipt.Id));
        Assert.Equal(1, uow.BeginCount);
        Assert.Equal(1, uow.CommitCount);
        Assert.Equal(0, uow.RollbackCount);
        Assert.Equal(2, eventBus.PublishedEvents.Count);
    }

    [Fact]
    public void StockDisposalService_BalanceStockCount_WhenPharmacist_ShouldThrowUnauthorizedAccessDomainException()
    {
        // Arrange
        var disposalRepo = new Mock<IDisposalReceiptRepository>(MockBehavior.Strict);
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var drugRepo = new Mock<IDrugRepository>(MockBehavior.Strict);
        var stockAdjustmentRepo = new InMemoryStockAdjustmentRepository();
        var uow = new FakeUnitOfWork();
        var eventBus = new FakeEventBus();
        ICurrentUserContext userContext = CreateUserContext(3, "duocsi01", UserRole.Pharmacist);

        var service = new StockDisposalService(
            disposalRepo.Object,
            batchRepo.Object,
            drugRepo.Object,
            uow,
            userContext,
            eventBus,
            stockAdjustmentRepo);

        var command = new CreateStockAdjustmentCommand(
            AdjustmentCode: "KKDC-RBAC",
            DocumentDate: FixedDate,
            Reason: "Thử cân bằng kho trái quyền",
            Notes: null,
            Items: [new StockAdjustmentLineInput(101, 25)]);

        // Act & Assert
        Assert.Throws<UnauthorizedAccessDomainException>(() => service.BalanceStockCount(command, FixedDate));
        Assert.Equal(0, uow.BeginCount);
    }
}
