-- ==============================================================================
-- Script: 05_ChuanHoaDonViCoSoVien.sql
-- Mô tả: Migration idempotent chuyển đổi các thuốc dạng viên từ đơn vị cơ sở
--        'Hộp' -> 'Viên' và sinh bảng quy đổi đa cấp dbo.QuyDoiDonViThuoc
--        (Viên -> Vỉ -> Hộp) để POS có thể bán lẻ viên, vỉ hoặc nguyên hộp.
-- ==============================================================================
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @DanhSachMucTieu TABLE (
    IdThuoc INT PRIMARY KEY,
    GiaHop DECIMAL(18,2),
    HeSoHop INT,
    HeSoVi INT,
    GiaVien DECIMAL(18,2)
);

INSERT INTO @DanhSachMucTieu (IdThuoc, GiaHop, HeSoHop, HeSoVi, GiaVien)
SELECT
    t.IdThuoc,
    t.GiaNiemYet,
    CASE
        WHEN t.TenThuoc LIKE N'%10X20%' THEN 200
        WHEN t.TenThuoc LIKE N'%25X4%'  THEN 100
        WHEN t.TenThuoc LIKE N'%3X10%'  THEN 30
        WHEN t.TenThuoc LIKE N'%2X10%'  THEN 20
        WHEN t.TenThuoc LIKE N'%1X10%'  THEN 10
        ELSE 100
    END AS HeSoHop,
    CASE
        WHEN t.TenThuoc LIKE N'%10X20%' THEN 20
        WHEN t.TenThuoc LIKE N'%25X4%'  THEN 4
        ELSE 10
    END AS HeSoVi,
    0
FROM dbo.Thuoc t
WHERE t.DonViTinh = N'Hộp'
  AND (
      t.DangBaoChe LIKE N'Viên%'
      OR t.TenThuoc LIKE N'%[0-9]X[0-9]%'
      OR t.TenThuoc LIKE N'%VIÊN%'
  )
  AND t.TenThuoc NOT LIKE N'%ML%'
  AND t.TenThuoc NOT LIKE N'%10G%'
  AND t.TenThuoc NOT LIKE N'%15G%'
  AND t.TenThuoc NOT LIKE N'%20G%'
  AND t.TenThuoc NOT LIKE N'%30G%'
  AND t.TenThuoc NOT LIKE N'%CREAM%'
  AND t.TenThuoc NOT LIKE N'%GEL%'
  AND t.TenThuoc NOT LIKE N'%DUNG DỊCH%'
  AND t.TenThuoc NOT LIKE N'%SIRÔ%'
  AND t.TenThuoc NOT LIKE N'%SIRO%'
  AND t.TenThuoc NOT LIKE N'%NHỎ MẮT%'
  AND t.TenThuoc NOT LIKE N'%XỊT%'
  AND t.TenThuoc NOT LIKE N'%DÁN%'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.QuyDoiDonViThuoc qd WHERE qd.IdThuoc = t.IdThuoc
  );

UPDATE @DanhSachMucTieu
SET GiaVien = CASE
    WHEN ROUND(GiaHop / HeSoHop, 0) < 100 THEN 100
    ELSE ROUND(GiaHop / HeSoHop, 0)
END;

-- 1. Đơn vị cơ sở: Viên (x1)
INSERT INTO dbo.QuyDoiDonViThuoc (IdThuoc, TenDonVi, HeSoQuyDoi, GiaBan, LaDonViCoSo, ThuTuHienThi)
SELECT IdThuoc, N'Viên', 1, GiaVien, 1, 1
FROM @DanhSachMucTieu;

-- 2. Đơn vị trung gian: Vỉ (khi HeSoHop > HeSoVi)
INSERT INTO dbo.QuyDoiDonViThuoc (IdThuoc, TenDonVi, HeSoQuyDoi, GiaBan, LaDonViCoSo, ThuTuHienThi)
SELECT
    IdThuoc,
    N'Vỉ',
    HeSoVi,
    ROUND(GiaHop * HeSoVi / HeSoHop, 0),
    0,
    2
FROM @DanhSachMucTieu
WHERE HeSoHop > HeSoVi;

-- 3. Đơn vị hộp: Hộp (xHeSoHop)
INSERT INTO dbo.QuyDoiDonViThuoc (IdThuoc, TenDonVi, HeSoQuyDoi, GiaBan, LaDonViCoSo, ThuTuHienThi)
SELECT IdThuoc, N'Hộp', HeSoHop, GiaHop, 0, 3
FROM @DanhSachMucTieu;

-- 4. Cập nhật đơn vị cơ sở, giá niêm yết và định mức tồn tối thiểu/tối đa trên bảng Thuoc
UPDATE t
SET
    t.DonViTinh = N'Viên',
    t.GiaNiemYet = m.GiaVien,
    t.DinhMucTonToiThieu = t.DinhMucTonToiThieu * m.HeSoHop,
    t.DinhMucTonToiDa = CASE
        WHEN t.DinhMucTonToiDa IS NOT NULL THEN t.DinhMucTonToiDa * m.HeSoHop
        ELSE NULL
    END,
    t.NgayCapNhat = SYSDATETIME()
FROM dbo.Thuoc t
INNER JOIN @DanhSachMucTieu m ON m.IdThuoc = t.IdThuoc;

-- 5. Quy đổi số lượng và giá vốn lịch sử các lô hiện có từ Hộp -> Viên
UPDATE lt
SET
    lt.SoLuongNhapBanDau = lt.SoLuongNhapBanDau * m.HeSoHop,
    lt.SoLuongTon = lt.SoLuongTon * m.HeSoHop,
    lt.GiaVonLichSu = ROUND(lt.GiaVonLichSu / m.HeSoHop, 2),
    lt.NgayCapNhat = SYSDATETIME()
FROM dbo.LoThuoc lt
INNER JOIN @DanhSachMucTieu m ON m.IdThuoc = lt.IdThuoc;

COMMIT TRANSACTION;
GO
