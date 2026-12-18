-- ============================================================================
-- 07_AddInventoryRulesAndUnitConversions.sql
-- Bổ sung định mức tồn kho tối đa trên dbo.Drug, bảng quy đổi đơn vị tính đa cấp
-- dbo.DrugUnitConversion và các khóa cấu hình Quy tắc Kho & Cảnh báo Dược phẩm.
-- ============================================================================

IF COL_LENGTH('dbo.Drug', 'MaximumStockLevel') IS NULL
BEGIN
    ALTER TABLE dbo.Drug
    ADD MaximumStockLevel INT NULL;
END
GO

IF OBJECT_ID('dbo.DrugUnitConversion', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.DrugUnitConversion (
        DrugUnitConversionId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        DrugId               INT           NOT NULL,
        UnitName             NVARCHAR(30)  NOT NULL,
        ConversionFactor     INT           NOT NULL,
        SellingPrice         DECIMAL(18,2) NOT NULL,
        Barcode              VARCHAR(64)   NULL,
        IsBaseUnit           BIT           NOT NULL DEFAULT 0,
        SortOrder            INT           NOT NULL DEFAULT 0,
        CreatedAt            DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
        UpdatedAt            DATETIME2(0)  NULL,
        CONSTRAINT FK_DrugUnitConversion_Drug
            FOREIGN KEY (DrugId) REFERENCES dbo.Drug(DrugId) ON DELETE CASCADE,
        CONSTRAINT CK_DrugUnitConversion_Factor CHECK (ConversionFactor >= 1),
        CONSTRAINT CK_DrugUnitConversion_Price CHECK (SellingPrice > 0),
        CONSTRAINT UQ_DrugUnitConversion_Drug_Unit UNIQUE (DrugId, UnitName)
    );

    CREATE INDEX IX_DrugUnitConversion_DrugId ON dbo.DrugUnitConversion(DrugId);
    CREATE INDEX IX_DrugUnitConversion_Barcode ON dbo.DrugUnitConversion(Barcode) WHERE Barcode IS NOT NULL;
END
GO
