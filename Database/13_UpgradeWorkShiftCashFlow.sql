-- ==============================================================================
-- BTL MI4090 — PHARMACY MANAGEMENT SYSTEM (GPP)
-- File: 13_UpgradeWorkShiftCashFlow.sql
-- Description: Add WorkShiftCashFlow table for internal cash-in / cash-out
--              transactions during a shift.
-- ==============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.WorkShiftCashFlow', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WorkShiftCashFlow
    (
        CashFlowId      INT IDENTITY(1,1) NOT NULL,
        WorkShiftId     INT               NOT NULL,
        FlowType        TINYINT           NOT NULL, -- 1=CashIn (Nộp thêm tiền lẻ), 2=CashOut (Chi lặt vặt)
        Amount          DECIMAL(18,2)     NOT NULL,
        Reason          NVARCHAR(400)     NOT NULL,
        CreatedByUserId INT               NOT NULL,
        CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_WorkShiftCashFlow_CreatedAt DEFAULT (SYSDATETIME()),

        CONSTRAINT PK_WorkShiftCashFlow PRIMARY KEY CLUSTERED (CashFlowId),
        CONSTRAINT FK_WorkShiftCashFlow_WorkShift FOREIGN KEY (WorkShiftId)
            REFERENCES dbo.WorkShift(WorkShiftId) ON DELETE CASCADE,
        CONSTRAINT FK_WorkShiftCashFlow_User FOREIGN KEY (CreatedByUserId)
            REFERENCES dbo.[User](UserId) ON DELETE NO ACTION,
        CONSTRAINT CK_WorkShiftCashFlow_FlowType CHECK (FlowType IN (1, 2)),
        CONSTRAINT CK_WorkShiftCashFlow_Amount CHECK (Amount > 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WorkShiftCashFlow_ShiftId' AND object_id = OBJECT_ID(N'dbo.WorkShiftCashFlow'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_WorkShiftCashFlow_ShiftId
        ON dbo.WorkShiftCashFlow (WorkShiftId, CreatedAt DESC)
        INCLUDE (FlowType, Amount, Reason, CreatedByUserId);
END
GO
