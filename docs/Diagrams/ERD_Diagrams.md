# Sơ đồ Thực thể Liên kết (ERD — 3NF) — `PharmacyManagement`

## 1. ERD 1: Danh mục cốt lõi & Hệ thống (`Catalog & System`)

```mermaid
erDiagram
    User {
        int UserId PK
        nvarchar Username
        tinyint Role
        bit IsActive
    }

    DrugCategory {
        int DrugCategoryId PK
        nvarchar GroupCode
        nvarchar GroupName
    }

    Drug {
        int DrugId PK
        int DrugCategoryId FK
        nvarchar DrugCode
        nvarchar DrugName
        decimal ListPrice
    }

    DrugUnitConversion {
        int DrugUnitConversionId PK
        int DrugId FK
        nvarchar UnitName
        int ConversionFactor
        decimal SellingPrice
        bit IsBaseUnit
    }

    SupplierGroup {
        int SupplierGroupId PK
        nvarchar GroupCode
        nvarchar GroupName
    }

    Supplier {
        int SupplierId PK
        int SupplierGroupId FK
        nvarchar SupplierCode
        nvarchar FullName
        decimal CurrentDebt
    }

    CustomerGroup {
        int CustomerGroupId PK
        nvarchar GroupCode
        nvarchar GroupName
    }

    Customer {
        int CustomerId PK
        int CustomerGroupId FK
        nvarchar CustomerCode
        nvarchar FullName
        decimal CurrentDebt
        int LoyaltyPoints
    }

    SystemSetting {
        nvarchar SettingKey PK
        nvarchar SettingValue
        int UpdatedByUserId FK
    }

    SystemAuditLog {
        bigint AuditLogId PK
        int ActorUserId
        nvarchar ActionType
        nvarchar EntityName
    }

    VietQrSetting {
        int VietQrSettingId PK
        nvarchar BankBin
        nvarchar AccountNumber
        int UpdatedByUserId FK
    }

    DrugCategory ||--o{ Drug : "contains"
    Drug ||--o{ DrugUnitConversion : "has_units"
    SupplierGroup |o--o{ Supplier : "groups"
    CustomerGroup |o--o{ Customer : "groups"
    User |o--o{ SystemSetting : "updates"
    User |o--o{ VietQrSetting : "updates"
```

---

## 2. ERD 2: Đặt hàng, Nhập kho & Quản lý Lô (`Procurement & Batches`)

```mermaid
erDiagram
    User {
        int UserId PK
    }
    Supplier {
        int SupplierId PK
    }
    Drug {
        int DrugId PK
    }

    PurchaseOrder {
        int PurchaseOrderId PK
        int SupplierId FK
        int CreatedByUserId FK
        int ApprovedByUserId FK
        nvarchar DocumentCode
        tinyint OrderStatus
    }

    PurchaseOrderItem {
        int PurchaseOrderItemId PK
        int PurchaseOrderId FK
        int DrugId FK
        int OrderedQuantity
        int ReceivedQuantity
    }

    ImportReceipt {
        int ImportReceiptId PK
        int SupplierId FK
        int PurchaseOrderId FK
        int CreatedByUserId FK
        nvarchar DocumentCode
        tinyint Status
    }

    ImportReceiptItem {
        int ImportReceiptItemId PK
        int ImportReceiptId FK
        int DrugId FK
        nvarchar BatchNumber
        int Quantity
        decimal UnitImportPrice
    }

    DrugBatch {
        int DrugBatchId PK
        int DrugId FK
        int ImportReceiptId FK
        nvarchar BatchNumber
        date ExpiryDate
        int QuantityOnHand
        tinyint Status
    }

    Supplier ||--o{ PurchaseOrder : "receives_po"
    User ||--o{ PurchaseOrder : "creates_approves"
    PurchaseOrder ||--|{ PurchaseOrderItem : "has_items"
    Drug ||--o{ PurchaseOrderItem : "ordered_in"

    PurchaseOrder |o--o{ ImportReceipt : "fulfilled_by"
    Supplier ||--o{ ImportReceipt : "supplies"
    User ||--o{ ImportReceipt : "creates"
    ImportReceipt ||--|{ ImportReceiptItem : "has_items"
    Drug ||--o{ ImportReceiptItem : "imported_in"

    ImportReceipt ||--o{ DrugBatch : "generates"
    Drug ||--o{ DrugBatch : "stocked_as"
```

---

## 3. ERD 3: Kiểm kê, Xuất hủy, Trả hàng & Công nợ NCC (`Stock Control & Supplier Finance`)

```mermaid
erDiagram
    User {
        int UserId PK
    }
    Supplier {
        int SupplierId PK
    }
    Drug {
        int DrugId PK
    }
    DrugBatch {
        int DrugBatchId PK
    }

    DisposalReceipt {
        int DisposalReceiptId PK
        int CreatedByUserId FK
        int ApprovedByUserId FK
        nvarchar DocumentCode
        tinyint Status
    }

    DisposalReceiptItem {
        int DisposalReceiptItemId PK
        int DisposalReceiptId FK
        int DrugBatchId FK
        int DisposedQuantity
    }

    StockAdjustmentReceipt {
        int StockAdjustmentReceiptId PK
        int CreatedByUserId FK
        nvarchar DocumentCode
        nvarchar Reason
    }

    StockAdjustmentItem {
        int StockAdjustmentItemId PK
        int StockAdjustmentReceiptId FK
        int DrugId FK
        int DrugBatchId FK
        int QuantityDelta
    }

    SupplierReturnReceipt {
        int SupplierReturnReceiptId PK
        int SupplierId FK
        int CreatedByUserId FK
        int CancelledByUserId FK
        nvarchar DocumentCode
    }

    SupplierReturnReceiptItem {
        int SupplierReturnReceiptItemId PK
        int SupplierReturnReceiptId FK
        int DrugId FK
        int DrugBatchId FK
        int Quantity
    }

    SupplierDebtPayment {
        int SupplierDebtPaymentId PK
        int SupplierId FK
        int CreatedByUserId FK
        int CancelledByUserId FK
        decimal PaymentAmount
    }

    User ||--o{ DisposalReceipt : "creates_approves"
    DisposalReceipt ||--|{ DisposalReceiptItem : "has_items"
    DrugBatch ||--o{ DisposalReceiptItem : "disposed_in"

    User ||--o{ StockAdjustmentReceipt : "creates"
    StockAdjustmentReceipt ||--|{ StockAdjustmentItem : "has_items"
    Drug ||--o{ StockAdjustmentItem : "adjusted_drug"
    DrugBatch ||--o{ StockAdjustmentItem : "adjusted_batch"

    Supplier ||--o{ SupplierReturnReceipt : "receives_return"
    User ||--o{ SupplierReturnReceipt : "creates_cancels"
    SupplierReturnReceipt ||--|{ SupplierReturnReceiptItem : "has_items"
    Drug ||--o{ SupplierReturnReceiptItem : "returned_drug"
    DrugBatch ||--o{ SupplierReturnReceiptItem : "returned_batch"

    Supplier ||--o{ SupplierDebtPayment : "paid_by"
    User ||--o{ SupplierDebtPayment : "creates_cancels"
```

---

## 4. ERD 4: Bán hàng POS, Ca làm việc, Khuyến mãi & Đổi trả (`Sales, Shifts & Pricing`)

```mermaid
erDiagram
    User {
        int UserId PK
    }
    CustomerGroup {
        int CustomerGroupId PK
    }
    Customer {
        int CustomerId PK
    }
    DrugCategory {
        int DrugCategoryId PK
    }
    Drug {
        int DrugId PK
    }
    DrugBatch {
        int DrugBatchId PK
    }

    WorkShift {
        int WorkShiftId PK
        int OpenedByUserId FK
        int ClosedByUserId FK
        nvarchar ShiftCode
        tinyint Status
    }

    WorkShiftCashFlow {
        int CashFlowId PK
        int WorkShiftId FK
        int CreatedByUserId FK
        tinyint FlowType
        decimal Amount
    }

    Invoice {
        int InvoiceId PK
        int CustomerId FK
        int ShiftId FK
        int CreatedByUserId FK
        int CancelledByUserId FK
        nvarchar DocumentCode
        decimal TotalAmount
    }

    InvoiceItem {
        int InvoiceItemId PK
        int InvoiceId FK
        int DrugId FK
        int DrugBatchId FK
        int Quantity
        decimal HistoricalUnitPrice
    }

    ReturnReceipt {
        int ReturnReceiptId PK
        int OriginalInvoiceId FK
        int CustomerId FK
        int ShiftId FK
        int CreatedByUserId FK
        decimal TotalRefundAmount
    }

    ReturnReceiptItem {
        int ReturnReceiptItemId PK
        int ReturnReceiptId FK
        int DrugId FK
        int DrugBatchId FK
        int ReturnedQuantity
    }

    Promotion {
        int PromotionId PK
        int TargetCategoryId FK
        int TargetDrugId FK
        nvarchar PromotionCode
        tinyint DiscountType
    }

    PriceBook {
        int PriceBookId PK
        int CustomerGroupId FK
        nvarchar PriceBookCode
        bit IsDefault
    }

    PriceBookItem {
        int PriceBookItemId PK
        int PriceBookId FK
        int DrugId FK
        decimal CustomPrice
    }

    PrescriptionTemplate {
        int PrescriptionTemplateId PK
        nvarchar TemplateCode
        nvarchar TemplateName
    }

    PrescriptionTemplateItem {
        int PrescriptionTemplateItemId PK
        int PrescriptionTemplateId FK
        int DrugId FK
        int Quantity
    }

    CustomerDebtPayment {
        int CustomerDebtPaymentId PK
        int CustomerId FK
        int CreatedByUserId FK
        int CancelledByUserId FK
        decimal PaymentAmount
    }

    User ||--o{ WorkShift : "opens_closes"
    WorkShift ||--o{ WorkShiftCashFlow : "tracks_cash"
    User ||--o{ WorkShiftCashFlow : "records"

    Customer |o--o{ Invoice : "buys"
    WorkShift |o--o{ Invoice : "in_shift"
    User ||--o{ Invoice : "creates_cancels"
    Invoice ||--|{ InvoiceItem : "has_items"
    Drug ||--o{ InvoiceItem : "sold_drug"
    DrugBatch ||--o{ InvoiceItem : "deducted_batch"

    Invoice ||--o{ ReturnReceipt : "returned_from"
    Customer |o--o{ ReturnReceipt : "requests"
    WorkShift |o--o{ ReturnReceipt : "in_shift"
    User ||--o{ ReturnReceipt : "processes"
    ReturnReceipt ||--|{ ReturnReceiptItem : "has_items"
    Drug ||--o{ ReturnReceiptItem : "returned_drug"
    DrugBatch ||--o{ ReturnReceiptItem : "restocked_batch"

    DrugCategory |o--o{ Promotion : "targets_category"
    Drug |o--o{ Promotion : "targets_drug"

    CustomerGroup |o--o{ PriceBook : "applies_to"
    PriceBook ||--|{ PriceBookItem : "has_prices"
    Drug ||--o{ PriceBookItem : "priced_in"

    PrescriptionTemplate ||--|{ PrescriptionTemplateItem : "contains"
    Drug ||--o{ PrescriptionTemplateItem : "prescribed_in"

    Customer ||--o{ CustomerDebtPayment : "pays_debt"
    User ||--o{ CustomerDebtPayment : "creates_cancels"
```
