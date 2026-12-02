-- ==============================================================================
-- Migration: 12_UpgradeCommercialGaps.sql
-- Description: Idempotent migration for PriceBook, PriceBookItem, and
--              CustomerDebtPayment tables.
-- Safe to run multiple times (idempotent via IF OBJECT_ID / sys.indexes).
-- ==============================================================================
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.PriceBook', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PriceBook
    (
        PriceBookId      INT IDENTITY(1,1) NOT NULL,
        PriceBookCode    NVARCHAR(30)      NOT NULL,
        PriceBookName    NVARCHAR(150)     NOT NULL,
        CustomerGroupId  INT               NULL,
        MinMemberTier    TINYINT           NULL,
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
END
GO

IF OBJECT_ID(N'dbo.PriceBookItem', N'U') IS NULL
BEGIN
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
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_PriceBook_IsActive' AND object_id = OBJECT_ID(N'dbo.PriceBook')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_PriceBook_IsActive
        ON dbo.PriceBook (IsActive, IsDefault)
        INCLUDE (PriceBookCode, PriceBookName, CustomerGroupId, MinMemberTier, StartDate, EndDate);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_PriceBookItem_PriceBookId' AND object_id = OBJECT_ID(N'dbo.PriceBookItem')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_PriceBookItem_PriceBookId
        ON dbo.PriceBookItem (PriceBookId)
        INCLUDE (DrugId, CustomPrice);
END
GO

IF OBJECT_ID(N'dbo.CustomerDebtPayment', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerDebtPayment
    (
        CustomerDebtPaymentId  INT IDENTITY(1,1) NOT NULL,
        PaymentCode            NVARCHAR(30)      NOT NULL,
        CustomerId             INT               NOT NULL,
        CreatedByUserId        INT               NOT NULL,
        PaymentDate            DATETIME2(0)      NOT NULL CONSTRAINT DF_CustomerDebtPayment_PaymentDate DEFAULT (SYSDATETIME()),
        PaymentAmount          DECIMAL(18,2)     NOT NULL,
        PaymentMethod          TINYINT           NOT NULL CONSTRAINT DF_CustomerDebtPayment_PaymentMethod DEFAULT (1),
        ReferenceNumber        NVARCHAR(80)      NULL,
        Status                 TINYINT           NOT NULL CONSTRAINT DF_CustomerDebtPayment_Status DEFAULT (1),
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
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_CustomerDebtPayment_Customer_PaymentDate' AND object_id = OBJECT_ID(N'dbo.CustomerDebtPayment')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_CustomerDebtPayment_Customer_PaymentDate
        ON dbo.CustomerDebtPayment (CustomerId, PaymentDate)
        INCLUDE (Status, PaymentAmount);
END
GO
