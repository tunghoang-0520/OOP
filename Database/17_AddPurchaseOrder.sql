-- ==============================================================================
-- Migration: 14_AddPurchaseOrder.sql
-- Description: Idempotent migration for PurchaseOrder & PurchaseOrderItem
--   1. Create dbo.PurchaseOrder & dbo.PurchaseOrderItem
--   2. Add optional PurchaseOrderId FK column on dbo.ImportReceipt
-- Safe to run multiple times (idempotent via IF OBJECT_ID / IF COL_LENGTH).
-- ==============================================================================
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.PurchaseOrder', N'U') IS NULL
BEGIN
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
END
GO

IF OBJECT_ID(N'dbo.PurchaseOrderItem', N'U') IS NULL
BEGIN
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
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_PurchaseOrder_Supplier_Date'
      AND object_id = OBJECT_ID(N'dbo.PurchaseOrder')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_PurchaseOrder_Supplier_Date
        ON dbo.PurchaseOrder (SupplierId, DocumentDate)
        INCLUDE (Status, TotalEstimatedAmount);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_PurchaseOrderItem_DrugId'
      AND object_id = OBJECT_ID(N'dbo.PurchaseOrderItem')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_PurchaseOrderItem_DrugId
        ON dbo.PurchaseOrderItem (DrugId)
        INCLUDE (PurchaseOrderId, OrderedQuantity, ReceivedQuantity);
END
GO

IF COL_LENGTH(N'dbo.ImportReceipt', N'PurchaseOrderId') IS NULL
BEGIN
    ALTER TABLE dbo.ImportReceipt
        ADD PurchaseOrderId INT NULL;
END
GO

IF OBJECT_ID(N'dbo.FK_ImportReceipt_PurchaseOrder', N'F') IS NULL
BEGIN
    ALTER TABLE dbo.ImportReceipt
        ADD CONSTRAINT FK_ImportReceipt_PurchaseOrder FOREIGN KEY (PurchaseOrderId)
            REFERENCES dbo.PurchaseOrder(PurchaseOrderId) ON DELETE NO ACTION;
END
GO
