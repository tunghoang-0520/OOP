-- ==============================================================================
-- Script: 14_SeedBoundaryTestData.sql
-- Description: Idempotent boundary-condition test data for PharmacyManagementDB:
--   1. Base-unit 'Viên' drugs with multi-level unit conversions (Viên -> Vỉ -> Hộp)
--   2. Boundary batches: Expiring in 30 days, 31 days, expired yesterday (-1 day),
--      below minimum stock, depleted (0), and over maximum stock
--   3. Boundary customers: Allergy (Penicillin/Amoxicillin) + High debt
--   4. Boundary suppliers: Zero debt + Inactive supplier
--   5. Boundary promotions: Expiring today + Expired yesterday
-- ==============================================================================
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

-- 1. Boundary Drugs (Unit = 'Viên' for proper Viên -> Vỉ -> Hộp conversion)
IF NOT EXISTS (SELECT 1 FROM dbo.Drug WHERE DrugCode = N'BOUND-PARA-500')
BEGIN
    INSERT INTO dbo.Drug (
        DrugCode, Barcode, DrugName, ShortName, DrugCategoryId, ActiveIngredient, Unit,
        ListPrice, MinimumStockLevel, MaximumStockLevel, StorageCondition, IsReturnable,
        NationalDrugCode, RegistrationNumber, DosageForm, Concentration, Manufacturer, CountryOfOrigin,
        IsPrescriptionDrug, StorageLocation, IsActive, CreatedAt
    )
    VALUES (
        N'BOUND-PARA-500', N'8939999000011', N'Paracetamol 500mg (Viên lẻ - Biên)', N'Para 500 Biên',
        7, N'Paracetamol', N'Viên',
        1500.00, 50, 500, N'Thường', 1,
        N'DQG-BOUND-001', N'VD-BOUND-001', N'Viên nén', N'500mg', N'Dược Hậu Giang', N'Việt Nam',
        0, N'Kệ A1-Biên', 1, SYSDATETIME()
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Drug WHERE DrugCode = N'BOUND-AMOX-500')
BEGIN
    INSERT INTO dbo.Drug (
        DrugCode, Barcode, DrugName, ShortName, DrugCategoryId, ActiveIngredient, Unit,
        ListPrice, MinimumStockLevel, MaximumStockLevel, StorageCondition, IsReturnable,
        NationalDrugCode, RegistrationNumber, DosageForm, Concentration, Manufacturer, CountryOfOrigin,
        IsPrescriptionDrug, StorageLocation, IsActive, CreatedAt
    )
    VALUES (
        N'BOUND-AMOX-500', N'8939999000028', N'Amoxicillin 500mg (Rx - Viên lẻ)', N'Amox 500 Biên',
        9, N'Amoxicillin', N'Viên',
        2500.00, 30, 300, N'Thường', 1,
        N'DQG-BOUND-002', N'VD-BOUND-002', N'Viên nang cứng', N'500mg', N'Imexpharm', N'Việt Nam',
        1, N'Kệ Rx-Biên', 1, SYSDATETIME()
    );
END
GO

-- 2. Multi-level DrugUnitConversion (Viên x1 -> Vỉ x10 -> Hộp x100)
DECLARE @ParaId INT = (SELECT DrugId FROM dbo.Drug WHERE DrugCode = N'BOUND-PARA-500');
IF @ParaId IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.DrugUnitConversion WHERE DrugId = @ParaId AND UnitName = N'Viên')
        INSERT INTO dbo.DrugUnitConversion (DrugId, UnitName, ConversionFactor, SellingPrice, Barcode, IsBaseUnit, SortOrder)
        VALUES (@ParaId, N'Viên', 1, 1500.00, N'8939999000011', 1, 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.DrugUnitConversion WHERE DrugId = @ParaId AND UnitName = N'Vỉ')
        INSERT INTO dbo.DrugUnitConversion (DrugId, UnitName, ConversionFactor, SellingPrice, Barcode, IsBaseUnit, SortOrder)
        VALUES (@ParaId, N'Vỉ', 10, 14000.00, N'8939999000012', 0, 2);

    IF NOT EXISTS (SELECT 1 FROM dbo.DrugUnitConversion WHERE DrugId = @ParaId AND UnitName = N'Hộp')
        INSERT INTO dbo.DrugUnitConversion (DrugId, UnitName, ConversionFactor, SellingPrice, Barcode, IsBaseUnit, SortOrder)
        VALUES (@ParaId, N'Hộp', 100, 130000.00, N'8939999000013', 0, 3);
END
GO

DECLARE @AmoxId INT = (SELECT DrugId FROM dbo.Drug WHERE DrugCode = N'BOUND-AMOX-500');
IF @AmoxId IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.DrugUnitConversion WHERE DrugId = @AmoxId AND UnitName = N'Viên')
        INSERT INTO dbo.DrugUnitConversion (DrugId, UnitName, ConversionFactor, SellingPrice, Barcode, IsBaseUnit, SortOrder)
        VALUES (@AmoxId, N'Viên', 1, 2500.00, N'8939999000028', 1, 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.DrugUnitConversion WHERE DrugId = @AmoxId AND UnitName = N'Vỉ')
        INSERT INTO dbo.DrugUnitConversion (DrugId, UnitName, ConversionFactor, SellingPrice, Barcode, IsBaseUnit, SortOrder)
        VALUES (@AmoxId, N'Vỉ', 10, 24000.00, N'8939999000029', 0, 2);

    IF NOT EXISTS (SELECT 1 FROM dbo.DrugUnitConversion WHERE DrugId = @AmoxId AND UnitName = N'Hộp')
        INSERT INTO dbo.DrugUnitConversion (DrugId, UnitName, ConversionFactor, SellingPrice, Barcode, IsBaseUnit, SortOrder)
        VALUES (@AmoxId, N'Hộp', 100, 220000.00, N'8939999000030', 0, 3);
END
GO

-- 3. Boundary DrugBatches (FEFO, Near-Expiry 30d/31d, Expired -1d, Depleted 0, Over-max)
DECLARE @ParaDrugId INT = (SELECT DrugId FROM dbo.Drug WHERE DrugCode = N'BOUND-PARA-500');
DECLARE @AmoxDrugId INT = (SELECT DrugId FROM dbo.Drug WHERE DrugCode = N'BOUND-AMOX-500');
DECLARE @Today DATE = CAST(GETDATE() AS DATE);
DECLARE @BoundImportId INT = (SELECT TOP 1 ImportReceiptId FROM dbo.ImportReceipt ORDER BY ImportReceiptId ASC);

IF @BoundImportId IS NULL
BEGIN
    DECLARE @SeedSupId INT = (SELECT TOP 1 SupplierId FROM dbo.Supplier ORDER BY SupplierId ASC);
    DECLARE @SeedUserId INT = (SELECT TOP 1 UserId FROM dbo.[User] ORDER BY UserId ASC);
    INSERT INTO dbo.ImportReceipt (ImportReceiptCode, DocumentDate, SupplierId, CreatedByUserId, Status, TotalImportAmount, Notes, CreatedAt)
    VALUES (N'PNK-BOUND-001', SYSDATETIME(), @SeedSupId, @SeedUserId, 2, 0, N'Phiếu nhập khởi tạo dữ liệu biên', SYSDATETIME());
    SET @BoundImportId = SCOPE_IDENTITY();
END

IF @ParaDrugId IS NOT NULL AND @BoundImportId IS NOT NULL
BEGIN
    -- Expired yesterday (-1 day): blocked from POS, eligible for disposal
    IF NOT EXISTS (SELECT 1 FROM dbo.DrugBatch WHERE DrugId = @ParaDrugId AND BatchNumber = N'LOT-BOUND-EXP-1D')
        INSERT INTO dbo.DrugBatch (DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate, InitialQuantity, QuantityOnHand, HistoricalCostPrice, Status, CreatedAt)
        VALUES (@ParaDrugId, @BoundImportId, N'LOT-BOUND-EXP-1D', DATEADD(YEAR, -2, @Today), DATEADD(DAY, -1, @Today), 50, 25, 900.00, 1, SYSDATETIME());

    -- Near-expiry exactly 30 days (FEFO first + near-expiry warning)
    IF NOT EXISTS (SELECT 1 FROM dbo.DrugBatch WHERE DrugId = @ParaDrugId AND BatchNumber = N'LOT-BOUND-30D')
        INSERT INTO dbo.DrugBatch (DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate, InitialQuantity, QuantityOnHand, HistoricalCostPrice, Status, CreatedAt)
        VALUES (@ParaDrugId, @BoundImportId, N'LOT-BOUND-30D', DATEADD(YEAR, -1, @Today), DATEADD(DAY, 30, @Today), 100, 15, 950.00, 1, SYSDATETIME());

    -- 31 days (just outside 30-day warning)
    IF NOT EXISTS (SELECT 1 FROM dbo.DrugBatch WHERE DrugId = @ParaDrugId AND BatchNumber = N'LOT-BOUND-31D')
        INSERT INTO dbo.DrugBatch (DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate, InitialQuantity, QuantityOnHand, HistoricalCostPrice, Status, CreatedAt)
        VALUES (@ParaDrugId, @BoundImportId, N'LOT-BOUND-31D', DATEADD(YEAR, -1, @Today), DATEADD(DAY, 31, @Today), 200, 200, 1000.00, 1, SYSDATETIME());

    -- Depleted (QuantityOnHand = 0, Status = 2)
    IF NOT EXISTS (SELECT 1 FROM dbo.DrugBatch WHERE DrugId = @ParaDrugId AND BatchNumber = N'LOT-BOUND-ZERO')
        INSERT INTO dbo.DrugBatch (DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate, InitialQuantity, QuantityOnHand, HistoricalCostPrice, Status, CreatedAt)
        VALUES (@ParaDrugId, @BoundImportId, N'LOT-BOUND-ZERO', DATEADD(MONTH, -6, @Today), DATEADD(YEAR, 1, @Today), 100, 0, 980.00, 2, SYSDATETIME());

    -- Over-max stock (> MaximumStockLevel = 500)
    IF NOT EXISTS (SELECT 1 FROM dbo.DrugBatch WHERE DrugId = @ParaDrugId AND BatchNumber = N'LOT-BOUND-OVERMAX')
        INSERT INTO dbo.DrugBatch (DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate, InitialQuantity, QuantityOnHand, HistoricalCostPrice, Status, CreatedAt)
        VALUES (@ParaDrugId, @BoundImportId, N'LOT-BOUND-OVERMAX', DATEADD(MONTH, -1, @Today), DATEADD(YEAR, 2, @Today), 600, 600, 920.00, 1, SYSDATETIME());
END

IF @AmoxDrugId IS NOT NULL AND @BoundImportId IS NOT NULL
BEGIN
    -- Low stock below MinimumStockLevel (5 < 30)
    IF NOT EXISTS (SELECT 1 FROM dbo.DrugBatch WHERE DrugId = @AmoxDrugId AND BatchNumber = N'LOT-BOUND-LOW5')
        INSERT INTO dbo.DrugBatch (DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate, InitialQuantity, QuantityOnHand, HistoricalCostPrice, Status, CreatedAt)
        VALUES (@AmoxDrugId, @BoundImportId, N'LOT-BOUND-LOW5', DATEADD(MONTH, -3, @Today), DATEADD(YEAR, 1, @Today), 50, 5, 1600.00, 1, SYSDATETIME());
END
GO

-- 4. Boundary Customers (Allergy & High Debt)
IF NOT EXISTS (SELECT 1 FROM dbo.Customer WHERE CustomerCode = N'KH-BOUND-01')
BEGIN
    INSERT INTO dbo.Customer (
        CustomerCode, FullName, CustomerGroupId, PhoneNumber, Gender, Address,
        AllergyNotes, CurrentDebt, LoyaltyPoints, MemberTier, IsActive, CreatedAt
    )
    VALUES (
        N'KH-BOUND-01', N'Nguyễn Thị Dị Ứng (Biên)', 1, N'0909888001', 2, N'123 Giải Phóng, Hà Nội',
        N'Dị ứng Penicillin, Amoxicillin', 0.00, 1000, 4, 1, SYSDATETIME()
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Customer WHERE CustomerCode = N'KH-BOUND-02')
BEGIN
    INSERT INTO dbo.Customer (
        CustomerCode, FullName, CustomerGroupId, PhoneNumber, Gender, Address,
        AllergyNotes, CurrentDebt, LoyaltyPoints, MemberTier, IsActive, CreatedAt
    )
    VALUES (
        N'KH-BOUND-02', N'Trần Văn Nợ Biên', 1, N'0909888002', 1, N'45 Bạch Mai, Hà Nội',
        NULL, 2500000.00, 999, 3, 1, SYSDATETIME()
    );
END
GO

-- 5. Boundary Suppliers (Zero Debt & Inactive)
IF NOT EXISTS (SELECT 1 FROM dbo.Supplier WHERE SupplierCode = N'NCC-BOUND-01')
BEGIN
    INSERT INTO dbo.Supplier (
        SupplierCode, SupplierName, SupplierGroupId, TaxCode, PhoneNumber, Email, Address,
        CurrentDebt, IsActive, CreatedAt
    )
    VALUES (
        N'NCC-BOUND-01', N'Công ty Dược Biên 0đ', 1, N'0109990001', N'0243999001', N'bien0d@ncc.vn',
        N'KCN Thăng Long, Hà Nội', 0.00, 1, SYSDATETIME()
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Supplier WHERE SupplierCode = N'NCC-BOUND-02')
BEGIN
    INSERT INTO dbo.Supplier (
        SupplierCode, SupplierName, SupplierGroupId, TaxCode, PhoneNumber, Email, Address,
        CurrentDebt, IsActive, CreatedAt
    )
    VALUES (
        N'NCC-BOUND-02', N'Công ty Dược Ngừng Hợp Tác', 1, N'0109990002', N'0243999002', N'ngung@ncc.vn',
        N'Thanh Xuân, Hà Nội', 0.00, 0, SYSDATETIME()
    );
END
GO

-- 6. Boundary Promotions (Ending Today & Expired Yesterday)
DECLARE @TodayPromo DATE = CAST(GETDATE() AS DATE);
IF NOT EXISTS (SELECT 1 FROM dbo.Promotion WHERE PromotionCode = N'KM-BOUND-TODAY')
BEGIN
    INSERT INTO dbo.Promotion (
        PromotionCode, ProgramName, Description, DiscountType, DiscountValue,
        MinOrderAmount, MaxDiscountAmount, StartDate, EndDate, IsActive, CreatedAt
    )
    VALUES (
        N'KM-BOUND-TODAY', N'Ưu đãi ngày cuối cùng (Hết hạn hôm nay)',
        N'Test điều kiện biên ngày kết thúc = hôm nay', 1, 10.00,
        100000.00, 50000.00, DATEADD(DAY, -7, @TodayPromo), @TodayPromo, 1, SYSDATETIME()
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Promotion WHERE PromotionCode = N'KM-BOUND-EXPIRED')
BEGIN
    DECLARE @YesterdayPromo DATE = DATEADD(DAY, -1, CAST(GETDATE() AS DATE));
    INSERT INTO dbo.Promotion (
        PromotionCode, ProgramName, Description, DiscountType, DiscountValue,
        MinOrderAmount, MaxDiscountAmount, StartDate, EndDate, IsActive, CreatedAt
    )
    VALUES (
        N'KM-BOUND-EXPIRED', N'Ưu đãi đã hết hạn hôm qua',
        N'Test điều kiện biên ngày kết thúc = hôm qua (không được áp dụng)', 1, 15.00,
        50000.00, 100000.00, DATEADD(DAY, -10, @YesterdayPromo), @YesterdayPromo, 1, SYSDATETIME()
    );
END
GO
