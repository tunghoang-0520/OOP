-- ==============================================================================
-- BTL MI4090 — HỆ THỐNG QUẢN LÝ NHÀ THUỐC (GPP)
-- File: 01_CreateSchema_3NF.sql
-- Mô tả: Khởi tạo lược đồ CSDL chuẩn 3NF, ràng buộc CHECK/FK/UNIQUE & Indexes
--        (Mọi FK dùng ON DELETE NO ACTION để bảo toàn lịch sử xuyên phân hệ)
-- ==============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- ==============================================================================
-- [PHẦN CHUNG] BẢNG NGƯỜI DÙNG & PHÂN QUYỀN RBAC (Dùng chung TV1 ↔ TV2)
-- ==============================================================================
CREATE TABLE dbo.NguoiDung
(
    NguoiDungId   INT IDENTITY(1,1) NOT NULL,
    MaNguoiDung   NVARCHAR(20)      NOT NULL,
    TenDangNhap   NVARCHAR(50)      NOT NULL,
    MatKhauHash   NVARCHAR(256)     NOT NULL,
    HoTen         NVARCHAR(120)     NOT NULL,
    SoDienThoai   NVARCHAR(20)      NULL,
    Email         NVARCHAR(120)     NULL,
    DiaChi        NVARCHAR(255)     NULL,
    VaiTro        TINYINT           NOT NULL, -- 1 = Admin, 2 = WarehouseManager, 3 = Pharmacist
    IsActive      BIT               NOT NULL CONSTRAINT DF_NguoiDung_IsActive DEFAULT (1),
    CreatedAt     DATETIME2(0)      NOT NULL CONSTRAINT DF_NguoiDung_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt     DATETIME2(0)      NULL,

    CONSTRAINT PK_NguoiDung PRIMARY KEY CLUSTERED (NguoiDungId),
    CONSTRAINT UQ_NguoiDung_MaNguoiDung UNIQUE (MaNguoiDung),
    CONSTRAINT UQ_NguoiDung_TenDangNhap UNIQUE (TenDangNhap),
    CONSTRAINT CK_NguoiDung_VaiTro CHECK (VaiTro IN (1, 2, 3))
);
GO

-- ==============================================================================
-- [PHẦN TV1 — 8 BẢNG 3NF] KHO THUỐC, LÔ FEFO, NHẬP HÀNG & XUẤT HỦY
-- ==============================================================================

-- 1. Nhóm thuốc
CREATE TABLE dbo.NhomThuoc
(
    NhomThuocId   INT IDENTITY(1,1) NOT NULL,
    MaNhom        NVARCHAR(20)      NOT NULL,
    TenNhom       NVARCHAR(120)     NOT NULL,
    MoTa          NVARCHAR(300)     NULL,
    IsActive      BIT               NOT NULL CONSTRAINT DF_NhomThuoc_IsActive DEFAULT (1),
    CreatedAt     DATETIME2(0)      NOT NULL CONSTRAINT DF_NhomThuoc_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt     DATETIME2(0)      NULL,

    CONSTRAINT PK_NhomThuoc PRIMARY KEY CLUSTERED (NhomThuocId),
    CONSTRAINT UQ_NhomThuoc_MaNhom UNIQUE (MaNhom),
    CONSTRAINT UQ_NhomThuoc_TenNhom UNIQUE (TenNhom)
);
GO

-- 2. Nhà cung cấp
CREATE TABLE dbo.NhaCungCap
(
    NhaCungCapId  INT IDENTITY(1,1) NOT NULL,
    MaNCC         NVARCHAR(20)      NOT NULL,
    TenNCC        NVARCHAR(150)     NOT NULL,
    MaSoThue      NVARCHAR(30)      NULL,
    SoDienThoai   NVARCHAR(20)      NULL,
    Email         NVARCHAR(120)     NULL,
    DiaChi        NVARCHAR(255)     NULL,
    CongNoHienTai DECIMAL(18,2)     NOT NULL CONSTRAINT DF_NhaCungCap_CongNo DEFAULT (0),
    IsActive      BIT               NOT NULL CONSTRAINT DF_NhaCungCap_IsActive DEFAULT (1),
    CreatedAt     DATETIME2(0)      NOT NULL CONSTRAINT DF_NhaCungCap_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt     DATETIME2(0)      NULL,

    CONSTRAINT PK_NhaCungCap PRIMARY KEY CLUSTERED (NhaCungCapId),
    CONSTRAINT UQ_NhaCungCap_MaNCC UNIQUE (MaNCC),
    CONSTRAINT CK_NhaCungCap_CongNoHienTai CHECK (CongNoHienTai >= 0)
);
GO

-- 3. Thuốc (Bảng cha dùng chung; TV2 nối FK từ ChiTietDonThuoc & ChiTietHoaDon)
CREATE TABLE dbo.Thuoc
(
    ThuocId             INT IDENTITY(1,1) NOT NULL,
    MaThuoc             NVARCHAR(20)      NOT NULL,
    TenThuoc            NVARCHAR(150)     NOT NULL,
    NhomThuocId         INT               NOT NULL,
    HoatChat            NVARCHAR(200)     NOT NULL,
    DonViTinh           NVARCHAR(30)      NOT NULL,
    GiaBanNiemYet       DECIMAL(18,2)     NOT NULL,
    DinhMucTonToiThieu  INT               NOT NULL CONSTRAINT DF_Thuoc_DinhMuc DEFAULT (10),
    IsPrescriptionOnly  BIT               NOT NULL CONSTRAINT DF_Thuoc_IsPrescriptionOnly DEFAULT (0),
    IsActive            BIT               NOT NULL CONSTRAINT DF_Thuoc_IsActive DEFAULT (1),
    CreatedAt           DATETIME2(0)      NOT NULL CONSTRAINT DF_Thuoc_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt           DATETIME2(0)      NULL,

    CONSTRAINT PK_Thuoc PRIMARY KEY CLUSTERED (ThuocId),
    CONSTRAINT UQ_Thuoc_MaThuoc UNIQUE (MaThuoc),
    CONSTRAINT FK_Thuoc_NhomThuoc FOREIGN KEY (NhomThuocId)
        REFERENCES dbo.NhomThuoc(NhomThuocId) ON DELETE NO ACTION,
    CONSTRAINT CK_Thuoc_GiaBanNiemYet CHECK (GiaBanNiemYet > 0),
    CONSTRAINT CK_Thuoc_DinhMuc CHECK (DinhMucTonToiThieu >= 0)
);
GO

-- 4. Phiếu nhập kho
CREATE TABLE dbo.PhieuNhap
(
    PhieuNhapId   INT IDENTITY(1,1) NOT NULL,
    MaPhieuNhap   NVARCHAR(30)      NOT NULL,
    NgayLap       DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuNhap_NgayLap DEFAULT (SYSDATETIME()),
    NhaCungCapId  INT               NOT NULL,
    NguoiLapId    INT               NOT NULL,
    TrangThai     TINYINT           NOT NULL CONSTRAINT DF_PhieuNhap_TrangThai DEFAULT (1), -- 1=Draft, 2=Completed, 3=Cancelled
    TongTienNhap  DECIMAL(18,2)     NOT NULL CONSTRAINT DF_PhieuNhap_TongTien DEFAULT (0),
    GhiChu        NVARCHAR(400)     NULL,
    CreatedAt     DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuNhap_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt     DATETIME2(0)      NULL,

    CONSTRAINT PK_PhieuNhap PRIMARY KEY CLUSTERED (PhieuNhapId),
    CONSTRAINT UQ_PhieuNhap_MaPhieuNhap UNIQUE (MaPhieuNhap),
    CONSTRAINT FK_PhieuNhap_NhaCungCap FOREIGN KEY (NhaCungCapId)
        REFERENCES dbo.NhaCungCap(NhaCungCapId) ON DELETE NO ACTION,
    CONSTRAINT FK_PhieuNhap_NguoiDung FOREIGN KEY (NguoiLapId)
        REFERENCES dbo.NguoiDung(NguoiDungId) ON DELETE NO ACTION,
    CONSTRAINT CK_PhieuNhap_TrangThai CHECK (TrangThai IN (1, 2, 3)),
    CONSTRAINT CK_PhieuNhap_TongTienNhap CHECK (TongTienNhap >= 0)
);
GO

-- 5. Chi tiết phiếu nhập (Bảng n-n #1: PhieuNhap <-> Thuoc)
CREATE TABLE dbo.ChiTietPhieuNhap
(
    ChiTietPhieuNhapId INT IDENTITY(1,1) NOT NULL,
    PhieuNhapId        INT               NOT NULL,
    ThuocId            INT               NOT NULL,
    SoLo               NVARCHAR(50)      NOT NULL,
    NgaySanXuat        DATE              NOT NULL,
    HanSuDung          DATE              NOT NULL,
    SoLuong            INT               NOT NULL,
    DonGiaNhap         DECIMAL(18,2)     NOT NULL,

    CONSTRAINT PK_ChiTietPhieuNhap PRIMARY KEY CLUSTERED (ChiTietPhieuNhapId),
    CONSTRAINT FK_CTPN_PhieuNhap FOREIGN KEY (PhieuNhapId)
        REFERENCES dbo.PhieuNhap(PhieuNhapId) ON DELETE NO ACTION,
    CONSTRAINT FK_CTPN_Thuoc FOREIGN KEY (ThuocId)
        REFERENCES dbo.Thuoc(ThuocId) ON DELETE NO ACTION,
    CONSTRAINT CK_CTPN_SoLuong CHECK (SoLuong > 0),
    CONSTRAINT CK_CTPN_DonGiaNhap CHECK (DonGiaNhap > 0),
    CONSTRAINT CK_CTPN_HSD_NSX CHECK (HanSuDung > NgaySanXuat),
    CONSTRAINT UQ_CTPN_PhieuNhap_Thuoc_SoLo UNIQUE (PhieuNhapId, ThuocId, SoLo)
);
GO

-- 6. Lô thuốc (Bảng cha để TV2 nối FK #3 từ ChiTietHoaDon.LoThuocId)
CREATE TABLE dbo.LoThuoc
(
    LoThuocId          INT IDENTITY(1,1) NOT NULL,
    ThuocId            INT               NOT NULL,
    PhieuNhapId        INT               NOT NULL,
    SoLo               NVARCHAR(50)      NOT NULL,
    NgaySanXuat        DATE              NOT NULL,
    HanSuDung          DATE              NOT NULL,
    SoLuongNhapBanDau  INT               NOT NULL,
    SoLuongTon         INT               NOT NULL,
    GiaNhapLichSu      DECIMAL(18,2)     NOT NULL,
    TrangThai          TINYINT           NOT NULL CONSTRAINT DF_LoThuoc_TrangThai DEFAULT (1), -- 1=Active, 2=Depleted, 3=Expired, 4=Disposed
    CreatedAt          DATETIME2(0)      NOT NULL CONSTRAINT DF_LoThuoc_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt          DATETIME2(0)      NULL,

    CONSTRAINT PK_LoThuoc PRIMARY KEY CLUSTERED (LoThuocId),
    CONSTRAINT FK_LoThuoc_Thuoc FOREIGN KEY (ThuocId)
        REFERENCES dbo.Thuoc(ThuocId) ON DELETE NO ACTION,
    CONSTRAINT FK_LoThuoc_PhieuNhap FOREIGN KEY (PhieuNhapId)
        REFERENCES dbo.PhieuNhap(PhieuNhapId) ON DELETE NO ACTION,
    CONSTRAINT CK_LoThuoc_SoLuongBanDau CHECK (SoLuongNhapBanDau > 0),
    CONSTRAINT CK_LoThuoc_SoLuongTon CHECK (SoLuongTon >= 0),
    CONSTRAINT CK_LoThuoc_TonKhongVuotBanDau CHECK (SoLuongTon <= SoLuongNhapBanDau),
    CONSTRAINT CK_LoThuoc_GiaNhapLichSu CHECK (GiaNhapLichSu > 0),
    CONSTRAINT CK_LoThuoc_HSD_NSX CHECK (HanSuDung > NgaySanXuat),
    CONSTRAINT CK_LoThuoc_TrangThai CHECK (TrangThai IN (1, 2, 3, 4)),
    CONSTRAINT UQ_LoThuoc_Thuoc_SoLo_PhieuNhap UNIQUE (ThuocId, SoLo, PhieuNhapId)
);
GO

-- 7. Phiếu xuất hủy
CREATE TABLE dbo.PhieuXuatHuy
(
    PhieuXuatHuyId      INT IDENTITY(1,1) NOT NULL,
    MaPhieuXuatHuy      NVARCHAR(30)      NOT NULL,
    NgayLap             DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuXuatHuy_NgayLap DEFAULT (SYSDATETIME()),
    NguoiLapId          INT               NOT NULL,
    NguoiDuyetId        INT               NULL,
    NgayDuyet           DATETIME2(0)      NULL,
    LyDoHuy             NVARCHAR(300)     NOT NULL,
    TrangThai           TINYINT           NOT NULL CONSTRAINT DF_PhieuXuatHuy_TrangThai DEFAULT (1), -- 1=Draft, 2=Completed, 3=Cancelled
    TongGiaTriThietHai  DECIMAL(18,2)     NOT NULL CONSTRAINT DF_PhieuXuatHuy_TongThietHai DEFAULT (0),
    GhiChu              NVARCHAR(400)     NULL,
    CreatedAt           DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuXuatHuy_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt           DATETIME2(0)      NULL,

    CONSTRAINT PK_PhieuXuatHuy PRIMARY KEY CLUSTERED (PhieuXuatHuyId),
    CONSTRAINT UQ_PhieuXuatHuy_MaPhieuXuatHuy UNIQUE (MaPhieuXuatHuy),
    CONSTRAINT FK_PhieuXuatHuy_NguoiLap FOREIGN KEY (NguoiLapId)
        REFERENCES dbo.NguoiDung(NguoiDungId) ON DELETE NO ACTION,
    CONSTRAINT FK_PhieuXuatHuy_NguoiDuyet FOREIGN KEY (NguoiDuyetId)
        REFERENCES dbo.NguoiDung(NguoiDungId) ON DELETE NO ACTION,
    CONSTRAINT CK_PhieuXuatHuy_TrangThai CHECK (TrangThai IN (1, 2, 3)),
    CONSTRAINT CK_PhieuXuatHuy_TongThietHai CHECK (TongGiaTriThietHai >= 0)
);
GO

-- 8. Chi tiết xuất hủy (Bảng n-n #2: PhieuXuatHuy <-> LoThuoc)
CREATE TABLE dbo.ChiTietXuatHuy
(
    ChiTietXuatHuyId INT IDENTITY(1,1) NOT NULL,
    PhieuXuatHuyId   INT               NOT NULL,
    LoThuocId        INT               NOT NULL,
    SoLuongHuy       INT               NOT NULL,
    DonGiaVonLichSu  DECIMAL(18,2)     NOT NULL,

    CONSTRAINT PK_ChiTietXuatHuy PRIMARY KEY CLUSTERED (ChiTietXuatHuyId),
    CONSTRAINT FK_CTXH_PhieuXuatHuy FOREIGN KEY (PhieuXuatHuyId)
        REFERENCES dbo.PhieuXuatHuy(PhieuXuatHuyId) ON DELETE NO ACTION,
    CONSTRAINT FK_CTXH_LoThuoc FOREIGN KEY (LoThuocId)
        REFERENCES dbo.LoThuoc(LoThuocId) ON DELETE NO ACTION,
    CONSTRAINT CK_CTXH_SoLuongHuy CHECK (SoLuongHuy > 0),
    CONSTRAINT CK_CTXH_DonGiaVonLichSu CHECK (DonGiaVonLichSu > 0),
    CONSTRAINT UQ_CTXH_PhieuXuatHuy_LoThuoc UNIQUE (PhieuXuatHuyId, LoThuocId)
);
GO

-- ==============================================================================
-- [INDEXES TV1] TỐI ƯU TRUY VẤN JOIN, PHÂN BỔ FEFO & BÁO CÁO KHO
-- ==============================================================================
CREATE NONCLUSTERED INDEX IX_Thuoc_NhomThuoc_IsActive
    ON dbo.Thuoc (NhomThuocId, IsActive)
    INCLUDE (MaThuoc, TenThuoc, HoatChat, GiaBanNiemYet, DinhMucTonToiThieu, IsPrescriptionOnly);
GO

CREATE NONCLUSTERED INDEX IX_Thuoc_TenThuoc
    ON dbo.Thuoc (TenThuoc);
GO

CREATE NONCLUSTERED INDEX IX_Thuoc_HoatChat
    ON dbo.Thuoc (HoatChat);
GO

CREATE NONCLUSTERED INDEX IX_LoThuoc_FEFO
    ON dbo.LoThuoc (ThuocId, TrangThai, HanSuDung ASC)
    INCLUDE (SoLo, SoLuongTon, GiaNhapLichSu, SoLuongNhapBanDau);
GO

CREATE NONCLUSTERED INDEX IX_LoThuoc_HanSuDung_TrangThai
    ON dbo.LoThuoc (HanSuDung, TrangThai)
    INCLUDE (ThuocId, SoLuongTon, GiaNhapLichSu);
GO

CREATE NONCLUSTERED INDEX IX_LoThuoc_PhieuNhapId
    ON dbo.LoThuoc (PhieuNhapId);
GO

CREATE NONCLUSTERED INDEX IX_PhieuNhap_NgayLap_TrangThai
    ON dbo.PhieuNhap (NgayLap, TrangThai)
    INCLUDE (NhaCungCapId, TongTienNhap);
GO

CREATE NONCLUSTERED INDEX IX_PhieuNhap_NhaCungCapId
    ON dbo.PhieuNhap (NhaCungCapId);
GO

CREATE NONCLUSTERED INDEX IX_CTPN_PhieuNhapId
    ON dbo.ChiTietPhieuNhap (PhieuNhapId);
GO

CREATE NONCLUSTERED INDEX IX_CTPN_ThuocId
    ON dbo.ChiTietPhieuNhap (ThuocId);
GO

CREATE NONCLUSTERED INDEX IX_PhieuXuatHuy_NgayLap_TrangThai
    ON dbo.PhieuXuatHuy (NgayLap, TrangThai)
    INCLUDE (TongGiaTriThietHai);
GO

CREATE NONCLUSTERED INDEX IX_CTXH_PhieuXuatHuyId
    ON dbo.ChiTietXuatHuy (PhieuXuatHuyId);
GO

CREATE NONCLUSTERED INDEX IX_CTXH_LoThuocId
    ON dbo.ChiTietXuatHuy (LoThuocId);
GO

-- ==============================================================================
-- [PHẦN TV2 — CHỜ GHÉP PR] 5 BẢNG BÁN THUỐC POS, ĐƠN RX & KHÁCH HÀNG
-- TV2 bổ sung vào vị trí này các bảng:
--   9.  dbo.KhachHang
--   10. dbo.DonThuoc
--   11. dbo.ChiTietDonThuoc (n-n #3, có FK #1 -> dbo.Thuoc(ThuocId) ON DELETE NO ACTION)
--   12. dbo.HoaDon
--   13. dbo.ChiTietHoaDon   (n-n #4, có FK #2 -> dbo.Thuoc(ThuocId), FK #3 -> dbo.LoThuoc(LoThuocId) ON DELETE NO ACTION)
-- + Indexes cho HoaDon(NgayLap, TrangThai), DonThuoc(NgayKeDon, TrangThai), FK nối.
-- ==============================================================================
