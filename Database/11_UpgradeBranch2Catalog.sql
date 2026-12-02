-- ==============================================================================
-- Migration: 11_UpgradeBranch2Catalog.sql
-- Description: Idempotent migration for Branch 2 (Catalog Management)
--   1. Extend dbo.Drug (GPP/National codes, Rx flag, ShortName, StorageLocation)
--   2. Create dbo.SupplierGroup & extend dbo.Supplier
--   3. Create dbo.CustomerGroup & extend dbo.Customer
--   4. Extend dbo.Promotion (Scope, TargetCategory/Drug, MinMemberTier, UsageLimit)
--   5. Create dbo.PrescriptionTemplate, dbo.PrescriptionTemplateItem
--   (Note: dbo.DrugUnitConversion is already created by 07_AddInventoryRulesAndUnitConversions.sql)
-- Safe to run multiple times (idempotent via IF COL_LENGTH / IF OBJECT_ID).
-- ==============================================================================
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

-- ==============================================================================
-- 1. Extend dbo.Drug + Indexes
-- ==============================================================================
IF COL_LENGTH(N'dbo.Drug', N'NationalDrugCode') IS NULL
BEGIN
    ALTER TABLE dbo.Drug ADD NationalDrugCode NVARCHAR(50) NULL;
END
GO

IF COL_LENGTH(N'dbo.Drug', N'RegistrationNumber') IS NULL
BEGIN
    ALTER TABLE dbo.Drug ADD RegistrationNumber NVARCHAR(50) NULL;
END
GO

IF COL_LENGTH(N'dbo.Drug', N'DosageForm') IS NULL
BEGIN
    ALTER TABLE dbo.Drug ADD DosageForm NVARCHAR(100) NULL;
END
GO

IF COL_LENGTH(N'dbo.Drug', N'Concentration') IS NULL
BEGIN
    ALTER TABLE dbo.Drug ADD Concentration NVARCHAR(100) NULL;
END
GO

IF COL_LENGTH(N'dbo.Drug', N'Manufacturer') IS NULL
BEGIN
    ALTER TABLE dbo.Drug ADD Manufacturer NVARCHAR(150) NULL;
END
GO

IF COL_LENGTH(N'dbo.Drug', N'CountryOfOrigin') IS NULL
BEGIN
    ALTER TABLE dbo.Drug ADD CountryOfOrigin NVARCHAR(80) NULL;
END
GO

IF COL_LENGTH(N'dbo.Drug', N'IsPrescriptionDrug') IS NULL
BEGIN
    ALTER TABLE dbo.Drug
        ADD IsPrescriptionDrug BIT NOT NULL
            CONSTRAINT DF_Drug_IsPrescriptionDrug DEFAULT (0);
END
GO

IF COL_LENGTH(N'dbo.Drug', N'ShortName') IS NULL
BEGIN
    ALTER TABLE dbo.Drug ADD ShortName NVARCHAR(50) NULL;
END
GO

IF COL_LENGTH(N'dbo.Drug', N'StorageLocation') IS NULL
BEGIN
    ALTER TABLE dbo.Drug ADD StorageLocation NVARCHAR(100) NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Drug_NationalDrugCode' AND object_id = OBJECT_ID(N'dbo.Drug')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Drug_NationalDrugCode
        ON dbo.Drug (NationalDrugCode)
        WHERE NationalDrugCode IS NOT NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Drug_RegistrationNumber' AND object_id = OBJECT_ID(N'dbo.Drug')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Drug_RegistrationNumber
        ON dbo.Drug (RegistrationNumber)
        WHERE RegistrationNumber IS NOT NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Drug_IsActive_IsPrescriptionDrug' AND object_id = OBJECT_ID(N'dbo.Drug')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Drug_IsActive_IsPrescriptionDrug
        ON dbo.Drug (IsActive, IsPrescriptionDrug)
        INCLUDE (DrugCode, DrugName, ShortName, Unit, ListPrice);
END
GO

-- ==============================================================================
-- 3. Create dbo.SupplierGroup & Extend dbo.Supplier
-- ==============================================================================
IF OBJECT_ID(N'dbo.SupplierGroup', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SupplierGroup
    (
        SupplierGroupId INT IDENTITY(1,1) NOT NULL,
        GroupCode       NVARCHAR(20)      NOT NULL,
        GroupName       NVARCHAR(120)     NOT NULL,
        Description     NVARCHAR(300)     NULL,
        IsActive        BIT               NOT NULL CONSTRAINT DF_SupplierGroup_IsActive DEFAULT (1),
        CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_SupplierGroup_CreatedAt DEFAULT (SYSDATETIME()),
        UpdatedAt       DATETIME2(0)      NULL,

        CONSTRAINT PK_SupplierGroup PRIMARY KEY CLUSTERED (SupplierGroupId),
        CONSTRAINT UQ_SupplierGroup_GroupCode UNIQUE (GroupCode),
        CONSTRAINT UQ_SupplierGroup_GroupName UNIQUE (GroupName)
    );
END
GO

IF COL_LENGTH(N'dbo.Supplier', N'SupplierGroupId') IS NULL
BEGIN
    ALTER TABLE dbo.Supplier ADD SupplierGroupId INT NULL;
END
GO

IF OBJECT_ID(N'dbo.FK_Supplier_SupplierGroup', N'F') IS NULL
BEGIN
    ALTER TABLE dbo.Supplier
        ADD CONSTRAINT FK_Supplier_SupplierGroup FOREIGN KEY (SupplierGroupId)
            REFERENCES dbo.SupplierGroup(SupplierGroupId) ON DELETE NO ACTION;
END
GO

IF COL_LENGTH(N'dbo.Supplier', N'ContactPerson') IS NULL
BEGIN
    ALTER TABLE dbo.Supplier ADD ContactPerson NVARCHAR(120) NULL;
END
GO

IF COL_LENGTH(N'dbo.Supplier', N'PaymentTermDays') IS NULL
BEGIN
    ALTER TABLE dbo.Supplier
        ADD PaymentTermDays INT NOT NULL
            CONSTRAINT DF_Supplier_PaymentTermDays DEFAULT (30);
END
GO

IF OBJECT_ID(N'dbo.CK_Supplier_PaymentTermDays', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.Supplier
        ADD CONSTRAINT CK_Supplier_PaymentTermDays CHECK (PaymentTermDays >= 0);
END
GO

-- ==============================================================================
-- 4. Create dbo.CustomerGroup & Extend dbo.Customer
-- ==============================================================================
IF OBJECT_ID(N'dbo.CustomerGroup', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerGroup
    (
        CustomerGroupId INT IDENTITY(1,1) NOT NULL,
        GroupCode       NVARCHAR(20)      NOT NULL,
        GroupName       NVARCHAR(120)     NOT NULL,
        Description     NVARCHAR(300)     NULL,
        IsActive        BIT               NOT NULL CONSTRAINT DF_CustomerGroup_IsActive DEFAULT (1),
        CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_CustomerGroup_CreatedAt DEFAULT (SYSDATETIME()),
        UpdatedAt       DATETIME2(0)      NULL,

        CONSTRAINT PK_CustomerGroup PRIMARY KEY CLUSTERED (CustomerGroupId),
        CONSTRAINT UQ_CustomerGroup_GroupCode UNIQUE (GroupCode),
        CONSTRAINT UQ_CustomerGroup_GroupName UNIQUE (GroupName)
    );
END
GO

IF COL_LENGTH(N'dbo.Customer', N'CustomerGroupId') IS NULL
BEGIN
    ALTER TABLE dbo.Customer ADD CustomerGroupId INT NULL;
END
GO

IF OBJECT_ID(N'dbo.FK_Customer_CustomerGroup', N'F') IS NULL
BEGIN
    ALTER TABLE dbo.Customer
        ADD CONSTRAINT FK_Customer_CustomerGroup FOREIGN KEY (CustomerGroupId)
            REFERENCES dbo.CustomerGroup(CustomerGroupId) ON DELETE NO ACTION;
END
GO

IF COL_LENGTH(N'dbo.Customer', N'DateOfBirth') IS NULL
BEGIN
    ALTER TABLE dbo.Customer ADD DateOfBirth DATE NULL;
END
GO

IF COL_LENGTH(N'dbo.Customer', N'Gender') IS NULL
BEGIN
    ALTER TABLE dbo.Customer ADD Gender TINYINT NULL;
END
GO

IF OBJECT_ID(N'dbo.CK_Customer_Gender', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.Customer
        ADD CONSTRAINT CK_Customer_Gender CHECK (Gender IS NULL OR Gender IN (1, 2, 3));
END
GO

IF COL_LENGTH(N'dbo.Customer', N'Address') IS NULL
BEGIN
    ALTER TABLE dbo.Customer ADD Address NVARCHAR(255) NULL;
END
GO

IF COL_LENGTH(N'dbo.Customer', N'CitizenId') IS NULL
BEGIN
    ALTER TABLE dbo.Customer ADD CitizenId NVARCHAR(20) NULL;
END
GO

IF COL_LENGTH(N'dbo.Customer', N'HealthInsuranceNumber') IS NULL
BEGIN
    ALTER TABLE dbo.Customer ADD HealthInsuranceNumber NVARCHAR(30) NULL;
END
GO

IF COL_LENGTH(N'dbo.Customer', N'AllergyNotes') IS NULL
BEGIN
    ALTER TABLE dbo.Customer ADD AllergyNotes NVARCHAR(300) NULL;
END
GO

IF COL_LENGTH(N'dbo.Customer', N'CurrentDebt') IS NULL
BEGIN
    ALTER TABLE dbo.Customer
        ADD CurrentDebt DECIMAL(18,2) NOT NULL
            CONSTRAINT DF_Customer_CurrentDebt DEFAULT (0);
END
GO

IF OBJECT_ID(N'dbo.CK_Customer_CurrentDebt', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.Customer
        ADD CONSTRAINT CK_Customer_CurrentDebt CHECK (CurrentDebt >= 0);
END
GO

-- ==============================================================================
-- 5. Extend dbo.Promotion
-- ==============================================================================
IF COL_LENGTH(N'dbo.Promotion', N'ApplicableScope') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion
        ADD ApplicableScope TINYINT NOT NULL
            CONSTRAINT DF_Promotion_ApplicableScope DEFAULT (1);
END
GO

IF COL_LENGTH(N'dbo.Promotion', N'TargetCategoryId') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion ADD TargetCategoryId INT NULL;
END
GO

IF COL_LENGTH(N'dbo.Promotion', N'TargetDrugId') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion ADD TargetDrugId INT NULL;
END
GO

IF COL_LENGTH(N'dbo.Promotion', N'MinMemberTier') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion ADD MinMemberTier TINYINT NULL;
END
GO

IF COL_LENGTH(N'dbo.Promotion', N'UsageLimit') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion ADD UsageLimit INT NULL;
END
GO

IF COL_LENGTH(N'dbo.Promotion', N'UsedCount') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion
        ADD UsedCount INT NOT NULL
            CONSTRAINT DF_Promotion_UsedCount DEFAULT (0);
END
GO

IF OBJECT_ID(N'dbo.FK_Promotion_TargetCategory', N'F') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion
        ADD CONSTRAINT FK_Promotion_TargetCategory FOREIGN KEY (TargetCategoryId)
            REFERENCES dbo.DrugCategory(DrugCategoryId) ON DELETE NO ACTION;
END
GO

IF OBJECT_ID(N'dbo.FK_Promotion_TargetDrug', N'F') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion
        ADD CONSTRAINT FK_Promotion_TargetDrug FOREIGN KEY (TargetDrugId)
            REFERENCES dbo.Drug(DrugId) ON DELETE NO ACTION;
END
GO

IF OBJECT_ID(N'dbo.CK_Promotion_ApplicableScope', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion
        ADD CONSTRAINT CK_Promotion_ApplicableScope CHECK (ApplicableScope IN (1, 2, 3));
END
GO

IF OBJECT_ID(N'dbo.CK_Promotion_ScopeConsistency', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion
        ADD CONSTRAINT CK_Promotion_ScopeConsistency CHECK (
            (ApplicableScope = 1 AND TargetCategoryId IS NULL AND TargetDrugId IS NULL) OR
            (ApplicableScope = 2 AND TargetCategoryId IS NOT NULL AND TargetDrugId IS NULL) OR
            (ApplicableScope = 3 AND TargetDrugId IS NOT NULL AND TargetCategoryId IS NULL)
        );
END
GO

IF OBJECT_ID(N'dbo.CK_Promotion_MinMemberTier', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion
        ADD CONSTRAINT CK_Promotion_MinMemberTier CHECK (MinMemberTier IS NULL OR MinMemberTier IN (1, 2, 3, 4));
END
GO

IF OBJECT_ID(N'dbo.CK_Promotion_UsageLimit', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion
        ADD CONSTRAINT CK_Promotion_UsageLimit CHECK (UsageLimit IS NULL OR UsageLimit > 0);
END
GO

IF OBJECT_ID(N'dbo.CK_Promotion_UsedCount', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion
        ADD CONSTRAINT CK_Promotion_UsedCount CHECK (UsedCount >= 0);
END
GO

IF OBJECT_ID(N'dbo.CK_Promotion_UsedCountWithinLimit', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.Promotion
        ADD CONSTRAINT CK_Promotion_UsedCountWithinLimit CHECK (UsageLimit IS NULL OR UsedCount <= UsageLimit);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Promotion_TargetCategoryId' AND object_id = OBJECT_ID(N'dbo.Promotion')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Promotion_TargetCategoryId
        ON dbo.Promotion (TargetCategoryId)
        WHERE TargetCategoryId IS NOT NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Promotion_TargetDrugId' AND object_id = OBJECT_ID(N'dbo.Promotion')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Promotion_TargetDrugId
        ON dbo.Promotion (TargetDrugId)
        WHERE TargetDrugId IS NOT NULL;
END
GO

-- ==============================================================================
-- 6. Create dbo.PrescriptionTemplate & dbo.PrescriptionTemplateItem
-- ==============================================================================
IF OBJECT_ID(N'dbo.PrescriptionTemplate', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PrescriptionTemplate
    (
        PrescriptionTemplateId  INT IDENTITY(1,1) NOT NULL,
        TemplateCode            NVARCHAR(30)      NOT NULL,
        TemplateName            NVARCHAR(150)     NOT NULL,
        Diagnosis               NVARCHAR(300)     NULL,
        Notes                   NVARCHAR(400)     NULL,
        IsActive                BIT               NOT NULL CONSTRAINT DF_PrescriptionTemplate_IsActive DEFAULT (1),
        CreatedAt               DATETIME2(0)      NOT NULL CONSTRAINT DF_PrescriptionTemplate_CreatedAt DEFAULT (SYSDATETIME()),
        UpdatedAt               DATETIME2(0)      NULL,

        CONSTRAINT PK_PrescriptionTemplate PRIMARY KEY CLUSTERED (PrescriptionTemplateId),
        CONSTRAINT UQ_PrescriptionTemplate_TemplateCode UNIQUE (TemplateCode)
    );
END
GO

IF OBJECT_ID(N'dbo.PrescriptionTemplateItem', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PrescriptionTemplateItem
    (
        PrescriptionTemplateItemId  INT IDENTITY(1,1) NOT NULL,
        PrescriptionTemplateId      INT               NOT NULL,
        DrugId                      INT               NOT NULL,
        Quantity                    INT               NOT NULL,
        DosageInstruction           NVARCHAR(200)     NOT NULL,

        CONSTRAINT PK_PrescriptionTemplateItem PRIMARY KEY CLUSTERED (PrescriptionTemplateItemId),
        CONSTRAINT FK_PrescriptionTemplateItem_PrescriptionTemplate FOREIGN KEY (PrescriptionTemplateId)
            REFERENCES dbo.PrescriptionTemplate(PrescriptionTemplateId) ON DELETE NO ACTION,
        CONSTRAINT FK_PrescriptionTemplateItem_Drug FOREIGN KEY (DrugId)
            REFERENCES dbo.Drug(DrugId) ON DELETE NO ACTION,
        CONSTRAINT CK_PrescriptionTemplateItem_Quantity CHECK (Quantity > 0),
        CONSTRAINT UQ_PrescriptionTemplateItem_Template_Drug UNIQUE (PrescriptionTemplateId, DrugId)
    );
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_PrescriptionTemplate_IsActive_TemplateName' AND object_id = OBJECT_ID(N'dbo.PrescriptionTemplate')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_PrescriptionTemplate_IsActive_TemplateName
        ON dbo.PrescriptionTemplate (IsActive, TemplateName)
        INCLUDE (TemplateCode, Diagnosis);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_PrescriptionTemplateItem_PrescriptionTemplateId' AND object_id = OBJECT_ID(N'dbo.PrescriptionTemplateItem')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_PrescriptionTemplateItem_PrescriptionTemplateId
        ON dbo.PrescriptionTemplateItem (PrescriptionTemplateId)
        INCLUDE (DrugId, Quantity, DosageInstruction);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_PrescriptionTemplateItem_DrugId' AND object_id = OBJECT_ID(N'dbo.PrescriptionTemplateItem')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_PrescriptionTemplateItem_DrugId
        ON dbo.PrescriptionTemplateItem (DrugId);
END
GO
