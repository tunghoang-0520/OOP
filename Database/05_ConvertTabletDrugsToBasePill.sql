-- ==============================================================================
-- Script: 05_ConvertTabletDrugsToBasePill.sql
-- Description: Idempotent migration to convert tablet/capsule drugs from base
--              unit 'Hộp' -> 'Viên' and populate multi-level DrugUnitConversion
--              (Viên -> Vỉ -> Hộp) so POS can sell individual pills, blisters,
--              or full boxes realistically.
-- ==============================================================================
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @Targets TABLE (
    DrugId INT PRIMARY KEY,
    BoxPrice DECIMAL(18,2),
    BoxFactor INT,
    BlisterFactor INT,
    PillPrice DECIMAL(18,2)
);

INSERT INTO @Targets (DrugId, BoxPrice, BoxFactor, BlisterFactor, PillPrice)
SELECT
    d.DrugId,
    d.ListPrice,
    CASE
        WHEN d.DrugName LIKE N'%10X20%' THEN 200
        WHEN d.DrugName LIKE N'%25X4%'  THEN 100
        WHEN d.DrugName LIKE N'%3X10%'  THEN 30
        WHEN d.DrugName LIKE N'%2X10%'  THEN 20
        WHEN d.DrugName LIKE N'%1X10%'  THEN 10
        ELSE 100
    END AS BoxFactor,
    CASE
        WHEN d.DrugName LIKE N'%10X20%' THEN 20
        WHEN d.DrugName LIKE N'%25X4%'  THEN 4
        ELSE 10
    END AS BlisterFactor,
    0
FROM dbo.Drug d
WHERE d.Unit = N'Hộp'
  AND (
      d.DosageForm LIKE N'Viên%'
      OR d.DrugName LIKE N'%[0-9]X[0-9]%'
      OR d.DrugName LIKE N'%VIÊN%'
  )
  AND d.DrugName NOT LIKE N'%ML%'
  AND d.DrugName NOT LIKE N'%10G%'
  AND d.DrugName NOT LIKE N'%15G%'
  AND d.DrugName NOT LIKE N'%20G%'
  AND d.DrugName NOT LIKE N'%30G%'
  AND d.DrugName NOT LIKE N'%CREAM%'
  AND d.DrugName NOT LIKE N'%GEL%'
  AND d.DrugName NOT LIKE N'%DUNG DỊCH%'
  AND d.DrugName NOT LIKE N'%SIRÔ%'
  AND d.DrugName NOT LIKE N'%SIRO%'
  AND d.DrugName NOT LIKE N'%NHỎ MẮT%'
  AND d.DrugName NOT LIKE N'%XỊT%'
  AND d.DrugName NOT LIKE N'%DÁN%'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.DrugUnitConversion duc WHERE duc.DrugId = d.DrugId
  );

UPDATE @Targets
SET PillPrice = CASE
    WHEN ROUND(BoxPrice / BoxFactor, 0) < 100 THEN 100
    ELSE ROUND(BoxPrice / BoxFactor, 0)
END;

-- 1. Base unit: Viên (x1)
INSERT INTO dbo.DrugUnitConversion (DrugId, UnitName, ConversionFactor, SellingPrice, IsBaseUnit, SortOrder)
SELECT DrugId, N'Viên', 1, PillPrice, 1, 1
FROM @Targets;

-- 2. Intermediate unit: Vỉ (when BoxFactor > BlisterFactor)
INSERT INTO dbo.DrugUnitConversion (DrugId, UnitName, ConversionFactor, SellingPrice, IsBaseUnit, SortOrder)
SELECT
    DrugId,
    N'Vỉ',
    BlisterFactor,
    ROUND(BoxPrice * BlisterFactor / BoxFactor, 0),
    0,
    2
FROM @Targets
WHERE BoxFactor > BlisterFactor;

-- 3. Box unit: Hộp (xBoxFactor)
INSERT INTO dbo.DrugUnitConversion (DrugId, UnitName, ConversionFactor, SellingPrice, IsBaseUnit, SortOrder)
SELECT DrugId, N'Hộp', BoxFactor, BoxPrice, 0, 3
FROM @Targets;

-- 4. Update Drug base unit, list price, and min/max stock levels
UPDATE d
SET
    d.Unit = N'Viên',
    d.ListPrice = t.PillPrice,
    d.MinimumStockLevel = d.MinimumStockLevel * t.BoxFactor,
    d.MaximumStockLevel = CASE
        WHEN d.MaximumStockLevel IS NOT NULL THEN d.MaximumStockLevel * t.BoxFactor
        ELSE NULL
    END,
    d.UpdatedAt = SYSDATETIME()
FROM dbo.Drug d
INNER JOIN @Targets t ON t.DrugId = d.DrugId;

-- 5. Scale existing DrugBatch quantities and unit cost from Box -> Pill
UPDATE db
SET
    db.InitialQuantity = db.InitialQuantity * t.BoxFactor,
    db.QuantityOnHand = db.QuantityOnHand * t.BoxFactor,
    db.HistoricalCostPrice = ROUND(db.HistoricalCostPrice / t.BoxFactor, 2),
    db.UpdatedAt = SYSDATETIME()
FROM dbo.DrugBatch db
INNER JOIN @Targets t ON t.DrugId = db.DrugId;

COMMIT TRANSACTION;
GO
