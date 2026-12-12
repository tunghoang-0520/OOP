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

public sealed class SupplierReturnTests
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
        private readonly FakeUnitOfWork _uow;

        public FakeEventBus(FakeUnitOfWork uow)
        {
            _uow = uow;
        }

        public List<(object? Event, bool HadActiveTransaction, int CommitCountAtPublish)> PublishedEvents { get; } = new();

        public void Subscribe<TEvent>(IPharmacyEventObserver<TEvent> observer) { }

        public void Unsubscribe<TEvent>(IPharmacyEventObserver<TEvent> observer) { }

        public void Publish<TEvent>(TEvent domainEvent)
        {
            PublishedEvents.Add((domainEvent, _uow.HasActiveTransaction, _uow.CommitCount));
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

    private static ICurrentUserContext CreateUserContext(int userId, string username, UserRole role)
    {
        var context = new CurrentUserContext();
        context.SetCurrentUser(userId, username, $"User {username}", role);
        return context;
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.WarehouseManager)]
    public void SupplierReturnService_CreateAndComplete_ShouldDeductBatchReduceDebtAndPublishEventAfterCommit(UserRole actorRole)
    {
        // Arrange
        var supplier = new Supplier("NCC01", "DHG Pharma", currentDebt: 2_000_000m, id: 1);
        var drug = new Drug("TH001", "Paracetamol 500mg", 1, "Paracetamol", "Hộp", 65_000m, minimumStockLevel: 10, id: 1);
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
        var drugRepo = new Mock<IDrugRepository>(MockBehavior.Strict);
        var uow = new FakeUnitOfWork();
        var eventBus = new FakeEventBus(uow);
        ICurrentUserContext userContext = CreateUserContext(2, "actor", actorRole);

        supplierRepo.Setup(x => x.GetById(1, uow)).Returns(supplier);
        supplierRepo.Setup(x => x.Update(supplier, uow));
        batchRepo.Setup(x => x.GetById(10, uow)).Returns(batch);
        batchRepo.Setup(x => x.Update(batch, uow));
        drugRepo.Setup(x => x.GetById(1, null)).Returns(drug);
        batchRepo.Setup(x => x.GetSellableBatchesByDrugId(1, FixedDate, null)).Returns([batch]);

        var service = new SupplierReturnService(
            returnRepo,
            supplierRepo.Object,
            batchRepo.Object,
            uow,
            userContext,
            drugRepo: drugRepo.Object,
            eventBus: eventBus);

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

        var published = Assert.Single(eventBus.PublishedEvents);
        StockChangedEvent stockEvent = Assert.IsType<StockChangedEvent>(published.Event);
        Assert.False(published.HadActiveTransaction);
        Assert.Equal(1, published.CommitCountAtPublish);
        Assert.Equal(1, stockEvent.DrugId);
        Assert.Equal(38, stockEvent.CurrentStockQuantity);
    }

    [Fact]
    public void SupplierReturnService_CreateAndComplete_WhenQuantityExceedsStock_ShouldThrowRollbackAndNotPublishEvent()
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
        var drugRepo = new Mock<IDrugRepository>(MockBehavior.Strict);
        var uow = new FakeUnitOfWork();
        var eventBus = new FakeEventBus(uow);
        ICurrentUserContext userContext = CreateUserContext(2, "kho01", UserRole.WarehouseManager);

        supplierRepo.Setup(x => x.GetById(1, uow)).Returns(supplier);
        batchRepo.Setup(x => x.GetById(11, uow)).Returns(batch);

        var service = new SupplierReturnService(
            returnRepo,
            supplierRepo.Object,
            batchRepo.Object,
            uow,
            userContext,
            drugRepo: drugRepo.Object,
            eventBus: eventBus);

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
        Assert.Empty(eventBus.PublishedEvents);
        Assert.Equal(1, uow.BeginCount);
        Assert.Equal(0, uow.CommitCount);
        Assert.Equal(1, uow.RollbackCount);
        Assert.False(uow.HasActiveTransaction);
    }

    [Fact]
    public void SupplierReturnService_Cancel_ByAdminWithin24Hours_ShouldRestoreStockDebtAndPublishEventAfterCommit()
    {
        // Arrange
        var supplier = new Supplier("NCC01", "DHG Pharma", currentDebt: 2_000_000m, id: 1);
        var drug = new Drug("TH001", "Paracetamol 500mg", 1, "Paracetamol", "Hộp", 65_000m, minimumStockLevel: 10, id: 1);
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
        var drugRepo = new Mock<IDrugRepository>(MockBehavior.Strict);
        var uow = new FakeUnitOfWork();
        var eventBus = new FakeEventBus(uow);
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(2, "kho01", "Thủ kho", UserRole.WarehouseManager);

        DateTime cancelAt = FixedDate.AddHours(24);
        supplierRepo.Setup(x => x.GetById(1, uow)).Returns(supplier);
        supplierRepo.Setup(x => x.Update(supplier, uow));
        batchRepo.Setup(x => x.GetById(12, uow)).Returns(batch);
        batchRepo.Setup(x => x.Update(batch, uow));
        drugRepo.Setup(x => x.GetById(1, null)).Returns(drug);
        batchRepo.Setup(x => x.GetSellableBatchesByDrugId(1, FixedDate, null)).Returns([]);
        batchRepo.Setup(x => x.GetSellableBatchesByDrugId(1, cancelAt, null)).Returns([batch]);

        var service = new SupplierReturnService(
            returnRepo,
            supplierRepo.Object,
            batchRepo.Object,
            uow,
            userContext,
            drugRepo: drugRepo.Object,
            eventBus: eventBus);

        // Return full batch (30/30) so batch transitions to Depleted and can still be restored on cancel
        SupplierReturnReceipt created = service.CreateAndComplete(
            returnCode: "THNCC-CAN",
            supplierId: 1,
            reason: "Xuất trả toàn bộ lô nhầm",
            items: [new SupplierReturnItemInput(DrugBatchId: 12, Quantity: 30, UnitReturnPrice: 40_000m)],
            documentDate: FixedDate);

        Assert.Equal(0, batch.QuantityOnHand);
        Assert.Equal(BatchStatus.Depleted, batch.Status);
        Assert.Equal(800_000m, supplier.CurrentDebt);

        // Act: Admin cancels exactly at the 24-hour boundary
        userContext.SetCurrentUser(1, "admin", "Quản trị viên", UserRole.Admin);
        SupplierReturnReceipt cancelled = service.Cancel(created.Id, "NCC không nhận lô này", cancelAt);

        // Assert
        Assert.Equal(DocumentStatus.Cancelled, cancelled.Status);
        Assert.Equal(30, batch.QuantityOnHand);
        Assert.Equal(BatchStatus.Active, batch.Status);
        Assert.Equal(2_000_000m, supplier.CurrentDebt);
        Assert.Equal(2, uow.CommitCount);
        Assert.Equal(0, uow.RollbackCount);
        Assert.Equal(2, eventBus.PublishedEvents.Count);
        Assert.False(eventBus.PublishedEvents[1].HadActiveTransaction);
        Assert.Equal(2, eventBus.PublishedEvents[1].CommitCountAtPublish);
    }

    [Fact]
    public void SupplierReturnService_Rbac_ShouldBlockPharmacistOnCreateAndWarehouseManagerOnCancelEvenInDynamicImportsScope()
    {
        // Arrange
        var returnRepo = new InMemorySupplierReturnRepository();
        var supplierRepo = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var uow = new FakeUnitOfWork();
        var userContext = new CurrentUserContext();

        var service = new SupplierReturnService(returnRepo, supplierRepo.Object, batchRepo.Object, uow, userContext);

        // Act & Assert 1: Pharmacist is blocked from CreateAndComplete
        userContext.SetCurrentUser(3, "duocsi01", "Dược sĩ", UserRole.Pharmacist);
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.CreateAndComplete(
                "THNCC-RBAC",
                1,
                "Không có quyền",
                [new SupplierReturnItemInput(1, 1, 10_000m)],
                documentDate: FixedDate));

        // Act & Assert 2: WarehouseManager is blocked from Cancel (Admin-only guard cannot be escalated by dynamic RBAC scope)
        userContext.SetCurrentUser(2, "kho01", "Thủ kho", UserRole.WarehouseManager);
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.Cancel(1, "Không có quyền hủy", FixedDate.AddHours(1)));

        using (RoleGuard.BeginDynamicFeatureScope([UserRole.Admin, UserRole.WarehouseManager]))
        {
            Assert.Throws<UnauthorizedAccessDomainException>(() =>
                service.Cancel(1, "Không được vượt quyền qua phạm vi imports", FixedDate.AddHours(1)));
        }

        Assert.Equal(0, uow.BeginCount);
    }
}
