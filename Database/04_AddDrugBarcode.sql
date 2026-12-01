-- ==============================================================================
-- Migration: Add optional Barcode column + filtered unique index on dbo.Drug
-- Safe to run multiple times (idempotent).
-- ==============================================================================

IF COL_LENGTH('dbo.Drug', 'Barcode') IS NULL
BEGIN
    ALTER TABLE dbo.Drug
        ADD Barcode NVARCHAR(50) NULL;
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_Drug_Barcode_Unique'
      AND object_id = OBJECT_ID('dbo.Drug')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX IX_Drug_Barcode_Unique
        ON dbo.Drug (Barcode)
        WHERE Barcode IS NOT NULL;
END
GO
