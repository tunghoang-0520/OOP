using Moq;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.UnitTests.Inventory;

public sealed class InventoryServiceAndObserverUnitTests
{
    private static readonly DateTime FixedDate = new(2026, 12, 1, 9, 0, 0);

    private sealed class InMemoryEventBus : IPharmacyEventBus
    {
        private readonly Dictionary<Type, List<object>> _subscribers = new();
        public List<object> PublishedEvents { get; } = new();

        public void Subscribe<TEvent>(IPharmacyEventObserver<TEvent> observer)
        {
            if (!_subscribers.TryGetValue(typeof(TEvent), out List<object>? list))
            {
                list = new List<object>();
                _subscribers[typeof(TEvent)] = list;
            }
            if (!list.Contains(observer))
            {
                list.Add(observer);
            }
        }

        public void Unsubscribe<TEvent>(IPharmacyEventObserver<TEvent> observer)
        {
            if (_subscribers.TryGetValue(typeof(TEvent), out List<object>? list))
            {
                list.Remove(observer);
            }
        }

        public void Publish<TEvent>(TEvent domainEvent)
        {
            PublishedEvents.Add(domainEvent!);
            if (_subscribers.TryGetValue(typeof(TEvent), out List<object>? list))
            {
                foreach (object sub in list.ToList())
                {
                    ((IPharmacyEventObserver<TEvent>)sub).Handle(domainEvent);
                }
            }
        }
    }

    private sealed class StubExporter(string formatCode, string displayName, string fileExtension) : IReportExporter
    {
        public string FormatCode { get; } = formatCode;
        public string DisplayName { get; } = displayName;
        public string FileExtension { get; } = fileExtension;

        public void Export(ReportExportRequest request, string outputFilePath)
        {
        }
    }

    private static Drug CreateDrug(int id = 1, bool isActive = true, int minStock = 10) =>
        new("TH001", "Paracetamol 500mg", "Paracetamol", "Viên", 1_000m, minStock, isActive, id);

    private static DrugBatch CreateBatch(int id, int drugId, DateTime expiry, int initialQty, int onHand, BatchStatus status = BatchStatus.Active) =>
        new(drugId, 1, $"LOT-{id}", new DateTime(2026, 1, 1), expiry, initialQty, onHand, 600m, status, id, FixedDate.AddMonths(-2));

    [Fact]
    public void InventoryService_AllocateAndDeductFefo_WithoutActiveTransaction_ShouldThrowBusinessRule()
    {
        // Arrange
        var drugRepo = new Mock<IDrugRepository>(MockBehavior.Strict);
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        uow.Setup(x => x.HasActiveTransaction).Returns(false);

        var service = new InventoryService(drugRepo.Object, batchRepo.Object, new FefoAllocator(), new InMemoryEventBus());

        // Act & Assert
        Assert.Throws<BusinessRuleException>(() =>
            service.AllocateAndDeductFefo(1, 5, FixedDate, uow.Object));
    }

    [Fact]
    public void InventoryService_AllocateAndDeductFefo_WhenDrugInactiveOrMissing_ShouldThrowBusinessRule()
    {
        // Arrange
        var drugRepo = new Mock<IDrugRepository>();
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(x => x.HasActiveTransaction).Returns(true);

        drugRepo.Setup(x => x.GetById(99, uow.Object)).Returns((Drug?)null);
        drugRepo.Setup(x => x.GetById(2, uow.Object)).Returns(CreateDrug(id: 2, isActive: false));

        var service = new InventoryService(drugRepo.Object, batchRepo.Object, new FefoAllocator(), new InMemoryEventBus());

        // Act & Assert
        Assert.Throws<BusinessRuleException>(() => service.AllocateAndDeductFefo(99, 5, FixedDate, uow.Object));
        Assert.Throws<BusinessRuleException>(() => service.AllocateAndDeductFefo(2, 5, FixedDate, uow.Object));
    }

    [Fact]
    public void InventoryService_AllocateAndDeductFefo_ShouldPersistUpdatedBatchAndPublishStockEvent()
    {
        // Arrange
        Drug drug = CreateDrug(id: 1, minStock: 15);
        DrugBatch earlier = CreateBatch(10, 1, FixedDate.AddDays(40), initialQty: 50, onHand: 10);
        DrugBatch later = CreateBatch(11, 1, FixedDate.AddDays(120), initialQty: 50, onHand: 20);

        var drugRepo = new Mock<IDrugRepository>();
        var batchRepo = new Mock<IDrugBatchRepository>();
        var uow = new Mock<IUnitOfWork>();
        var eventBus = new InMemoryEventBus();

        uow.Setup(x => x.HasActiveTransaction).Returns(true);
        drugRepo.Setup(x => x.GetById(1, uow.Object)).Returns(drug);
        batchRepo.Setup(x => x.GetSellableBatchesByDrugId(1, FixedDate, uow.Object)).Returns([later, earlier]);

        var service = new InventoryService(drugRepo.Object, batchRepo.Object, new FefoAllocator(), eventBus);

        // Act
        IReadOnlyList<BatchAllocationResult> result = service.AllocateAndDeductFefo(1, 12, FixedDate, uow.Object);

        // Assert
        Assert.Equal(2, result.Count);
        batchRepo.Verify(x => x.Update(earlier, uow.Object), Times.Once);
        batchRepo.Verify(x => x.Update(later, uow.Object), Times.Once);

        StockChangedEvent published = Assert.IsType<StockChangedEvent>(Assert.Single(eventBus.PublishedEvents));
        Assert.Equal(1, published.DrugId);
        Assert.Equal(18, published.CurrentStockQuantity);
        Assert.Equal(later.ExpiryDate, published.NearestExpiryDate);
    }

    [Fact]
    public void InventoryService_RestoreBatchStock_ShouldReactivateDepletedBatchAndPublishEvent()
    {
        // Arrange (simulates TV2 invoice cancellation / return restoring stock)
        Drug drug = CreateDrug(id: 1, minStock: 10);
        DrugBatch depleted = CreateBatch(50, 1, FixedDate.AddDays(90), initialQty: 30, onHand: 0, status: BatchStatus.Depleted);

        var drugRepo = new Mock<IDrugRepository>();
        var batchRepo = new Mock<IDrugBatchRepository>();
        var uow = new Mock<IUnitOfWork>();
        var eventBus = new InMemoryEventBus();

        uow.Setup(x => x.HasActiveTransaction).Returns(true);
        batchRepo.Setup(x => x.GetById(50, uow.Object)).Returns(depleted);
        drugRepo.Setup(x => x.GetById(1, uow.Object)).Returns(drug);
        batchRepo.Setup(x => x.GetSellableBatchesByDrugId(1, It.IsAny<DateTime>(), uow.Object)).Returns([depleted]);

        var service = new InventoryService(drugRepo.Object, batchRepo.Object, new FefoAllocator(), eventBus);

        // Act
        service.RestoreBatchStock([new BatchRestoreRequest(50, 5), new BatchRestoreRequest(50, 7)], uow.Object);

        // Assert (quantities aggregated per batchId: 5 + 7 = 12)
        Assert.Equal(12, depleted.QuantityOnHand);
        Assert.Equal(BatchStatus.Active, depleted.Status);
        batchRepo.Verify(x => x.Update(depleted, uow.Object), Times.Once);
        Assert.IsType<StockChangedEvent>(Assert.Single(eventBus.PublishedEvents));
    }

    [Fact]
    public void InventoryService_SearchAvailableDrugs_ShouldExcludeInactiveAndDelegateKeyword()
    {
        // Arrange
        var drugRepo = new Mock<IDrugRepository>();
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var expected = new List<DrugSummaryDto>
        {
            new(
                DrugId: 1,
                DrugCode: "TH001",
                DrugName: "Paracetamol",
                ActiveIngredient: "Paracetamol",
                Unit: "Viên",
                ListPrice: 1_000m,
                MinimumStockLevel: 10,
                TotalAvailableStock: 100,
                IsActive: true,
                Barcode: "8931")
        };
        drugRepo.Setup(x => x.Search("para", false, false, null, null, null)).Returns(expected);

        var service = new InventoryService(drugRepo.Object, batchRepo.Object, new FefoAllocator(), new InMemoryEventBus());

        // Act
        IReadOnlyList<DrugSummaryDto> result = service.SearchAvailableDrugs("para");

        // Assert
        Assert.Single(result);
        Assert.Equal("TH001", result[0].DrugCode);
    }

    [Fact]
    public void LowStockAlertObserver_Lifecycle_WarningCriticalClearAndDetach()
    {
        // Arrange
        var bus = new InMemoryEventBus();
        int changeNotifications = 0;
        using var observer = new LowStockAlertObserver(bus);
        observer.AlertsChanged += _ => changeNotifications++;

        // Act 1 — stock at exact minimum raises Warning
        bus.Publish(new StockChangedEvent(1, "Para", 10, 10, "Sale", FixedDate));
        InventoryAlertItem warning = Assert.Single(observer.GetCurrentAlerts());
        Assert.Equal(InventoryAlertSeverity.Warning, warning.Severity);

        // Act 2 — stock reaches zero escalates to Critical
        bus.Publish(new StockChangedEvent(1, "Para", 0, 10, "Sale", FixedDate.AddMinutes(1)));
        InventoryAlertItem critical = Assert.Single(observer.GetCurrentAlerts());
        Assert.Equal(InventoryAlertSeverity.Critical, critical.Severity);

        // Act 3 — stock replenished above minimum clears alert
        bus.Publish(new StockChangedEvent(1, "Para", 11, 10, "Import", FixedDate.AddMinutes(2)));
        Assert.Empty(observer.GetCurrentAlerts());
        Assert.Equal(3, changeNotifications);

        // Act 4 — after Detach, further events are ignored
        observer.Detach();
        bus.Publish(new StockChangedEvent(1, "Para", 0, 10, "Sale", FixedDate.AddMinutes(3)));
        Assert.Empty(observer.GetCurrentAlerts());
        Assert.Equal(3, changeNotifications);
    }

    [Fact]
    public void NearExpiryAlertObserver_BoundariesAndCrossModuleInvoiceEventAndDetach()
    {
        // Arrange
        var bus = new InMemoryEventBus();
        using var observer = new NearExpiryAlertObserver(bus, warningDays: 30);

        // Act 1 — exactly 30 days remaining raises Warning
        bus.Publish(new StockChangedEvent(1, "Amox", 20, 5, "Import", FixedDate, FixedDate.AddDays(30)));
        Assert.Equal(InventoryAlertSeverity.Warning, Assert.Single(observer.GetCurrentAlerts()).Severity);

        // Act 2 — 0 days remaining escalates to Critical
        bus.Publish(new StockChangedEvent(1, "Amox", 20, 5, "Check", FixedDate, FixedDate));
        Assert.Equal(InventoryAlertSeverity.Critical, Assert.Single(observer.GetCurrentAlerts()).Severity);

        // Act 3 — 31 days remaining clears alert
        bus.Publish(new StockChangedEvent(1, "Amox", 20, 5, "Import", FixedDate, FixedDate.AddDays(31)));
        Assert.Empty(observer.GetCurrentAlerts());

        // Act 4 — handles TV2 cross-module InvoiceCompletedEvent
        DateTime completedAt = FixedDate.AddHours(1);
        bus.Publish(new InvoiceCompletedEvent(7, "HD-TV2-007", 3, 150_000m, completedAt));
        Assert.Equal("HD-TV2-007", observer.LastInvoiceCode);
        Assert.Equal(completedAt, observer.LastInvoiceCompletedAt);

        // Act 5 — Detach stops both StockChangedEvent and InvoiceCompletedEvent
        observer.Detach();
        bus.Publish(new StockChangedEvent(1, "Amox", 5, 10, "Sale", FixedDate, FixedDate));
        bus.Publish(new InvoiceCompletedEvent(8, "HD-TV2-008", 3, 50_000m, completedAt.AddMinutes(5)));
        Assert.Empty(observer.GetCurrentAlerts());
        Assert.Equal("HD-TV2-007", observer.LastInvoiceCode);
    }

    [Fact]
    public void NearExpiryAlertObserver_Constructor_NonPositiveWarningDays_ShouldThrow()
    {
        // Arrange
        var bus = new InMemoryEventBus();

        // Act & Assert
        Assert.Throws<ValidationDomainException>(() => new NearExpiryAlertObserver(bus, warningDays: 0));
        Assert.Throws<ValidationDomainException>(() => new NearExpiryAlertObserver(bus, warningDays: -10));
    }

    [Fact]
    public void ReportExporterFactory_OcpRegistrationAndValidation_ShouldWorkCaseInsensitively()
    {
        // Arrange
        var factory = new ReportExporterFactory([new StubExporter("EXCEL", "Excel (.xlsx)", "xlsx")]);

        // Act — extend factory at runtime with a new CSV exporter (OCP)
        factory.Register(new StubExporter("CSV", "CSV (.csv)", "csv"));
        IReportExporter csv = factory.Create("csv");
        IReadOnlyList<ReportFormatOption> formats = factory.GetSupportedFormats();

        // Assert
        Assert.Equal("CSV", csv.FormatCode);
        Assert.True(factory.Supports("excel"));
        Assert.True(factory.Supports("CSV"));
        Assert.False(factory.Supports("XML"));
        Assert.Equal([".csv", ".xlsx"], formats.Select(f => f.FileExtension).ToArray());

        Assert.Throws<ValidationDomainException>(() => factory.Create("   "));
        Assert.Throws<BusinessRuleException>(() => factory.Create("YAML"));
        Assert.Throws<ValidationDomainException>(() => factory.Register("", "Empty", ".txt", () => csv));
    }
}
