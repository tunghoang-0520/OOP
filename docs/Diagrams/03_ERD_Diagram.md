# Sơ đồ Thực thể – Liên kết (ERD — 17 Bảng Chuẩn 3NF)

> Đồng bộ 1–1 với [01_CreateSchema_3NF.sql](file:///b:/OOP/Database/01_CreateSchema_3NF.sql) và [03_AddInventoryRulesAndUnitConversions.sql](file:///b:/OOP/Database/03_AddInventoryRulesAndUnitConversions.sql).  
> Toàn bộ khóa ngoại dùng `ON DELETE NO ACTION` (riêng `DrugUnitConversion → Drug` dùng `ON DELETE CASCADE`) để bảo toàn lịch sử kiểm toán.

```mermaid
erDiagram
    User {
        int UserId PK
        nvarchar UserCode UK
        nvarchar Username UK
        nvarchar PasswordHash
        nvarchar FullName
        tinyint Role
        bit IsActive
    }

    RbacPermissionMatrix {
        varchar FeatureKey PK
        int SortOrder
        nvarchar GroupName
        nvarchar FeatureName
        varchar RoutePath
        nvarchar AdminAccess
        nvarchar WarehouseManagerAccess
        nvarchar PharmacistAccess
        bit IsAdminLocked
    }

    Supplier {
        int SupplierId PK
        nvarchar SupplierCode UK
        nvarchar SupplierName
        nvarchar TaxCode
        nvarchar PhoneNumber
        int PaymentTermDays
        decimal CurrentDebt
        bit IsActive
    }

    Drug {
        int DrugId PK
        nvarchar DrugCode UK
        nvarchar Barcode UK
        nvarchar DrugName
        nvarchar ActiveIngredient
        nvarchar Unit
        decimal ListPrice
        int MinimumStockLevel
        int MaximumStockLevel
        bit IsPrescriptionDrug
        bit IsReturnable
        bit IsActive
    }

    DrugUnitConversion {
        int DrugUnitConversionId PK
        int DrugId FK
        nvarchar UnitName
        int ConversionFactor
        decimal SellingPrice
        bit IsBaseUnit
    }

    ImportReceipt {
        int ImportReceiptId PK
        nvarchar ImportReceiptCode UK
        datetime2 DocumentDate
        int SupplierId FK
        int CreatedByUserId FK
        tinyint Status
        decimal DiscountAmount
        decimal VatPercent
        decimal VatAmount
        decimal PaidAmount
        decimal TotalImportAmount
    }

    ImportReceiptItem {
        int ImportReceiptItemId PK
        int ImportReceiptId FK
        int DrugId FK
        nvarchar BatchNumber
        date ManufactureDate
        date ExpiryDate
        int Quantity
        decimal UnitImportPrice
    }

    DrugBatch {
        int DrugBatchId PK
        int DrugId FK
        int ImportReceiptId FK
        nvarchar BatchNumber
        date ManufactureDate
        date ExpiryDate
        int InitialQuantity
        int QuantityOnHand
        decimal HistoricalCostPrice
        tinyint Status
    }

    DisposalReceipt {
        int DisposalReceiptId PK
        nvarchar DisposalReceiptCode UK
        datetime2 DocumentDate
        int CreatedByUserId FK
        int ApprovedByUserId FK
        tinyint DisposalType
        tinyint Status
        decimal TotalLossAmount
    }

    DisposalReceiptItem {
        int DisposalReceiptItemId PK
        int DisposalReceiptId FK
        int DrugBatchId FK
        int DisposedQuantity
        decimal HistoricalCostPrice
    }

    SupplierDebtPayment {
        int SupplierDebtPaymentId PK
        nvarchar PaymentCode UK
        int SupplierId FK
        int CreatedByUserId FK
        int CancelledByUserId FK
        datetime2 PaymentDate
        decimal PaymentAmount
        tinyint PaymentMethod
        tinyint Status
    }

    Customer {
        int CustomerId PK
        nvarchar CustomerCode UK
        nvarchar FullName
        nvarchar PhoneNumber
        int LoyaltyPoints
        tinyint MemberTier
        bit IsActive
    }

    Promotion {
        int PromotionId PK
        nvarchar PromotionCode UK
        nvarchar ProgramName
        tinyint DiscountType
        decimal DiscountValue
        decimal MaxDiscountAmount
        decimal MinOrderAmount
        tinyint ApplicableScope
        int TargetDrugId FK
        tinyint MinMemberTier
        int UsageLimit
        int UsedCount
        date StartDate
        date EndDate
        bit IsActive
    }

    Invoice {
        int InvoiceId PK
        nvarchar InvoiceCode UK
        datetime2 DocumentDate
        int CustomerId FK
        int CreatedByUserId FK
        int CancelledByUserId FK
        tinyint PaymentMethod
        nvarchar DiscountStrategyCode
        decimal Subtotal
        decimal DiscountAmount
        decimal TotalAmount
        int EarnedPoints
        tinyint Status
    }

    InvoiceItem {
        int InvoiceItemId PK
        int InvoiceId FK
        int DrugId FK
        int DrugBatchId FK
        int Quantity
        decimal HistoricalUnitPrice
        decimal HistoricalCostPrice
    }

    ReturnReceipt {
        int ReturnReceiptId PK
        nvarchar ReturnDocumentCode UK
        int OriginalInvoiceId FK
        int CustomerId FK
        int CreatedByUserId FK
        datetime2 DocumentDate
        nvarchar Reason
        decimal TotalRefundAmount
        tinyint Status
    }

    ReturnReceiptItem {
        int ReturnReceiptItemId PK
        int ReturnReceiptId FK
        int DrugId FK
        int DrugBatchId FK
        int ReturnedQuantity
        decimal HistoricalRefundUnitPrice
        bit RestockToInventory
    }

    %% Quan he Shared / TV1
    Drug ||--o{ DrugUnitConversion : "co quy doi DVT"
    Supplier ||--o{ ImportReceipt : "cung cap"
    User ||--o{ ImportReceipt : "lap phieu nhap"
    ImportReceipt ||--|{ ImportReceiptItem : "gom dong nhap"
    Drug ||--o{ ImportReceiptItem : "nhap thuoc (n-n #1)"
    Drug ||--o{ DrugBatch : "co lo FEFO"
    ImportReceipt ||--o{ DrugBatch : "sinh lo"

    User ||--o{ DisposalReceipt : "lap phieu huy"
    User ||--o{ DisposalReceipt : "duyet huy"
    DisposalReceipt ||--|{ DisposalReceiptItem : "gom dong huy"
    DrugBatch ||--o{ DisposalReceiptItem : "xuat huy lo (n-n #2)"

    Supplier ||--o{ SupplierDebtPayment : "nhan thanh toan no"
    User ||--o{ SupplierDebtPayment : "lap phieu chi"
    User ||--o{ SupplierDebtPayment : "huy phieu chi"

    %% Quan he TV2 & Xuyen phan he TV2 -> TV1
    Drug ||--o{ Promotion : "ap dung KM (Cross FK)"
    Customer ||--o{ Invoice : "mua hang"
    User ||--o{ Invoice : "lap hoa don"
    User ||--o{ Invoice : "huy hoa don"
    Invoice ||--|{ InvoiceItem : "gom dong hoa don"
    Drug ||--o{ InvoiceItem : "ban thuoc (Cross FK, n-n #3)"
    DrugBatch ||--o{ InvoiceItem : "tru lo FEFO (Cross FK)"

    Invoice ||--o{ ReturnReceipt : "hoa don goc"
    Customer ||--o{ ReturnReceipt : "doi tra"
    User ||--o{ ReturnReceipt : "lap phieu tra"
    ReturnReceipt ||--|{ ReturnReceiptItem : "gom dong tra"
    Drug ||--o{ ReturnReceiptItem : "tra thuoc (Cross FK, n-n #4)"
    DrugBatch ||--o{ ReturnReceiptItem : "hoan lo (Cross FK)"
```

## Chú thích kỹ thuật 3NF & Thuộc tính lịch sử

| Bảng trung gian (n–n) | Thuộc tính lịch sử snapshot | Mục đích |
| :--- | :--- | :--- |
| `ImportReceiptItem` | `UnitImportPrice`, `BatchNumber`, `ExpiryDate` | Lưu đơn giá nhập từng lô tại thời điểm nhập |
| `DisposalReceiptItem` | `HistoricalCostPrice`, `DisposedQuantity` | Tính chính xác giá trị tổn thất xuất hủy |
| `InvoiceItem` | `HistoricalUnitPrice`, `HistoricalCostPrice` | Chống sai lệch doanh thu & giá vốn COGS (BC05) khi giá niêm yết thay đổi |
| `ReturnReceiptItem` | `HistoricalRefundUnitPrice`, `RestockToInventory` | Hoàn tiền đúng giá thực trả trên hóa đơn gốc |

- **5 FK xuyên phân hệ (`TV2 → TV1`):** `Promotion.TargetDrugId → Drug`, `InvoiceItem.DrugId → Drug`, `InvoiceItem.DrugBatchId → DrugBatch`, `ReturnReceiptItem.DrugId → Drug`, `ReturnReceiptItem.DrugBatchId → DrugBatch`.
- **Tổng số bảng:** **17 bảng** (Shared: `User`, `RbacPermissionMatrix`; TV1: 9 bảng; TV2: 6 bảng).

