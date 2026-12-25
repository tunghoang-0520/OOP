-- ============================================================================
-- 03_BoSungQuyDoiDonViVaDinhMuc.sql
-- Bổ sung định mức tồn kho tối đa trên dbo.Thuoc, bảng quy đổi đơn vị tính đa cấp
-- dbo.QuyDoiDonViThuoc và các khóa cấu hình Quy tắc Kho & Cảnh báo Dược phẩm.
-- ============================================================================

IF COL_LENGTH('dbo.Thuoc', 'DinhMucTonToiDa') IS NULL
BEGIN
    ALTER TABLE dbo.Thuoc
    ADD DinhMucTonToiDa INT NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = N'CK_Thuoc_DinhMucTonToiDa'
      AND parent_object_id = OBJECT_ID(N'dbo.Thuoc')
)
BEGIN
    ALTER TABLE dbo.Thuoc
    ADD CONSTRAINT CK_Thuoc_DinhMucTonToiDa
        CHECK (DinhMucTonToiDa IS NULL OR (DinhMucTonToiDa > 0 AND DinhMucTonToiDa >= DinhMucTonToiThieu));
END
GO

IF OBJECT_ID('dbo.QuyDoiDonViThuoc', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.QuyDoiDonViThuoc (
        IdQuyDoiDonViThuoc INT IDENTITY(1,1) NOT NULL,
        IdThuoc            INT           NOT NULL,
        TenDonVi           NVARCHAR(30)  NOT NULL,
        HeSoQuyDoi         INT           NOT NULL,
        GiaBan             DECIMAL(18,2) NOT NULL,
        LaDonViCoSo        BIT           NOT NULL CONSTRAINT DF_QuyDoiDonViThuoc_LaDonViCoSo DEFAULT 0,
        ThuTuHienThi       INT           NOT NULL CONSTRAINT DF_QuyDoiDonViThuoc_ThuTuHienThi DEFAULT 0,
        NgayTao            DATETIME2(0)  NOT NULL CONSTRAINT DF_QuyDoiDonViThuoc_NgayTao DEFAULT SYSDATETIME(),
        NgayCapNhat        DATETIME2(0)  NULL,
        CONSTRAINT PK_QuyDoiDonViThuoc PRIMARY KEY CLUSTERED (IdQuyDoiDonViThuoc),
        CONSTRAINT FK_QuyDoiDonViThuoc_Thuoc
            FOREIGN KEY (IdThuoc) REFERENCES dbo.Thuoc(IdThuoc) ON DELETE CASCADE,
        CONSTRAINT CK_QuyDoiDonViThuoc_HeSoQuyDoi CHECK (HeSoQuyDoi >= 1),
        CONSTRAINT CK_QuyDoiDonViThuoc_GiaBan CHECK (GiaBan > 0),
        CONSTRAINT CK_QuyDoiDonViThuoc_DonViCoSoHeSo1 CHECK (LaDonViCoSo = 0 OR HeSoQuyDoi = 1),
        CONSTRAINT UQ_QuyDoiDonViThuoc_IdThuoc_TenDonVi UNIQUE (IdThuoc, TenDonVi)
    );

    CREATE INDEX IX_QuyDoiDonViThuoc_IdThuoc ON dbo.QuyDoiDonViThuoc(IdThuoc);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = N'CK_QuyDoiDonViThuoc_DonViCoSoHeSo1'
      AND parent_object_id = OBJECT_ID(N'dbo.QuyDoiDonViThuoc')
)
BEGIN
    ALTER TABLE dbo.QuyDoiDonViThuoc
    ADD CONSTRAINT CK_QuyDoiDonViThuoc_DonViCoSoHeSo1
        CHECK (LaDonViCoSo = 0 OR HeSoQuyDoi = 1);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'UX_QuyDoiDonViThuoc_IdThuoc_DonViCoSo'
      AND object_id = OBJECT_ID(N'dbo.QuyDoiDonViThuoc')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_QuyDoiDonViThuoc_IdThuoc_DonViCoSo
        ON dbo.QuyDoiDonViThuoc (IdThuoc)
        WHERE LaDonViCoSo = 1;
END
GO
