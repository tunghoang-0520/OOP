-- ==============================================================================
-- Migration: 13_UpgradeBranch3Inventory.sql
-- Description: Idempotent migration for Branch 3 (Warehouse Management)
--   1. Extend dbo.ImportReceipt (DiscountAmount, VatPercent, VatAmount, PaidAmount)
--   2. Extend dbo.DisposalReceipt (DisposalType)
--   3. Create dbo.SupplierReturnReceipt & dbo.SupplierReturnReceiptItem
--   4. Create dbo.StockAdjustmentReceipt & dbo.StockAdjustmentItem
-- Safe to run multiple times (idempotent via IF COL_LENGTH / IF OBJECT_ID).
-- ==============================================================================
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

-- ==============================================================================
-- 1. Extend dbo.ImportReceipt
-- ==============================================================================
IF COL_LENGTH(N'dbo.ImportReceipt', N'DiscountAmount') IS NULL
BEGIN
    ALTER TABLE dbo.ImportReceipt
        ADD DiscountAmount DECIMAL(18,2) NOT NULL
            CONSTRAINT DF_ImportReceipt_DiscountAmount DEFAULT (0);
END
GO

IF OBJECT_ID(N'dbo.CK_ImportReceipt_DiscountAmount', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.ImportReceipt
        ADD CONSTRAINT CK_ImportReceipt_DiscountAmount CHECK (DiscountAmount >= 0);
END
GO

IF COL_LENGTH(N'dbo.ImportReceipt', N'VatPercent') IS NULL
BEGIN
    ALTER TABLE dbo.ImportReceipt
        ADD VatPercent DECIMAL(5,2) NOT NULL
            CONSTRAINT DF_ImportReceipt_VatPercent DEFAULT (0);
END
GO

IF OBJECT_ID(N'dbo.CK_ImportReceipt_VatPercent', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.ImportReceipt
        ADD CONSTRAINT CK_ImportReceipt_VatPercent CHECK (VatPercent >= 0 AND VatPercent <= 100);
END
GO

IF COL_LENGTH(N'dbo.ImportReceipt', N'VatAmount') IS NULL
BEGIN
    ALTER TABLE dbo.ImportReceipt
        ADD VatAmount DECIMAL(18,2) NOT NULL
            CONSTRAINT DF_ImportReceipt_VatAmount DEFAULT (0);
END
GO

IF OBJECT_ID(N'dbo.CK_ImportReceipt_VatAmount', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.ImportReceipt
        ADD CONSTRAINT CK_ImportReceipt_VatAmount CHECK (VatAmount >= 0);
END
GO

IF COL_LENGTH(N'dbo.ImportReceipt', N'PaidAmount') IS NULL
BEGIN
    ALTER TABLE dbo.ImportReceipt
        ADD PaidAmount DECIMAL(18,2) NOT NULL
            CONSTRAINT DF_ImportReceipt_PaidAmount DEFAULT (0);
END
GO

IF OBJECT_ID(N'dbo.CK_ImportReceipt_PaidAmount', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.ImportReceipt
        ADD CONSTRAINT CK_ImportReceipt_PaidAmount CHECK (PaidAmount >= 0);
END
GO

-- ==============================================================================
-- 2. Extend dbo.DisposalReceipt
-- ==============================================================================
IF COL_LENGTH(N'dbo.DisposalReceipt', N'DisposalType') IS NULL
BEGIN
    ALTER TABLE dbo.DisposalReceipt
        ADD DisposalType TINYINT NOT NULL
            CONSTRAINT DF_DisposalReceipt_DisposalType DEFAULT (1);
END
GO

IF OBJECT_ID(N'dbo.CK_DisposalReceipt_DisposalType', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.DisposalReceipt
        ADD CONSTRAINT CK_DisposalReceipt_DisposalType CHECK (DisposalType IN (1, 2, 3));
END
GO

-- ==============================================================================
-- 3. Create dbo.SupplierReturnReceipt & dbo.SupplierReturnReceiptItem
-- ==============================================================================
IF OBJECT_ID(N'dbo.SupplierReturnReceipt', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SupplierReturnReceipt
    (
        SupplierReturnReceiptId  INT IDENTITY(1,1) NOT NULL,
        ReturnCode               NVARCHAR(30)      NOT NULL,
        DocumentDate             DATETIME2(0)      NOT NULL CONSTRAINT DF_SupplierReturnReceipt_DocumentDate DEFAULT (SYSDATETIME()),
        SupplierId               INT               NOT NULL,
        CreatedByUserId          INT               NOT NULL,
        Status                   TINYINT           NOT NULL CONSTRAINT DF_SupplierReturnReceipt_Status DEFAULT (1),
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
END
GO

IF OBJECT_ID(N'dbo.SupplierReturnReceiptItem', N'U') IS NULL
BEGIN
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
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_SupplierReturnReceipt_Supplier_Date' AND object_id = OBJECT_ID(N'dbo.SupplierReturnReceipt')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_SupplierReturnReceipt_Supplier_Date
        ON dbo.SupplierReturnReceipt (SupplierId, DocumentDate)
        INCLUDE (Status, TotalReturnAmount);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_SupplierReturnReceiptItem_ReceiptId' AND object_id = OBJECT_ID(N'dbo.SupplierReturnReceiptItem')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_SupplierReturnReceiptItem_ReceiptId
        ON dbo.SupplierReturnReceiptItem (SupplierReturnReceiptId)
        INCLUDE (DrugId, DrugBatchId, Quantity, UnitReturnPrice);
END
GO

-- ==============================================================================
-- 4. Create dbo.StockAdjustmentReceipt & dbo.StockAdjustmentItem
-- ==============================================================================
IF OBJECT_ID(N'dbo.StockAdjustmentReceipt', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StockAdjustmentReceipt
    (
        StockAdjustmentReceiptId  INT IDENTITY(1,1) NOT NULL,
        AdjustmentCode            NVARCHAR(30)      NOT NULL,
        DocumentDate              DATETIME2(0)      NOT NULL CONSTRAINT DF_StockAdjustmentReceipt_DocumentDate DEFAULT (SYSDATETIME()),
        CreatedByUserId           INT               NOT NULL,
        Reason                    NVARCHAR(300)     NOT NULL,
        Status                    TINYINT           NOT NULL CONSTRAINT DF_StockAdjustmentReceipt_Status DEFAULT (1),
        Notes                     NVARCHAR(400)     NULL,
        CreatedAt                 DATETIME2(0)      NOT NULL CONSTRAINT DF_StockAdjustmentReceipt_CreatedAt DEFAULT (SYSDATETIME()),
        UpdatedAt                 DATETIME2(0)      NULL,

        CONSTRAINT PK_StockAdjustmentReceipt PRIMARY KEY CLUSTERED (StockAdjustmentReceiptId),
        CONSTRAINT UQ_StockAdjustmentReceipt_AdjustmentCode UNIQUE (AdjustmentCode),
        CONSTRAINT FK_StockAdjustmentReceipt_CreatedByUser FOREIGN KEY (CreatedByUserId)
            REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
        CONSTRAINT CK_StockAdjustmentReceipt_Status CHECK (Status IN (1, 2, 3))
    );
END
GO

IF OBJECT_ID(N'dbo.StockAdjustmentItem', N'U') IS NULL
BEGIN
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
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_StockAdjustmentItem_ReceiptId' AND object_id = OBJECT_ID(N'dbo.StockAdjustmentItem')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_StockAdjustmentItem_ReceiptId
        ON dbo.StockAdjustmentItem (StockAdjustmentReceiptId)
        INCLUDE (DrugId, DrugBatchId, SystemQuantity, ActualQuantity, QuantityDelta, UnitCostPrice);
END
GO
