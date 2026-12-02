-- ==============================================================================
-- BTL MI4090 — PHARMACY MANAGEMENT SYSTEM (GPP)
-- File: 10_AddWorkShiftManagement.sql
-- Description: Add POS WorkShift table (single open shift per store) and link
--              ShiftId (nullable FK) to Invoice and ReturnReceipt.
-- ==============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.WorkShift', N'U') IS NULL
BEGIN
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
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_WorkShift_SingleOpenShift' AND object_id = OBJECT_ID(N'dbo.WorkShift'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_WorkShift_SingleOpenShift
        ON dbo.WorkShift (Status)
        WHERE Status = 1;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WorkShift_OpenedAt_Status' AND object_id = OBJECT_ID(N'dbo.WorkShift'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_WorkShift_OpenedAt_Status
        ON dbo.WorkShift (OpenedAt DESC, Status)
        INCLUDE (ShiftCode, OpenedByUserId, ClosedByUserId, OpeningCash, ExpectedCash, ActualClosingCash, CashVariance);
END
GO

IF COL_LENGTH(N'dbo.Invoice', N'ShiftId') IS NULL
BEGIN
    ALTER TABLE dbo.Invoice
        ADD ShiftId INT NULL;

    ALTER TABLE dbo.Invoice
        ADD CONSTRAINT FK_Invoice_WorkShift FOREIGN KEY (ShiftId)
            REFERENCES dbo.WorkShift(WorkShiftId) ON DELETE NO ACTION;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Invoice_ShiftId_Status' AND object_id = OBJECT_ID(N'dbo.Invoice'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Invoice_ShiftId_Status
        ON dbo.Invoice (ShiftId, Status)
        INCLUDE (PaymentMethod, TotalAmount)
        WHERE ShiftId IS NOT NULL;
END
GO

IF COL_LENGTH(N'dbo.ReturnReceipt', N'ShiftId') IS NULL
BEGIN
    ALTER TABLE dbo.ReturnReceipt
        ADD ShiftId INT NULL;

    ALTER TABLE dbo.ReturnReceipt
        ADD CONSTRAINT FK_ReturnReceipt_WorkShift FOREIGN KEY (ShiftId)
            REFERENCES dbo.WorkShift(WorkShiftId) ON DELETE NO ACTION;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReturnReceipt_ShiftId_Status' AND object_id = OBJECT_ID(N'dbo.ReturnReceipt'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_ReturnReceipt_ShiftId_Status
        ON dbo.ReturnReceipt (ShiftId, Status)
        INCLUDE (TotalRefundAmount)
        WHERE ShiftId IS NOT NULL;
END
GO
