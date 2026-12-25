-- ==============================================================================
-- BTL MI4090 — PHARMACY MANAGEMENT SYSTEM (GPP)
-- File: 01_TaoLuocDo_3NF.sql
-- Description: Khởi tạo lược đồ CSDL quan hệ chuẩn 3NF (16 bảng (+ QuyDoiDonViThuoc = 17 bảng),
--              27 FK, 4 bảng trung gian n-n, 5 FK liên phân hệ TV1 -> TV2, CHECK/UQ & Indexes).
--              Ánh xạ 1-1 với các thực thể miền C#.
--              Tất cả FK dùng ON DELETE NO ACTION để bảo toàn lịch sử kiểm toán.
-- ==============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- ==============================================================================
-- [DÙNG CHUNG] BẢNG NGƯỜI DÙNG & PHÂN QUYỀN (TV1 <-> TV2)
-- ==============================================================================
CREATE TABLE dbo.NguoiDung
(
    IdNguoiDung      INT IDENTITY(1,1) NOT NULL,
    MaNguoiDung      NVARCHAR(20)      NOT NULL,
    TenDangNhap      NVARCHAR(50)      NOT NULL,
    MatKhauBam       NVARCHAR(256)     NOT NULL,
    HoTen            NVARCHAR(120)     NOT NULL,
    SoDienThoai      NVARCHAR(20)      NULL,
    Email            NVARCHAR(120)     NULL,
    DiaChi           NVARCHAR(255)     NULL,
    BangCap          NVARCHAR(120)     NULL,
    SoBangCap        NVARCHAR(60)      NULL,
    NoiCapBangCap    NVARCHAR(150)     NULL,
    NgayCapBangCap   DATE              NULL,
    DuongDanAnhBangCap NVARCHAR(300)   NULL,
    VaiTro           TINYINT           NOT NULL, -- 1 = QuanTriVien, 2 = ThuKho, 3 = DuocSi
    DangHoatDong     BIT               NOT NULL CONSTRAINT DF_NguoiDung_DangHoatDong DEFAULT (1),
    NgayTao          DATETIME2(0)      NOT NULL CONSTRAINT DF_NguoiDung_NgayTao DEFAULT (SYSDATETIME()),
    NgayCapNhat      DATETIME2(0)      NULL,

    CONSTRAINT PK_NguoiDung PRIMARY KEY CLUSTERED (IdNguoiDung),
    CONSTRAINT UQ_NguoiDung_MaNguoiDung UNIQUE (MaNguoiDung),
    CONSTRAINT UQ_NguoiDung_TenDangNhap UNIQUE (TenDangNhap),
    CONSTRAINT CK_NguoiDung_VaiTro CHECK (VaiTro IN (1, 2, 3))
);
GO

-- ==============================================================================
-- [TV2 — 8 BẢNG 3NF] KHO, LÔ FEFO, NHẬP HÀNG, XUẤT HỦY & CÔNG NỢ
-- ==============================================================================

-- 1. NhaCungCap
CREATE TABLE dbo.NhaCungCap
(
    IdNhaCungCap     INT IDENTITY(1,1) NOT NULL,
    MaNhaCungCap     NVARCHAR(20)      NOT NULL,
    TenNhaCungCap    NVARCHAR(150)     NOT NULL,
    MaSoThue         NVARCHAR(30)      NULL,
    NguoiLienHe      NVARCHAR(120)     NULL,
    SoDienThoai      NVARCHAR(20)      NULL,
    Email            NVARCHAR(120)     NULL,
    DiaChi           NVARCHAR(255)     NULL,
    HanThanhToanNgay INT               NOT NULL CONSTRAINT DF_NhaCungCap_HanThanhToanNgay DEFAULT (30),
    CongNoHienTai    DECIMAL(18,2)     NOT NULL CONSTRAINT DF_NhaCungCap_CongNoHienTai DEFAULT (0),
    DangHoatDong     BIT               NOT NULL CONSTRAINT DF_NhaCungCap_DangHoatDong DEFAULT (1),
    NgayTao          DATETIME2(0)      NOT NULL CONSTRAINT DF_NhaCungCap_NgayTao DEFAULT (SYSDATETIME()),
    NgayCapNhat      DATETIME2(0)      NULL,

    CONSTRAINT PK_NhaCungCap PRIMARY KEY CLUSTERED (IdNhaCungCap),
    CONSTRAINT UQ_NhaCungCap_MaNhaCungCap UNIQUE (MaNhaCungCap),
    CONSTRAINT CK_NhaCungCap_HanThanhToanNgay CHECK (HanThanhToanNgay >= 0),
    CONSTRAINT CK_NhaCungCap_CongNoHienTai CHECK (CongNoHienTai >= 0)
);
GO

-- 3. Thuoc (Bảng cha dùng chung; TV1 nối FK từ ChiTietHoaDon & ChiTietPhieuDoiTra)
CREATE TABLE dbo.Thuoc
(
    IdThuoc            INT IDENTITY(1,1) NOT NULL,
    MaThuoc            NVARCHAR(20)      NOT NULL,
    MaVach             NVARCHAR(50)      NULL,
    SoDangKy           NVARCHAR(50)      NULL,
    TenThuoc           NVARCHAR(150)     NOT NULL,
    HoatChat           NVARCHAR(200)     NOT NULL,
    DangBaoChe         NVARCHAR(100)     NULL,
    HamLuong           NVARCHAR(100)     NULL,
    NhaSanXuat         NVARCHAR(150)     NULL,
    DonViTinh          NVARCHAR(30)      NOT NULL,
    GiaNiemYet         DECIMAL(18,2)     NOT NULL,
    DinhMucTonToiThieu INT               NOT NULL CONSTRAINT DF_Thuoc_DinhMucTonToiThieu DEFAULT (10),
    DieuKienBaoQuan    NVARCHAR(100)     NOT NULL CONSTRAINT DF_Thuoc_DieuKienBaoQuan DEFAULT (N'Thường'),
    ViTriLuuTru        NVARCHAR(100)     NULL,
    LaThuocKeDon       BIT               NOT NULL CONSTRAINT DF_Thuoc_LaThuocKeDon DEFAULT (0),
    DuocPhepDoiTra     BIT               NOT NULL CONSTRAINT DF_Thuoc_DuocPhepDoiTra DEFAULT (1),
    DangHoatDong       BIT               NOT NULL CONSTRAINT DF_Thuoc_DangHoatDong DEFAULT (1),
    NgayTao            DATETIME2(0)      NOT NULL CONSTRAINT DF_Thuoc_NgayTao DEFAULT (SYSDATETIME()),
    NgayCapNhat        DATETIME2(0)      NULL,

    CONSTRAINT PK_Thuoc PRIMARY KEY CLUSTERED (IdThuoc),
    CONSTRAINT UQ_Thuoc_MaThuoc UNIQUE (MaThuoc),
    CONSTRAINT CK_Thuoc_GiaNiemYet CHECK (GiaNiemYet > 0),
    CONSTRAINT CK_Thuoc_DinhMucTonToiThieu CHECK (DinhMucTonToiThieu >= 0)
);
GO

CREATE UNIQUE NONCLUSTERED INDEX IX_Thuoc_MaVach_Unique
    ON dbo.Thuoc (MaVach)
    WHERE MaVach IS NOT NULL;
GO

CREATE NONCLUSTERED INDEX IX_Thuoc_SoDangKy
    ON dbo.Thuoc (SoDangKy)
    WHERE SoDangKy IS NOT NULL;
GO

CREATE NONCLUSTERED INDEX IX_Thuoc_DangHoatDong_LaThuocKeDon
    ON dbo.Thuoc (DangHoatDong, LaThuocKeDon)
    INCLUDE (MaThuoc, TenThuoc, DonViTinh, GiaNiemYet);
GO

-- 4. PhieuNhap
CREATE TABLE dbo.PhieuNhap
(
    IdPhieuNhap       INT IDENTITY(1,1) NOT NULL,
    MaPhieuNhap       NVARCHAR(30)      NOT NULL,
    NgayLap           DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuNhap_NgayLap DEFAULT (SYSDATETIME()),
    IdNhaCungCap      INT               NOT NULL,
    IdNguoiLap        INT               NOT NULL,
    TrangThai         TINYINT           NOT NULL CONSTRAINT DF_PhieuNhap_TrangThai DEFAULT (1), -- 1=Nhap, 2=HoanTat, 3=DaHuy
    SoTienChietKhau   DECIMAL(18,2)     NOT NULL CONSTRAINT DF_PhieuNhap_SoTienChietKhau DEFAULT (0),
    PhanTramVat       DECIMAL(5,2)      NOT NULL CONSTRAINT DF_PhieuNhap_PhanTramVat DEFAULT (0),
    SoTienVat         DECIMAL(18,2)     NOT NULL CONSTRAINT DF_PhieuNhap_SoTienVat DEFAULT (0),
    SoTienDaThanhToan DECIMAL(18,2)     NOT NULL CONSTRAINT DF_PhieuNhap_SoTienDaThanhToan DEFAULT (0),
    TongTienNhap      DECIMAL(18,2)     NOT NULL CONSTRAINT DF_PhieuNhap_TongTienNhap DEFAULT (0),
    GhiChu            NVARCHAR(400)     NULL,
    NgayTao           DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuNhap_NgayTao DEFAULT (SYSDATETIME()),
    NgayCapNhat       DATETIME2(0)      NULL,

    CONSTRAINT PK_PhieuNhap PRIMARY KEY CLUSTERED (IdPhieuNhap),
    CONSTRAINT UQ_PhieuNhap_MaPhieuNhap UNIQUE (MaPhieuNhap),
    CONSTRAINT FK_PhieuNhap_NhaCungCap FOREIGN KEY (IdNhaCungCap)
        REFERENCES dbo.NhaCungCap(IdNhaCungCap) ON DELETE NO ACTION,
    CONSTRAINT FK_PhieuNhap_NguoiDung_NguoiLap FOREIGN KEY (IdNguoiLap)
        REFERENCES dbo.NguoiDung(IdNguoiDung) ON DELETE NO ACTION,
    CONSTRAINT CK_PhieuNhap_TrangThai CHECK (TrangThai IN (1, 2, 3)),
    CONSTRAINT CK_PhieuNhap_SoTienChietKhau CHECK (SoTienChietKhau >= 0),
    CONSTRAINT CK_PhieuNhap_PhanTramVat CHECK (PhanTramVat >= 0 AND PhanTramVat <= 100),
    CONSTRAINT CK_PhieuNhap_SoTienVat CHECK (SoTienVat >= 0),
    CONSTRAINT CK_PhieuNhap_SoTienDaThanhToan CHECK (SoTienDaThanhToan >= 0),
    CONSTRAINT CK_PhieuNhap_TongTienNhap CHECK (TongTienNhap >= 0)
);
GO

-- 5. ChiTietPhieuNhap (Bảng trung gian n-n #1: PhieuNhap <-> Thuoc)
CREATE TABLE dbo.ChiTietPhieuNhap
(
    IdChiTietPhieuNhap INT IDENTITY(1,1) NOT NULL,
    IdPhieuNhap        INT               NOT NULL,
    IdThuoc            INT               NOT NULL,
    SoLo               NVARCHAR(50)      NOT NULL,
    NgaySanXuat        DATE              NOT NULL,
    HanSuDung          DATE              NOT NULL,
    SoLuong            INT               NOT NULL,
    DonGiaNhap         DECIMAL(18,2)     NOT NULL,

    CONSTRAINT PK_ChiTietPhieuNhap PRIMARY KEY CLUSTERED (IdChiTietPhieuNhap),
    CONSTRAINT FK_ChiTietPhieuNhap_PhieuNhap FOREIGN KEY (IdPhieuNhap)
        REFERENCES dbo.PhieuNhap(IdPhieuNhap) ON DELETE NO ACTION,
    CONSTRAINT FK_ChiTietPhieuNhap_Thuoc FOREIGN KEY (IdThuoc)
        REFERENCES dbo.Thuoc(IdThuoc) ON DELETE NO ACTION,
    CONSTRAINT CK_ChiTietPhieuNhap_SoLuong CHECK (SoLuong > 0),
    CONSTRAINT CK_ChiTietPhieuNhap_DonGiaNhap CHECK (DonGiaNhap > 0),
    CONSTRAINT CK_ChiTietPhieuNhap_HanSuDungSauNgaySX CHECK (HanSuDung > NgaySanXuat),
    CONSTRAINT UQ_ChiTietPhieuNhap_PhieuNhap_Thuoc_SoLo UNIQUE (IdPhieuNhap, IdThuoc, SoLo)
);
GO

-- 6. LoThuoc (Bảng cha dùng chung cho FEFO; TV1 nối FK từ ChiTietHoaDon & ChiTietPhieuDoiTra)
CREATE TABLE dbo.LoThuoc
(
    IdLoThuoc         INT IDENTITY(1,1) NOT NULL,
    IdThuoc           INT               NOT NULL,
    IdPhieuNhap       INT               NOT NULL,
    SoLo              NVARCHAR(50)      NOT NULL,
    NgaySanXuat       DATE              NOT NULL,
    HanSuDung         DATE              NOT NULL,
    SoLuongNhapBanDau INT               NOT NULL,
    SoLuongTon        INT               NOT NULL,
    GiaVonLichSu      DECIMAL(18,2)     NOT NULL,
    TrangThai         TINYINT           NOT NULL CONSTRAINT DF_LoThuoc_TrangThai DEFAULT (1), -- 1=DangBan, 2=HetTon, 3=HetHan, 4=DaHuy
    NgayTao           DATETIME2(0)      NOT NULL CONSTRAINT DF_LoThuoc_NgayTao DEFAULT (SYSDATETIME()),
    NgayCapNhat       DATETIME2(0)      NULL,

    CONSTRAINT PK_LoThuoc PRIMARY KEY CLUSTERED (IdLoThuoc),
    CONSTRAINT FK_LoThuoc_Thuoc FOREIGN KEY (IdThuoc)
        REFERENCES dbo.Thuoc(IdThuoc) ON DELETE NO ACTION,
    CONSTRAINT FK_LoThuoc_PhieuNhap FOREIGN KEY (IdPhieuNhap)
        REFERENCES dbo.PhieuNhap(IdPhieuNhap) ON DELETE NO ACTION,
    CONSTRAINT CK_LoThuoc_SoLuongNhapBanDau CHECK (SoLuongNhapBanDau > 0),
    CONSTRAINT CK_LoThuoc_SoLuongTon CHECK (SoLuongTon >= 0),
    CONSTRAINT CK_LoThuoc_TonKhongVuotNhap CHECK (SoLuongTon <= SoLuongNhapBanDau),
    CONSTRAINT CK_LoThuoc_GiaVonLichSu CHECK (GiaVonLichSu > 0),
    CONSTRAINT CK_LoThuoc_HanSuDungSauNgaySX CHECK (HanSuDung > NgaySanXuat),
    CONSTRAINT CK_LoThuoc_TrangThai CHECK (TrangThai IN (1, 2, 3, 4)),
    CONSTRAINT UQ_LoThuoc_Thuoc_SoLo_PhieuNhap UNIQUE (IdThuoc, SoLo, IdPhieuNhap)
);
GO

-- 7. PhieuXuatHuy
CREATE TABLE dbo.PhieuXuatHuy
(
    IdPhieuXuatHuy     INT IDENTITY(1,1) NOT NULL,
    MaPhieuXuatHuy     NVARCHAR(30)      NOT NULL,
    NgayLap            DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuXuatHuy_NgayLap DEFAULT (SYSDATETIME()),
    IdNguoiLap         INT               NOT NULL,
    IdNguoiDuyet       INT               NULL,
    ThoiDiemDuyet      DATETIME2(0)      NULL,
    LoaiXuatHuy        TINYINT           NOT NULL CONSTRAINT DF_PhieuXuatHuy_LoaiXuatHuy DEFAULT (1), -- 1=HetHanHoacHuHong, 2=ThuHoiBoYTe, 3=SuDungNoiBo
    LyDoXuatHuy        NVARCHAR(300)     NOT NULL,
    TrangThai          TINYINT           NOT NULL CONSTRAINT DF_PhieuXuatHuy_TrangThai DEFAULT (1), -- 1=Nhap, 2=HoanTat, 3=DaHuy
    TongGiaTriThietHai DECIMAL(18,2)     NOT NULL CONSTRAINT DF_PhieuXuatHuy_TongGiaTriThietHai DEFAULT (0),
    GhiChu             NVARCHAR(400)     NULL,
    NgayTao            DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuXuatHuy_NgayTao DEFAULT (SYSDATETIME()),
    NgayCapNhat        DATETIME2(0)      NULL,

    CONSTRAINT PK_PhieuXuatHuy PRIMARY KEY CLUSTERED (IdPhieuXuatHuy),
    CONSTRAINT UQ_PhieuXuatHuy_MaPhieuXuatHuy UNIQUE (MaPhieuXuatHuy),
    CONSTRAINT FK_PhieuXuatHuy_NguoiDung_NguoiLap FOREIGN KEY (IdNguoiLap)
        REFERENCES dbo.NguoiDung(IdNguoiDung) ON DELETE NO ACTION,
    CONSTRAINT FK_PhieuXuatHuy_NguoiDung_NguoiDuyet FOREIGN KEY (IdNguoiDuyet)
        REFERENCES dbo.NguoiDung(IdNguoiDung) ON DELETE NO ACTION,
    CONSTRAINT CK_PhieuXuatHuy_LoaiXuatHuy CHECK (LoaiXuatHuy IN (1, 2, 3)),
    CONSTRAINT CK_PhieuXuatHuy_TrangThai CHECK (TrangThai IN (1, 2, 3)),
    CONSTRAINT CK_PhieuXuatHuy_TongGiaTriThietHai CHECK (TongGiaTriThietHai >= 0)
);
GO

-- 8. ChiTietPhieuXuatHuy (Bảng trung gian n-n #2: PhieuXuatHuy <-> LoThuoc)
CREATE TABLE dbo.ChiTietPhieuXuatHuy
(
    IdChiTietPhieuXuatHuy INT IDENTITY(1,1) NOT NULL,
    IdPhieuXuatHuy        INT               NOT NULL,
    IdLoThuoc             INT               NOT NULL,
    SoLuongXuatHuy        INT               NOT NULL,
    GiaVonLichSu          DECIMAL(18,2)     NOT NULL,

    CONSTRAINT PK_ChiTietPhieuXuatHuy PRIMARY KEY CLUSTERED (IdChiTietPhieuXuatHuy),
    CONSTRAINT FK_ChiTietPhieuXuatHuy_PhieuXuatHuy FOREIGN KEY (IdPhieuXuatHuy)
        REFERENCES dbo.PhieuXuatHuy(IdPhieuXuatHuy) ON DELETE NO ACTION,
    CONSTRAINT FK_ChiTietPhieuXuatHuy_LoThuoc FOREIGN KEY (IdLoThuoc)
        REFERENCES dbo.LoThuoc(IdLoThuoc) ON DELETE NO ACTION,
    CONSTRAINT CK_ChiTietPhieuXuatHuy_SoLuongXuatHuy CHECK (SoLuongXuatHuy > 0),
    CONSTRAINT CK_ChiTietPhieuXuatHuy_GiaVonLichSu CHECK (GiaVonLichSu > 0),
    CONSTRAINT UQ_ChiTietPhieuXuatHuy_Phieu_Lo UNIQUE (IdPhieuXuatHuy, IdLoThuoc)
);
GO

-- 9. PhieuThanhToanCongNo (BFD 3.4 — BR13)
CREATE TABLE dbo.PhieuThanhToanCongNo
(
    IdPhieuThanhToanCongNo INT IDENTITY(1,1) NOT NULL,
    MaPhieuThanhToan       NVARCHAR(30)      NOT NULL,
    IdNhaCungCap           INT               NOT NULL,
    IdNguoiLap             INT               NOT NULL,
    NgayThanhToan          DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuThanhToanCongNo_NgayThanhToan DEFAULT (SYSDATETIME()),
    SoTienThanhToan        DECIMAL(18,2)     NOT NULL,
    PhuongThucThanhToan    TINYINT           NOT NULL CONSTRAINT DF_PhieuThanhToanCongNo_PhuongThucThanhToan DEFAULT (2), -- 1=TienMat, 2=ChuyenKhoan
    SoChungTuThamChieu     NVARCHAR(80)      NULL,
    TrangThai              TINYINT           NOT NULL CONSTRAINT DF_PhieuThanhToanCongNo_TrangThai DEFAULT (2), -- 1=Nhap, 2=HoanTat, 3=DaHuy
    LyDoHuy                NVARCHAR(300)     NULL,
    IdNguoiHuy             INT               NULL,
    ThoiDiemHuy            DATETIME2(0)      NULL,
    GhiChu                 NVARCHAR(400)     NULL,
    NgayTao                DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuThanhToanCongNo_NgayTao DEFAULT (SYSDATETIME()),
    NgayCapNhat            DATETIME2(0)      NULL,

    CONSTRAINT PK_PhieuThanhToanCongNo PRIMARY KEY CLUSTERED (IdPhieuThanhToanCongNo),
    CONSTRAINT UQ_PhieuThanhToanCongNo_MaPhieuThanhToan UNIQUE (MaPhieuThanhToan),
    CONSTRAINT FK_PhieuThanhToanCongNo_NhaCungCap FOREIGN KEY (IdNhaCungCap)
        REFERENCES dbo.NhaCungCap(IdNhaCungCap) ON DELETE NO ACTION,
    CONSTRAINT FK_PhieuThanhToanCongNo_NguoiDung_NguoiLap FOREIGN KEY (IdNguoiLap)
        REFERENCES dbo.NguoiDung(IdNguoiDung) ON DELETE NO ACTION,
    CONSTRAINT FK_PhieuThanhToanCongNo_NguoiDung_NguoiHuy FOREIGN KEY (IdNguoiHuy)
        REFERENCES dbo.NguoiDung(IdNguoiDung) ON DELETE NO ACTION,
    CONSTRAINT CK_PhieuThanhToanCongNo_SoTienThanhToan CHECK (SoTienThanhToan > 0),
    CONSTRAINT CK_PhieuThanhToanCongNo_PhuongThucThanhToan CHECK (PhuongThucThanhToan IN (1, 2)),
    CONSTRAINT CK_PhieuThanhToanCongNo_TrangThai CHECK (TrangThai IN (1, 2, 3)),
    CONSTRAINT CK_PhieuThanhToanCongNo_ThoiDiemHuy CHECK (ThoiDiemHuy IS NULL OR ThoiDiemHuy >= NgayThanhToan)
);
GO

-- ==============================================================================
-- [TV2 INDEXES] TỐI ƯU JOIN, PHÂN BỔ FEFO & BÁO CÁO KHO
-- ==============================================================================
CREATE NONCLUSTERED INDEX IX_Thuoc_TenThuoc
    ON dbo.Thuoc (TenThuoc);
GO

CREATE NONCLUSTERED INDEX IX_Thuoc_HoatChat
    ON dbo.Thuoc (HoatChat);
GO

CREATE NONCLUSTERED INDEX IX_LoThuoc_FEFO
    ON dbo.LoThuoc (IdThuoc, TrangThai, HanSuDung ASC)
    INCLUDE (SoLo, SoLuongTon, GiaVonLichSu, SoLuongNhapBanDau);
GO

CREATE NONCLUSTERED INDEX IX_LoThuoc_HanSuDung_TrangThai
    ON dbo.LoThuoc (HanSuDung, TrangThai)
    INCLUDE (IdThuoc, SoLuongTon, GiaVonLichSu);
GO

CREATE NONCLUSTERED INDEX IX_LoThuoc_IdPhieuNhap
    ON dbo.LoThuoc (IdPhieuNhap);
GO

CREATE NONCLUSTERED INDEX IX_PhieuNhap_NgayLap_TrangThai
    ON dbo.PhieuNhap (NgayLap, TrangThai)
    INCLUDE (IdNhaCungCap, TongTienNhap);
GO

CREATE NONCLUSTERED INDEX IX_PhieuNhap_IdNhaCungCap
    ON dbo.PhieuNhap (IdNhaCungCap);
GO

CREATE NONCLUSTERED INDEX IX_ChiTietPhieuNhap_IdPhieuNhap
    ON dbo.ChiTietPhieuNhap (IdPhieuNhap);
GO

CREATE NONCLUSTERED INDEX IX_ChiTietPhieuNhap_IdThuoc
    ON dbo.ChiTietPhieuNhap (IdThuoc);
GO

CREATE NONCLUSTERED INDEX IX_PhieuXuatHuy_NgayLap_TrangThai
    ON dbo.PhieuXuatHuy (NgayLap, TrangThai)
    INCLUDE (TongGiaTriThietHai);
GO

CREATE NONCLUSTERED INDEX IX_ChiTietPhieuXuatHuy_IdPhieuXuatHuy
    ON dbo.ChiTietPhieuXuatHuy (IdPhieuXuatHuy);
GO

CREATE NONCLUSTERED INDEX IX_ChiTietPhieuXuatHuy_IdLoThuoc
    ON dbo.ChiTietPhieuXuatHuy (IdLoThuoc);
GO

CREATE NONCLUSTERED INDEX IX_PhieuThanhToanCongNo_IdNhaCungCap_NgayThanhToan
    ON dbo.PhieuThanhToanCongNo (IdNhaCungCap, NgayThanhToan)
    INCLUDE (TrangThai, SoTienThanhToan);
GO

CREATE NONCLUSTERED INDEX IX_PhieuThanhToanCongNo_NgayThanhToan_TrangThai
    ON dbo.PhieuThanhToanCongNo (NgayThanhToan, TrangThai)
    INCLUDE (IdNhaCungCap, SoTienThanhToan);
GO

-- ==============================================================================
-- [TV1 — 6 BẢNG 3NF] BÁN HÀNG POS, KHÁCH HÀNG, KHUYẾN MÃI & ĐỔI TRẢ
-- Tổng cộng: 17 bảng 3NF (2 dùng chung + 9 TV2 gồm QuyDoiDonViThuoc + 6 TV1),
-- 27 FK, 4 bảng trung gian n-n, và 5 FK trực tiếp liên phân hệ (TV1 -> TV2):
--   Cross FK #1: KhuyenMai.IdThuocApDung       -> dbo.Thuoc(IdThuoc)
--   Cross FK #2: ChiTietHoaDon.IdThuoc         -> dbo.Thuoc(IdThuoc)
--   Cross FK #3: ChiTietHoaDon.IdLoThuoc       -> dbo.LoThuoc(IdLoThuoc)
--   Cross FK #4: ChiTietPhieuDoiTra.IdThuoc    -> dbo.Thuoc(IdThuoc)
--   Cross FK #5: ChiTietPhieuDoiTra.IdLoThuoc  -> dbo.LoThuoc(IdLoThuoc)
-- ==============================================================================

-- Ràng buộc bảo mật bổ sung trên bảng dùng chung dbo.NguoiDung
ALTER TABLE dbo.NguoiDung
    ADD CONSTRAINT CK_NguoiDung_MatKhauBam CHECK (LEN(LTRIM(RTRIM(MatKhauBam))) > 0);
GO

-- 10. KhachHang (Hỗ trợ BR10 nâng hạng tự động)
CREATE TABLE dbo.KhachHang
(
    IdKhachHang    INT IDENTITY(1,1) NOT NULL,
    MaKhachHang    NVARCHAR(20)      NOT NULL,
    HoTen          NVARCHAR(120)     NOT NULL,
    SoDienThoai    NVARCHAR(20)      NULL,
    NgaySinh       DATE              NULL,
    GioiTinh       TINYINT           NULL, -- 1 = Nam, 2 = Nu, 3 = Khac
    DiaChi         NVARCHAR(255)     NULL,
    SoCccd         NVARCHAR(20)      NULL,
    SoTheBhyt      NVARCHAR(30)      NULL,
    GhiChuDiUng    NVARCHAR(300)     NULL,
    DiemTichLuy    INT               NOT NULL CONSTRAINT DF_KhachHang_DiemTichLuy DEFAULT (0),
    HangKhachHang  TINYINT           NOT NULL CONSTRAINT DF_KhachHang_HangKhachHang DEFAULT (1), -- 1=CoBan, 2=Bac, 3=Vang, 4=VIP
    DangHoatDong   BIT               NOT NULL CONSTRAINT DF_KhachHang_DangHoatDong DEFAULT (1),
    NgayTao        DATETIME2(0)      NOT NULL CONSTRAINT DF_KhachHang_NgayTao DEFAULT (SYSDATETIME()),
    NgayCapNhat    DATETIME2(0)      NULL,

    CONSTRAINT PK_KhachHang PRIMARY KEY CLUSTERED (IdKhachHang),
    CONSTRAINT UQ_KhachHang_MaKhachHang UNIQUE (MaKhachHang),
    CONSTRAINT CK_KhachHang_GioiTinh CHECK (GioiTinh IS NULL OR GioiTinh IN (1, 2, 3)),
    CONSTRAINT CK_KhachHang_DiemTichLuy CHECK (DiemTichLuy >= 0),
    CONSTRAINT CK_KhachHang_HangKhachHang CHECK (HangKhachHang IN (1, 2, 3, 4)),
    CONSTRAINT CK_KhachHang_HangKhopDiem CHECK (
        (DiemTichLuy < 100 AND HangKhachHang = 1) OR
        (DiemTichLuy >= 100 AND DiemTichLuy < 500 AND HangKhachHang = 2) OR
        (DiemTichLuy >= 500 AND DiemTichLuy < 1000 AND HangKhachHang = 3) OR
        (DiemTichLuy >= 1000 AND HangKhachHang = 4)
    )
);
GO

-- 11. HoaDon (Hỗ trợ BR08 bất biến tài chính & BR09 hủy trong 24h)
CREATE TABLE dbo.HoaDon
(
    IdHoaDon           INT IDENTITY(1,1) NOT NULL,
    MaHoaDon           NVARCHAR(30)      NOT NULL,
    NgayLap            DATETIME2(0)      NOT NULL CONSTRAINT DF_HoaDon_NgayLap DEFAULT (SYSDATETIME()),
    IdKhachHang        INT               NULL, -- NULL cho khách vãng lai không tích điểm
    IdNguoiLap         INT               NOT NULL,
    PhuongThucThanhToan TINYINT          NOT NULL CONSTRAINT DF_HoaDon_PhuongThucThanhToan DEFAULT (1), -- 1=TienMat, 2=ChuyenKhoan
    MaChienLuocGiamGia NVARCHAR(40)      NOT NULL CONSTRAINT DF_HoaDon_MaChienLuocGiamGia DEFAULT (N'NONE'),
    TamTinh            DECIMAL(18,2)     NOT NULL CONSTRAINT DF_HoaDon_TamTinh DEFAULT (0),
    SoTienGiam         DECIMAL(18,2)     NOT NULL CONSTRAINT DF_HoaDon_SoTienGiam DEFAULT (0),
    TongThanhToan      DECIMAL(18,2)     NOT NULL CONSTRAINT DF_HoaDon_TongThanhToan DEFAULT (0),
    DiemTichLuyNhanDuoc INT              NOT NULL CONSTRAINT DF_HoaDon_DiemTichLuyNhanDuoc DEFAULT (0),
    TrangThai          TINYINT           NOT NULL CONSTRAINT DF_HoaDon_TrangThai DEFAULT (1), -- 1=Nhap, 2=HoanTat, 3=DaHuy
    LyDoHuy            NVARCHAR(300)     NULL,
    IdNguoiHuy         INT               NULL,
    ThoiDiemHuy        DATETIME2(0)      NULL,
    GhiChu             NVARCHAR(400)     NULL,
    NgayTao            DATETIME2(0)      NOT NULL CONSTRAINT DF_HoaDon_NgayTao DEFAULT (SYSDATETIME()),
    NgayCapNhat        DATETIME2(0)      NULL,

    CONSTRAINT PK_HoaDon PRIMARY KEY CLUSTERED (IdHoaDon),
    CONSTRAINT UQ_HoaDon_MaHoaDon UNIQUE (MaHoaDon),
    CONSTRAINT FK_HoaDon_KhachHang FOREIGN KEY (IdKhachHang)
        REFERENCES dbo.KhachHang(IdKhachHang) ON DELETE NO ACTION,
    CONSTRAINT FK_HoaDon_NguoiDung_NguoiLap FOREIGN KEY (IdNguoiLap)
        REFERENCES dbo.NguoiDung(IdNguoiDung) ON DELETE NO ACTION,
    CONSTRAINT FK_HoaDon_NguoiDung_NguoiHuy FOREIGN KEY (IdNguoiHuy)
        REFERENCES dbo.NguoiDung(IdNguoiDung) ON DELETE NO ACTION,
    CONSTRAINT CK_HoaDon_PhuongThucThanhToan CHECK (PhuongThucThanhToan IN (1, 2)),
    CONSTRAINT CK_HoaDon_TrangThai CHECK (TrangThai IN (1, 2, 3)),
    CONSTRAINT CK_HoaDon_TamTinh CHECK (TamTinh >= 0),
    CONSTRAINT CK_HoaDon_SoTienGiam CHECK (SoTienGiam >= 0 AND SoTienGiam <= TamTinh),
    CONSTRAINT CK_HoaDon_TongThanhToan CHECK (TongThanhToan >= 0 AND TongThanhToan = TamTinh - SoTienGiam),
    CONSTRAINT CK_HoaDon_DiemTichLuyNhanDuoc CHECK (DiemTichLuyNhanDuoc >= 0),
    CONSTRAINT CK_HoaDon_ThoiDiemHuy CHECK (ThoiDiemHuy IS NULL OR ThoiDiemHuy >= NgayLap)
);
GO

-- 14. ChiTietHoaDon (Bảng trung gian n-n #3: HoaDon <-> Thuoc/LoThuoc; Cross-Module FK #2 & #3 TV1 -> TV2)
--     Lưu chụp DonGiaBanLichSu & GiaVonLichSu theo từng lô FEFO để tính chính xác COGS/BC05 (BR08)
CREATE TABLE dbo.ChiTietHoaDon
(
    IdChiTietHoaDon  INT IDENTITY(1,1) NOT NULL,
    IdHoaDon         INT               NOT NULL,
    IdThuoc          INT               NOT NULL,
    IdLoThuoc        INT               NOT NULL,
    SoLuong          INT               NOT NULL,
    DonGiaBanLichSu  DECIMAL(18,2)     NOT NULL,
    GiaVonLichSu     DECIMAL(18,2)     NOT NULL,

    CONSTRAINT PK_ChiTietHoaDon PRIMARY KEY CLUSTERED (IdChiTietHoaDon),
    CONSTRAINT FK_ChiTietHoaDon_HoaDon FOREIGN KEY (IdHoaDon)
        REFERENCES dbo.HoaDon(IdHoaDon) ON DELETE NO ACTION,
    CONSTRAINT FK_ChiTietHoaDon_Thuoc FOREIGN KEY (IdThuoc)
        REFERENCES dbo.Thuoc(IdThuoc) ON DELETE NO ACTION,
    CONSTRAINT FK_ChiTietHoaDon_LoThuoc FOREIGN KEY (IdLoThuoc)
        REFERENCES dbo.LoThuoc(IdLoThuoc) ON DELETE NO ACTION,
    CONSTRAINT CK_ChiTietHoaDon_SoLuong CHECK (SoLuong > 0),
    CONSTRAINT CK_ChiTietHoaDon_DonGiaBanLichSu CHECK (DonGiaBanLichSu > 0),
    CONSTRAINT CK_ChiTietHoaDon_GiaVonLichSu CHECK (GiaVonLichSu >= 0),
    CONSTRAINT UQ_ChiTietHoaDon_HoaDon_LoThuoc UNIQUE (IdHoaDon, IdLoThuoc)
);
GO

-- ==============================================================================
-- [TV1 INDEXES] TỐI ƯU POS, KHÁCH HÀNG & BÁO CÁO BC03/BC04/BC05
-- ==============================================================================
CREATE NONCLUSTERED INDEX IX_NguoiDung_VaiTro_DangHoatDong
    ON dbo.NguoiDung (VaiTro, DangHoatDong)
    INCLUDE (MaNguoiDung, TenDangNhap, HoTen);
GO

CREATE NONCLUSTERED INDEX IX_KhachHang_SoDienThoai
    ON dbo.KhachHang (SoDienThoai)
    INCLUDE (MaKhachHang, HoTen, HangKhachHang, DiemTichLuy);
GO

CREATE NONCLUSTERED INDEX IX_KhachHang_HangKhachHang_DangHoatDong
    ON dbo.KhachHang (HangKhachHang, DangHoatDong)
    INCLUDE (MaKhachHang, HoTen, DiemTichLuy);
GO

CREATE NONCLUSTERED INDEX IX_HoaDon_NgayLap_TrangThai
    ON dbo.HoaDon (NgayLap, TrangThai)
    INCLUDE (IdNguoiLap, IdKhachHang, TamTinh, SoTienGiam, TongThanhToan);
GO

CREATE NONCLUSTERED INDEX IX_HoaDon_IdKhachHang
    ON dbo.HoaDon (IdKhachHang);
GO

CREATE NONCLUSTERED INDEX IX_HoaDon_IdNguoiLap
    ON dbo.HoaDon (IdNguoiLap);
GO

CREATE NONCLUSTERED INDEX IX_ChiTietHoaDon_IdHoaDon
    ON dbo.ChiTietHoaDon (IdHoaDon)
    INCLUDE (IdThuoc, IdLoThuoc, SoLuong, DonGiaBanLichSu, GiaVonLichSu);
GO

CREATE NONCLUSTERED INDEX IX_ChiTietHoaDon_IdThuoc
    ON dbo.ChiTietHoaDon (IdThuoc);
GO

CREATE NONCLUSTERED INDEX IX_ChiTietHoaDon_IdLoThuoc
    ON dbo.ChiTietHoaDon (IdLoThuoc);
GO

-- ==============================================================================
-- [TV1 MỞ RỘNG — BẢNG #16] DANH MỤC KHUYẾN MÃI (BFD 2.4, BR14)
-- ==============================================================================
CREATE TABLE dbo.KhuyenMai
(
    IdKhuyenMai          INT IDENTITY(1,1) NOT NULL,
    MaKhuyenMai          NVARCHAR(30)      NOT NULL,
    TenChuongTrinh       NVARCHAR(150)     NOT NULL,
    LoaiGiamGia          TINYINT           NOT NULL, -- 1 = PhanTram (%), 2 = SoTienCoDinh (VND)
    GiaTriGiam           DECIMAL(18,2)     NOT NULL,
    GiamToiDa            DECIMAL(18,2)     NULL,
    DonHangToiThieu      DECIMAL(18,2)     NOT NULL CONSTRAINT DF_KhuyenMai_DonHangToiThieu DEFAULT (0),
    PhamViApDung         TINYINT           NOT NULL CONSTRAINT DF_KhuyenMai_PhamViApDung DEFAULT (1), -- 1 = ToanHoaDon, 2 = TheoThuoc
    IdThuocApDung        INT               NULL,
    HangKhachHangToiThieu TINYINT          NULL, -- NULL = Tat ca hang, 1 = CoBan, 2 = Bac, 3 = Vang, 4 = VIP
    GioiHanLuotDung      INT               NULL,
    SoLuotDaDung         INT               NOT NULL CONSTRAINT DF_KhuyenMai_SoLuotDaDung DEFAULT (0),
    NgayBatDau           DATE              NOT NULL,
    NgayKetThuc          DATE              NOT NULL,
    DangHoatDong         BIT               NOT NULL CONSTRAINT DF_KhuyenMai_DangHoatDong DEFAULT (1),
    MoTa                 NVARCHAR(400)     NULL,
    NgayTao              DATETIME2(0)      NOT NULL CONSTRAINT DF_KhuyenMai_NgayTao DEFAULT (SYSDATETIME()),
    NgayCapNhat          DATETIME2(0)      NULL,

    CONSTRAINT PK_KhuyenMai PRIMARY KEY CLUSTERED (IdKhuyenMai),
    CONSTRAINT UQ_KhuyenMai_MaKhuyenMai UNIQUE (MaKhuyenMai),
    CONSTRAINT FK_KhuyenMai_Thuoc_IdThuocApDung FOREIGN KEY (IdThuocApDung)
        REFERENCES dbo.Thuoc(IdThuoc) ON DELETE NO ACTION,
    CONSTRAINT CK_KhuyenMai_LoaiGiamGia CHECK (LoaiGiamGia IN (1, 2)),
    CONSTRAINT CK_KhuyenMai_GiaTriGiam CHECK (GiaTriGiam > 0),
    CONSTRAINT CK_KhuyenMai_PhamViPhanTram CHECK (LoaiGiamGia <> 1 OR (GiaTriGiam > 0 AND GiaTriGiam <= 100)),
    CONSTRAINT CK_KhuyenMai_GiamToiDa CHECK (GiamToiDa IS NULL OR GiamToiDa > 0),
    CONSTRAINT CK_KhuyenMai_DonHangToiThieu CHECK (DonHangToiThieu >= 0),
    CONSTRAINT CK_KhuyenMai_PhamViApDung CHECK (PhamViApDung IN (1, 2)),
    CONSTRAINT CK_KhuyenMai_NhatQuanPhamVi CHECK (
        (PhamViApDung = 1 AND IdThuocApDung IS NULL) OR
        (PhamViApDung = 2 AND IdThuocApDung IS NOT NULL)
    ),
    CONSTRAINT CK_KhuyenMai_HangKhachHangToiThieu CHECK (HangKhachHangToiThieu IS NULL OR HangKhachHangToiThieu IN (1, 2, 3, 4)),
    CONSTRAINT CK_KhuyenMai_GioiHanLuotDung CHECK (GioiHanLuotDung IS NULL OR GioiHanLuotDung > 0),
    CONSTRAINT CK_KhuyenMai_SoLuotDaDung CHECK (SoLuotDaDung >= 0),
    CONSTRAINT CK_KhuyenMai_SoLuotKhongVuotGioiHan CHECK (GioiHanLuotDung IS NULL OR SoLuotDaDung <= GioiHanLuotDung),
    CONSTRAINT CK_KhuyenMai_NgayHieuLuc CHECK (NgayKetThuc >= NgayBatDau)
);
GO

CREATE NONCLUSTERED INDEX IX_KhuyenMai_DangHoatDong_NgayHieuLuc
    ON dbo.KhuyenMai (DangHoatDong, NgayBatDau, NgayKetThuc)
    INCLUDE (MaKhuyenMai, TenChuongTrinh, LoaiGiamGia, GiaTriGiam, GiamToiDa, DonHangToiThieu, PhamViApDung, IdThuocApDung, HangKhachHangToiThieu, GioiHanLuotDung, SoLuotDaDung);
GO

CREATE NONCLUSTERED INDEX IX_KhuyenMai_IdThuocApDung
    ON dbo.KhuyenMai (IdThuocApDung)
    WHERE IdThuocApDung IS NOT NULL;
GO

-- ==============================================================================
-- [TV1 MỞ RỘNG — BẢNG #17 & #18] QUẢN LÝ ĐỔI TRẢ (BFD 4.3, BR15)
-- ChiTietPhieuDoiTra là bảng trung gian n-n #4, tạo Cross-Module FK #4 (-> Thuoc) & #5 (-> LoThuoc)
-- ==============================================================================
CREATE TABLE dbo.PhieuDoiTra
(
    IdPhieuDoiTra  INT IDENTITY(1,1) NOT NULL,
    MaPhieuDoiTra  NVARCHAR(30)      NOT NULL,
    IdHoaDonGoc    INT               NOT NULL,
    IdKhachHang    INT               NULL,
    IdNguoiLap     INT               NOT NULL,
    NgayLap        DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuDoiTra_NgayLap DEFAULT (SYSDATETIME()),
    LyDo           NVARCHAR(300)     NOT NULL,
    TongTienHoan   DECIMAL(18,2)     NOT NULL CONSTRAINT DF_PhieuDoiTra_TongTienHoan DEFAULT (0),
    TrangThai      TINYINT           NOT NULL CONSTRAINT DF_PhieuDoiTra_TrangThai DEFAULT (1), -- 1=Nhap, 2=HoanTat, 3=DaHuy
    GhiChu         NVARCHAR(400)     NULL,
    NgayTao        DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuDoiTra_NgayTao DEFAULT (SYSDATETIME()),
    NgayCapNhat    DATETIME2(0)      NULL,

    CONSTRAINT PK_PhieuDoiTra PRIMARY KEY CLUSTERED (IdPhieuDoiTra),
    CONSTRAINT UQ_PhieuDoiTra_MaPhieuDoiTra UNIQUE (MaPhieuDoiTra),
    CONSTRAINT FK_PhieuDoiTra_HoaDon_IdHoaDonGoc FOREIGN KEY (IdHoaDonGoc)
        REFERENCES dbo.HoaDon(IdHoaDon) ON DELETE NO ACTION,
    CONSTRAINT FK_PhieuDoiTra_KhachHang FOREIGN KEY (IdKhachHang)
        REFERENCES dbo.KhachHang(IdKhachHang) ON DELETE NO ACTION,
    CONSTRAINT FK_PhieuDoiTra_NguoiDung_NguoiLap FOREIGN KEY (IdNguoiLap)
        REFERENCES dbo.NguoiDung(IdNguoiDung) ON DELETE NO ACTION,
    CONSTRAINT CK_PhieuDoiTra_TongTienHoan CHECK (TongTienHoan >= 0),
    CONSTRAINT CK_PhieuDoiTra_TrangThai CHECK (TrangThai IN (1, 2, 3))
);
GO

CREATE TABLE dbo.ChiTietPhieuDoiTra
(
    IdChiTietPhieuDoiTra INT IDENTITY(1,1) NOT NULL,
    IdPhieuDoiTra        INT               NOT NULL,
    IdThuoc              INT               NOT NULL,
    IdLoThuoc            INT               NOT NULL,
    SoLuongTra           INT               NOT NULL,
    DonGiaHoanLichSu     DECIMAL(18,2)     NOT NULL,
    HoanTonVeKho         BIT               NOT NULL CONSTRAINT DF_ChiTietPhieuDoiTra_HoanTonVeKho DEFAULT (1),

    CONSTRAINT PK_ChiTietPhieuDoiTra PRIMARY KEY CLUSTERED (IdChiTietPhieuDoiTra),
    CONSTRAINT FK_ChiTietPhieuDoiTra_PhieuDoiTra FOREIGN KEY (IdPhieuDoiTra)
        REFERENCES dbo.PhieuDoiTra(IdPhieuDoiTra) ON DELETE NO ACTION,
    CONSTRAINT FK_ChiTietPhieuDoiTra_Thuoc FOREIGN KEY (IdThuoc)
        REFERENCES dbo.Thuoc(IdThuoc) ON DELETE NO ACTION,
    CONSTRAINT FK_ChiTietPhieuDoiTra_LoThuoc FOREIGN KEY (IdLoThuoc)
        REFERENCES dbo.LoThuoc(IdLoThuoc) ON DELETE NO ACTION,
    CONSTRAINT CK_ChiTietPhieuDoiTra_SoLuongTra CHECK (SoLuongTra > 0),
    CONSTRAINT CK_ChiTietPhieuDoiTra_DonGiaHoanLichSu CHECK (DonGiaHoanLichSu > 0),
    CONSTRAINT UQ_ChiTietPhieuDoiTra_Phieu_Lo UNIQUE (IdPhieuDoiTra, IdLoThuoc)
);
GO

CREATE NONCLUSTERED INDEX IX_PhieuDoiTra_IdHoaDonGoc_TrangThai
    ON dbo.PhieuDoiTra (IdHoaDonGoc, TrangThai)
    INCLUDE (MaPhieuDoiTra, NgayLap, TongTienHoan);
GO

CREATE NONCLUSTERED INDEX IX_PhieuDoiTra_NgayLap_TrangThai
    ON dbo.PhieuDoiTra (NgayLap, TrangThai)
    INCLUDE (IdHoaDonGoc, IdKhachHang, TongTienHoan);
GO

CREATE NONCLUSTERED INDEX IX_ChiTietPhieuDoiTra_IdPhieuDoiTra
    ON dbo.ChiTietPhieuDoiTra (IdPhieuDoiTra)
    INCLUDE (IdThuoc, IdLoThuoc, SoLuongTra, DonGiaHoanLichSu, HoanTonVeKho);
GO

CREATE NONCLUSTERED INDEX IX_ChiTietPhieuDoiTra_IdThuoc
    ON dbo.ChiTietPhieuDoiTra (IdThuoc);
GO

CREATE NONCLUSTERED INDEX IX_ChiTietPhieuDoiTra_IdLoThuoc
    ON dbo.ChiTietPhieuDoiTra (IdLoThuoc);
GO

/* ============================================================================
   MA TRẬN PHÂN QUYỀN RBAC ĐỘNG (QUẢN TRỊ HỆ THỐNG)
   ============================================================================ */
CREATE TABLE dbo.MaTranPhanQuyen
(
    MaChucNang       VARCHAR(100)  NOT NULL,
    ThuTuHienThi     INT           NOT NULL CONSTRAINT DF_MaTranPhanQuyen_ThuTuHienThi DEFAULT (0),
    TenNhom          NVARCHAR(120) NOT NULL,
    TenChucNang      NVARCHAR(200) NOT NULL,
    DuongDan         VARCHAR(120)  NULL,
    QuyenQuanTriVien NVARCHAR(120) NULL,
    QuyenThuKho      NVARCHAR(120) NULL,
    QuyenDuocSi      NVARCHAR(120) NULL,
    KhoaQuanTriVien  BIT           NOT NULL CONSTRAINT DF_MaTranPhanQuyen_KhoaQuanTriVien DEFAULT (0),
    IdNguoiCapNhat   INT           NULL,
    NgayCapNhat      DATETIME2(0)  NOT NULL CONSTRAINT DF_MaTranPhanQuyen_NgayCapNhat DEFAULT (SYSDATETIME()),

    CONSTRAINT PK_MaTranPhanQuyen PRIMARY KEY CLUSTERED (MaChucNang),
    CONSTRAINT FK_MaTranPhanQuyen_NguoiCapNhat FOREIGN KEY (IdNguoiCapNhat)
        REFERENCES dbo.NguoiDung(IdNguoiDung) ON DELETE NO ACTION
);
GO
