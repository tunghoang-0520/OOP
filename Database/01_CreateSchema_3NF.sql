-- ==============================================================================
-- BTL MI4090 — PHARMACY MANAGEMENT SYSTEM (GPP)
-- File: 01_CreateSchema_3NF.sql
-- Description: Initialize 3NF relational database schema (18 tables, 31 FKs,
--              5 junction n-n tables, 5 cross-module FKs TV2 -> TV1, CHECK/UQ & Indexes).
--              1-to-1 alignment with C# Rich Domain Entities (0% drift).
--              All FKs use ON DELETE NO ACTION to preserve cross-module audit history.
-- ==============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- ==============================================================================
-- [SHARED] USER & RBAC TABLE (Shared TV1 <-> TV2; mapped 1-to-1 with User)
-- ==============================================================================
CREATE TABLE dbo.[User]
(
    UserId        INT IDENTITY(1,1) NOT NULL,
    UserCode      NVARCHAR(20)      NOT NULL,
    Username      NVARCHAR(50)      NOT NULL,
    PasswordHash  NVARCHAR(256)     NOT NULL,
    FullName      NVARCHAR(120)     NOT NULL,
    PhoneNumber   NVARCHAR(20)      NULL,
    Email         NVARCHAR(120)     NULL,
    Address       NVARCHAR(255)     NULL,
    Degree        NVARCHAR(120)     NULL,
    DegreeNumber  NVARCHAR(60)      NULL,
    DegreeIssuedBy NVARCHAR(150)    NULL,
    DegreeIssuedDate DATE           NULL,
    DegreeImageUrl NVARCHAR(300)    NULL,
    Role          TINYINT           NOT NULL, -- 1 = Admin, 2 = WarehouseManager, 3 = Pharmacist
    IsActive      BIT               NOT NULL CONSTRAINT DF_User_IsActive DEFAULT (1),
    CreatedAt     DATETIME2(0)      NOT NULL CONSTRAINT DF_User_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt     DATETIME2(0)      NULL,

    CONSTRAINT PK_User PRIMARY KEY CLUSTERED (UserId),
    CONSTRAINT UQ_User_UserCode UNIQUE (UserCode),
    CONSTRAINT UQ_User_Username UNIQUE (Username),
    CONSTRAINT CK_User_Role CHECK (Role IN (1, 2, 3))
);
GO

-- ==============================================================================
-- [TV1 — 9 TABLES 3NF] INVENTORY, FEFO BATCHES, PROCUREMENT, DISPOSAL & DEBT
-- ==============================================================================

-- 1. DrugCategory (mapped 1-to-1 with DrugCategory)
CREATE TABLE dbo.DrugCategory
(
    DrugCategoryId INT IDENTITY(1,1) NOT NULL,
    GroupCode      NVARCHAR(20)      NOT NULL,
    GroupName      NVARCHAR(120)     NOT NULL,
    Description    NVARCHAR(300)     NULL,
    IsActive       BIT               NOT NULL CONSTRAINT DF_DrugCategory_IsActive DEFAULT (1),
    CreatedAt      DATETIME2(0)      NOT NULL CONSTRAINT DF_DrugCategory_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt      DATETIME2(0)      NULL,

    CONSTRAINT PK_DrugCategory PRIMARY KEY CLUSTERED (DrugCategoryId),
    CONSTRAINT UQ_DrugCategory_GroupCode UNIQUE (GroupCode),
    CONSTRAINT UQ_DrugCategory_GroupName UNIQUE (GroupName)
);
GO

-- 2a. SupplierGroup (3NF lookup table for Supplier classification)
CREATE TABLE dbo.SupplierGroup
(
    SupplierGroupId INT IDENTITY(1,1) NOT NULL,
    GroupCode       NVARCHAR(20)      NOT NULL,
    GroupName       NVARCHAR(120)     NOT NULL,
    Description     NVARCHAR(300)     NULL,
    IsActive        BIT               NOT NULL CONSTRAINT DF_SupplierGroup_IsActive DEFAULT (1),
    CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_SupplierGroup_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt       DATETIME2(0)      NULL,

    CONSTRAINT PK_SupplierGroup PRIMARY KEY CLUSTERED (SupplierGroupId),
    CONSTRAINT UQ_SupplierGroup_GroupCode UNIQUE (GroupCode),
    CONSTRAINT UQ_SupplierGroup_GroupName UNIQUE (GroupName)
);
GO

-- 2b. Supplier (mapped 1-to-1 with Supplier)
CREATE TABLE dbo.Supplier
(
    SupplierId       INT IDENTITY(1,1) NOT NULL,
    SupplierCode     NVARCHAR(20)      NOT NULL,
    SupplierName     NVARCHAR(150)     NOT NULL,
    SupplierGroupId  INT               NULL,
    TaxCode          NVARCHAR(30)      NULL,
    ContactPerson    NVARCHAR(120)     NULL,
    PhoneNumber      NVARCHAR(20)      NULL,
    Email            NVARCHAR(120)     NULL,
    Address          NVARCHAR(255)     NULL,
    PaymentTermDays  INT               NOT NULL CONSTRAINT DF_Supplier_PaymentTermDays DEFAULT (30),
    CurrentDebt      DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Supplier_CurrentDebt DEFAULT (0),
    IsActive         BIT               NOT NULL CONSTRAINT DF_Supplier_IsActive DEFAULT (1),
    CreatedAt        DATETIME2(0)      NOT NULL CONSTRAINT DF_Supplier_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt        DATETIME2(0)      NULL,

    CONSTRAINT PK_Supplier PRIMARY KEY CLUSTERED (SupplierId),
    CONSTRAINT UQ_Supplier_SupplierCode UNIQUE (SupplierCode),
    CONSTRAINT FK_Supplier_SupplierGroup FOREIGN KEY (SupplierGroupId)
        REFERENCES dbo.SupplierGroup(SupplierGroupId) ON DELETE NO ACTION,
    CONSTRAINT CK_Supplier_PaymentTermDays CHECK (PaymentTermDays >= 0),
    CONSTRAINT CK_Supplier_CurrentDebt CHECK (CurrentDebt >= 0)
);
GO

-- 3. Drug (Shared parent table; TV2 links FKs from InvoiceItem & ReturnReceiptItem)
CREATE TABLE dbo.Drug
(
    DrugId              INT IDENTITY(1,1) NOT NULL,
    DrugCode            NVARCHAR(20)      NOT NULL,
    Barcode             NVARCHAR(50)      NULL,
    NationalDrugCode    NVARCHAR(50)      NULL,
    RegistrationNumber  NVARCHAR(50)      NULL,
    DrugName            NVARCHAR(150)     NOT NULL,
    ShortName           NVARCHAR(50)      NULL,
    DrugCategoryId      INT               NOT NULL,
    ActiveIngredient    NVARCHAR(200)     NOT NULL,
    DosageForm          NVARCHAR(100)     NULL,
    Concentration       NVARCHAR(100)     NULL,
    Manufacturer        NVARCHAR(150)     NULL,
    CountryOfOrigin     NVARCHAR(80)      NULL,
    Unit                NVARCHAR(30)      NOT NULL,
    ListPrice           DECIMAL(18,2)     NOT NULL,
    MinimumStockLevel   INT               NOT NULL CONSTRAINT DF_Drug_MinimumStockLevel DEFAULT (10),
    StorageCondition    NVARCHAR(100)     NOT NULL CONSTRAINT DF_Drug_StorageCondition DEFAULT (N'Thường'),
    StorageLocation     NVARCHAR(100)     NULL,
    IsPrescriptionDrug  BIT               NOT NULL CONSTRAINT DF_Drug_IsPrescriptionDrug DEFAULT (0),
    IsReturnable        BIT               NOT NULL CONSTRAINT DF_Drug_IsReturnable DEFAULT (1),
    IsActive            BIT               NOT NULL CONSTRAINT DF_Drug_IsActive DEFAULT (1),
    CreatedAt           DATETIME2(0)      NOT NULL CONSTRAINT DF_Drug_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt           DATETIME2(0)      NULL,

    CONSTRAINT PK_Drug PRIMARY KEY CLUSTERED (DrugId),
    CONSTRAINT UQ_Drug_DrugCode UNIQUE (DrugCode),
    CONSTRAINT FK_Drug_DrugCategory FOREIGN KEY (DrugCategoryId)
        REFERENCES dbo.DrugCategory(DrugCategoryId) ON DELETE NO ACTION,
    CONSTRAINT CK_Drug_ListPrice CHECK (ListPrice > 0),
    CONSTRAINT CK_Drug_MinimumStockLevel CHECK (MinimumStockLevel >= 0)
);
GO

CREATE UNIQUE NONCLUSTERED INDEX IX_Drug_Barcode_Unique
    ON dbo.Drug (Barcode)
    WHERE Barcode IS NOT NULL;
GO

CREATE NONCLUSTERED INDEX IX_Drug_NationalDrugCode
    ON dbo.Drug (NationalDrugCode)
    WHERE NationalDrugCode IS NOT NULL;
GO

CREATE NONCLUSTERED INDEX IX_Drug_RegistrationNumber
    ON dbo.Drug (RegistrationNumber)
    WHERE RegistrationNumber IS NOT NULL;
GO

CREATE NONCLUSTERED INDEX IX_Drug_IsActive_IsPrescriptionDrug
    ON dbo.Drug (IsActive, IsPrescriptionDrug)
    INCLUDE (DrugCode, DrugName, ShortName, Unit, ListPrice);
GO

-- 4. ImportReceipt (mapped 1-to-1 with ImportReceipt)
CREATE TABLE dbo.ImportReceipt
(
    ImportReceiptId    INT IDENTITY(1,1) NOT NULL,
    ImportReceiptCode  NVARCHAR(30)      NOT NULL,
    DocumentDate       DATETIME2(0)      NOT NULL CONSTRAINT DF_ImportReceipt_DocumentDate DEFAULT (SYSDATETIME()),
    SupplierId         INT               NOT NULL,
    PurchaseOrderId    INT               NULL,
    CreatedByUserId    INT               NOT NULL,
    Status             TINYINT           NOT NULL CONSTRAINT DF_ImportReceipt_Status DEFAULT (1), -- 1=Draft, 2=Completed, 3=Cancelled
    DiscountAmount     DECIMAL(18,2)     NOT NULL CONSTRAINT DF_ImportReceipt_DiscountAmount DEFAULT (0),
    VatPercent         DECIMAL(5,2)      NOT NULL CONSTRAINT DF_ImportReceipt_VatPercent DEFAULT (0),
    VatAmount          DECIMAL(18,2)     NOT NULL CONSTRAINT DF_ImportReceipt_VatAmount DEFAULT (0),
    PaidAmount         DECIMAL(18,2)     NOT NULL CONSTRAINT DF_ImportReceipt_PaidAmount DEFAULT (0),
    TotalImportAmount  DECIMAL(18,2)     NOT NULL CONSTRAINT DF_ImportReceipt_TotalImportAmount DEFAULT (0),
    Notes              NVARCHAR(400)     NULL,
    CreatedAt          DATETIME2(0)      NOT NULL CONSTRAINT DF_ImportReceipt_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt          DATETIME2(0)      NULL,

    CONSTRAINT PK_ImportReceipt PRIMARY KEY CLUSTERED (ImportReceiptId),
    CONSTRAINT UQ_ImportReceipt_ImportReceiptCode UNIQUE (ImportReceiptCode),
    CONSTRAINT FK_ImportReceipt_Supplier FOREIGN KEY (SupplierId)
        REFERENCES dbo.Supplier(SupplierId) ON DELETE NO ACTION,
    CONSTRAINT FK_ImportReceipt_CreatedByUser FOREIGN KEY (CreatedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT CK_ImportReceipt_Status CHECK (Status IN (1, 2, 3)),
    CONSTRAINT CK_ImportReceipt_DiscountAmount CHECK (DiscountAmount >= 0),
    CONSTRAINT CK_ImportReceipt_VatPercent CHECK (VatPercent >= 0 AND VatPercent <= 100),
    CONSTRAINT CK_ImportReceipt_VatAmount CHECK (VatAmount >= 0),
    CONSTRAINT CK_ImportReceipt_PaidAmount CHECK (PaidAmount >= 0),
    CONSTRAINT CK_ImportReceipt_TotalImportAmount CHECK (TotalImportAmount >= 0)
);
GO

-- 5. ImportReceiptItem (Junction n-n #1: ImportReceipt <-> Drug)
CREATE TABLE dbo.ImportReceiptItem
(
    ImportReceiptItemId  INT IDENTITY(1,1) NOT NULL,
    ImportReceiptId      INT               NOT NULL,
    DrugId               INT               NOT NULL,
    BatchNumber          NVARCHAR(50)      NOT NULL,
    ManufactureDate      DATE              NOT NULL,
    ExpiryDate           DATE              NOT NULL,
    Quantity             INT               NOT NULL,
    UnitImportPrice      DECIMAL(18,2)     NOT NULL,

    CONSTRAINT PK_ImportReceiptItem PRIMARY KEY CLUSTERED (ImportReceiptItemId),
    CONSTRAINT FK_ImportReceiptItem_ImportReceipt FOREIGN KEY (ImportReceiptId)
        REFERENCES dbo.ImportReceipt(ImportReceiptId) ON DELETE NO ACTION,
    CONSTRAINT FK_ImportReceiptItem_Drug FOREIGN KEY (DrugId)
        REFERENCES dbo.Drug(DrugId) ON DELETE NO ACTION,
    CONSTRAINT CK_ImportReceiptItem_Quantity CHECK (Quantity > 0),
    CONSTRAINT CK_ImportReceiptItem_UnitImportPrice CHECK (UnitImportPrice > 0),
    CONSTRAINT CK_ImportReceiptItem_ExpiryAfterManufacture CHECK (ExpiryDate > ManufactureDate),
    CONSTRAINT UQ_ImportReceiptItem_Receipt_Drug_Batch UNIQUE (ImportReceiptId, DrugId, BatchNumber)
);
GO

-- 6. DrugBatch (Shared parent for FEFO; TV2 links FKs from InvoiceItem & ReturnReceiptItem)
CREATE TABLE dbo.DrugBatch
(
    DrugBatchId          INT IDENTITY(1,1) NOT NULL,
    DrugId               INT               NOT NULL,
    ImportReceiptId      INT               NOT NULL,
    BatchNumber          NVARCHAR(50)      NOT NULL,
    ManufactureDate      DATE              NOT NULL,
    ExpiryDate           DATE              NOT NULL,
    InitialQuantity      INT               NOT NULL,
    QuantityOnHand       INT               NOT NULL,
    HistoricalCostPrice  DECIMAL(18,2)     NOT NULL,
    Status               TINYINT           NOT NULL CONSTRAINT DF_DrugBatch_Status DEFAULT (1), -- 1=Active, 2=Depleted, 3=Expired, 4=Disposed
    CreatedAt            DATETIME2(0)      NOT NULL CONSTRAINT DF_DrugBatch_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt            DATETIME2(0)      NULL,

    CONSTRAINT PK_DrugBatch PRIMARY KEY CLUSTERED (DrugBatchId),
    CONSTRAINT FK_DrugBatch_Drug FOREIGN KEY (DrugId)
        REFERENCES dbo.Drug(DrugId) ON DELETE NO ACTION,
    CONSTRAINT FK_DrugBatch_ImportReceipt FOREIGN KEY (ImportReceiptId)
        REFERENCES dbo.ImportReceipt(ImportReceiptId) ON DELETE NO ACTION,
    CONSTRAINT CK_DrugBatch_InitialQuantity CHECK (InitialQuantity > 0),
    CONSTRAINT CK_DrugBatch_QuantityOnHand CHECK (QuantityOnHand >= 0),
    CONSTRAINT CK_DrugBatch_QuantityNotExceedInitial CHECK (QuantityOnHand <= InitialQuantity),
    CONSTRAINT CK_DrugBatch_HistoricalCostPrice CHECK (HistoricalCostPrice > 0),
    CONSTRAINT CK_DrugBatch_ExpiryAfterManufacture CHECK (ExpiryDate > ManufactureDate),
    CONSTRAINT CK_DrugBatch_Status CHECK (Status IN (1, 2, 3, 4)),
    CONSTRAINT UQ_DrugBatch_Drug_Batch_Receipt UNIQUE (DrugId, BatchNumber, ImportReceiptId)
);
GO

-- 7. DisposalReceipt (mapped 1-to-1 with DisposalReceipt)
CREATE TABLE dbo.DisposalReceipt
(
    DisposalReceiptId    INT IDENTITY(1,1) NOT NULL,
    DisposalReceiptCode  NVARCHAR(30)      NOT NULL,
    DocumentDate         DATETIME2(0)      NOT NULL CONSTRAINT DF_DisposalReceipt_DocumentDate DEFAULT (SYSDATETIME()),
    CreatedByUserId      INT               NOT NULL,
    ApprovedByUserId     INT               NULL,
    ApprovedAt           DATETIME2(0)      NULL,
    DisposalType         TINYINT           NOT NULL CONSTRAINT DF_DisposalReceipt_DisposalType DEFAULT (1), -- 1=ExpiredOrDamaged, 2=MinistryRecall, 3=InternalUse
    DisposalReason       NVARCHAR(300)     NOT NULL,
    Status               TINYINT           NOT NULL CONSTRAINT DF_DisposalReceipt_Status DEFAULT (1), -- 1=Draft, 2=Completed, 3=Cancelled
    TotalLossAmount      DECIMAL(18,2)     NOT NULL CONSTRAINT DF_DisposalReceipt_TotalLossAmount DEFAULT (0),
    Notes                NVARCHAR(400)     NULL,
    CreatedAt            DATETIME2(0)      NOT NULL CONSTRAINT DF_DisposalReceipt_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt            DATETIME2(0)      NULL,

    CONSTRAINT PK_DisposalReceipt PRIMARY KEY CLUSTERED (DisposalReceiptId),
    CONSTRAINT UQ_DisposalReceipt_DisposalReceiptCode UNIQUE (DisposalReceiptCode),
    CONSTRAINT FK_DisposalReceipt_CreatedByUser FOREIGN KEY (CreatedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT FK_DisposalReceipt_ApprovedByUser FOREIGN KEY (ApprovedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT CK_DisposalReceipt_DisposalType CHECK (DisposalType IN (1, 2, 3)),
    CONSTRAINT CK_DisposalReceipt_Status CHECK (Status IN (1, 2, 3)),
    CONSTRAINT CK_DisposalReceipt_TotalLossAmount CHECK (TotalLossAmount >= 0)
);
GO

-- 8. DisposalReceiptItem (Junction n-n #2: DisposalReceipt <-> DrugBatch)
CREATE TABLE dbo.DisposalReceiptItem
(
    DisposalReceiptItemId  INT IDENTITY(1,1) NOT NULL,
    DisposalReceiptId      INT               NOT NULL,
    DrugBatchId            INT               NOT NULL,
    DisposedQuantity       INT               NOT NULL,
    HistoricalCostPrice    DECIMAL(18,2)     NOT NULL,

    CONSTRAINT PK_DisposalReceiptItem PRIMARY KEY CLUSTERED (DisposalReceiptItemId),
    CONSTRAINT FK_DisposalReceiptItem_DisposalReceipt FOREIGN KEY (DisposalReceiptId)
        REFERENCES dbo.DisposalReceipt(DisposalReceiptId) ON DELETE NO ACTION,
    CONSTRAINT FK_DisposalReceiptItem_DrugBatch FOREIGN KEY (DrugBatchId)
        REFERENCES dbo.DrugBatch(DrugBatchId) ON DELETE NO ACTION,
    CONSTRAINT CK_DisposalReceiptItem_DisposedQuantity CHECK (DisposedQuantity > 0),
    CONSTRAINT CK_DisposalReceiptItem_HistoricalCostPrice CHECK (HistoricalCostPrice > 0),
    CONSTRAINT UQ_DisposalReceiptItem_Receipt_Batch UNIQUE (DisposalReceiptId, DrugBatchId)
);
GO

-- 9. SupplierDebtPayment (BFD 3.4 — BR13; mapped 1-to-1 with SupplierDebtPayment)
CREATE TABLE dbo.SupplierDebtPayment
(
    SupplierDebtPaymentId  INT IDENTITY(1,1) NOT NULL,
    PaymentCode            NVARCHAR(30)      NOT NULL,
    SupplierId             INT               NOT NULL,
    CreatedByUserId        INT               NOT NULL,
    PaymentDate            DATETIME2(0)      NOT NULL CONSTRAINT DF_SupplierDebtPayment_PaymentDate DEFAULT (SYSDATETIME()),
    PaymentAmount          DECIMAL(18,2)     NOT NULL,
    PaymentMethod          TINYINT           NOT NULL CONSTRAINT DF_SupplierDebtPayment_PaymentMethod DEFAULT (2), -- 1=Cash, 2=BankTransfer
    ReferenceNumber        NVARCHAR(80)      NULL,
    Status                 TINYINT           NOT NULL CONSTRAINT DF_SupplierDebtPayment_Status DEFAULT (2), -- 1=Draft, 2=Completed, 3=Cancelled
    CancelReason           NVARCHAR(300)     NULL,
    CancelledByUserId      INT               NULL,
    CancelledAt            DATETIME2(0)      NULL,
    Notes                  NVARCHAR(400)     NULL,
    CreatedAt              DATETIME2(0)      NOT NULL CONSTRAINT DF_SupplierDebtPayment_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt              DATETIME2(0)      NULL,

    CONSTRAINT PK_SupplierDebtPayment PRIMARY KEY CLUSTERED (SupplierDebtPaymentId),
    CONSTRAINT UQ_SupplierDebtPayment_PaymentCode UNIQUE (PaymentCode),
    CONSTRAINT FK_SupplierDebtPayment_Supplier FOREIGN KEY (SupplierId)
        REFERENCES dbo.Supplier(SupplierId) ON DELETE NO ACTION,
    CONSTRAINT FK_SupplierDebtPayment_CreatedByUser FOREIGN KEY (CreatedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT FK_SupplierDebtPayment_CancelledByUser FOREIGN KEY (CancelledByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT CK_SupplierDebtPayment_PaymentAmount CHECK (PaymentAmount > 0),
    CONSTRAINT CK_SupplierDebtPayment_PaymentMethod CHECK (PaymentMethod IN (1, 2)),
    CONSTRAINT CK_SupplierDebtPayment_Status CHECK (Status IN (1, 2, 3)),
    CONSTRAINT CK_SupplierDebtPayment_CancelledAt CHECK (CancelledAt IS NULL OR CancelledAt >= PaymentDate)
);
GO

-- ==============================================================================
-- [TV1 INDEXES] OPTIMIZE JOINS, FEFO ALLOCATION & INVENTORY REPORTS
-- ==============================================================================
CREATE NONCLUSTERED INDEX IX_Drug_DrugCategory_IsActive
    ON dbo.Drug (DrugCategoryId, IsActive)
    INCLUDE (DrugCode, DrugName, ActiveIngredient, ListPrice, MinimumStockLevel);
GO

CREATE NONCLUSTERED INDEX IX_Drug_DrugName
    ON dbo.Drug (DrugName);
GO

CREATE NONCLUSTERED INDEX IX_Drug_ActiveIngredient
    ON dbo.Drug (ActiveIngredient);
GO

CREATE NONCLUSTERED INDEX IX_DrugBatch_FEFO
    ON dbo.DrugBatch (DrugId, Status, ExpiryDate ASC)
    INCLUDE (BatchNumber, QuantityOnHand, HistoricalCostPrice, InitialQuantity);
GO

CREATE NONCLUSTERED INDEX IX_DrugBatch_ExpiryDate_Status
    ON dbo.DrugBatch (ExpiryDate, Status)
    INCLUDE (DrugId, QuantityOnHand, HistoricalCostPrice);
GO

CREATE NONCLUSTERED INDEX IX_DrugBatch_ImportReceiptId
    ON dbo.DrugBatch (ImportReceiptId);
GO

CREATE NONCLUSTERED INDEX IX_ImportReceipt_DocumentDate_Status
    ON dbo.ImportReceipt (DocumentDate, Status)
    INCLUDE (SupplierId, TotalImportAmount);
GO

CREATE NONCLUSTERED INDEX IX_ImportReceipt_SupplierId
    ON dbo.ImportReceipt (SupplierId);
GO

CREATE NONCLUSTERED INDEX IX_ImportReceiptItem_ImportReceiptId
    ON dbo.ImportReceiptItem (ImportReceiptId);
GO

CREATE NONCLUSTERED INDEX IX_ImportReceiptItem_DrugId
    ON dbo.ImportReceiptItem (DrugId);
GO

CREATE NONCLUSTERED INDEX IX_DisposalReceipt_DocumentDate_Status
    ON dbo.DisposalReceipt (DocumentDate, Status)
    INCLUDE (TotalLossAmount);
GO

CREATE NONCLUSTERED INDEX IX_DisposalReceiptItem_DisposalReceiptId
    ON dbo.DisposalReceiptItem (DisposalReceiptId);
GO

CREATE NONCLUSTERED INDEX IX_DisposalReceiptItem_DrugBatchId
    ON dbo.DisposalReceiptItem (DrugBatchId);
GO

CREATE NONCLUSTERED INDEX IX_SupplierDebtPayment_Supplier_PaymentDate
    ON dbo.SupplierDebtPayment (SupplierId, PaymentDate)
    INCLUDE (Status, PaymentAmount);
GO

CREATE NONCLUSTERED INDEX IX_SupplierDebtPayment_PaymentDate_Status
    ON dbo.SupplierDebtPayment (PaymentDate, Status)
    INCLUDE (SupplierId, PaymentAmount);
GO

-- ==============================================================================
-- [TV2 — 8 TABLES 3NF] POS SALES, PRESCRIPTIONS (Rx), CUSTOMERS, PROMOTIONS & RETURNS
-- System total: 18 3NF tables (1 Shared User + 9 TV1 + 8 TV2), 31 FKs,
-- 5 junction n-n tables, and 5 direct cross-module FKs (TV2 -> TV1):
--   Cross FK #1: PrescriptionItem.DrugId     -> dbo.Drug(DrugId)
--   Cross FK #2: InvoiceItem.DrugId          -> dbo.Drug(DrugId)
--   Cross FK #3: InvoiceItem.DrugBatchId     -> dbo.DrugBatch(DrugBatchId)
--   Cross FK #4: ReturnReceiptItem.DrugId    -> dbo.Drug(DrugId)
--   Cross FK #5: ReturnReceiptItem.DrugBatchId -> dbo.DrugBatch(DrugBatchId)
-- ==============================================================================

-- Additional security constraint on shared dbo.[User] (owned by TV2 Auth/RBAC)
ALTER TABLE dbo.[User]
    ADD CONSTRAINT CK_User_PasswordHash CHECK (LEN(LTRIM(RTRIM(PasswordHash))) > 0);
GO

-- 10a. CustomerGroup (3NF lookup table for Customer classification)
CREATE TABLE dbo.CustomerGroup
(
    CustomerGroupId INT IDENTITY(1,1) NOT NULL,
    GroupCode       NVARCHAR(20)      NOT NULL,
    GroupName       NVARCHAR(120)     NOT NULL,
    Description     NVARCHAR(300)     NULL,
    IsActive        BIT               NOT NULL CONSTRAINT DF_CustomerGroup_IsActive DEFAULT (1),
    CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_CustomerGroup_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt       DATETIME2(0)      NULL,

    CONSTRAINT PK_CustomerGroup PRIMARY KEY CLUSTERED (CustomerGroupId),
    CONSTRAINT UQ_CustomerGroup_GroupCode UNIQUE (GroupCode),
    CONSTRAINT UQ_CustomerGroup_GroupName UNIQUE (GroupName)
);
GO

-- 10b. Customer (Supports BR10 automatic tier upgrades)
CREATE TABLE dbo.Customer
(
    CustomerId            INT IDENTITY(1,1) NOT NULL,
    CustomerCode          NVARCHAR(20)      NOT NULL,
    FullName              NVARCHAR(120)     NOT NULL,
    CustomerGroupId       INT               NULL,
    PhoneNumber           NVARCHAR(20)      NULL,
    DateOfBirth           DATE              NULL,
    Gender                TINYINT           NULL, -- 1 = Male, 2 = Female, 3 = Other
    Address               NVARCHAR(255)     NULL,
    CitizenId             NVARCHAR(20)      NULL,
    HealthInsuranceNumber NVARCHAR(30)      NULL,
    AllergyNotes          NVARCHAR(300)     NULL,
    CurrentDebt           DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Customer_CurrentDebt DEFAULT (0),
    LoyaltyPoints         INT               NOT NULL CONSTRAINT DF_Customer_LoyaltyPoints DEFAULT (0),
    MemberTier            TINYINT           NOT NULL CONSTRAINT DF_Customer_MemberTier DEFAULT (1), -- 1=Standard, 2=Silver, 3=Gold, 4=VIP
    IsActive              BIT               NOT NULL CONSTRAINT DF_Customer_IsActive DEFAULT (1),
    CreatedAt             DATETIME2(0)      NOT NULL CONSTRAINT DF_Customer_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt             DATETIME2(0)      NULL,

    CONSTRAINT PK_Customer PRIMARY KEY CLUSTERED (CustomerId),
    CONSTRAINT UQ_Customer_CustomerCode UNIQUE (CustomerCode),
    CONSTRAINT FK_Customer_CustomerGroup FOREIGN KEY (CustomerGroupId)
        REFERENCES dbo.CustomerGroup(CustomerGroupId) ON DELETE NO ACTION,
    CONSTRAINT CK_Customer_Gender CHECK (Gender IS NULL OR Gender IN (1, 2, 3)),
    CONSTRAINT CK_Customer_CurrentDebt CHECK (CurrentDebt >= 0),
    CONSTRAINT CK_Customer_LoyaltyPoints CHECK (LoyaltyPoints >= 0),
    CONSTRAINT CK_Customer_MemberTier CHECK (MemberTier IN (1, 2, 3, 4)),
    CONSTRAINT CK_Customer_TierMatchesPoints CHECK (
        (LoyaltyPoints < 100 AND MemberTier = 1) OR
        (LoyaltyPoints >= 100 AND LoyaltyPoints < 500 AND MemberTier = 2) OR
        (LoyaltyPoints >= 500 AND LoyaltyPoints < 1000 AND MemberTier = 3) OR
        (LoyaltyPoints >= 1000 AND MemberTier = 4)
    )
);
GO

-- 10b. WorkShift (POS Cashier Shift Management - single open shift per store)
CREATE TABLE dbo.WorkShift
(
    WorkShiftId        INT IDENTITY(1,1) NOT NULL,
    ShiftCode          NVARCHAR(30)      NOT NULL,
    OpenedByUserId     INT               NOT NULL,
    OpenedAt           DATETIME2(0)      NOT NULL CONSTRAINT DF_WorkShift_OpenedAt DEFAULT (SYSDATETIME()),
    OpeningCash        DECIMAL(18,2)     NOT NULL CONSTRAINT DF_WorkShift_OpeningCash DEFAULT (0),
    ClosedByUserId     INT               NULL,
    ClosedAt           DATETIME2(0)      NULL,
    ExpectedCash       DECIMAL(18,2)     NULL,
    ActualClosingCash  DECIMAL(18,2)     NULL,
    CashVariance       DECIMAL(18,2)     NULL,
    Status             TINYINT           NOT NULL CONSTRAINT DF_WorkShift_Status DEFAULT (1), -- 1=Open, 2=Closed
    OpenNotes          NVARCHAR(400)     NULL,
    CloseNotes         NVARCHAR(400)     NULL,
    CreatedAt          DATETIME2(0)      NOT NULL CONSTRAINT DF_WorkShift_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt          DATETIME2(0)      NULL,

    CONSTRAINT PK_WorkShift PRIMARY KEY CLUSTERED (WorkShiftId),
    CONSTRAINT UQ_WorkShift_ShiftCode UNIQUE (ShiftCode),
    CONSTRAINT FK_WorkShift_OpenedByUser FOREIGN KEY (OpenedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT FK_WorkShift_ClosedByUser FOREIGN KEY (ClosedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT CK_WorkShift_OpeningCash CHECK (OpeningCash >= 0),
    CONSTRAINT CK_WorkShift_ActualClosingCash CHECK (ActualClosingCash IS NULL OR ActualClosingCash >= 0),
    CONSTRAINT CK_WorkShift_Status CHECK (Status IN (1, 2)),
    CONSTRAINT CK_WorkShift_ClosedAt CHECK (ClosedAt IS NULL OR ClosedAt >= OpenedAt)
);
GO

CREATE UNIQUE NONCLUSTERED INDEX UX_WorkShift_SingleOpenShift
    ON dbo.WorkShift (Status)
    WHERE Status = 1;
GO

CREATE NONCLUSTERED INDEX IX_WorkShift_OpenedAt_Status
    ON dbo.WorkShift (OpenedAt DESC, Status)
    INCLUDE (ShiftCode, OpenedByUserId, ClosedByUserId, OpeningCash, ExpectedCash, ActualClosingCash, CashVariance);
GO

-- 11. Invoice (Supports BR08 financial invariants & BR09 24h cancellation State Guard)
CREATE TABLE dbo.Invoice
(
    InvoiceId             INT IDENTITY(1,1) NOT NULL,
    InvoiceCode           NVARCHAR(30)      NOT NULL,
    DocumentDate          DATETIME2(0)      NOT NULL CONSTRAINT DF_Invoice_DocumentDate DEFAULT (SYSDATETIME()),
    CustomerId            INT               NULL, -- NULL for walk-in customers without loyalty points
    ShiftId               INT               NULL,
    CreatedByUserId       INT               NOT NULL,
    PaymentMethod         TINYINT           NOT NULL CONSTRAINT DF_Invoice_PaymentMethod DEFAULT (1), -- 1=Cash, 2=BankTransfer
    DiscountStrategyCode  NVARCHAR(40)      NOT NULL CONSTRAINT DF_Invoice_DiscountStrategyCode DEFAULT (N'NONE'),
    Subtotal              DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Invoice_Subtotal DEFAULT (0),
    DiscountAmount        DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Invoice_DiscountAmount DEFAULT (0),
    TotalAmount           DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Invoice_TotalAmount DEFAULT (0),
    EarnedPoints          INT               NOT NULL CONSTRAINT DF_Invoice_EarnedPoints DEFAULT (0),
    Status                TINYINT           NOT NULL CONSTRAINT DF_Invoice_Status DEFAULT (1), -- 1=Draft, 2=Completed, 3=Cancelled
    CancelReason          NVARCHAR(300)     NULL,
    CancelledByUserId     INT               NULL,
    CancelledAt           DATETIME2(0)      NULL,
    Notes                 NVARCHAR(400)     NULL,
    CreatedAt             DATETIME2(0)      NOT NULL CONSTRAINT DF_Invoice_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt             DATETIME2(0)      NULL,

    CONSTRAINT PK_Invoice PRIMARY KEY CLUSTERED (InvoiceId),
    CONSTRAINT UQ_Invoice_InvoiceCode UNIQUE (InvoiceCode),
    CONSTRAINT FK_Invoice_Customer FOREIGN KEY (CustomerId)
        REFERENCES dbo.Customer(CustomerId) ON DELETE NO ACTION,
    CONSTRAINT FK_Invoice_WorkShift FOREIGN KEY (ShiftId)
        REFERENCES dbo.WorkShift(WorkShiftId) ON DELETE NO ACTION,
    CONSTRAINT FK_Invoice_CreatedByUser FOREIGN KEY (CreatedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT FK_Invoice_CancelledByUser FOREIGN KEY (CancelledByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT CK_Invoice_PaymentMethod CHECK (PaymentMethod IN (1, 2)),
    CONSTRAINT CK_Invoice_Status CHECK (Status IN (1, 2, 3)),
    CONSTRAINT CK_Invoice_Subtotal CHECK (Subtotal >= 0),
    CONSTRAINT CK_Invoice_DiscountAmount CHECK (DiscountAmount >= 0 AND DiscountAmount <= Subtotal),
    CONSTRAINT CK_Invoice_TotalAmount CHECK (TotalAmount >= 0 AND TotalAmount = Subtotal - DiscountAmount),
    CONSTRAINT CK_Invoice_EarnedPoints CHECK (EarnedPoints >= 0),
    CONSTRAINT CK_Invoice_CancelledAt CHECK (CancelledAt IS NULL OR CancelledAt >= DocumentDate)
);
GO

-- 14. InvoiceItem (Junction n-n #4: Invoice <-> Drug/DrugBatch; Cross-Module FK #2 & #3 TV2 -> TV1)
--     Snapshots HistoricalUnitPrice & HistoricalCostPrice per FEFO batch for exact COGS/BC05 (BR08)
CREATE TABLE dbo.InvoiceItem
(
    InvoiceItemId        INT IDENTITY(1,1) NOT NULL,
    InvoiceId            INT               NOT NULL,
    DrugId               INT               NOT NULL,
    DrugBatchId          INT               NOT NULL,
    Quantity             INT               NOT NULL,
    HistoricalUnitPrice  DECIMAL(18,2)     NOT NULL,
    HistoricalCostPrice  DECIMAL(18,2)     NOT NULL,

    CONSTRAINT PK_InvoiceItem PRIMARY KEY CLUSTERED (InvoiceItemId),
    CONSTRAINT FK_InvoiceItem_Invoice FOREIGN KEY (InvoiceId)
        REFERENCES dbo.Invoice(InvoiceId) ON DELETE NO ACTION,
    CONSTRAINT FK_InvoiceItem_Drug FOREIGN KEY (DrugId)
        REFERENCES dbo.Drug(DrugId) ON DELETE NO ACTION,
    CONSTRAINT FK_InvoiceItem_DrugBatch FOREIGN KEY (DrugBatchId)
        REFERENCES dbo.DrugBatch(DrugBatchId) ON DELETE NO ACTION,
    CONSTRAINT CK_InvoiceItem_Quantity CHECK (Quantity > 0),
    CONSTRAINT CK_InvoiceItem_HistoricalUnitPrice CHECK (HistoricalUnitPrice > 0),
    CONSTRAINT CK_InvoiceItem_HistoricalCostPrice CHECK (HistoricalCostPrice >= 0),
    CONSTRAINT UQ_InvoiceItem_Invoice_DrugBatch UNIQUE (InvoiceId, DrugBatchId)
);
GO

-- ==============================================================================
-- [TV2 INDEXES] OPTIMIZE POS, PRESCRIPTION, CUSTOMER & BC03/BC04/BC05 REPORTS
-- ==============================================================================
CREATE NONCLUSTERED INDEX IX_User_Role_IsActive
    ON dbo.[User] (Role, IsActive)
    INCLUDE (UserCode, Username, FullName);
GO

CREATE NONCLUSTERED INDEX IX_Customer_PhoneNumber
    ON dbo.Customer (PhoneNumber)
    INCLUDE (CustomerCode, FullName, MemberTier, LoyaltyPoints);
GO

CREATE NONCLUSTERED INDEX IX_Customer_MemberTier_IsActive
    ON dbo.Customer (MemberTier, IsActive)
    INCLUDE (CustomerCode, FullName, LoyaltyPoints);
GO

CREATE NONCLUSTERED INDEX IX_Invoice_DocumentDate_Status
    ON dbo.Invoice (DocumentDate, Status)
    INCLUDE (CreatedByUserId, CustomerId, Subtotal, DiscountAmount, TotalAmount);
GO

CREATE NONCLUSTERED INDEX IX_Invoice_CustomerId
    ON dbo.Invoice (CustomerId);
GO

CREATE NONCLUSTERED INDEX IX_Invoice_CreatedByUserId
    ON dbo.Invoice (CreatedByUserId);
GO

CREATE NONCLUSTERED INDEX IX_InvoiceItem_InvoiceId
    ON dbo.InvoiceItem (InvoiceId)
    INCLUDE (DrugId, DrugBatchId, Quantity, HistoricalUnitPrice, HistoricalCostPrice);
GO

CREATE NONCLUSTERED INDEX IX_InvoiceItem_DrugId
    ON dbo.InvoiceItem (DrugId);
GO

CREATE NONCLUSTERED INDEX IX_InvoiceItem_DrugBatchId
    ON dbo.InvoiceItem (DrugBatchId);
GO

-- ==============================================================================
-- [TV2 EXTENSION — TABLE #16] PROMOTION CATALOG (BFD 2.4, BR14)
-- ==============================================================================
CREATE TABLE dbo.Promotion
(
    PromotionId        INT IDENTITY(1,1) NOT NULL,
    PromotionCode      NVARCHAR(30)      NOT NULL,
    ProgramName        NVARCHAR(150)     NOT NULL,
    DiscountType       TINYINT           NOT NULL, -- 1 = Percentage (%), 2 = FixedAmount (VND)
    DiscountValue      DECIMAL(18,2)     NOT NULL,
    MaxDiscountAmount  DECIMAL(18,2)     NULL,
    MinOrderAmount     DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Promotion_MinOrderAmount DEFAULT (0),
    ApplicableScope    TINYINT           NOT NULL CONSTRAINT DF_Promotion_ApplicableScope DEFAULT (1), -- 1 = All, 2 = Category, 3 = Drug
    TargetCategoryId   INT               NULL,
    TargetDrugId       INT               NULL,
    MinMemberTier      TINYINT           NULL, -- NULL = All tiers, 1 = Standard, 2 = Silver, 3 = Gold, 4 = VIP
    UsageLimit         INT               NULL,
    UsedCount          INT               NOT NULL CONSTRAINT DF_Promotion_UsedCount DEFAULT (0),
    StartDate          DATE              NOT NULL,
    EndDate            DATE              NOT NULL,
    IsActive           BIT               NOT NULL CONSTRAINT DF_Promotion_IsActive DEFAULT (1),
    Description        NVARCHAR(400)     NULL,
    CreatedAt          DATETIME2(0)      NOT NULL CONSTRAINT DF_Promotion_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt          DATETIME2(0)      NULL,

    CONSTRAINT PK_Promotion PRIMARY KEY CLUSTERED (PromotionId),
    CONSTRAINT UQ_Promotion_PromotionCode UNIQUE (PromotionCode),
    CONSTRAINT FK_Promotion_TargetCategory FOREIGN KEY (TargetCategoryId)
        REFERENCES dbo.DrugCategory(DrugCategoryId) ON DELETE NO ACTION,
    CONSTRAINT FK_Promotion_TargetDrug FOREIGN KEY (TargetDrugId)
        REFERENCES dbo.Drug(DrugId) ON DELETE NO ACTION,
    CONSTRAINT CK_Promotion_DiscountType CHECK (DiscountType IN (1, 2)),
    CONSTRAINT CK_Promotion_DiscountValue CHECK (DiscountValue > 0),
    CONSTRAINT CK_Promotion_PercentageRange CHECK (DiscountType <> 1 OR (DiscountValue > 0 AND DiscountValue <= 100)),
    CONSTRAINT CK_Promotion_MaxDiscountAmount CHECK (MaxDiscountAmount IS NULL OR MaxDiscountAmount > 0),
    CONSTRAINT CK_Promotion_MinOrderAmount CHECK (MinOrderAmount >= 0),
    CONSTRAINT CK_Promotion_ApplicableScope CHECK (ApplicableScope IN (1, 2, 3)),
    CONSTRAINT CK_Promotion_ScopeConsistency CHECK (
        (ApplicableScope = 1 AND TargetCategoryId IS NULL AND TargetDrugId IS NULL) OR
        (ApplicableScope = 2 AND TargetCategoryId IS NOT NULL AND TargetDrugId IS NULL) OR
        (ApplicableScope = 3 AND TargetDrugId IS NOT NULL AND TargetCategoryId IS NULL)
    ),
    CONSTRAINT CK_Promotion_MinMemberTier CHECK (MinMemberTier IS NULL OR MinMemberTier IN (1, 2, 3, 4)),
    CONSTRAINT CK_Promotion_UsageLimit CHECK (UsageLimit IS NULL OR UsageLimit > 0),
    CONSTRAINT CK_Promotion_UsedCount CHECK (UsedCount >= 0),
    CONSTRAINT CK_Promotion_UsedCountWithinLimit CHECK (UsageLimit IS NULL OR UsedCount <= UsageLimit),
    CONSTRAINT CK_Promotion_EffectiveDates CHECK (EndDate >= StartDate)
);
GO

CREATE NONCLUSTERED INDEX IX_Promotion_Active_Dates
    ON dbo.Promotion (IsActive, StartDate, EndDate)
    INCLUDE (PromotionCode, ProgramName, DiscountType, DiscountValue, MaxDiscountAmount, MinOrderAmount, ApplicableScope, TargetCategoryId, TargetDrugId, MinMemberTier, UsageLimit, UsedCount);
GO

CREATE NONCLUSTERED INDEX IX_Promotion_TargetCategoryId
    ON dbo.Promotion (TargetCategoryId)
    WHERE TargetCategoryId IS NOT NULL;
GO

CREATE NONCLUSTERED INDEX IX_Promotion_TargetDrugId
    ON dbo.Promotion (TargetDrugId)
    WHERE TargetDrugId IS NOT NULL;
GO

-- ==============================================================================
-- [TV2 EXTENSION — TABLES #17 & #18] RETURN & EXCHANGE MANAGEMENT (BFD 4.3, BR15)
-- ReturnReceiptItem is Junction n-n #5, creating Cross-Module FK #4 (-> Drug) & #5 (-> DrugBatch)
-- ==============================================================================
CREATE TABLE dbo.ReturnReceipt
(
    ReturnReceiptId     INT IDENTITY(1,1) NOT NULL,
    ReturnDocumentCode  NVARCHAR(30)      NOT NULL,
    OriginalInvoiceId   INT               NOT NULL,
    CustomerId          INT               NULL,
    ShiftId             INT               NULL,
    CreatedByUserId     INT               NOT NULL,
    DocumentDate        DATETIME2(0)      NOT NULL CONSTRAINT DF_ReturnReceipt_DocumentDate DEFAULT (SYSDATETIME()),
    TransactionType     TINYINT           NOT NULL, -- 1 = Return, 2 = Exchange
    Reason              NVARCHAR(300)     NOT NULL,
    TotalRefundAmount   DECIMAL(18,2)     NOT NULL CONSTRAINT DF_ReturnReceipt_TotalRefundAmount DEFAULT (0),
    Status              TINYINT           NOT NULL CONSTRAINT DF_ReturnReceipt_Status DEFAULT (1), -- 1=Draft, 2=Completed, 3=Cancelled
    Notes               NVARCHAR(400)     NULL,
    CreatedAt           DATETIME2(0)      NOT NULL CONSTRAINT DF_ReturnReceipt_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt           DATETIME2(0)      NULL,

    CONSTRAINT PK_ReturnReceipt PRIMARY KEY CLUSTERED (ReturnReceiptId),
    CONSTRAINT UQ_ReturnReceipt_ReturnDocumentCode UNIQUE (ReturnDocumentCode),
    CONSTRAINT FK_ReturnReceipt_OriginalInvoice FOREIGN KEY (OriginalInvoiceId)
        REFERENCES dbo.Invoice(InvoiceId) ON DELETE NO ACTION,
    CONSTRAINT FK_ReturnReceipt_Customer FOREIGN KEY (CustomerId)
        REFERENCES dbo.Customer(CustomerId) ON DELETE NO ACTION,
    CONSTRAINT FK_ReturnReceipt_WorkShift FOREIGN KEY (ShiftId)
        REFERENCES dbo.WorkShift(WorkShiftId) ON DELETE NO ACTION,
    CONSTRAINT FK_ReturnReceipt_CreatedByUser FOREIGN KEY (CreatedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT CK_ReturnReceipt_TransactionType CHECK (TransactionType IN (1, 2)),
    CONSTRAINT CK_ReturnReceipt_TotalRefundAmount CHECK (TotalRefundAmount >= 0),
    CONSTRAINT CK_ReturnReceipt_Status CHECK (Status IN (1, 2, 3))
);
GO

CREATE TABLE dbo.ReturnReceiptItem
(
    ReturnReceiptItemId        INT IDENTITY(1,1) NOT NULL,
    ReturnReceiptId            INT               NOT NULL,
    DrugId                     INT               NOT NULL,
    DrugBatchId                INT               NOT NULL,
    ReturnedQuantity           INT               NOT NULL,
    HistoricalRefundUnitPrice  DECIMAL(18,2)     NOT NULL,
    RestockToInventory         BIT               NOT NULL CONSTRAINT DF_ReturnReceiptItem_RestockToInventory DEFAULT (1),

    CONSTRAINT PK_ReturnReceiptItem PRIMARY KEY CLUSTERED (ReturnReceiptItemId),
    CONSTRAINT FK_ReturnReceiptItem_ReturnReceipt FOREIGN KEY (ReturnReceiptId)
        REFERENCES dbo.ReturnReceipt(ReturnReceiptId) ON DELETE NO ACTION,
    CONSTRAINT FK_ReturnReceiptItem_Drug FOREIGN KEY (DrugId)
        REFERENCES dbo.Drug(DrugId) ON DELETE NO ACTION,
    CONSTRAINT FK_ReturnReceiptItem_DrugBatch FOREIGN KEY (DrugBatchId)
        REFERENCES dbo.DrugBatch(DrugBatchId) ON DELETE NO ACTION,
    CONSTRAINT CK_ReturnReceiptItem_ReturnedQuantity CHECK (ReturnedQuantity > 0),
    CONSTRAINT CK_ReturnReceiptItem_HistoricalRefundUnitPrice CHECK (HistoricalRefundUnitPrice > 0),
    CONSTRAINT UQ_ReturnReceiptItem_Receipt_DrugBatch UNIQUE (ReturnReceiptId, DrugBatchId)
);
GO

CREATE NONCLUSTERED INDEX IX_ReturnReceipt_OriginalInvoiceId_Status
    ON dbo.ReturnReceipt (OriginalInvoiceId, Status)
    INCLUDE (ReturnDocumentCode, DocumentDate, TransactionType, TotalRefundAmount);
GO

CREATE NONCLUSTERED INDEX IX_ReturnReceipt_DocumentDate_Status
    ON dbo.ReturnReceipt (DocumentDate, Status)
    INCLUDE (OriginalInvoiceId, CustomerId, TransactionType, TotalRefundAmount);
GO

CREATE NONCLUSTERED INDEX IX_ReturnReceiptItem_ReturnReceiptId
    ON dbo.ReturnReceiptItem (ReturnReceiptId)
    INCLUDE (DrugId, DrugBatchId, ReturnedQuantity, HistoricalRefundUnitPrice, RestockToInventory);
GO

CREATE NONCLUSTERED INDEX IX_ReturnReceiptItem_DrugId
    ON dbo.ReturnReceiptItem (DrugId);
GO

CREATE NONCLUSTERED INDEX IX_ReturnReceiptItem_DrugBatchId
    ON dbo.ReturnReceiptItem (DrugBatchId);
GO

-- ==============================================================================
-- 19. VietQrSetting (Singleton configuration for POS Dynamic VietQR Payment)
-- ==============================================================================
CREATE TABLE dbo.VietQrSetting
(
    VietQrSettingId   INT IDENTITY(1,1) NOT NULL,
    SingletonKey      TINYINT           NOT NULL CONSTRAINT DF_VietQrSetting_SingletonKey DEFAULT (1),
    BankBin           VARCHAR(6)        NOT NULL,
    BankShortName     NVARCHAR(50)      NOT NULL,
    AccountNumber     VARCHAR(30)       NOT NULL,
    AccountName       NVARCHAR(120)     NOT NULL,
    TransferPrefix    NVARCHAR(20)      NULL,
    UpdatedByUserId   INT               NULL,
    CreatedAt         DATETIME2(0)      NOT NULL CONSTRAINT DF_VietQrSetting_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt         DATETIME2(0)      NULL,

    CONSTRAINT PK_VietQrSetting PRIMARY KEY CLUSTERED (VietQrSettingId),
    CONSTRAINT UQ_VietQrSetting_SingletonKey UNIQUE (SingletonKey),
    CONSTRAINT CK_VietQrSetting_SingletonKey CHECK (SingletonKey = 1),
    CONSTRAINT CK_VietQrSetting_BankBin CHECK (LEN(BankBin) = 6 AND BankBin NOT LIKE '%[^0-9]%'),
    CONSTRAINT CK_VietQrSetting_AccountNumber CHECK (LEN(LTRIM(RTRIM(AccountNumber))) >= 4),
    CONSTRAINT FK_VietQrSetting_UpdatedByUser FOREIGN KEY (UpdatedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION
);
GO

-- ==============================================================================
-- 20 & 21. PrescriptionTemplate & PrescriptionTemplateItem
-- ==============================================================================
CREATE TABLE dbo.PrescriptionTemplate
(
    PrescriptionTemplateId  INT IDENTITY(1,1) NOT NULL,
    TemplateCode            NVARCHAR(30)      NOT NULL,
    TemplateName            NVARCHAR(150)     NOT NULL,
    Diagnosis               NVARCHAR(300)     NULL,
    Notes                   NVARCHAR(400)     NULL,
    IsActive                BIT               NOT NULL CONSTRAINT DF_PrescriptionTemplate_IsActive DEFAULT (1),
    CreatedAt               DATETIME2(0)      NOT NULL CONSTRAINT DF_PrescriptionTemplate_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt               DATETIME2(0)      NULL,

    CONSTRAINT PK_PrescriptionTemplate PRIMARY KEY CLUSTERED (PrescriptionTemplateId),
    CONSTRAINT UQ_PrescriptionTemplate_TemplateCode UNIQUE (TemplateCode)
);
GO

CREATE TABLE dbo.PrescriptionTemplateItem
(
    PrescriptionTemplateItemId  INT IDENTITY(1,1) NOT NULL,
    PrescriptionTemplateId      INT               NOT NULL,
    DrugId                      INT               NOT NULL,
    Quantity                    INT               NOT NULL,
    DosageInstruction           NVARCHAR(200)     NOT NULL,

    CONSTRAINT PK_PrescriptionTemplateItem PRIMARY KEY CLUSTERED (PrescriptionTemplateItemId),
    CONSTRAINT FK_PrescriptionTemplateItem_PrescriptionTemplate FOREIGN KEY (PrescriptionTemplateId)
        REFERENCES dbo.PrescriptionTemplate(PrescriptionTemplateId) ON DELETE NO ACTION,
    CONSTRAINT FK_PrescriptionTemplateItem_Drug FOREIGN KEY (DrugId)
        REFERENCES dbo.Drug(DrugId) ON DELETE NO ACTION,
    CONSTRAINT CK_PrescriptionTemplateItem_Quantity CHECK (Quantity > 0),
    CONSTRAINT UQ_PrescriptionTemplateItem_Template_Drug UNIQUE (PrescriptionTemplateId, DrugId)
);
GO

CREATE NONCLUSTERED INDEX IX_PrescriptionTemplate_IsActive_TemplateName
    ON dbo.PrescriptionTemplate (IsActive, TemplateName)
    INCLUDE (TemplateCode, Diagnosis);
GO

CREATE NONCLUSTERED INDEX IX_PrescriptionTemplateItem_PrescriptionTemplateId
    ON dbo.PrescriptionTemplateItem (PrescriptionTemplateId)
    INCLUDE (DrugId, Quantity, DosageInstruction);
GO

CREATE NONCLUSTERED INDEX IX_PrescriptionTemplateItem_DrugId
    ON dbo.PrescriptionTemplateItem (DrugId);
GO

-- ==============================================================================
-- 22 & 23. PriceBook & PriceBookItem (Multi-tier / Channel Pricing)
-- ==============================================================================
CREATE TABLE dbo.PriceBook
(
    PriceBookId      INT IDENTITY(1,1) NOT NULL,
    PriceBookCode    NVARCHAR(30)      NOT NULL,
    PriceBookName    NVARCHAR(150)     NOT NULL,
    CustomerGroupId  INT               NULL,
    MinMemberTier    TINYINT           NULL, -- NULL = All, 1..4 = Standard..VIP
    StartDate        DATE              NULL,
    EndDate          DATE              NULL,
    IsDefault        BIT               NOT NULL CONSTRAINT DF_PriceBook_IsDefault DEFAULT (0),
    IsActive         BIT               NOT NULL CONSTRAINT DF_PriceBook_IsActive DEFAULT (1),
    Description      NVARCHAR(300)     NULL,
    CreatedAt        DATETIME2(0)      NOT NULL CONSTRAINT DF_PriceBook_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt        DATETIME2(0)      NULL,

    CONSTRAINT PK_PriceBook PRIMARY KEY CLUSTERED (PriceBookId),
    CONSTRAINT UQ_PriceBook_PriceBookCode UNIQUE (PriceBookCode),
    CONSTRAINT FK_PriceBook_CustomerGroup FOREIGN KEY (CustomerGroupId)
        REFERENCES dbo.CustomerGroup(CustomerGroupId) ON DELETE NO ACTION,
    CONSTRAINT CK_PriceBook_MinMemberTier CHECK (MinMemberTier IS NULL OR MinMemberTier IN (1, 2, 3, 4)),
    CONSTRAINT CK_PriceBook_EffectiveDates CHECK (StartDate IS NULL OR EndDate IS NULL OR EndDate >= StartDate)
);
GO

CREATE TABLE dbo.PriceBookItem
(
    PriceBookItemId  INT IDENTITY(1,1) NOT NULL,
    PriceBookId      INT               NOT NULL,
    DrugId           INT               NOT NULL,
    CustomPrice      DECIMAL(18,2)     NOT NULL,
    UpdatedAt        DATETIME2(0)      NULL,

    CONSTRAINT PK_PriceBookItem PRIMARY KEY CLUSTERED (PriceBookItemId),
    CONSTRAINT FK_PriceBookItem_PriceBook FOREIGN KEY (PriceBookId)
        REFERENCES dbo.PriceBook(PriceBookId) ON DELETE NO ACTION,
    CONSTRAINT FK_PriceBookItem_Drug FOREIGN KEY (DrugId)
        REFERENCES dbo.Drug(DrugId) ON DELETE NO ACTION,
    CONSTRAINT CK_PriceBookItem_CustomPrice CHECK (CustomPrice > 0),
    CONSTRAINT UQ_PriceBookItem_Book_Drug UNIQUE (PriceBookId, DrugId)
);
GO

CREATE NONCLUSTERED INDEX IX_PriceBook_IsActive
    ON dbo.PriceBook (IsActive, IsDefault)
    INCLUDE (PriceBookCode, PriceBookName, CustomerGroupId, MinMemberTier, StartDate, EndDate);
GO

CREATE NONCLUSTERED INDEX IX_PriceBookItem_PriceBookId
    ON dbo.PriceBookItem (PriceBookId)
    INCLUDE (DrugId, CustomPrice);
GO

-- ==============================================================================
-- 24. CustomerDebtPayment (Customer Receivable / Debt Settlement)
-- ==============================================================================
CREATE TABLE dbo.CustomerDebtPayment
(
    CustomerDebtPaymentId  INT IDENTITY(1,1) NOT NULL,
    PaymentCode            NVARCHAR(30)      NOT NULL,
    CustomerId             INT               NOT NULL,
    CreatedByUserId        INT               NOT NULL,
    PaymentDate            DATETIME2(0)      NOT NULL CONSTRAINT DF_CustomerDebtPayment_PaymentDate DEFAULT (SYSDATETIME()),
    PaymentAmount          DECIMAL(18,2)     NOT NULL,
    PaymentMethod          TINYINT           NOT NULL CONSTRAINT DF_CustomerDebtPayment_PaymentMethod DEFAULT (1), -- 1=Cash, 2=BankTransfer
    ReferenceNumber        NVARCHAR(80)      NULL,
    Status                 TINYINT           NOT NULL CONSTRAINT DF_CustomerDebtPayment_Status DEFAULT (1), -- 1=Draft, 2=Completed, 3=Cancelled
    CancelReason           NVARCHAR(300)     NULL,
    CancelledByUserId      INT               NULL,
    CancelledAt            DATETIME2(0)      NULL,
    Notes                  NVARCHAR(400)     NULL,
    CreatedAt              DATETIME2(0)      NOT NULL CONSTRAINT DF_CustomerDebtPayment_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt              DATETIME2(0)      NULL,

    CONSTRAINT PK_CustomerDebtPayment PRIMARY KEY CLUSTERED (CustomerDebtPaymentId),
    CONSTRAINT UQ_CustomerDebtPayment_PaymentCode UNIQUE (PaymentCode),
    CONSTRAINT FK_CustomerDebtPayment_Customer FOREIGN KEY (CustomerId)
        REFERENCES dbo.Customer(CustomerId) ON DELETE NO ACTION,
    CONSTRAINT FK_CustomerDebtPayment_CreatedByUser FOREIGN KEY (CreatedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT FK_CustomerDebtPayment_CancelledByUser FOREIGN KEY (CancelledByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT CK_CustomerDebtPayment_PaymentAmount CHECK (PaymentAmount > 0),
    CONSTRAINT CK_CustomerDebtPayment_PaymentMethod CHECK (PaymentMethod IN (1, 2)),
    CONSTRAINT CK_CustomerDebtPayment_Status CHECK (Status IN (1, 2, 3)),
    CONSTRAINT CK_CustomerDebtPayment_CancelledAt CHECK (CancelledAt IS NULL OR CancelledAt >= PaymentDate)
);
GO

CREATE NONCLUSTERED INDEX IX_CustomerDebtPayment_Customer_PaymentDate
    ON dbo.CustomerDebtPayment (CustomerId, PaymentDate)
    INCLUDE (Status, PaymentAmount);
GO

-- ==============================================================================
-- 25 & 26. SupplierReturnReceipt & SupplierReturnReceiptItem (Branch 3 Inventory)
-- ==============================================================================
CREATE TABLE dbo.SupplierReturnReceipt
(
    SupplierReturnReceiptId  INT IDENTITY(1,1) NOT NULL,
    ReturnCode               NVARCHAR(30)      NOT NULL,
    DocumentDate             DATETIME2(0)      NOT NULL CONSTRAINT DF_SupplierReturnReceipt_DocumentDate DEFAULT (SYSDATETIME()),
    SupplierId               INT               NOT NULL,
    CreatedByUserId          INT               NOT NULL,
    Status                   TINYINT           NOT NULL CONSTRAINT DF_SupplierReturnReceipt_Status DEFAULT (1), -- 1=Draft, 2=Completed, 3=Cancelled
    TotalReturnAmount        DECIMAL(18,2)     NOT NULL CONSTRAINT DF_SupplierReturnReceipt_TotalReturnAmount DEFAULT (0),
    Reason                   NVARCHAR(300)     NOT NULL,
    CancelledByUserId        INT               NULL,
    CancelledAt              DATETIME2(0)      NULL,
    Notes                    NVARCHAR(400)     NULL,
    CreatedAt                DATETIME2(0)      NOT NULL CONSTRAINT DF_SupplierReturnReceipt_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt                DATETIME2(0)      NULL,

    CONSTRAINT PK_SupplierReturnReceipt PRIMARY KEY CLUSTERED (SupplierReturnReceiptId),
    CONSTRAINT UQ_SupplierReturnReceipt_ReturnCode UNIQUE (ReturnCode),
    CONSTRAINT FK_SupplierReturnReceipt_Supplier FOREIGN KEY (SupplierId)
        REFERENCES dbo.Supplier(SupplierId) ON DELETE NO ACTION,
    CONSTRAINT FK_SupplierReturnReceipt_CreatedByUser FOREIGN KEY (CreatedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT FK_SupplierReturnReceipt_CancelledByUser FOREIGN KEY (CancelledByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT CK_SupplierReturnReceipt_Status CHECK (Status IN (1, 2, 3)),
    CONSTRAINT CK_SupplierReturnReceipt_TotalReturnAmount CHECK (TotalReturnAmount >= 0),
    CONSTRAINT CK_SupplierReturnReceipt_CancelledAt CHECK (CancelledAt IS NULL OR CancelledAt >= DocumentDate)
);
GO

CREATE TABLE dbo.SupplierReturnReceiptItem
(
    SupplierReturnReceiptItemId  INT IDENTITY(1,1) NOT NULL,
    SupplierReturnReceiptId      INT               NOT NULL,
    DrugId                       INT               NOT NULL,
    DrugBatchId                  INT               NOT NULL,
    Quantity                     INT               NOT NULL,
    UnitReturnPrice              DECIMAL(18,2)     NOT NULL,

    CONSTRAINT PK_SupplierReturnReceiptItem PRIMARY KEY CLUSTERED (SupplierReturnReceiptItemId),
    CONSTRAINT FK_SupplierReturnReceiptItem_Receipt FOREIGN KEY (SupplierReturnReceiptId)
        REFERENCES dbo.SupplierReturnReceipt(SupplierReturnReceiptId) ON DELETE NO ACTION,
    CONSTRAINT FK_SupplierReturnReceiptItem_Drug FOREIGN KEY (DrugId)
        REFERENCES dbo.Drug(DrugId) ON DELETE NO ACTION,
    CONSTRAINT FK_SupplierReturnReceiptItem_DrugBatch FOREIGN KEY (DrugBatchId)
        REFERENCES dbo.DrugBatch(DrugBatchId) ON DELETE NO ACTION,
    CONSTRAINT CK_SupplierReturnReceiptItem_Quantity CHECK (Quantity > 0),
    CONSTRAINT CK_SupplierReturnReceiptItem_UnitReturnPrice CHECK (UnitReturnPrice > 0),
    CONSTRAINT UQ_SupplierReturnReceiptItem_Receipt_DrugBatch UNIQUE (SupplierReturnReceiptId, DrugBatchId)
);
GO

CREATE NONCLUSTERED INDEX IX_SupplierReturnReceipt_Supplier_Date
    ON dbo.SupplierReturnReceipt (SupplierId, DocumentDate)
    INCLUDE (Status, TotalReturnAmount);
GO

CREATE NONCLUSTERED INDEX IX_SupplierReturnReceiptItem_ReceiptId
    ON dbo.SupplierReturnReceiptItem (SupplierReturnReceiptId)
    INCLUDE (DrugId, DrugBatchId, Quantity, UnitReturnPrice);
GO

-- ==============================================================================
-- 27 & 28. StockAdjustmentReceipt & StockAdjustmentItem (Branch 3 Stock Count Balance)
-- ==============================================================================
CREATE TABLE dbo.StockAdjustmentReceipt
(
    StockAdjustmentReceiptId  INT IDENTITY(1,1) NOT NULL,
    AdjustmentCode            NVARCHAR(30)      NOT NULL,
    DocumentDate              DATETIME2(0)      NOT NULL CONSTRAINT DF_StockAdjustmentReceipt_DocumentDate DEFAULT (SYSDATETIME()),
    CreatedByUserId           INT               NOT NULL,
    Reason                    NVARCHAR(300)     NOT NULL,
    Status                    TINYINT           NOT NULL CONSTRAINT DF_StockAdjustmentReceipt_Status DEFAULT (1), -- 1=Draft, 2=Completed, 3=Cancelled
    Notes                     NVARCHAR(400)     NULL,
    CreatedAt                 DATETIME2(0)      NOT NULL CONSTRAINT DF_StockAdjustmentReceipt_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt                 DATETIME2(0)      NULL,

    CONSTRAINT PK_StockAdjustmentReceipt PRIMARY KEY CLUSTERED (StockAdjustmentReceiptId),
    CONSTRAINT UQ_StockAdjustmentReceipt_AdjustmentCode UNIQUE (AdjustmentCode),
    CONSTRAINT FK_StockAdjustmentReceipt_CreatedByUser FOREIGN KEY (CreatedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT CK_StockAdjustmentReceipt_Status CHECK (Status IN (1, 2, 3))
);
GO

CREATE TABLE dbo.StockAdjustmentItem
(
    StockAdjustmentItemId     INT IDENTITY(1,1) NOT NULL,
    StockAdjustmentReceiptId  INT               NOT NULL,
    DrugId                    INT               NOT NULL,
    DrugBatchId               INT               NOT NULL,
    SystemQuantity            INT               NOT NULL,
    ActualQuantity            INT               NOT NULL,
    QuantityDelta             INT               NOT NULL,
    UnitCostPrice             DECIMAL(18,2)     NOT NULL,

    CONSTRAINT PK_StockAdjustmentItem PRIMARY KEY CLUSTERED (StockAdjustmentItemId),
    CONSTRAINT FK_StockAdjustmentItem_Receipt FOREIGN KEY (StockAdjustmentReceiptId)
        REFERENCES dbo.StockAdjustmentReceipt(StockAdjustmentReceiptId) ON DELETE NO ACTION,
    CONSTRAINT FK_StockAdjustmentItem_Drug FOREIGN KEY (DrugId)
        REFERENCES dbo.Drug(DrugId) ON DELETE NO ACTION,
    CONSTRAINT FK_StockAdjustmentItem_DrugBatch FOREIGN KEY (DrugBatchId)
        REFERENCES dbo.DrugBatch(DrugBatchId) ON DELETE NO ACTION,
    CONSTRAINT CK_StockAdjustmentItem_SystemQuantity CHECK (SystemQuantity >= 0),
    CONSTRAINT CK_StockAdjustmentItem_ActualQuantity CHECK (ActualQuantity >= 0),
    CONSTRAINT CK_StockAdjustmentItem_QuantityDelta CHECK (QuantityDelta <> 0),
    CONSTRAINT CK_StockAdjustmentItem_UnitCostPrice CHECK (UnitCostPrice >= 0),
    CONSTRAINT UQ_StockAdjustmentItem_Receipt_DrugBatch UNIQUE (StockAdjustmentReceiptId, DrugBatchId)
);
GO

CREATE NONCLUSTERED INDEX IX_StockAdjustmentItem_ReceiptId
    ON dbo.StockAdjustmentItem (StockAdjustmentReceiptId)
    INCLUDE (DrugId, DrugBatchId, SystemQuantity, ActualQuantity, QuantityDelta, UnitCostPrice);
GO

-- ==============================================================================
-- 29 & 30. PurchaseOrder & PurchaseOrderItem (Branch 3 Supplier Procurement)
-- ==============================================================================
CREATE TABLE dbo.PurchaseOrder
(
    PurchaseOrderId       INT IDENTITY(1,1) NOT NULL,
    OrderCode             NVARCHAR(30)      NOT NULL,
    DocumentDate          DATETIME2(0)      NOT NULL CONSTRAINT DF_PurchaseOrder_DocumentDate DEFAULT (SYSDATETIME()),
    ExpectedDeliveryDate  DATE              NULL,
    SupplierId            INT               NOT NULL,
    CreatedByUserId       INT               NOT NULL,
    ApprovedByUserId      INT               NULL,
    ApprovedAt            DATETIME2(0)      NULL,
    Status                TINYINT           NOT NULL CONSTRAINT DF_PurchaseOrder_Status DEFAULT (1), -- 1=Draft, 2=Approved, 3=PartiallyReceived, 4=Completed, 5=Cancelled
    TotalEstimatedAmount  DECIMAL(18,2)     NOT NULL CONSTRAINT DF_PurchaseOrder_TotalEstimatedAmount DEFAULT (0),
    Notes                 NVARCHAR(400)     NULL,
    CreatedAt             DATETIME2(0)      NOT NULL CONSTRAINT DF_PurchaseOrder_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt             DATETIME2(0)      NULL,

    CONSTRAINT PK_PurchaseOrder PRIMARY KEY CLUSTERED (PurchaseOrderId),
    CONSTRAINT UQ_PurchaseOrder_OrderCode UNIQUE (OrderCode),
    CONSTRAINT FK_PurchaseOrder_Supplier FOREIGN KEY (SupplierId)
        REFERENCES dbo.Supplier(SupplierId) ON DELETE NO ACTION,
    CONSTRAINT FK_PurchaseOrder_CreatedByUser FOREIGN KEY (CreatedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT FK_PurchaseOrder_ApprovedByUser FOREIGN KEY (ApprovedByUserId)
        REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
    CONSTRAINT CK_PurchaseOrder_Status CHECK (Status IN (1, 2, 3, 4, 5)),
    CONSTRAINT CK_PurchaseOrder_TotalEstimatedAmount CHECK (TotalEstimatedAmount >= 0)
);
GO

CREATE TABLE dbo.PurchaseOrderItem
(
    PurchaseOrderItemId  INT IDENTITY(1,1) NOT NULL,
    PurchaseOrderId      INT               NOT NULL,
    DrugId               INT               NOT NULL,
    OrderedQuantity      INT               NOT NULL,
    ReceivedQuantity     INT               NOT NULL CONSTRAINT DF_PurchaseOrderItem_ReceivedQuantity DEFAULT (0),
    EstimatedUnitPrice   DECIMAL(18,2)     NOT NULL,

    CONSTRAINT PK_PurchaseOrderItem PRIMARY KEY CLUSTERED (PurchaseOrderItemId),
    CONSTRAINT FK_PurchaseOrderItem_PurchaseOrder FOREIGN KEY (PurchaseOrderId)
        REFERENCES dbo.PurchaseOrder(PurchaseOrderId) ON DELETE NO ACTION,
    CONSTRAINT FK_PurchaseOrderItem_Drug FOREIGN KEY (DrugId)
        REFERENCES dbo.Drug(DrugId) ON DELETE NO ACTION,
    CONSTRAINT CK_PurchaseOrderItem_OrderedQuantity CHECK (OrderedQuantity > 0),
    CONSTRAINT CK_PurchaseOrderItem_ReceivedQuantity CHECK (ReceivedQuantity >= 0 AND ReceivedQuantity <= OrderedQuantity),
    CONSTRAINT CK_PurchaseOrderItem_EstimatedUnitPrice CHECK (EstimatedUnitPrice >= 0),
    CONSTRAINT UQ_PurchaseOrderItem_PO_Drug UNIQUE (PurchaseOrderId, DrugId)
);
GO

CREATE NONCLUSTERED INDEX IX_PurchaseOrder_Supplier_Date
    ON dbo.PurchaseOrder (SupplierId, DocumentDate)
    INCLUDE (Status, TotalEstimatedAmount);
GO

CREATE NONCLUSTERED INDEX IX_PurchaseOrderItem_DrugId
    ON dbo.PurchaseOrderItem (DrugId)
    INCLUDE (PurchaseOrderId, OrderedQuantity, ReceivedQuantity);
GO

ALTER TABLE dbo.ImportReceipt
    ADD CONSTRAINT FK_ImportReceipt_PurchaseOrder FOREIGN KEY (PurchaseOrderId)
        REFERENCES dbo.PurchaseOrder(PurchaseOrderId) ON DELETE NO ACTION;
GO

/* ============================================================================
   MA TRẬN PHÂN QUYỀN RBAC ĐỘNG (QUẢN TRỊ HỆ THỐNG)
   ============================================================================ */
CREATE TABLE dbo.RbacPermissionMatrix
(
    FeatureKey              VARCHAR(100)  NOT NULL,
    SortOrder               INT           NOT NULL CONSTRAINT DF_RbacMatrix_SortOrder DEFAULT (0),
    GroupName               NVARCHAR(120) NOT NULL,
    FeatureName             NVARCHAR(200) NOT NULL,
    RoutePath               VARCHAR(120)  NULL,
    AdminAccess             NVARCHAR(120) NULL,
    WarehouseManagerAccess  NVARCHAR(120) NULL,
    PharmacistAccess        NVARCHAR(120) NULL,
    IsAdminLocked           BIT           NOT NULL CONSTRAINT DF_RbacMatrix_IsAdminLocked DEFAULT (0),
    UpdatedByUserId         INT           NULL,
    UpdatedAt               DATETIME2(0)  NOT NULL CONSTRAINT DF_RbacMatrix_UpdatedAt DEFAULT (SYSDATETIME()),

    CONSTRAINT PK_RbacPermissionMatrix PRIMARY KEY CLUSTERED (FeatureKey)
);
GO
