# Sơ đồ Lớp UML Tổng thể (UML Class Diagram — 50 Lớp & Interface Thực chất)

> Đồng bộ **1–1 tuyệt đối** với mã nguồn C# trên nhánh `main` và Composition Root [`PharmacyComposition.cs`](../../src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs).  
> Đáp ứng tiêu chí **`4.1`**, **`4.4`**, **`4.5`**, **`4.6`** của [Checklist_BTL_HTTTQL_v2026.md](../Checklist_BTL_HTTTQL_v2026.md).

## 1. Thống kê tổng quan & Quy tắc đếm lớp thực chất

| Phân hệ / Tầng | Số lớp / interface | Phạm vi thực chất |
| :--- | :---: | :--- |
| **`Pharmacy.Shared`** (`[Shared]`) | **14** | 3 abstract base classes (`BaseEntity`, `BaseDocument`, `PersonBase`), 3 Domain Entities dùng chung (`Drug`, `DrugUnitConversion`, `User`), 8 Interfaces hợp đồng/bảo mật |
| **`Pharmacy.Inventory`** (`[TV1]`) | **16** | 7 Domain Entities, 5 Services (`FefoAllocator`, `InventoryService`, `ProcurementService`, `StockDisposalService`, `SupplierDebtPaymentService`), 1 Engine đa hình (`DocumentAuditEngine`), 3 lớp Pattern (`ReportExporterFactory`, `LowStockAlertObserver`, `NearExpiryAlertObserver`) |
| **`Pharmacy.Sales`** (`[TV2]`) | **16** | 6 Domain Entities, 1 Interface + 4 Strategy classes, 1 Resolver, 2 lớp Observer/EventBus, 1 Facade (`PharmacyCheckoutFacade`), 1 Service (`ReturnExchangeService`) |
| **`Pharmacy.Infrastructure`** (`[Infrastructure]`) | **4** | `SqlUnitOfWork`, `ExcelReportExporter`, `PdfReportExporter`, `Pbkdf2PasswordHasher` (chứng minh DIP & Realization) |
| **Tổng cộng** | **50** | **100% lớp/interface có hành vi/bất biến/hợp đồng thực chất** (KHÔNG tính DTO rỗng, Enum ≤ 2 giá trị, `Program.cs` hay tệp sinh tự động) |

---

## 2. Sơ đồ Lớp UML Tổng (`classDiagram` — Mermaid)

```mermaid
classDiagram
    direction TB

    namespace Pharmacy_Shared {
        class BaseEntity {
            <<abstract>>
            +int Id
            +DateTime CreatedAt
            +DateTime? UpdatedAt
            #BaseEntity(int id, DateTime? createdAt, DateTime? updatedAt)
            +SetId(int id) void
            +MarkUpdated(DateTime? now) void
            +Equals(object? obj) bool
            +GetHashCode() int
        }

        class BaseDocument {
            <<abstract>>
            +string DocumentCode
            +DateTime DocumentDate
            +int CreatedByUserId
            +DocumentStatus Status
            +string? Notes
            +string DocumentTypeCode*
            #EnsureStatus(DocumentStatus expected, string actionName) void
            +UpdateNote(string? notes, DateTime? now) void
            +CalculateTotalAmount()* decimal
            +ValidateBusinessInvariants()* void
            +GetLedgerSummary()* DocumentLedgerSummary
        }

        class PersonBase {
            <<abstract>>
            +string Code
            +string FullName
            +string? PhoneNumber
            +string? Email
            +string? Address
            +bool IsActive
            +UpdateContactInfo(string fullName, string? phoneNumber, string? email, string? address, DateTime? now) void
            +Deactivate(DateTime? now) void
            +Activate(DateTime? now) void
            +GetDisplayProfile()* string
            +GetContactSummary() string
        }

        class Drug {
            +string DrugCode
            +string? Barcode
            +string DrugName
            +string ActiveIngredient
            +string Unit
            +decimal ListPrice
            +int MinimumStockLevel
            +int? MaximumStockLevel
            +string StorageCondition
            +bool IsPrescriptionDrug
            +bool IsReturnable
            +bool IsActive
            +UpdateDetails(string drugName, string activeIngredient, string unit, DateTime? now) void
            +ChangeListedPrice(decimal newPrice, DateTime? now) void
            +UpdateMinimumStockThreshold(int newThreshold, DateTime? now) void
            +UpdateMaximumStockThreshold(int? newMaxThreshold, DateTime? now) void
            +Deactivate(DateTime? now) void
            +Activate(DateTime? now) void
        }

        class DrugUnitConversion {
            +int DrugId
            +string UnitName
            +int ConversionFactor
            +decimal SellingPrice
            +bool IsBaseUnit
            +int SortOrder
        }

        class User {
            +string UserCode
            +string Username
            +string PasswordHash
            +UserRole Role
            +string? Degree
            +string? DegreeNumber
            +string? DegreeIssuedBy
            +DateTime? DegreeIssuedDate
            +string? DegreeImageUrl
            +CreateWithPlainPassword(string userCode, string username, string plainPassword, string fullName, UserRole role, IPasswordHasher passwordHasher)$ User
            +UpdateDegree(string? degree, string? degreeNumber, string? degreeIssuedBy, DateTime? degreeIssuedDate, string? degreeImageUrl, DateTime? now) void
            +VerifyPassword(string plainPassword, IPasswordHasher passwordHasher) bool
            +EnsureAccountActive() void
            +ChangePassword(string currentPlainPassword, string newPlainPassword, IPasswordHasher passwordHasher, DateTime? now) void
            +ResetPassword(string newPlainPassword, IPasswordHasher passwordHasher, DateTime? now) void
            +LockAccount(DateTime? now) void
            +UnlockAccount(DateTime? now) void
            +ChangeRole(UserRole newRole, DateTime? now) void
            +HasRole(UserRole role) bool
            +HasAnyRole(UserRole[] roles) bool
            +GetDisplayProfile() string
            +GetContactSummary() string
        }

        class IUnitOfWork {
            <<interface>>
            +bool HasActiveTransaction
            +BeginTransaction() void
            +Commit() void
            +Rollback() void
        }

        class IInventoryService {
            <<interface>>
            +AllocateAndDeductFefo(int drugId, int quantity, DateTime saleDate, IUnitOfWork uow) IReadOnlyList~BatchAllocationResult~
            +RestoreBatchStock(IReadOnlyList~BatchRestoreRequest~ items, IUnitOfWork uow) void
            +DeductSpecificBatchStock(IReadOnlyList~BatchDeductRequest~ items, DateTime referenceDate, IUnitOfWork uow) void
            +RecordDefectiveReturnForDisposal(string returnDocumentCode, IReadOnlyList~BatchRestoreRequest~ defectiveItems, int actorUserId, DateTime returnDate, IUnitOfWork uow) void
        }

        class IInventoryQueryService {
            <<interface>>
            +GetDrugInfo(int drugId) DrugSummaryDto?
            +SearchAvailableDrugs(string? keyword) IReadOnlyList~DrugSummaryDto~
            +GetDrugUnitConversions(int drugId) IReadOnlyList~DrugUnitConversionInfoDto~
        }

        class IPharmacyEventBus {
            <<interface>>
            +Subscribe~TEvent~(IPharmacyEventObserver~TEvent~ observer) void
            +Unsubscribe~TEvent~(IPharmacyEventObserver~TEvent~ observer) void
            +Publish~TEvent~(TEvent domainEvent) void
        }

        class IPharmacyEventObserver {
            <<interface>>
            +Handle(TEvent domainEvent) void
        }

        class IReportExporter {
            <<interface>>
            +string FormatCode
            +string DisplayName
            +string FileExtension
            +Export(ReportExportRequest request, string outputFilePath) void
        }

        class IPasswordHasher {
            <<interface>>
            +HashPassword(string plainPassword) string
            +VerifyPassword(string plainPassword, string storedHash) bool
        }

        class ICurrentUserContext {
            <<interface>>
            +int? UserId
            +string? Username
            +string? FullName
            +UserRole? Role
            +bool IsAuthenticated
            +SetCurrentUser(int userId, string username, string fullName, UserRole role) void
            +Clear() void
        }
    }

    namespace Pharmacy_Inventory_TV1 {
        class Supplier {
            +string SupplierCode
            +string SupplierName
            +string? TaxCode
            +string? ContactPerson
            +int PaymentTermDays
            +decimal CurrentDebt
            +UpdateProfile(string supplierName, string? taxCode, string? phoneNumber, string? email, string? address, string? contactPerson, int paymentTermDays) void
            +IncreaseDebt(decimal amount, DateTime? now) void
            +DecreaseDebt(decimal amount, DateTime? now) void
            +GetDisplayProfile() string
            +GetContactSummary() string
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
            +IsExpiredAt(DateTime referenceDate) bool
            +IsNearExpiryAt(DateTime referenceDate, int warningDays) bool
            +IsSellableAt(DateTime saleDate) bool
            +CanCancelImport() bool
            +CalculateRemainingStockValue() decimal
            +DeductStock(int quantity, DateTime saleDate, DateTime? now) void
            +RestoreStock(int quantity, DateTime? now) void
            +ReverseRestoredStock(int quantity, DateTime? now) void
            +MarkExpired(DateTime referenceDate, DateTime? now) void
            +DisposeStock(int disposeQuantity, DateTime? now) void
            +AdjustStockQuantity(int actualQuantity, DateTime? now) void
        }

        class ImportReceipt {
            -List~ImportReceiptItem~ _items
            +int SupplierId
            +decimal DiscountAmount
            +decimal VatPercent
            +decimal VatAmount
            +decimal PaidAmount
            +decimal TotalImportAmount
            +decimal DebtIncreaseAmount
            +string ImportReceiptCode
            +IReadOnlyList~ImportReceiptItem~ Items
            +string DocumentTypeCode
            +SetFinancialTerms(decimal discountAmount, decimal vatPercent, decimal paidAmount, DateTime? now) void
            +ChangeSupplier(int supplierId, DateTime? now) void
            +AddLineItem(int drugId, string batchNumber, DateTime manufactureDate, DateTime expiryDate, int quantity, decimal unitImportPrice, DateTime? now) ImportReceiptItem
            +UpdateLineItem(int drugId, string oldBatchNumber, string newBatchNumber, DateTime manufactureDate, DateTime expiryDate, int quantity, decimal unitImportPrice, DateTime? now) void
            +RemoveLineItem(int drugId, string batchNumber, DateTime? now) void
            +Approve(DateTime? now) IReadOnlyList~DrugBatch~
            +Cancel(bool hasUsedBatches, string? reason, DateTime? now) void
            +CalculateSubtotal() decimal
            +CalculateTotalAmount() decimal
            +ValidateBusinessInvariants() void
            +GetLedgerSummary() DocumentLedgerSummary
        }

        class ImportReceiptItem {
            +int ImportReceiptId
            +int DrugId
            +string BatchNumber
            +DateTime ManufactureDate
            +DateTime ExpiryDate
            +int Quantity
            +decimal UnitImportPrice
            +decimal LineTotal
            +ValidateShelfLifeForImport(DateTime importDate) void
            +UpdateLine(string batchNumber, DateTime manufactureDate, DateTime expiryDate, int quantity, decimal unitImportPrice, DateTime? now) void
        }

        class DisposalReceipt {
            -List~DisposalReceiptItem~ _items
            +string DisposalReceiptCode
            +bool IsFromDefectiveReturn
            +string DisposalReason
            +DisposalType DisposalType
            +int? ApprovedByUserId
            +DateTime? ApprovedAt
            +IReadOnlyList~DisposalReceiptItem~ Items
            +string DocumentTypeCode
            +UpdateReason(string disposalReason, DateTime? now) void
            +UpdateDisposalType(DisposalType disposalType, DateTime? now) void
            +AddLineItem(int batchId, int disposedQuantity, decimal historicalCostPrice, DateTime? now) DisposalReceiptItem
            +UpdateLineItem(int batchId, int disposedQuantity, DateTime? now) void
            +RemoveLineItem(int batchId, DateTime? now) void
            +Approve(int approvedByUserId, DateTime? now) void
            +Cancel(string? reason, DateTime? now) void
            +CalculateTotalAmount() decimal
            +ValidateBusinessInvariants() void
            +GetLedgerSummary() DocumentLedgerSummary
        }

        class DisposalReceiptItem {
            +int DisposalReceiptId
            +int BatchId
            +int DisposedQuantity
            +decimal HistoricalCostPrice
            +decimal LossAmount
            +UpdateQuantity(int disposedQuantity, DateTime? now) void
        }

        class SupplierDebtPayment {
            +string PaymentCode
            +DateTime PaymentDate
            +int SupplierId
            +decimal PaymentAmount
            +PaymentMethod PaymentMethod
            +string? ReferenceNumber
            +string? CancelReason
            +int? CancelledByUserId
            +DateTime? CancelledAt
            +string DocumentTypeCode
            +Complete(decimal currentSupplierDebt, DateTime? now) void
            +Cancel(UserRole actorRole, int actorUserId, DateTime cancelTime, string reason, int? maxCancelWindowHours) void
            +CalculateTotalAmount() decimal
            +ValidateBusinessInvariants() void
            +GetLedgerSummary() DocumentLedgerSummary
        }

        class FefoAllocator {
            +Allocate(int drugId, int requestedQuantity, DateTime saleDate, IEnumerable~DrugBatch~ candidateBatches, DateTime? now, string stockOutStrategy, int nearExpiryLockDays) IReadOnlyList~BatchAllocationResult~
        }

        class InventoryService {
            -IDrugRepository _drugRepo
            -IDrugBatchRepository _batchRepo
            -FefoAllocator _fefoAllocator
            -IPharmacyEventBus _eventBus
            -IDisposalReceiptRepository? _disposalRepo
            -ISystemConfigProvider? _systemConfigProvider
            -IDrugUnitConversionRepository? _unitConversionRepo
            +AllocateAndDeductFefo(int drugId, int quantity, DateTime saleDate, IUnitOfWork uow) IReadOnlyList~BatchAllocationResult~
            +RestoreBatchStock(IReadOnlyList~BatchRestoreRequest~ items, IUnitOfWork uow) void
            +DeductSpecificBatchStock(IReadOnlyList~BatchDeductRequest~ items, DateTime referenceDate, IUnitOfWork uow) void
            +RecordDefectiveReturnForDisposal(string returnDocumentCode, IReadOnlyList~BatchRestoreRequest~ defectiveItems, int actorUserId, DateTime returnDate, IUnitOfWork uow) void
            +GetDrugInfo(int drugId) DrugSummaryDto?
            +SearchAvailableDrugs(string? keyword) IReadOnlyList~DrugSummaryDto~
            +GetDrugUnitConversions(int drugId) IReadOnlyList~DrugUnitConversionInfoDto~
        }

        class ProcurementService {
            -IImportReceiptRepository _importReceiptRepo
            -IDrugBatchRepository _batchRepo
            -ISupplierRepository _supplierRepo
            -IDrugRepository _drugRepo
            -IUnitOfWork _uow
            -ICurrentUserContext _userContext
            -IPharmacyEventBus _eventBus
            +GetImports(DateTime? fromDate, DateTime? toDate, DocumentStatus? status) IReadOnlyList~ImportReceipt~
            +GetImportById(int importReceiptId) ImportReceipt?
            +CreateDraft(ImportReceipt importReceipt) int
            +UpdateDraft(ImportReceipt importReceipt) void
            +ApproveImport(int importReceiptId, DateTime? now) IReadOnlyList~DrugBatch~
            +CancelImport(int importReceiptId, string? reason, DateTime? now) void
        }

        class StockDisposalService {
            -IDisposalReceiptRepository _disposalReceiptRepo
            -IDrugBatchRepository _batchRepo
            -IDrugRepository _drugRepo
            -IUnitOfWork _uow
            -ICurrentUserContext _userContext
            -IPharmacyEventBus _eventBus
            +GetDisposals(DateTime? fromDate, DateTime? toDate, DocumentStatus? status) IReadOnlyList~DisposalReceipt~
            +GetDisposalById(int disposalReceiptId) DisposalReceipt?
            +CreateDraft(DisposalReceipt disposalReceipt) int
            +UpdateDraft(DisposalReceipt disposalReceipt) void
            +CancelDraft(int disposalReceiptId, string? reason, DateTime? now) void
            +ApproveDisposal(int disposalReceiptId, DateTime? now) void
        }

        class SupplierDebtPaymentService {
            -ISupplierDebtPaymentRepository _debtPaymentRepo
            -ISupplierRepository _supplierRepo
            -IUnitOfWork _uow
            -ICurrentUserContext _userContext
            -ISystemConfigProvider? _systemConfigProvider
            +GetPayments(DateTime? fromDate, DateTime? toDate, int? supplierId) IReadOnlyList~SupplierDebtPayment~
            +GetById(int paymentId) SupplierDebtPayment?
            +PaySupplierDebt(string paymentCode, int supplierId, decimal paymentAmount, PaymentMethod paymentMethod, string? referenceNumber, string? notes, DateTime? paymentDate) SupplierDebtPayment
            +CancelPayment(int paymentId, string reason, DateTime? cancelTime) SupplierDebtPayment
        }

        class DocumentAuditEngine {
            +GenerateAuditSummary(IEnumerable~BaseDocument~ documents) DocumentAuditReport
        }

        class ReportExporterFactory {
            -Dictionary _registry
            +Register(IReportExporter exporter) void
            +Create(string formatCode) IReportExporter
            +Supports(string formatCode) bool
            +GetSupportedFormats() IReadOnlyList~ReportFormatOption~
        }

        class LowStockAlertObserver {
            -IPharmacyEventBus _eventBus
            -Dictionary _activeAlerts
            -bool _subscribed
            +Attach() void
            +Detach() void
            +GetCurrentAlerts() IReadOnlyList~InventoryAlertItem~
            +Handle(StockChangedEvent domainEvent) void
            +Dispose() void
        }

        class NearExpiryAlertObserver {
            -IPharmacyEventBus _eventBus
            -int _warningDays
            -Dictionary _activeAlerts
            -bool _subscribed
            +DateTime? LastInvoiceCompletedAt
            +string? LastInvoiceCode
            +Attach() void
            +Detach() void
            +GetCurrentAlerts() IReadOnlyList~InventoryAlertItem~
            +Handle(StockChangedEvent domainEvent) void
            +Handle(InvoiceCompletedEvent domainEvent) void
            +Dispose() void
        }
    }

    namespace Pharmacy_Sales_TV2 {
        class Customer {
            +string CustomerCode
            +DateTime? DateOfBirth
            +byte? Gender
            +string? CitizenId
            +string? HealthInsuranceNumber
            +string? AllergyNotes
            +int LoyaltyPoints
            +CustomerTier MemberTier
            +CalculateTier(int points)$ CustomerTier
            +CalculatePointsFromAmount(decimal paidAmount, decimal? amountPerPoint)$ int
            +EarnPoints(decimal paidAmount, DateTime? now, decimal? amountPerPoint) int
            +DeductPoints(int points, DateTime? now) int
            +RestorePoints(int points, DateTime? now) int
            +GetDisplayProfile() string
            +GetContactSummary() string
        }

        class Invoice {
            -List~InvoiceItem~ _items
            +string InvoiceCode
            +int? CustomerId
            +PaymentMethod PaymentMethod
            +string DiscountStrategyCode
            +decimal Subtotal
            +decimal DiscountAmount
            +decimal TotalAmount
            +int EarnedPoints
            +string? CancelReason
            +int? CancelledByUserId
            +DateTime? CancelledAt
            +IReadOnlyList~InvoiceItem~ Items
            +string DocumentTypeCode
            +AddLineItem(int drugId, int batchId, int quantity, decimal historicalUnitPrice, decimal historicalCostPrice, DateTime? now) InvoiceItem
            +RemoveLineItem(int batchId, DateTime? now) void
            +LoadExistingLineItem(InvoiceItem item) void
            +AssignCustomer(int? customerId, DateTime? now) void
            +ChangePaymentMethod(PaymentMethod paymentMethod, DateTime? now) void
            +ApplyDiscountAmount(decimal discountAmount, string strategyCode, DateTime? now) void
            +ApplyDiscount(IDiscountStrategy strategy, Customer? customer, DateTime? now) decimal
            +Complete(int awardedPoints, DateTime? now) void
            +Cancel(UserRole actorRole, int actorUserId, DateTime cancelTime, string reason, int? maxCancelWindowHours) void
            +CalculateTotalCostOfGoods() decimal
            +CalculateGrossProfit() decimal
            +CalculateTotalAmount() decimal
            +ValidateBusinessInvariants() void
            +GetLedgerSummary() DocumentLedgerSummary
        }

        class InvoiceItem {
            +int InvoiceId
            +int DrugId
            +int BatchId
            +int Quantity
            +decimal HistoricalUnitPrice
            +decimal HistoricalCostPrice
            +decimal LineTotal
            +decimal TotalCost
            +CalculateGrossProfit() decimal
            +AttachToInvoice(int invoiceId) void
        }

        class ReturnReceipt {
            -List~ReturnReceiptItem~ _items
            +string ReturnDocumentCode
            +int OriginalInvoiceId
            +int? CustomerId
            +string Reason
            +decimal TotalRefundAmount
            +IReadOnlyList~ReturnReceiptItem~ Items
            +string DocumentTypeCode
            +AddLineItem(int drugId, int batchId, int returnedQuantity, decimal historicalRefundUnitPrice, bool restockToInventory, DateTime? now) ReturnReceiptItem
            +LoadExistingLineItem(ReturnReceiptItem item) void
            +EnsureWithinReturnWindow(DateTime originalInvoiceDate, int? maxReturnWindowDays) void
            +Complete(DateTime? now) void
            +Cancel(UserRole actorRole, DateTime cancelTime, string reason, int? maxCancelWindowHours) void
            +CalculateTotalAmount() decimal
            +ValidateBusinessInvariants() void
            +GetLedgerSummary() DocumentLedgerSummary
        }

        class ReturnReceiptItem {
            +int ReturnDocumentId
            +int DrugId
            +int BatchId
            +int ReturnedQuantity
            +decimal HistoricalRefundUnitPrice
            +bool RestockToInventory
            +decimal RefundLineTotal
            +AttachToReturn(int returnDocumentId) void
        }

        class Promotion {
            +string PromotionCode
            +string ProgramName
            +PromotionDiscountType DiscountType
            +decimal DiscountValue
            +decimal? MaxDiscountAmount
            +decimal MinOrderAmount
            +PromotionApplicableScope ApplicableScope
            +int? TargetDrugId
            +CustomerTier? MinMemberTier
            +int? UsageLimit
            +int UsedCount
            +DateTime StartDate
            +DateTime EndDate
            +bool IsActive
            +Activate(DateTime? now) void
            +Deactivate(DateTime? now) void
            +HasRemainingUsage() bool
            +IsEligibleForCustomer(Customer? customer) bool
            +IncrementUsage(DateTime? now) void
            +DecrementUsage(DateTime? now) void
            +IsEffectiveOn(DateTime saleDate) bool
            +IsEligibleAt(DateTime saleDate, decimal subtotal) bool
            +CalculateDiscountAmount(DateTime saleDate, decimal subtotal, decimal? minOrderCheckSubtotal) decimal
            +GetDiscountSummary() string
        }

        class IDiscountStrategy {
            <<interface>>
            +string Code
            +string DisplayName
            +bool RequiresDrugDetails
            +CalculateDiscount(Invoice invoice, Customer? customer) decimal
            +CalculateDiscountForDrugs(Invoice invoice, Customer? customer, IReadOnlyDictionary~int_DrugSummaryDto~ drugMap) decimal
        }

        class NoDiscountStrategy {
            +string Code
            +string DisplayName
            +CalculateDiscount(Invoice invoice, Customer? customer) decimal
        }

        class MemberTierDiscountStrategy {
            +string Code
            +string DisplayName
            +CalculateDiscount(Invoice invoice, Customer? customer) decimal
            -GetRateForTier(CustomerTier tier)$ decimal
        }

        class BulkOrderDiscountStrategy {
            -ISystemConfigProvider? _configProvider
            +string Code
            +string DisplayName
            +CalculateDiscount(Invoice invoice, Customer? customer) decimal
        }

        class CatalogPromotionDiscountStrategy {
            +Promotion Promotion
            +string Code
            +string DisplayName
            +bool RequiresDrugDetails
            +Promotion? AssociatedPromotion
            +CalculateDiscount(Invoice invoice, Customer? customer) decimal
            +CalculateDiscountForDrugs(Invoice invoice, Customer? customer, IReadOnlyDictionary~int_DrugSummaryDto~ drugMap) decimal
            +ExtractPromotionCode(string strategyCode)$ string
        }

        class DiscountStrategyResolver {
            -Dictionary _strategiesByCode
            -IReadOnlyList~IDiscountStrategy~ _orderedStrategies
            -IPromotionRepository? _promotionRepo
            +GetAllStrategies() IReadOnlyList~IDiscountStrategy~
            +GetAllStrategiesWithCatalogPromotions(DateTime? asOfDate) IReadOnlyList~IDiscountStrategy~
            +Resolve(string? code) IDiscountStrategy
            +TryResolve(string? code, out IDiscountStrategy? strategy) bool
        }

        class PharmacyEventBus {
            -object _syncRoot
            -Dictionary _subscribers
            +Subscribe~TEvent~(IPharmacyEventObserver~TEvent~ observer) void
            +Unsubscribe~TEvent~(IPharmacyEventObserver~TEvent~ observer) void
            +Publish~TEvent~(TEvent domainEvent) void
            +GetSubscriberCount~TEvent~() int
        }

        class DashboardMetricsObserver {
            -IPharmacyEventBus _eventBus
            -Queue~string~ _recentActivities
            -bool _subscribed
            +Attach() void
            +Detach() void
            +Handle(InvoiceCompletedEvent domainEvent) void
            +Handle(InvoiceCancelledEvent domainEvent) void
            +Handle(ReturnExchangeCompletedEvent domainEvent) void
            +Handle(ReturnExchangeCancelledEvent domainEvent) void
            +GetSnapshot() DashboardMetricsSnapshot
            +ResetSessionMetrics() void
            +Dispose() void
        }

        class PharmacyCheckoutFacade {
            -IInventoryService _inventoryService
            -IInventoryQueryService _inventoryQueryService
            -IInvoiceRepository _invoiceRepo
            -ICustomerRepository _customerRepo
            -DiscountStrategyResolver _discountStrategyResolver
            -IUnitOfWork _uow
            -IPharmacyEventBus _eventBus
            -ICurrentUserContext _userContext
            -IReturnReceiptRepository? _returnReceiptRepo
            -ISystemConfigProvider? _systemConfigProvider
            -IPromotionRepository? _promotionRepo
            +CompleteSale(CompleteSaleRequest request) CompleteSaleResult
            +CancelInvoice(int invoiceId, string reason, DateTime? cancelTime) Invoice
            -ExecuteSaleTransaction(...) Invoice
            -ExecuteCancelTransaction(...) void
        }

        class ReturnExchangeService {
            -IReturnReceiptRepository _returnRepo
            -IInvoiceRepository _invoiceRepo
            -ICustomerRepository _customerRepo
            -IInventoryService _inventoryService
            -IInventoryQueryService? _inventoryQueryService
            -IUnitOfWork _uow
            -IPharmacyEventBus _eventBus
            -ICurrentUserContext _userContext
            -ISystemConfigProvider? _systemConfigProvider
            +GetById(int returnDocumentId) ReturnReceipt?
            +GetReturnableLinesForInvoice(int originalInvoiceId) IReadOnlyList~ReturnableInvoiceLineDto~
            +CreateAndCompleteReturn(CreateReturnExchangeRequest request) ReturnExchangeResult
            +CancelReturn(int returnDocumentId, string reason, DateTime? cancelTime) ReturnReceipt
        }
    }

    namespace Pharmacy_Infrastructure {
        class SqlUnitOfWork {
            -SqlConnectionFactory _connectionFactory
            -List~Action~ _afterCommitCallbacks
            -SqlConnection? _connection
            -SqlTransaction? _transaction
            +bool HasActiveTransaction
            +BeginTransaction() void
            +RegisterAfterCommit(Action callback) void
            +Commit() void
            +Rollback() void
            +Dispose() void
        }

        class ExcelReportExporter {
            -ISystemConfigProvider? _systemConfigProvider
            +string FormatCode
            +string DisplayName
            +string FileExtension
            +Export(ReportExportRequest request, string outputFilePath) void
        }

        class PdfReportExporter {
            +string FormatCode
            +string DisplayName
            +string FileExtension
            +Export(ReportExportRequest request, string outputFilePath) void
        }

        class Pbkdf2PasswordHasher {
            -int _iterations
            +HashPassword(string plainPassword) string
            +VerifyPassword(string plainPassword, string storedHash) bool
        }
    }

    %% 1. INHERITANCE (Ke thua)
    BaseEntity <|-- BaseDocument
    BaseEntity <|-- PersonBase
    BaseEntity <|-- Drug
    BaseEntity <|-- DrugUnitConversion
    BaseEntity <|-- DrugBatch
    BaseEntity <|-- ImportReceiptItem
    BaseEntity <|-- DisposalReceiptItem
    BaseEntity <|-- InvoiceItem
    BaseEntity <|-- ReturnReceiptItem
    BaseEntity <|-- Promotion

    BaseDocument <|-- ImportReceipt
    BaseDocument <|-- DisposalReceipt
    BaseDocument <|-- SupplierDebtPayment
    BaseDocument <|-- Invoice
    BaseDocument <|-- ReturnReceipt

    PersonBase <|-- User
    PersonBase <|-- Supplier
    PersonBase <|-- Customer

    %% 2. REALIZATION (Hien thuc Interface)
    IInventoryService <|.. InventoryService
    IInventoryQueryService <|.. InventoryService
    IDiscountStrategy <|.. NoDiscountStrategy
    IDiscountStrategy <|.. MemberTierDiscountStrategy
    IDiscountStrategy <|.. BulkOrderDiscountStrategy
    IDiscountStrategy <|.. CatalogPromotionDiscountStrategy
    IReportExporter <|.. ExcelReportExporter
    IReportExporter <|.. PdfReportExporter
    IPharmacyEventBus <|.. PharmacyEventBus
    IPharmacyEventObserver <|.. LowStockAlertObserver
    IPharmacyEventObserver <|.. NearExpiryAlertObserver
    IPharmacyEventObserver <|.. DashboardMetricsObserver
    IUnitOfWork <|.. SqlUnitOfWork
    IPasswordHasher <|.. Pbkdf2PasswordHasher

    %% 3. COMPOSITION (Hop thanh — vong doi chi tiet gan chat chung tu cha)
    ImportReceipt "1" *-- "1..*" ImportReceiptItem : gom dong nhap
    DisposalReceipt "1" *-- "1..*" DisposalReceiptItem : gom dong huy
    Invoice "1" *-- "1..*" InvoiceItem : gom dong hoa don
    ReturnReceipt "1" *-- "1..*" ReturnReceiptItem : gom dong tra

    %% 4. AGGREGATION (Tap hop — quan ly danh sach doi tuong doc lap)
    DiscountStrategyResolver "1" o-- "*" IDiscountStrategy : quan ly chien luoc
    ReportExporterFactory "1" o-- "*" IReportExporter : dang ky bo xuat
    PharmacyEventBus "1" o-- "*" IPharmacyEventObserver : luu danh sach subscriber

    %% 5. ASSOCIATION (Ket hop — tham chieu mien / FK CSDL)
    Drug "1" --> "*" DrugBatch : co lo FEFO
    Drug "1" --> "*" DrugUnitConversion : quy doi DVT
    Drug "0..1" --> "*" Promotion : muc tieu KM
    DrugBatch "1" --> "*" DisposalReceiptItem : xuat huy lo
    Supplier "1" --> "*" ImportReceipt : cung cap
    Supplier "1" --> "*" SupplierDebtPayment : thanh toan no
    Customer "0..1" --> "*" Invoice : mua hang
    Invoice "1" --> "*" ReturnReceipt : hoa don goc
    CatalogPromotionDiscountStrategy "1" --> "1" Promotion : boc quy tac KM

    %% 6. DEPENDENCY (Phu thuoc — DI qua Interface / tham so phuong thuc)
    PharmacyCheckoutFacade ..> IInventoryService : tru / hoan kho FEFO
    PharmacyCheckoutFacade ..> IInventoryQueryService : tra cuu thuoc
    PharmacyCheckoutFacade ..> DiscountStrategyResolver : chon Strategy
    PharmacyCheckoutFacade ..> IUnitOfWork : ACID transaction
    PharmacyCheckoutFacade ..> IPharmacyEventBus : phat su kien
    PharmacyCheckoutFacade ..> ICurrentUserContext : kiem tra RBAC
    ReturnExchangeService ..> IInventoryService : hoan kho / bao loi
    ReturnExchangeService ..> IUnitOfWork : ACID transaction
    ReturnExchangeService ..> IPharmacyEventBus : phat su kien
    DocumentAuditEngine ..> BaseDocument : kiem toan da hinh LSP
    InventoryService ..> FefoAllocator : phan bo FEFO/FIFO
    InventoryService ..> IPharmacyEventBus : phat StockChangedEvent
    ProcurementService ..> IUnitOfWork : ACID transaction
    StockDisposalService ..> IUnitOfWork : ACID transaction
    SupplierDebtPaymentService ..> IUnitOfWork : ACID transaction
    User ..> IPasswordHasher : bam & xac thuc
```

---

## 3. Bảng chú thích 6 loại quan hệ chuẩn UML (Tiêu chí `4.1`)

| # | Loại quan hệ UML | Ký hiệu Mermaid | Cặp lớp / interface minh chứng thực tế | Bằng chứng trong mã nguồn / CSDL |
| :-: | :--- | :---: | :--- | :--- |
| **1** | **Kế thừa** (*Inheritance / Generalization*) | `<\|--` | `BaseEntity`, `BaseDocument` → `ImportReceipt`, `DisposalReceipt`, `SupplierDebtPayment`, `Invoice`, `ReturnReceipt`; `PersonBase` → `User`, `Supplier`, `Customer` | Hai cây kế thừa trừu tượng dùng chung TV1–TV2 ([`BaseDocument.cs`](../../src/Pharmacy.Shared/Domain/BaseDocument.cs), [`PersonBase.cs`](../../src/Pharmacy.Shared/Domain/PersonBase.cs)) |
| **2** | **Hiện thực** (*Realization*) | `<\|..` | `IInventoryService`/`IInventoryQueryService` ← `InventoryService`; `IDiscountStrategy` ← 4 lớp giảm giá; `IReportExporter` ← `Excel`/`PdfReportExporter`; `IPharmacyEventBus` ← `PharmacyEventBus`; `IPharmacyEventObserver` ← 3 Observer; `IUnitOfWork` ← `SqlUnitOfWork`; `IPasswordHasher` ← `Pbkdf2PasswordHasher` | Đảm bảo DIP — lõi nghiệp vụ chỉ phụ thuộc Abstraction trong `Pharmacy.Shared` |
| **3** | **Hợp thành** (*Composition*) | `*--` | `ImportReceipt *-- ImportReceiptItem`; `DisposalReceipt *-- DisposalReceiptItem`; `Invoice *-- InvoiceItem`; `ReturnReceipt *-- ReturnReceiptItem` | Danh sách `_items` `private readonly List<T>` khởi tạo nội bộ trong chứng từ cha, expose qua `IReadOnlyList<T>`, dòng chi tiết không tồn tại độc lập ngoài chứng từ |
| **4** | **Tập hợp** (*Aggregation*) | `o--` | `DiscountStrategyResolver o-- IDiscountStrategy`; `ReportExporterFactory o-- IReportExporter`; `PharmacyEventBus o-- IPharmacyEventObserver` | Các Strategy / Exporter / Observer được khởi tạo độc lập tại [`PharmacyComposition.cs`](../../src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs) rồi đăng ký vào tập hợp qua Constructor / `Subscribe()` |
| **5** | **Kết hợp** (*Association*) | `-->` | `Drug --> DrugBatch`; `Drug --> DrugUnitConversion`; `Drug --> Promotion`; `Supplier --> ImportReceipt`; `Supplier --> SupplierDebtPayment`; `Customer --> Invoice`; `Invoice --> ReturnReceipt`; `DrugBatch --> DisposalReceiptItem`; `CatalogPromotionDiscountStrategy --> Promotion` | Tương ứng khóa ngoại thực tế trong [`01_CreateSchema_3NF.sql`](../../Database/01_CreateSchema_3NF.sql) & [`03_AddInventoryRulesAndUnitConversions.sql`](../../Database/03_AddInventoryRulesAndUnitConversions.sql) |
| **6** | **Phụ thuộc** (*Dependency*) | `..>` | `PharmacyCheckoutFacade ..> IInventoryService`, `IInventoryQueryService`, `DiscountStrategyResolver`, `IUnitOfWork`, `IPharmacyEventBus`, `ICurrentUserContext`; `ReturnExchangeService ..> IInventoryService`; `DocumentAuditEngine ..> BaseDocument`; `InventoryService ..> FefoAllocator`; `User ..> IPasswordHasher` | Constructor Injection (100% Interface ở biên TV2↔TV1) và tham số phương thức (`DocumentAuditEngine.GenerateAuditSummary(IEnumerable<BaseDocument>)`, `User.VerifyPassword(..., IPasswordHasher)`) |

---

## 4. Phân định sở hữu & Kiểm chứng OOP / SOLID / LSP (Tiêu chí `4.4`, `4.5`)

| Nhóm sở hữu | Lớp / Interface | Vai trò & Bất biến đóng gói (*Encapsulation*) | Tệp nguồn |
| :---: | :--- | :--- | :--- |
| **`[Shared]`** | `BaseEntity`, `BaseDocument`, `PersonBase` | Khung trừu tượng dùng chung TV1–TV2; `protected set`, `EnsureStatus(...)` State Guard | `src/Pharmacy.Shared/Domain/` |
| **`[Shared]`** | `Drug`, `DrugUnitConversion`, `User` | Miền chung: validate giá > 0, hệ số quy đổi ≥ 1, hash mật khẩu (`[JsonIgnore]`), khóa/mở khóa tài khoản | `src/Pharmacy.Shared/Domain/` |
| **`[Shared]`** | `IInventoryService`, `IInventoryQueryService`, `IUnitOfWork`, `IPharmacyEventBus`, `IPharmacyEventObserver`, `IReportExporter`, `IPasswordHasher`, `ICurrentUserContext` | Hợp đồng ISP nhỏ gọn & ranh giới DIP giữa TV1, TV2, Infrastructure và WebApi | `src/Pharmacy.Shared/Contracts/`, `Security/` |
| **`[TV1]`** | `Supplier`, `DrugBatch`, `ImportReceipt`, `ImportReceiptItem`, `DisposalReceipt`, `DisposalReceiptItem`, `SupplierDebtPayment` | Nghiệp vụ kho, lô FEFO, nhập/xuất hủy, công nợ NCC (0 public setter, `IReadOnlyList<T>` cho `_items`) | `src/Pharmacy.Inventory/Domain/` |
| **`[TV1]`** | `FefoAllocator`, `InventoryService`, `ProcurementService`, `StockDisposalService`, `SupplierDebtPaymentService`, `DocumentAuditEngine` | Phân bổ FEFO/FIFO, giao dịch nhập/hủy/trả nợ ACID, kiểm toán đa hình chứng từ xuyên phân hệ | `src/Pharmacy.Inventory/Services/` |
| **`[TV1]`** | `ReportExporterFactory`, `LowStockAlertObserver`, `NearExpiryAlertObserver` | Factory Method xuất báo cáo + Observer cảnh báo tồn thấp / cận hạn | `src/Pharmacy.Inventory/Patterns/` |
| **`[TV2]`** | `Customer`, `Invoice`, `InvoiceItem`, `ReturnReceipt`, `ReturnReceiptItem`, `Promotion` | Tích điểm & hạng thành viên, hóa đơn snapshot giá lịch sử (BR08), hủy ≤ 24h (BR09), đổi trả (BR15), khuyến mãi (BR14) | `src/Pharmacy.Sales/Domain/` |
| **`[TV2]`** | `IDiscountStrategy`, `NoDiscountStrategy`, `MemberTierDiscountStrategy`, `BulkOrderDiscountStrategy`, `CatalogPromotionDiscountStrategy`, `DiscountStrategyResolver` | Strategy Pattern tính giảm giá động tại Runtime (không `if/else` cứng) | `src/Pharmacy.Sales/Patterns/` |
| **`[TV2]`** | `PharmacyEventBus`, `DashboardMetricsObserver`, `PharmacyCheckoutFacade`, `ReturnExchangeService` | Event Bus nội bộ, Observer KPI doanh thu, Facade điều phối bán/hủy & đổi/trả liên phân hệ qua `IInventoryService` | `src/Pharmacy.Sales/Patterns/`, `Services/` |
| **`[Infrastructure]`** | `SqlUnitOfWork`, `ExcelReportExporter`, `PdfReportExporter`, `Pbkdf2PasswordHasher` | Cài đặt chi tiết SQL Server ACID Transaction, ClosedXML, QuestPDF Unicode, PBKDF2-SHA256 | `src/Pharmacy.Infrastructure/` |

### Chứng minh Cross-Module LSP (`4.4`)
1. **Cây #1 — `BaseDocument`:** [`DocumentAuditEngine`](../../src/Pharmacy.Inventory/Services/DocumentAuditEngine.cs) (thuộc **TV1**) nhận `IEnumerable<BaseDocument>` và gọi đa hình `ValidateBusinessInvariants()`, `GetLedgerSummary()`, `CalculateTotalAmount()` trên cả chứng từ **TV1** (`ImportReceipt`, `DisposalReceipt`, `SupplierDebtPayment`) lẫn chứng từ **TV2** (`Invoice`, `ReturnReceipt`) mà **không có bất kỳ `is`/`as`/cast nào**.
2. **Cây #2 — `PersonBase`:** `User` (**Shared**), `Supplier` (**TV1**) và `Customer` (**TV2**) đều thay thế được cho `PersonBase` qua `GetDisplayProfile()` và `GetContactSummary()` với validation SĐT/Email thống nhất.

---

## 5. Ánh xạ 4 mẫu GoF & 2 điểm mở Live OCP (Tiêu chí `4.6`)

| Mẫu GoF | Nhóm GoF | Vai trò / Lớp thực tế | Chủ sở hữu & Cầu nối | Điểm mở Live OCP (0 sửa lớp cũ) |
| :--- | :--- | :--- | :---: | :--- |
| **Factory Method** | *Creational* | `ReportExporterFactory` → `IReportExporter` (`ExcelReportExporter`, `PdfReportExporter`) | `[TV1]` | Đăng ký thêm 1 dòng trong `PharmacyComposition.cs` (VD: `CsvReportExporter`) |
| **Strategy** | *Behavioral* | `DiscountStrategyResolver` → `IDiscountStrategy` (`NoDiscount`, `MemberTier`, `BulkOrder`, `CatalogPromotion`) | `[TV2]` | Đăng ký thêm 1 dòng trong `PharmacyComposition.cs` (VD: `HolidayDiscountStrategy`) |
| **Observer** | *Behavioral* | `IPharmacyEventBus` (`PharmacyEventBus`) → `LowStockAlertObserver`, `NearExpiryAlertObserver`, `DashboardMetricsObserver` | **Cầu nối `TV1 ↔ TV2`** | Tạo Observer mới cài đặt `IPharmacyEventObserver<TEvent>` và `Subscribe()` |
| **Facade** | *Structural* | `PharmacyCheckoutFacade` điều phối `IInventoryService` (TV1) + `DiscountStrategyResolver` + `IInvoiceRepository` + `ICustomerRepository` + `IUnitOfWork` + `IPharmacyEventBus` | **Cầu nối `TV2 → TV1`** | Thay đổi cài đặt `IInventoryService` / `IDiscountStrategy` không sửa Facade |

> **Lưu ý kiểm toán ngược (`B → A`):** Các phương thức dài nhiều tham số (như `UpdateDetails`, `UpdateProfile`, `ExecuteSaleTransaction`) được hiển thị đúng tên và tham số cốt lõi trên sơ đồ; khi kiểm toán chi tiết từng tham số tùy chọn (`optional = null`), đối chiếu trực tiếp tệp `.cs` tương ứng ở bảng Mục 4.
