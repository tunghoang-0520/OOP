# Biểu đồ lớp (Class Diagram) — `PharmacyManagement`

## 1. Biểu đồ lớp Domain Core & Inventory (`Pharmacy.Shared` & `Pharmacy.Inventory`)

```mermaid
classDiagram
    direction TB

    class BaseEntity {
        <<abstract>>
    }

    class BaseDocument {
        <<abstract>>
    }

    class PersonBase {
        <<abstract>>
    }

    class User
    class DrugCategory
    class Drug
    class DrugUnitConversion
    class DrugBatch
    class SupplierGroup
    class Supplier
    class PurchaseOrder
    class PurchaseOrderItem
    class ImportReceipt
    class ImportReceiptItem
    class DisposalReceipt
    class DisposalReceiptItem
    class StockAdjustmentReceipt
    class StockAdjustmentItem
    class SupplierDebtPayment
    class SupplierReturnReceipt
    class SupplierReturnReceiptItem

    BaseEntity <|-- BaseDocument
    BaseEntity <|-- PersonBase
    BaseEntity <|-- DrugCategory
    BaseEntity <|-- Drug
    BaseEntity <|-- DrugUnitConversion
    BaseEntity <|-- DrugBatch
    BaseEntity <|-- SupplierGroup

    PersonBase <|-- User
    PersonBase <|-- Supplier

    BaseDocument <|-- PurchaseOrder
    BaseDocument <|-- ImportReceipt
    BaseDocument <|-- DisposalReceipt
    BaseDocument <|-- StockAdjustmentReceipt
    BaseDocument <|-- SupplierDebtPayment
    BaseDocument <|-- SupplierReturnReceipt

    PurchaseOrder *-- PurchaseOrderItem
    ImportReceipt *-- ImportReceiptItem
    DisposalReceipt *-- DisposalReceiptItem
    StockAdjustmentReceipt *-- StockAdjustmentItem
    SupplierReturnReceipt *-- SupplierReturnReceiptItem

    DrugCategory "1" --> "*" Drug
    Drug "1" --> "*" DrugUnitConversion
    Drug "1" --> "*" DrugBatch
    SupplierGroup "0..1" --> "*" Supplier
    Supplier "1" --> "*" PurchaseOrder
    Supplier "1" --> "*" ImportReceipt
    Supplier "1" --> "*" SupplierDebtPayment
    Supplier "1" --> "*" SupplierReturnReceipt
    PurchaseOrder "0..1" --> "*" ImportReceipt
```

---

## 2. Biểu đồ lớp Domain Sales (`Pharmacy.Sales`)

```mermaid
classDiagram
    direction TB

    class BaseEntity {
        <<abstract>>
    }

    class BaseDocument {
        <<abstract>>
    }

    class PersonBase {
        <<abstract>>
    }

    class CustomerGroup
    class Customer
    class PriceBook
    class PriceBookItem
    class Promotion
    class PrescriptionTemplate
    class PrescriptionTemplateItem
    class Invoice
    class InvoiceItem
    class ReturnReceipt
    class ReturnReceiptItem
    class WorkShift
    class WorkShiftCashFlow
    class VietQrSetting

    BaseEntity <|-- CustomerGroup
    BaseEntity <|-- PriceBook
    BaseEntity <|-- Promotion
    BaseEntity <|-- PrescriptionTemplate
    BaseEntity <|-- WorkShift
    BaseEntity <|-- WorkShiftCashFlow
    BaseEntity <|-- VietQrSetting
    PersonBase <|-- Customer
    BaseDocument <|-- Invoice
    BaseDocument <|-- ReturnReceipt

    CustomerGroup "0..1" --> "*" Customer
    CustomerGroup "0..1" --> "*" PriceBook
    PriceBook *-- PriceBookItem
    PrescriptionTemplate *-- PrescriptionTemplateItem
    Invoice *-- InvoiceItem
    ReturnReceipt *-- ReturnReceiptItem
    WorkShift *-- WorkShiftCashFlow

    Customer "0..1" --> "*" Invoice
    WorkShift "0..1" --> "*" Invoice
    Invoice "1" --> "*" ReturnReceipt
```

---

## 3. Biểu đồ lớp Design Patterns (GoF) & Cross-Module Contracts

### 3.1. Facade Pattern & Cross-Module Contracts

```mermaid
classDiagram
    direction LR

    class IInventoryService {
        <<interface>>
    }

    class IInventoryQueryService {
        <<interface>>
    }

    class IUnitOfWork {
        <<interface>>
    }

    class IPharmacyEventBus {
        <<interface>>
    }

    class DiscountStrategyResolver

    class InventoryService
    class FefoAllocator
    class SqlUnitOfWork

    IInventoryService <|.. InventoryService
    IInventoryQueryService <|.. InventoryService
    IUnitOfWork <|.. SqlUnitOfWork
    InventoryService --> FefoAllocator : uses

    class PharmacyCheckoutFacade {
        <<Facade>>
    }

    class ReturnExchangeService

    PharmacyCheckoutFacade --> IInventoryService
    PharmacyCheckoutFacade --> IInventoryQueryService
    PharmacyCheckoutFacade --> IUnitOfWork
    PharmacyCheckoutFacade --> DiscountStrategyResolver
    PharmacyCheckoutFacade --> IPharmacyEventBus
    ReturnExchangeService --> IInventoryService
    ReturnExchangeService --> IUnitOfWork
    ReturnExchangeService --> IPharmacyEventBus
```

### 3.2. Strategy Pattern (Chiết khấu & Phân tích QR đơn thuốc)

```mermaid
classDiagram
    direction TB

    class IDiscountStrategy {
        <<interface>>
    }

    class DiscountStrategyResolver
    class NoDiscountStrategy
    class MemberTierDiscountStrategy
    class BulkOrderDiscountStrategy
    class NearExpiryClearanceStrategy
    class CatalogPromotionDiscountStrategy
    class MemberTierAndPromotionDiscountStrategy

    IDiscountStrategy <|.. NoDiscountStrategy
    IDiscountStrategy <|.. MemberTierDiscountStrategy
    IDiscountStrategy <|.. BulkOrderDiscountStrategy
    IDiscountStrategy <|.. NearExpiryClearanceStrategy
    IDiscountStrategy <|.. CatalogPromotionDiscountStrategy
    IDiscountStrategy <|.. MemberTierAndPromotionDiscountStrategy
    DiscountStrategyResolver o-- IDiscountStrategy

    class IPrescriptionQrParserStrategy {
        <<interface>>
    }

    class JsonPrescriptionQrStrategy
    class InternalCodePrescriptionQrStrategy
    class NationalUrlPrescriptionQrStrategy

    IPrescriptionQrParserStrategy <|.. JsonPrescriptionQrStrategy
    IPrescriptionQrParserStrategy <|.. InternalCodePrescriptionQrStrategy
    IPrescriptionQrParserStrategy <|.. NationalUrlPrescriptionQrStrategy
```

### 3.3. Observer Pattern (Event Bus & Cảnh báo)

```mermaid
classDiagram
    direction LR

    class IPharmacyEventBus {
        <<interface>>
    }

    class IPharmacyEventObserver {
        <<interface>>
    }

    class PharmacyEventBus
    class LowStockAlertObserver
    class NearExpiryAlertObserver
    class DashboardMetricsObserver

    IPharmacyEventBus <|.. PharmacyEventBus
    IPharmacyEventObserver <|.. LowStockAlertObserver
    IPharmacyEventObserver <|.. NearExpiryAlertObserver
    IPharmacyEventObserver <|.. DashboardMetricsObserver
    PharmacyEventBus ..> IPharmacyEventObserver : notifies
```

### 3.4. Factory Method Pattern (Xuất báo cáo)

```mermaid
classDiagram
    direction LR

    class IReportExporter {
        <<interface>>
    }

    class ReportExporterFactory {
        <<Factory Method>>
    }

    class ExcelReportExporter
    class PdfReportExporter

    IReportExporter <|.. ExcelReportExporter
    IReportExporter <|.. PdfReportExporter
    ReportExporterFactory o-- IReportExporter
```

---

## 4. Biểu đồ tổng quan các Namespace (Kiến trúc phân tầng)

```mermaid
classDiagram
    direction TB

    class Pharmacy_WebApi {
        <<namespace>>
    }

    class Pharmacy_Sales {
        <<namespace>>
    }

    class Pharmacy_Inventory {
        <<namespace>>
    }

    class Pharmacy_Infrastructure {
        <<namespace>>
    }

    class Pharmacy_Shared {
        <<namespace>>
    }

    Pharmacy_WebApi --> Pharmacy_Sales
    Pharmacy_WebApi --> Pharmacy_Inventory
    Pharmacy_WebApi --> Pharmacy_Infrastructure
    Pharmacy_WebApi --> Pharmacy_Shared

    Pharmacy_Infrastructure --> Pharmacy_Sales
    Pharmacy_Infrastructure --> Pharmacy_Inventory
    Pharmacy_Infrastructure --> Pharmacy_Shared

    Pharmacy_Sales --> Pharmacy_Shared
    Pharmacy_Inventory --> Pharmacy_Shared
```
