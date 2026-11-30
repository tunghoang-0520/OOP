# Biểu đồ lớp (Class Diagram) — `PharmacyManagement`

## 1. Biểu đồ lớp Domain & Core Contracts (OOP Hierarchy)

```mermaid
classDiagram
    direction TB

    class BaseEntity {
        <<abstract>>
        +int Id
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +SetId(int id) void
        +MarkUpdated(DateTime now) void
    }

    class BaseDocument {
        <<abstract>>
        +string DocumentCode
        +DateTime DocumentDate
        +int CreatedByUserId
        +DocumentStatus Status
        +string Notes
        +string DocumentTypeCode*
        +CalculateTotalAmount()* decimal
        +ValidateBusinessInvariants() void
        +GetLedgerSummary() DocumentLedgerSummary
    }

    class PersonBase {
        <<abstract>>
        +string Code
        +string FullName
        +string PhoneNumber
        +string Email
        +string Address
        +bool IsActive
        +UpdateContactInfo(...) void
        +GetDisplayProfile() string
        +GetContactSummary() string
    }

    class Drug {
        +string DrugCode
        +string DrugName
        +int DrugGroupId
        +string ActiveIngredient
        +string Unit
        +decimal ListPrice
        +int MinimumStockLevel
        +bool IsPrescriptionOnly
        +bool IsActive
        +IsBelowMinimumStock(int currentStock) bool
        +ContainsActiveIngredient(string allergen) bool
    }

    class User {
        +string Username
        +string PasswordHash
        +UserRole Role
        +CreateWithPlainPassword(...) User
        +VerifyPassword(string plain, IPasswordHasher hasher) bool
        +EnsureAccountActive() void
    }

    class DrugCategory {
        +string GroupCode
        +string GroupName
        +bool IsActive
    }

    class Supplier {
        +string TaxCode
        +decimal CurrentDebt
        +IncreaseDebt(decimal amount) void
        +DecreaseDebt(decimal amount) void
    }

    class DrugBatch {
        +int DrugId
        +int ImportReceiptId
        +string BatchNumber
        +DateTime ManufactureDate
        +DateTime ExpiryDate
        +int InitialQuantity
        +int QuantityOnHand
        +decimal HistoricalCostPrice
        +BatchStatus Status
        +IsSellableAt(DateTime saleDate) bool
        +DeductStock(int qty, DateTime saleDate) void
        +RestoreStock(int qty) void
        +ReverseRestoredStock(int qty) void
        +MarkExpired(DateTime refDate) void
    }

    class ImportReceipt {
        +int SupplierId
        +AddLineItem(...) ImportReceiptItem
        +Approve(DateTime now) IReadOnlyList~DrugBatch~
        +Cancel(bool hasUsedBatches, string reason) void
        +CalculateTotalAmount() decimal
    }

    class ImportReceiptItem {
        +int ImportReceiptId
        +int DrugId
        +string BatchNumber
        +DateTime ExpiryDate
        +int Quantity
        +decimal UnitImportPrice
        +ValidateShelfLifeForImport(DateTime importDate) void
    }

    class DisposalReceipt {
        +string DisposalReason
        +int ApprovedByUserId
        +DateTime ApprovedAt
        +Approve(int approvedByUserId) void
        +CalculateTotalAmount() decimal
    }

    class DisposalReceiptItem {
        +int DisposalReceiptId
        +int BatchId
        +int DisposedQuantity
        +decimal HistoricalCostPrice
    }

    class SupplierDebtPayment {
        +int SupplierId
        +decimal PaymentAmount
        +PaymentMethod PaymentMethod
        +Complete(decimal currentDebt) void
        +Cancel(UserRole role, int userId, DateTime time, string reason) void
    }

    class Customer {
        +DateTime DateOfBirth
        +string AllergyHistory
        +int LoyaltyPoints
        +CustomerTier MemberTier
        +EarnPoints(decimal paidAmount) int
        +DeductPoints(int points) int
        +EnsureNoAllergyConflict(string activeIngredient) void
    }

    class Promotion {
        +string PromotionCode
        +string ProgramName
        +PromotionDiscountType DiscountType
        +decimal DiscountValue
        +decimal MinOrderAmount
        +DateTime StartDate
        +DateTime EndDate
        +bool IsActive
        +IsEffectiveOn(DateTime saleDate) bool
        +CalculateDiscountAmount(DateTime saleDate, decimal subtotal) decimal
    }

    class Prescription {
        +int CustomerId
        +string PrescribingDoctor
        +string MedicalFacility
        +string Diagnosis
        +DateTime PrescriptionDate
        +DateTime ExpiryDate
        +PrescriptionStatus PrescriptionStatus
        +EnsureValidForDispensing(DateTime asOfDate) void
        +ValidateMatchesSaleItems(...) void
    }

    class PrescriptionItem {
        +int PrescriptionId
        +int DrugId
        +int PrescribedQuantity
        +string Dosage
        +CanDispenseQuantity(int requestedQty) bool
    }

    class Invoice {
        +int CustomerId
        +int PrescriptionId
        +PaymentMethod PaymentMethod
        +string DiscountStrategyCode
        +decimal Subtotal
        +decimal DiscountAmount
        +decimal TotalAmount
        +int EarnedPoints
        +AddLineItem(...) InvoiceItem
        +ApplyDiscount(IDiscountStrategy strategy, Customer customer) decimal
    }

    class InvoiceItem {
        +int InvoiceId
        +int DrugId
        +int BatchId
        +int Quantity
        +decimal HistoricalUnitPrice
        +decimal HistoricalCostPrice
        +CalculateGrossProfit() decimal
    }

    class ReturnReceipt {
        +int OriginalInvoiceId
        +int CustomerId
        +ReturnExchangeType TransactionType
        +string Reason
        +decimal TotalRefundAmount
        +EnsureWithinReturnWindow(DateTime invoiceDate) void
        +Complete(DateTime now) void
    }

    class ReturnReceiptItem {
        +int ReturnDocumentId
        +int DrugId
        +int BatchId
        +int ReturnedQuantity
        +decimal HistoricalRefundUnitPrice
        +bool RestockToInventory
    }

    BaseEntity <|-- BaseDocument
    BaseEntity <|-- PersonBase
    BaseEntity <|-- Drug
    BaseEntity <|-- DrugCategory
    BaseEntity <|-- DrugBatch
    BaseEntity <|-- Promotion

    PersonBase <|-- User
    PersonBase <|-- Supplier
    PersonBase <|-- Customer

    BaseDocument <|-- ImportReceipt
    BaseDocument <|-- DisposalReceipt
    BaseDocument <|-- SupplierDebtPayment
    BaseDocument <|-- Prescription
    BaseDocument <|-- Invoice
    BaseDocument <|-- ReturnReceipt

    ImportReceipt *-- ImportReceiptItem
    DisposalReceipt *-- DisposalReceiptItem
    Prescription *-- PrescriptionItem
    Invoice *-- InvoiceItem
    ReturnReceipt *-- ReturnReceiptItem

    DrugCategory "1" --> "*" Drug
    Drug "1" --> "*" DrugBatch
    Supplier "1" --> "*" ImportReceipt
    Supplier "1" --> "*" SupplierDebtPayment
    Customer "1" --> "*" Prescription
    Customer "1" --> "*" Invoice
    Prescription "0..1" --> "*" Invoice
    Invoice "1" --> "*" ReturnReceipt
```

---

## 2. Biểu đồ lớp 4 Mẫu GoF & Cross-Module Services

```mermaid
classDiagram
    direction LR

    class IInventoryService {
        <<interface>>
        +AllocateAndDeductFefo(int drugId, int qty, DateTime saleDate, IUnitOfWork uow) IReadOnlyList~BatchAllocationResult~
        +RestoreBatchStock(IReadOnlyList~BatchRestoreRequest~ items, IUnitOfWork uow) void
        +DeductSpecificBatchStock(IReadOnlyList~BatchDeductRequest~ items, DateTime referenceDate, IUnitOfWork uow) void
    }

    class IInventoryQueryService {
        <<interface>>
        +GetDrugInfo(int drugId) DrugSummaryDto
        +SearchAvailableDrugs(...) IReadOnlyList~DrugSummaryDto~
    }

    class IUnitOfWork {
        <<interface>>
        +BeginTransaction() void
        +Commit() void
        +Rollback() void
    }

    class InventoryService {
        +AllocateAndDeductFefo(...) IReadOnlyList~BatchAllocationResult~
        +RestoreBatchStock(...) void
        +DeductSpecificBatchStock(...) void
        +GetDrugInfo(int drugId) DrugSummaryDto
        +SearchAvailableDrugs(...) IReadOnlyList~DrugSummaryDto~
    }

    class FefoAllocator {
        +Allocate(int drugId, int qty, DateTime saleDate, IEnumerable~DrugBatch~ batches) IReadOnlyList~BatchAllocationResult~
    }

    class SqlUnitOfWork {
        +BeginTransaction() void
        +Commit() void
        +Rollback() void
    }

    IInventoryService <|.. InventoryService
    IInventoryQueryService <|.. InventoryService
    IUnitOfWork <|.. SqlUnitOfWork
    InventoryService --> FefoAllocator : uses

    class PharmacyCheckoutFacade {
        <<Facade>>
        +CompleteSale(CompleteSaleRequest request) CompleteSaleResult
        +CancelInvoice(int invoiceId, string reason) Invoice
    }

    class ReturnExchangeService {
        +CreateAndCompleteReturn(CreateReturnExchangeRequest request) ReturnExchangeResult
    }

    PharmacyCheckoutFacade --> IInventoryService
    PharmacyCheckoutFacade --> IInventoryQueryService
    PharmacyCheckoutFacade --> IUnitOfWork
    PharmacyCheckoutFacade --> DiscountStrategyResolver
    PharmacyCheckoutFacade --> IPharmacyEventBus
    ReturnExchangeService --> IInventoryService
    ReturnExchangeService --> IUnitOfWork
    ReturnExchangeService --> IPharmacyEventBus

    class IDiscountStrategy {
        <<interface>>
        +string Code
        +string DisplayName
        +CalculateDiscount(Invoice invoice, Customer customer) decimal
    }

    class DiscountStrategyResolver {
        +Resolve(string code) IDiscountStrategy
        +GetAllStrategiesWithCatalogPromotions(DateTime asOfDate) IReadOnlyList~IDiscountStrategy~
    }

    class NoDiscountStrategy
    class MemberTierDiscountStrategy
    class BulkOrderDiscountStrategy
    class NearExpiryClearanceStrategy
    class CatalogPromotionDiscountStrategy {
        +Promotion Promotion
    }

    IDiscountStrategy <|.. NoDiscountStrategy
    IDiscountStrategy <|.. MemberTierDiscountStrategy
    IDiscountStrategy <|.. BulkOrderDiscountStrategy
    IDiscountStrategy <|.. NearExpiryClearanceStrategy
    IDiscountStrategy <|.. CatalogPromotionDiscountStrategy
    DiscountStrategyResolver o-- IDiscountStrategy

    class IPharmacyEventBus {
        <<interface>>
        +Subscribe~TEvent~(IPharmacyEventObserver~TEvent~ observer) void
        +Unsubscribe~TEvent~(IPharmacyEventObserver~TEvent~ observer) void
        +Publish~TEvent~(TEvent domainEvent) void
    }

    class IPharmacyEventObserver~TEvent~ {
        <<interface>>
        +Handle(TEvent domainEvent) void
    }

    class PharmacyEventBus
    class LowStockAlertObserver {
        +GetCurrentAlerts() IReadOnlyList~InventoryAlertItem~
    }
    class NearExpiryAlertObserver {
        +GetCurrentAlerts() IReadOnlyList~InventoryAlertItem~
    }
    class DashboardMetricsObserver {
        +GetSnapshot() DashboardMetricsSnapshot
    }

    IPharmacyEventBus <|.. PharmacyEventBus
    IPharmacyEventObserver <|.. LowStockAlertObserver
    IPharmacyEventObserver <|.. NearExpiryAlertObserver
    IPharmacyEventObserver <|.. DashboardMetricsObserver
    PharmacyEventBus ..> IPharmacyEventObserver : notifies

    class IReportExporter {
        <<interface>>
        +string FormatCode
        +string DisplayName
        +string FileExtension
        +Export(ReportExportRequest request, string outputPath) void
    }

    class ReportExporterFactory {
        <<Factory Method>>
        +Register(IReportExporter exporter) void
        +Create(string formatCode) IReportExporter
        +GetSupportedFormats() IReadOnlyList~ReportFormatOption~
    }

    class ExcelReportExporter
    class PdfReportExporter

    IReportExporter <|.. ExcelReportExporter
    IReportExporter <|.. PdfReportExporter
    ReportExporterFactory o-- IReportExporter
```
