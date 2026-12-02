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

MERGE dbo.SystemSetting AS target
USING (VALUES
    ('NearExpiryLockDays',              N'0',                                  N'Số ngày trước khi hết hạn sẽ báo đỏ và khóa xuất bán tại quầy POS (0 = chỉ khóa khi đã hết hạn)'),
    ('AllowAdminOverrideNearExpiryLock',N'true',                               N'Cho phép Admin mở khóa xuất bán đối với lô đang bị khóa cận date'),
    ('DefaultMinStockThreshold',        N'20',                                 N'Ngưỡng tồn kho tối thiểu mặc định toàn hệ thống để gợi ý nhập hàng'),
    ('DefaultMaxStockThreshold',        N'500',                                N'Ngưỡng tồn kho tối đa mặc định toàn hệ thống để cảnh báo đọng vốn'),
    ('DefaultStockOutStrategy',         N'FEFO',                               N'Nguyên tắc ưu tiên xuất kho mặc định: FEFO (Hết hạn trước xuất trước) hoặc FIFO (Nhập trước xuất trước)'),
    ('StandardUnits',                   N'Hộp,Vỉ,Viên,Chai,Tuýp,Gói,Ống,Lọ',  N'Danh mục đơn vị tính chuẩn dùng khi khai báo thuốc và quy đổi'),
    ('DoseRoundingMode',                N'ROUND_UP',                           N'Quy tắc làm tròn số lẻ khi bán lẻ theo liều: ROUND_UP, ROUND_NEAREST hoặc NONE')
) AS source (SettingKey, SettingValue, Description)
ON target.SettingKey = source.SettingKey
WHEN NOT MATCHED THEN
    INSERT (SettingKey, SettingValue, Description, UpdatedAt)
    VALUES (source.SettingKey, source.SettingValue, source.Description, SYSDATETIME());
GO
