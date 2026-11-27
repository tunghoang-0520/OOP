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

-- 9. Phiếu thanh toán công nợ nhà cung cấp (Mục 3.4 BFD.pdf — BR13)
CREATE TABLE dbo.PhieuThanhToanCongNo
(
    PhieuThanhToanId    INT IDENTITY(1,1) NOT NULL,
    MaPhieuChi          NVARCHAR(30)      NOT NULL,
    NhaCungCapId        INT               NOT NULL,
    NguoiLapId          INT               NOT NULL,
    NgayThanhToan       DATETIME2(0)      NOT NULL CONSTRAINT DF_PTTCN_NgayTT DEFAULT (SYSDATETIME()),
    SoTienThanhToan     DECIMAL(18,2)     NOT NULL,
    PhuongThucThanhToan TINYINT           NOT NULL CONSTRAINT DF_PTTCN_PTTT DEFAULT (2), -- 1=Cash, 2=BankTransfer, 3=Card
    SoThamChieu         NVARCHAR(80)      NULL,
    TrangThai           TINYINT           NOT NULL CONSTRAINT DF_PTTCN_TrangThai DEFAULT (2), -- 1=Draft, 2=Completed, 3=Cancelled
    LyDoHuy             NVARCHAR(300)     NULL,
    NguoiHuyId          INT               NULL,
    NgayHuy             DATETIME2(0)      NULL,
    GhiChu              NVARCHAR(400)     NULL,
    CreatedAt           DATETIME2(0)      NOT NULL CONSTRAINT DF_PTTCN_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt           DATETIME2(0)      NULL,

    CONSTRAINT PK_PhieuThanhToanCongNo PRIMARY KEY CLUSTERED (PhieuThanhToanId),
    CONSTRAINT UQ_PTTCN_MaPhieuChi UNIQUE (MaPhieuChi),
    CONSTRAINT FK_PTTCN_NhaCungCap FOREIGN KEY (NhaCungCapId)
        REFERENCES dbo.NhaCungCap(NhaCungCapId) ON DELETE NO ACTION,
    CONSTRAINT FK_PTTCN_NguoiLap FOREIGN KEY (NguoiLapId)
        REFERENCES dbo.NguoiDung(NguoiDungId) ON DELETE NO ACTION,
    CONSTRAINT FK_PTTCN_NguoiHuy FOREIGN KEY (NguoiHuyId)
        REFERENCES dbo.NguoiDung(NguoiDungId) ON DELETE NO ACTION,
    CONSTRAINT CK_PTTCN_SoTien CHECK (SoTienThanhToan > 0),
    CONSTRAINT CK_PTTCN_PTTT CHECK (PhuongThucThanhToan IN (1, 2, 3)),
    CONSTRAINT CK_PTTCN_TrangThai CHECK (TrangThai IN (1, 2, 3)),
    CONSTRAINT CK_PTTCN_NgayHuy CHECK (NgayHuy IS NULL OR NgayHuy >= NgayThanhToan)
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

CREATE NONCLUSTERED INDEX IX_PTTCN_NhaCungCap_NgayTT
    ON dbo.PhieuThanhToanCongNo (NhaCungCapId, NgayThanhToan)
    INCLUDE (TrangThai, SoTienThanhToan);
GO

CREATE NONCLUSTERED INDEX IX_PTTCN_NgayTT_TrangThai
    ON dbo.PhieuThanhToanCongNo (NgayThanhToan, TrangThai)
    INCLUDE (NhaCungCapId, SoTienThanhToan);
GO

-- ==============================================================================
-- [PHẦN TV2 — 5 BẢNG BÁN THUỐC POS, ĐƠN RX & KHÁCH HÀNG + BỔ SUNG NGUOIDUNG]
-- Tổng toàn hệ thống: 15 bảng 3NF (1 Shared NguoiDung + 9 TV1 + 5 TV2),
-- gồm 4 bảng n-n và 3 khóa ngoại nối trực tiếp TV2 -> TV1:
--   FK #1: ChiTietDonThuoc.ThuocId -> dbo.Thuoc(ThuocId)
--   FK #2: ChiTietHoaDon.ThuocId   -> dbo.Thuoc(ThuocId)
--   FK #3: ChiTietHoaDon.LoThuocId -> dbo.LoThuoc(LoThuocId)
-- ==============================================================================

-- Ràng buộc bổ sung cho bảng dùng chung dbo.NguoiDung (TV2 chủ sở hữu xác thực/RBAC)
ALTER TABLE dbo.NguoiDung
    ADD CONSTRAINT CK_NguoiDung_MatKhauHash CHECK (LEN(LTRIM(RTRIM(MatKhauHash))) > 0);
GO

-- 9. Khách hàng (Hỗ trợ BR07 dị ứng hoạt chất & BR10 tích điểm tự động thăng hạng)
CREATE TABLE dbo.KhachHang
(
    KhachHangId    INT IDENTITY(1,1) NOT NULL,
    MaKhachHang    NVARCHAR(20)      NOT NULL,
    HoTen          NVARCHAR(120)     NOT NULL,
    SoDienThoai    NVARCHAR(20)      NULL,
    Email          NVARCHAR(120)     NULL,
    DiaChi         NVARCHAR(255)     NULL,
    NgaySinh       DATE              NULL,
    TienSuDiUng    NVARCHAR(400)     NULL, -- Danh sách hoạt chất dị ứng (VD: N'Penicillin, Aspirin')
    DiemTichLuy    INT               NOT NULL CONSTRAINT DF_KhachHang_DiemTichLuy DEFAULT (0),
    HangThanhVien  TINYINT           NOT NULL CONSTRAINT DF_KhachHang_HangThanhVien DEFAULT (1), -- 1=Standard, 2=Silver, 3=Gold, 4=VIP
    IsActive       BIT               NOT NULL CONSTRAINT DF_KhachHang_IsActive DEFAULT (1),
    CreatedAt      DATETIME2(0)      NOT NULL CONSTRAINT DF_KhachHang_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt      DATETIME2(0)      NULL,

    CONSTRAINT PK_KhachHang PRIMARY KEY CLUSTERED (KhachHangId),
    CONSTRAINT UQ_KhachHang_MaKhachHang UNIQUE (MaKhachHang),
    CONSTRAINT CK_KhachHang_DiemTichLuy CHECK (DiemTichLuy >= 0),
    CONSTRAINT CK_KhachHang_HangThanhVien CHECK (HangThanhVien IN (1, 2, 3, 4)),
    CONSTRAINT CK_KhachHang_Hang_Diem CHECK (
        (DiemTichLuy < 100 AND HangThanhVien = 1) OR
        (DiemTichLuy >= 100 AND DiemTichLuy < 500 AND HangThanhVien = 2) OR
        (DiemTichLuy >= 500 AND DiemTichLuy < 1000 AND HangThanhVien = 3) OR
        (DiemTichLuy >= 1000 AND HangThanhVien = 4)
    )
);
GO

-- 10. Đơn thuốc bác sĩ (Rx — Hỗ trợ BR06 hiệu lực 5 ngày kể từ NgayKeDon)
CREATE TABLE dbo.DonThuoc
(
    DonThuocId     INT IDENTITY(1,1) NOT NULL,
    MaDonThuoc     NVARCHAR(30)      NOT NULL,
    KhachHangId    INT               NOT NULL,
    NguoiLapId     INT               NOT NULL,
    BacSiKeDon     NVARCHAR(120)     NOT NULL,
    CoSoYTe        NVARCHAR(200)     NOT NULL,
    ChanDoan       NVARCHAR(300)     NOT NULL,
    NgayKeDon      DATE              NOT NULL,
    NgayHetHanDon  DATE              NOT NULL,
    NgayLap        DATETIME2(0)      NOT NULL CONSTRAINT DF_DonThuoc_NgayLap DEFAULT (SYSDATETIME()),
    TrangThai      TINYINT           NOT NULL CONSTRAINT DF_DonThuoc_TrangThai DEFAULT (1), -- 1=Pending, 2=Fulfilled, 3=Expired, 4=Cancelled
    GhiChu         NVARCHAR(400)     NULL,
    CreatedAt      DATETIME2(0)      NOT NULL CONSTRAINT DF_DonThuoc_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt      DATETIME2(0)      NULL,

    CONSTRAINT PK_DonThuoc PRIMARY KEY CLUSTERED (DonThuocId),
    CONSTRAINT UQ_DonThuoc_MaDonThuoc UNIQUE (MaDonThuoc),
    CONSTRAINT FK_DonThuoc_KhachHang FOREIGN KEY (KhachHangId)
        REFERENCES dbo.KhachHang(KhachHangId) ON DELETE NO ACTION,
    CONSTRAINT FK_DonThuoc_NguoiDung FOREIGN KEY (NguoiLapId)
        REFERENCES dbo.NguoiDung(NguoiDungId) ON DELETE NO ACTION,
    CONSTRAINT CK_DonThuoc_TrangThai CHECK (TrangThai IN (1, 2, 3, 4)),
    CONSTRAINT CK_DonThuoc_HanDon CHECK (NgayHetHanDon >= NgayKeDon)
);
GO

-- 11. Chi tiết đơn thuốc (Bảng n-n #3: DonThuoc <-> Thuoc; FK #1 nối TV2 -> TV1)
CREATE TABLE dbo.ChiTietDonThuoc
(
    ChiTietDonThuocId  INT IDENTITY(1,1) NOT NULL,
    DonThuocId         INT               NOT NULL,
    ThuocId            INT               NOT NULL,
    SoLuongKe          INT               NOT NULL,
    LieuDung           NVARCHAR(200)     NOT NULL,
    GhiChuCachDung     NVARCHAR(300)     NULL,

    CONSTRAINT PK_ChiTietDonThuoc PRIMARY KEY CLUSTERED (ChiTietDonThuocId),
    CONSTRAINT FK_CTDT_DonThuoc FOREIGN KEY (DonThuocId)
        REFERENCES dbo.DonThuoc(DonThuocId) ON DELETE NO ACTION,
    CONSTRAINT FK_CTDT_Thuoc FOREIGN KEY (ThuocId)
        REFERENCES dbo.Thuoc(ThuocId) ON DELETE NO ACTION,
    CONSTRAINT CK_CTDT_SoLuongKe CHECK (SoLuongKe > 0),
    CONSTRAINT UQ_CTDT_DonThuoc_Thuoc UNIQUE (DonThuocId, ThuocId)
);
GO

-- 12. Hóa đơn bán thuốc (Hỗ trợ BR08 bất biến tài chính & BR09 State Guard hủy đơn)
CREATE TABLE dbo.HoaDon
(
    HoaDonId             INT IDENTITY(1,1) NOT NULL,
    MaHoaDon             NVARCHAR(30)      NOT NULL,
    NgayLap              DATETIME2(0)      NOT NULL CONSTRAINT DF_HoaDon_NgayLap DEFAULT (SYSDATETIME()),
    KhachHangId          INT               NULL, -- NULL với khách vãng lai mua OTC không tích điểm
    DonThuocId           INT               NULL, -- Bắt buộc có khi hóa đơn chứa thuốc Rx (BR06)
    NguoiLapId           INT               NOT NULL,
    PhuongThucThanhToan  TINYINT           NOT NULL CONSTRAINT DF_HoaDon_PhuongThucTT DEFAULT (1), -- 1=Cash, 2=BankTransfer, 3=Card
    MaChienLuocGiamGia   NVARCHAR(40)      NOT NULL CONSTRAINT DF_HoaDon_MaGiamGia DEFAULT (N'NONE'),
    TamTinh              DECIMAL(18,2)     NOT NULL CONSTRAINT DF_HoaDon_TamTinh DEFAULT (0),
    TienGiamGia          DECIMAL(18,2)     NOT NULL CONSTRAINT DF_HoaDon_TienGiamGia DEFAULT (0),
    TongThanhToan        DECIMAL(18,2)     NOT NULL CONSTRAINT DF_HoaDon_TongThanhToan DEFAULT (0),
    DiemTichLuyCong      INT               NOT NULL CONSTRAINT DF_HoaDon_DiemCong DEFAULT (0),
    TrangThai            TINYINT           NOT NULL CONSTRAINT DF_HoaDon_TrangThai DEFAULT (1), -- 1=Draft, 2=Completed, 3=Cancelled
    LyDoHuy              NVARCHAR(300)     NULL,
    NguoiHuyId           INT               NULL,
    NgayHuy              DATETIME2(0)      NULL,
    GhiChu               NVARCHAR(400)     NULL,
    CreatedAt            DATETIME2(0)      NOT NULL CONSTRAINT DF_HoaDon_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt            DATETIME2(0)      NULL,

    CONSTRAINT PK_HoaDon PRIMARY KEY CLUSTERED (HoaDonId),
    CONSTRAINT UQ_HoaDon_MaHoaDon UNIQUE (MaHoaDon),
    CONSTRAINT FK_HoaDon_KhachHang FOREIGN KEY (KhachHangId)
        REFERENCES dbo.KhachHang(KhachHangId) ON DELETE NO ACTION,
    CONSTRAINT FK_HoaDon_DonThuoc FOREIGN KEY (DonThuocId)
        REFERENCES dbo.DonThuoc(DonThuocId) ON DELETE NO ACTION,
    CONSTRAINT FK_HoaDon_NguoiLap FOREIGN KEY (NguoiLapId)
        REFERENCES dbo.NguoiDung(NguoiDungId) ON DELETE NO ACTION,
    CONSTRAINT FK_HoaDon_NguoiHuy FOREIGN KEY (NguoiHuyId)
        REFERENCES dbo.NguoiDung(NguoiDungId) ON DELETE NO ACTION,
    CONSTRAINT CK_HoaDon_PhuongThucTT CHECK (PhuongThucThanhToan IN (1, 2, 3)),
    CONSTRAINT CK_HoaDon_TrangThai CHECK (TrangThai IN (1, 2, 3)),
    CONSTRAINT CK_HoaDon_TamTinh CHECK (TamTinh >= 0),
    CONSTRAINT CK_HoaDon_TienGiamGia CHECK (TienGiamGia >= 0 AND TienGiamGia <= TamTinh),
    CONSTRAINT CK_HoaDon_TongThanhToan CHECK (TongThanhToan >= 0 AND TongThanhToan = TamTinh - TienGiamGia),
    CONSTRAINT CK_HoaDon_DiemTichLuyCong CHECK (DiemTichLuyCong >= 0),
    CONSTRAINT CK_HoaDon_NgayHuy CHECK (NgayHuy IS NULL OR NgayHuy >= NgayLap)
);
GO

-- 13. Chi tiết hóa đơn (Bảng n-n #4: HoaDon <-> Thuoc/LoThuoc; FK #2 & FK #3 nối TV2 -> TV1)
--     Lưu snapshot DonGiaBanLichSu & DonGiaVonLichSu theo từng lô FEFO để tính chuẩn COGS/BC05 (BR08)
CREATE TABLE dbo.ChiTietHoaDon
(
    ChiTietHoaDonId   INT IDENTITY(1,1) NOT NULL,
    HoaDonId          INT               NOT NULL,
    ThuocId           INT               NOT NULL,
    LoThuocId         INT               NOT NULL,
    SoLuong           INT               NOT NULL,
    DonGiaBanLichSu   DECIMAL(18,2)     NOT NULL,
    DonGiaVonLichSu   DECIMAL(18,2)     NOT NULL,

    CONSTRAINT PK_ChiTietHoaDon PRIMARY KEY CLUSTERED (ChiTietHoaDonId),
    CONSTRAINT FK_CTHD_HoaDon FOREIGN KEY (HoaDonId)
        REFERENCES dbo.HoaDon(HoaDonId) ON DELETE NO ACTION,
    CONSTRAINT FK_CTHD_Thuoc FOREIGN KEY (ThuocId)
        REFERENCES dbo.Thuoc(ThuocId) ON DELETE NO ACTION,
    CONSTRAINT FK_CTHD_LoThuoc FOREIGN KEY (LoThuocId)
        REFERENCES dbo.LoThuoc(LoThuocId) ON DELETE NO ACTION,
    CONSTRAINT CK_CTHD_SoLuong CHECK (SoLuong > 0),
    CONSTRAINT CK_CTHD_DonGiaBanLichSu CHECK (DonGiaBanLichSu > 0),
    CONSTRAINT CK_CTHD_DonGiaVonLichSu CHECK (DonGiaVonLichSu >= 0),
    CONSTRAINT UQ_CTHD_HoaDon_LoThuoc UNIQUE (HoaDonId, LoThuocId)
);
GO

-- ==============================================================================
-- [INDEXES TV2] TỐI ƯU TRUY VẤN POS, ĐƠN RX, KHÁCH HÀNG & BÁO CÁO BC03/BC04/BC05
-- ==============================================================================
CREATE NONCLUSTERED INDEX IX_NguoiDung_VaiTro_IsActive
    ON dbo.NguoiDung (VaiTro, IsActive)
    INCLUDE (MaNguoiDung, TenDangNhap, HoTen);
GO

CREATE NONCLUSTERED INDEX IX_KhachHang_SoDienThoai
    ON dbo.KhachHang (SoDienThoai)
    INCLUDE (MaKhachHang, HoTen, HangThanhVien, DiemTichLuy, TienSuDiUng);
GO

CREATE NONCLUSTERED INDEX IX_KhachHang_HangThanhVien_IsActive
    ON dbo.KhachHang (HangThanhVien, IsActive)
    INCLUDE (MaKhachHang, HoTen, DiemTichLuy);
GO

CREATE NONCLUSTERED INDEX IX_DonThuoc_NgayKeDon_TrangThai
    ON dbo.DonThuoc (NgayKeDon, TrangThai)
    INCLUDE (KhachHangId, NgayHetHanDon, BacSiKeDon);
GO

CREATE NONCLUSTERED INDEX IX_DonThuoc_KhachHangId_TrangThai
    ON dbo.DonThuoc (KhachHangId, TrangThai)
    INCLUDE (MaDonThuoc, NgayKeDon, NgayHetHanDon);
GO

CREATE NONCLUSTERED INDEX IX_CTDT_DonThuocId
    ON dbo.ChiTietDonThuoc (DonThuocId);
GO

CREATE NONCLUSTERED INDEX IX_CTDT_ThuocId
    ON dbo.ChiTietDonThuoc (ThuocId);
GO

CREATE NONCLUSTERED INDEX IX_HoaDon_NgayLap_TrangThai
    ON dbo.HoaDon (NgayLap, TrangThai)
    INCLUDE (NguoiLapId, KhachHangId, DonThuocId, TamTinh, TienGiamGia, TongThanhToan);
GO

CREATE NONCLUSTERED INDEX IX_HoaDon_KhachHangId
    ON dbo.HoaDon (KhachHangId);
GO

CREATE NONCLUSTERED INDEX IX_HoaDon_DonThuocId
    ON dbo.HoaDon (DonThuocId);
GO

CREATE NONCLUSTERED INDEX IX_HoaDon_NguoiLapId
    ON dbo.HoaDon (NguoiLapId);
GO

CREATE NONCLUSTERED INDEX IX_CTHD_HoaDonId
    ON dbo.ChiTietHoaDon (HoaDonId)
    INCLUDE (ThuocId, LoThuocId, SoLuong, DonGiaBanLichSu, DonGiaVonLichSu);
GO

CREATE NONCLUSTERED INDEX IX_CTHD_ThuocId
    ON dbo.ChiTietHoaDon (ThuocId);
GO

CREATE NONCLUSTERED INDEX IX_CTHD_LoThuocId
    ON dbo.ChiTietHoaDon (LoThuocId);
GO

-- ==============================================================================
-- [PHẦN TV2 BỔ SUNG — BẢNG THỨ 16] DANH MỤC KHUYẾN MÃI (BFD 2.4, BR14)
-- ==============================================================================
CREATE TABLE dbo.KhuyenMai
(
    KhuyenMaiId     INT IDENTITY(1,1) NOT NULL,
    MaKhuyenMai     NVARCHAR(30)      NOT NULL,
    TenChuongTrinh  NVARCHAR(150)     NOT NULL,
    LoaiGiamGia     TINYINT           NOT NULL, -- 1 = Percentage (%), 2 = FixedAmount (VNĐ)
    GiaTriGiam      DECIMAL(18,2)     NOT NULL,
    GiamToiDa       DECIMAL(18,2)     NULL,
    DonToiThieu     DECIMAL(18,2)     NOT NULL CONSTRAINT DF_KhuyenMai_DonToiThieu DEFAULT (0),
    NgayBatDau      DATE              NOT NULL,
    NgayKetThuc     DATE              NOT NULL,
    IsActive        BIT               NOT NULL CONSTRAINT DF_KhuyenMai_IsActive DEFAULT (1),
    MoTa            NVARCHAR(400)     NULL,
    CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_KhuyenMai_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt       DATETIME2(0)      NULL,

    CONSTRAINT PK_KhuyenMai PRIMARY KEY CLUSTERED (KhuyenMaiId),
    CONSTRAINT UQ_KhuyenMai_MaKhuyenMai UNIQUE (MaKhuyenMai),
    CONSTRAINT CK_KhuyenMai_LoaiGiamGia CHECK (LoaiGiamGia IN (1, 2)),
    CONSTRAINT CK_KhuyenMai_GiaTriGiam CHECK (GiaTriGiam > 0),
    CONSTRAINT CK_KhuyenMai_PhanTram CHECK (LoaiGiamGia <> 1 OR (GiaTriGiam > 0 AND GiaTriGiam <= 100)),
    CONSTRAINT CK_KhuyenMai_GiamToiDa CHECK (GiamToiDa IS NULL OR GiamToiDa > 0),
    CONSTRAINT CK_KhuyenMai_DonToiThieu CHECK (DonToiThieu >= 0),
    CONSTRAINT CK_KhuyenMai_NgayHieuLuc CHECK (NgayKetThuc >= NgayBatDau)
);
GO

CREATE NONCLUSTERED INDEX IX_KhuyenMai_Active_Dates
    ON dbo.KhuyenMai (IsActive, NgayBatDau, NgayKetThuc)
    INCLUDE (MaKhuyenMai, TenChuongTrinh, LoaiGiamGia, GiaTriGiam, GiamToiDa, DonToiThieu);
GO

-- ==============================================================================
-- [PHẦN TV2 BỔ SUNG — BẢNG THỨ 17 & 18] QUẢN LÝ ĐỔI TRẢ THUỐC (BFD 4.3, BR15)
-- ChiTietDoiTra là bảng n-n #5, tạo FK nối #4 (-> Thuoc) & #5 (-> LoThuoc) TV2 -> TV1
-- ==============================================================================
CREATE TABLE dbo.PhieuDoiTra
(
    PhieuDoiTraId   INT IDENTITY(1,1) NOT NULL,
    MaPhieuDoiTra   NVARCHAR(30)      NOT NULL,
    HoaDonGocId     INT               NOT NULL,
    KhachHangId     INT               NULL,
    NguoiLapId      INT               NOT NULL,
    NgayLap         DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuDoiTra_NgayLap DEFAULT (SYSDATETIME()),
    LoaiGiaoDich    TINYINT           NOT NULL, -- 1 = TraHang, 2 = DoiHang
    LyDo            NVARCHAR(300)     NOT NULL,
    TongTienHoan    DECIMAL(18,2)     NOT NULL CONSTRAINT DF_PhieuDoiTra_TongTienHoan DEFAULT (0),
    TrangThai       TINYINT           NOT NULL CONSTRAINT DF_PhieuDoiTra_TrangThai DEFAULT (1), -- 1=Draft, 2=Completed, 3=Cancelled
    GhiChu          NVARCHAR(400)     NULL,
    CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuDoiTra_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt       DATETIME2(0)      NULL,

    CONSTRAINT PK_PhieuDoiTra PRIMARY KEY CLUSTERED (PhieuDoiTraId),
    CONSTRAINT UQ_PhieuDoiTra_MaPhieuDoiTra UNIQUE (MaPhieuDoiTra),
    CONSTRAINT FK_PhieuDoiTra_HoaDon FOREIGN KEY (HoaDonGocId)
        REFERENCES dbo.HoaDon(HoaDonId) ON DELETE NO ACTION,
    CONSTRAINT FK_PhieuDoiTra_KhachHang FOREIGN KEY (KhachHangId)
        REFERENCES dbo.KhachHang(KhachHangId) ON DELETE NO ACTION,
    CONSTRAINT FK_PhieuDoiTra_NguoiDung FOREIGN KEY (NguoiLapId)
        REFERENCES dbo.NguoiDung(NguoiDungId) ON DELETE NO ACTION,
    CONSTRAINT CK_PhieuDoiTra_LoaiGiaoDich CHECK (LoaiGiaoDich IN (1, 2)),
    CONSTRAINT CK_PhieuDoiTra_TongTienHoan CHECK (TongTienHoan >= 0),
    CONSTRAINT CK_PhieuDoiTra_TrangThai CHECK (TrangThai IN (1, 2, 3))
);
GO

CREATE TABLE dbo.ChiTietDoiTra
(
    ChiTietDoiTraId   INT IDENTITY(1,1) NOT NULL,
    PhieuDoiTraId     INT               NOT NULL,
    ThuocId           INT               NOT NULL,
    LoThuocId         INT               NOT NULL,
    SoLuongTra        INT               NOT NULL,
    DonGiaHoanLichSu  DECIMAL(18,2)     NOT NULL,
    CoHoanKho         BIT               NOT NULL CONSTRAINT DF_ChiTietDoiTra_CoHoanKho DEFAULT (1),

    CONSTRAINT PK_ChiTietDoiTra PRIMARY KEY CLUSTERED (ChiTietDoiTraId),
    CONSTRAINT FK_CTDTRA_PhieuDoiTra FOREIGN KEY (PhieuDoiTraId)
        REFERENCES dbo.PhieuDoiTra(PhieuDoiTraId) ON DELETE NO ACTION,
    CONSTRAINT FK_CTDTRA_Thuoc FOREIGN KEY (ThuocId)
        REFERENCES dbo.Thuoc(ThuocId) ON DELETE NO ACTION,
    CONSTRAINT FK_CTDTRA_LoThuoc FOREIGN KEY (LoThuocId)
        REFERENCES dbo.LoThuoc(LoThuocId) ON DELETE NO ACTION,
    CONSTRAINT CK_CTDTRA_SoLuongTra CHECK (SoLuongTra > 0),
    CONSTRAINT CK_CTDTRA_DonGiaHoan CHECK (DonGiaHoanLichSu > 0),
    CONSTRAINT UQ_CTDTRA_PhieuDoiTra_LoThuoc UNIQUE (PhieuDoiTraId, LoThuocId)
);
GO

CREATE NONCLUSTERED INDEX IX_PhieuDoiTra_HoaDonGocId_TrangThai
    ON dbo.PhieuDoiTra (HoaDonGocId, TrangThai)
    INCLUDE (MaPhieuDoiTra, NgayLap, LoaiGiaoDich, TongTienHoan);
GO

CREATE NONCLUSTERED INDEX IX_PhieuDoiTra_NgayLap_TrangThai
    ON dbo.PhieuDoiTra (NgayLap, TrangThai)
    INCLUDE (HoaDonGocId, KhachHangId, LoaiGiaoDich, TongTienHoan);
GO

CREATE NONCLUSTERED INDEX IX_CTDTRA_PhieuDoiTraId
    ON dbo.ChiTietDoiTra (PhieuDoiTraId)
    INCLUDE (ThuocId, LoThuocId, SoLuongTra, DonGiaHoanLichSu, CoHoanKho);
GO

CREATE NONCLUSTERED INDEX IX_CTDTRA_ThuocId
    ON dbo.ChiTietDoiTra (ThuocId);
GO

CREATE NONCLUSTERED INDEX IX_CTDTRA_LoThuocId
    ON dbo.ChiTietDoiTra (LoThuocId);
GO
