-- ==============================================================================
-- Script: 04_DuLieuBienKiemThu.sql
-- Mô tả: Dữ liệu kiểm thử điều kiện biên (idempotent) cho QuanLyNhaThuocDB:
--   1. Thuốc đơn vị cơ sở 'Viên' kèm quy đổi đa cấp (Viên -> Vỉ -> Hộp)
--   2. Các lô biên: Cận hạn đúng 30 ngày, 31 ngày, hết hạn hôm qua (-1 ngày),
--      dưới định mức tối thiểu, hết tồn (0), và vượt định mức tối đa
--   3. Khách hàng biên: Dị ứng (Penicillin/Amoxicillin) + khách cận ngưỡng VIP
--   4. Nhà cung cấp biên: Công nợ 0đ + NCC ngừng hợp tác
--   5. Khuyến mãi biên: Hết hạn hôm nay + đã hết hạn hôm qua
-- ==============================================================================
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

-- 1. Thuốc biên (DonViTinh = 'Viên' để quy đổi chuẩn Viên -> Vỉ -> Hộp)
IF NOT EXISTS (SELECT 1 FROM dbo.Thuoc WHERE MaThuoc = N'BOUND-PARA-500')
BEGIN
    INSERT INTO dbo.Thuoc (
        MaThuoc, MaVach, TenThuoc, HoatChat, DonViTinh,
        GiaNiemYet, DinhMucTonToiThieu, DinhMucTonToiDa, DieuKienBaoQuan, DuocPhepDoiTra,
        SoDangKy, DangBaoChe, HamLuong, NhaSanXuat,
        LaThuocKeDon, ViTriLuuTru, DangHoatDong, NgayTao
    )
    VALUES (
        N'BOUND-PARA-500', N'8939999000011', N'Paracetamol 500mg (Viên lẻ - Biên)',
        N'Paracetamol', N'Viên',
        1500.00, 50, 500, N'Thường', 1,
        N'VD-BOUND-001', N'Viên nén', N'500mg', N'Dược Hậu Giang',
        0, N'Kệ A1-Biên', 1, SYSDATETIME()
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Thuoc WHERE MaThuoc = N'BOUND-AMOX-500')
BEGIN
    INSERT INTO dbo.Thuoc (
        MaThuoc, MaVach, TenThuoc, HoatChat, DonViTinh,
        GiaNiemYet, DinhMucTonToiThieu, DinhMucTonToiDa, DieuKienBaoQuan, DuocPhepDoiTra,
        SoDangKy, DangBaoChe, HamLuong, NhaSanXuat,
        LaThuocKeDon, ViTriLuuTru, DangHoatDong, NgayTao
    )
    VALUES (
        N'BOUND-AMOX-500', N'8939999000028', N'Amoxicillin 500mg (Rx - Viên lẻ)',
        N'Amoxicillin', N'Viên',
        2500.00, 30, 300, N'Thường', 1,
        N'VD-BOUND-002', N'Viên nang cứng', N'500mg', N'Imexpharm',
        1, N'Kệ Rx-Biên', 1, SYSDATETIME()
    );
END
GO

-- 2. Quy đổi đơn vị đa cấp (Viên x1 -> Vỉ x10 -> Hộp x100)
DECLARE @IdPara INT = (SELECT IdThuoc FROM dbo.Thuoc WHERE MaThuoc = N'BOUND-PARA-500');
IF @IdPara IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.QuyDoiDonViThuoc WHERE IdThuoc = @IdPara AND TenDonVi = N'Viên')
        INSERT INTO dbo.QuyDoiDonViThuoc (IdThuoc, TenDonVi, HeSoQuyDoi, GiaBan, LaDonViCoSo, ThuTuHienThi)
        VALUES (@IdPara, N'Viên', 1, 1500.00, 1, 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.QuyDoiDonViThuoc WHERE IdThuoc = @IdPara AND TenDonVi = N'Vỉ')
        INSERT INTO dbo.QuyDoiDonViThuoc (IdThuoc, TenDonVi, HeSoQuyDoi, GiaBan, LaDonViCoSo, ThuTuHienThi)
        VALUES (@IdPara, N'Vỉ', 10, 14000.00, 0, 2);

    IF NOT EXISTS (SELECT 1 FROM dbo.QuyDoiDonViThuoc WHERE IdThuoc = @IdPara AND TenDonVi = N'Hộp')
        INSERT INTO dbo.QuyDoiDonViThuoc (IdThuoc, TenDonVi, HeSoQuyDoi, GiaBan, LaDonViCoSo, ThuTuHienThi)
        VALUES (@IdPara, N'Hộp', 100, 130000.00, 0, 3);
END
GO

DECLARE @IdAmox INT = (SELECT IdThuoc FROM dbo.Thuoc WHERE MaThuoc = N'BOUND-AMOX-500');
IF @IdAmox IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.QuyDoiDonViThuoc WHERE IdThuoc = @IdAmox AND TenDonVi = N'Viên')
        INSERT INTO dbo.QuyDoiDonViThuoc (IdThuoc, TenDonVi, HeSoQuyDoi, GiaBan, LaDonViCoSo, ThuTuHienThi)
        VALUES (@IdAmox, N'Viên', 1, 2500.00, 1, 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.QuyDoiDonViThuoc WHERE IdThuoc = @IdAmox AND TenDonVi = N'Vỉ')
        INSERT INTO dbo.QuyDoiDonViThuoc (IdThuoc, TenDonVi, HeSoQuyDoi, GiaBan, LaDonViCoSo, ThuTuHienThi)
        VALUES (@IdAmox, N'Vỉ', 10, 24000.00, 0, 2);

    IF NOT EXISTS (SELECT 1 FROM dbo.QuyDoiDonViThuoc WHERE IdThuoc = @IdAmox AND TenDonVi = N'Hộp')
        INSERT INTO dbo.QuyDoiDonViThuoc (IdThuoc, TenDonVi, HeSoQuyDoi, GiaBan, LaDonViCoSo, ThuTuHienThi)
        VALUES (@IdAmox, N'Hộp', 100, 220000.00, 0, 3);
END
GO

-- 3. Các lô thuốc biên (FEFO, cận hạn 30d/31d, hết hạn -1d, hết tồn 0, vượt tối đa)
DECLARE @IdThuocPara INT = (SELECT IdThuoc FROM dbo.Thuoc WHERE MaThuoc = N'BOUND-PARA-500');
DECLARE @IdThuocAmox INT = (SELECT IdThuoc FROM dbo.Thuoc WHERE MaThuoc = N'BOUND-AMOX-500');
DECLARE @HomNay DATE = CAST(GETDATE() AS DATE);
DECLARE @IdPhieuNhapBien INT = (SELECT TOP 1 IdPhieuNhap FROM dbo.PhieuNhap ORDER BY IdPhieuNhap ASC);

IF @IdPhieuNhapBien IS NULL
BEGIN
    DECLARE @IdNccMau INT = (SELECT TOP 1 IdNhaCungCap FROM dbo.NhaCungCap ORDER BY IdNhaCungCap ASC);
    DECLARE @IdNguoiDungMau INT = (SELECT TOP 1 IdNguoiDung FROM dbo.NguoiDung ORDER BY IdNguoiDung ASC);
    IF @IdNccMau IS NOT NULL AND @IdNguoiDungMau IS NOT NULL
    BEGIN
        INSERT INTO dbo.PhieuNhap (MaPhieuNhap, NgayLap, IdNhaCungCap, IdNguoiLap, TrangThai, TongTienNhap, GhiChu, NgayTao)
        VALUES (N'PNK-BOUND-001', SYSDATETIME(), @IdNccMau, @IdNguoiDungMau, 2, 0, N'Phiếu nhập khởi tạo dữ liệu biên', SYSDATETIME());
        SET @IdPhieuNhapBien = SCOPE_IDENTITY();
    END
END

IF @IdThuocPara IS NOT NULL AND @IdPhieuNhapBien IS NOT NULL
BEGIN
    -- Hết hạn hôm qua (-1 ngày): chặn bán tại POS, đủ điều kiện xuất hủy
    IF NOT EXISTS (SELECT 1 FROM dbo.LoThuoc WHERE IdThuoc = @IdThuocPara AND SoLo = N'LOT-BOUND-EXP-1D')
        INSERT INTO dbo.LoThuoc (IdThuoc, IdPhieuNhap, SoLo, NgaySanXuat, HanSuDung, SoLuongNhapBanDau, SoLuongTon, GiaVonLichSu, TrangThai, NgayTao)
        VALUES (@IdThuocPara, @IdPhieuNhapBien, N'LOT-BOUND-EXP-1D', DATEADD(YEAR, -2, @HomNay), DATEADD(DAY, -1, @HomNay), 50, 25, 900.00, 1, SYSDATETIME());

    -- Cận hạn đúng 30 ngày (ưu tiên FEFO + cảnh báo cận hạn)
    IF NOT EXISTS (SELECT 1 FROM dbo.LoThuoc WHERE IdThuoc = @IdThuocPara AND SoLo = N'LOT-BOUND-30D')
        INSERT INTO dbo.LoThuoc (IdThuoc, IdPhieuNhap, SoLo, NgaySanXuat, HanSuDung, SoLuongNhapBanDau, SoLuongTon, GiaVonLichSu, TrangThai, NgayTao)
        VALUES (@IdThuocPara, @IdPhieuNhapBien, N'LOT-BOUND-30D', DATEADD(YEAR, -1, @HomNay), DATEADD(DAY, 30, @HomNay), 100, 15, 950.00, 1, SYSDATETIME());

    -- 31 ngày (vừa ngoài ngưỡng cảnh báo 30 ngày)
    IF NOT EXISTS (SELECT 1 FROM dbo.LoThuoc WHERE IdThuoc = @IdThuocPara AND SoLo = N'LOT-BOUND-31D')
        INSERT INTO dbo.LoThuoc (IdThuoc, IdPhieuNhap, SoLo, NgaySanXuat, HanSuDung, SoLuongNhapBanDau, SoLuongTon, GiaVonLichSu, TrangThai, NgayTao)
        VALUES (@IdThuocPara, @IdPhieuNhapBien, N'LOT-BOUND-31D', DATEADD(YEAR, -1, @HomNay), DATEADD(DAY, 31, @HomNay), 200, 200, 1000.00, 1, SYSDATETIME());

    -- Hết tồn (SoLuongTon = 0, TrangThai = 2)
    IF NOT EXISTS (SELECT 1 FROM dbo.LoThuoc WHERE IdThuoc = @IdThuocPara AND SoLo = N'LOT-BOUND-ZERO')
        INSERT INTO dbo.LoThuoc (IdThuoc, IdPhieuNhap, SoLo, NgaySanXuat, HanSuDung, SoLuongNhapBanDau, SoLuongTon, GiaVonLichSu, TrangThai, NgayTao)
        VALUES (@IdThuocPara, @IdPhieuNhapBien, N'LOT-BOUND-ZERO', DATEADD(MONTH, -6, @HomNay), DATEADD(YEAR, 1, @HomNay), 100, 0, 980.00, 2, SYSDATETIME());

    -- Vượt định mức tối đa (> DinhMucTonToiDa = 500)
    IF NOT EXISTS (SELECT 1 FROM dbo.LoThuoc WHERE IdThuoc = @IdThuocPara AND SoLo = N'LOT-BOUND-OVERMAX')
        INSERT INTO dbo.LoThuoc (IdThuoc, IdPhieuNhap, SoLo, NgaySanXuat, HanSuDung, SoLuongNhapBanDau, SoLuongTon, GiaVonLichSu, TrangThai, NgayTao)
        VALUES (@IdThuocPara, @IdPhieuNhapBien, N'LOT-BOUND-OVERMAX', DATEADD(MONTH, -1, @HomNay), DATEADD(YEAR, 2, @HomNay), 600, 600, 920.00, 1, SYSDATETIME());
END

IF @IdThuocAmox IS NOT NULL AND @IdPhieuNhapBien IS NOT NULL
BEGIN
    -- Tồn thấp dưới định mức tối thiểu (5 < 30)
    IF NOT EXISTS (SELECT 1 FROM dbo.LoThuoc WHERE IdThuoc = @IdThuocAmox AND SoLo = N'LOT-BOUND-LOW5')
        INSERT INTO dbo.LoThuoc (IdThuoc, IdPhieuNhap, SoLo, NgaySanXuat, HanSuDung, SoLuongNhapBanDau, SoLuongTon, GiaVonLichSu, TrangThai, NgayTao)
        VALUES (@IdThuocAmox, @IdPhieuNhapBien, N'LOT-BOUND-LOW5', DATEADD(MONTH, -3, @HomNay), DATEADD(YEAR, 1, @HomNay), 50, 5, 1600.00, 1, SYSDATETIME());
END
GO

-- 4. Khách hàng biên (Dị ứng & Cận ngưỡng VIP)
IF NOT EXISTS (SELECT 1 FROM dbo.KhachHang WHERE MaKhachHang = N'KH-BOUND-01')
BEGIN
    INSERT INTO dbo.KhachHang (
        MaKhachHang, HoTen, SoDienThoai, GioiTinh, DiaChi,
        GhiChuDiUng, DiemTichLuy, HangKhachHang, DangHoatDong, NgayTao
    )
    VALUES (
        N'KH-BOUND-01', N'Nguyễn Thị Dị Ứng (Biên)', N'0909888001', 2, N'123 Giải Phóng, Hà Nội',
        N'Dị ứng Penicillin, Amoxicillin', 1000, 4, 1, SYSDATETIME()
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.KhachHang WHERE MaKhachHang = N'KH-BOUND-02')
BEGIN
    INSERT INTO dbo.KhachHang (
        MaKhachHang, HoTen, SoDienThoai, GioiTinh, DiaChi,
        GhiChuDiUng, DiemTichLuy, HangKhachHang, DangHoatDong, NgayTao
    )
    VALUES (
        N'KH-BOUND-02', N'Trần Văn Nợ Biên', N'0909888002', 1, N'45 Bạch Mai, Hà Nội',
        NULL, 999, 3, 1, SYSDATETIME()
    );
END
GO

-- 5. Nhà cung cấp biên (Công nợ 0đ & Ngừng hợp tác)
IF NOT EXISTS (SELECT 1 FROM dbo.NhaCungCap WHERE MaNhaCungCap = N'NCC-BOUND-01')
BEGIN
    INSERT INTO dbo.NhaCungCap (
        MaNhaCungCap, TenNhaCungCap, MaSoThue, SoDienThoai, Email, DiaChi,
        CongNoHienTai, DangHoatDong, NgayTao
    )
    VALUES (
        N'NCC-BOUND-01', N'Công ty Dược Biên 0đ', N'0109990001', N'0243999001', N'bien0d@ncc.vn',
        N'KCN Thăng Long, Hà Nội', 0.00, 1, SYSDATETIME()
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.NhaCungCap WHERE MaNhaCungCap = N'NCC-BOUND-02')
BEGIN
    INSERT INTO dbo.NhaCungCap (
        MaNhaCungCap, TenNhaCungCap, MaSoThue, SoDienThoai, Email, DiaChi,
        CongNoHienTai, DangHoatDong, NgayTao
    )
    VALUES (
        N'NCC-BOUND-02', N'Công ty Dược Ngừng Hợp Tác', N'0109990002', N'0243999002', N'ngung@ncc.vn',
        N'Thanh Xuân, Hà Nội', 0.00, 0, SYSDATETIME()
    );
END
GO

-- 6. Khuyến mãi biên (Kết thúc hôm nay & Đã hết hạn hôm qua)
DECLARE @HomNayKm DATE = CAST(GETDATE() AS DATE);
IF NOT EXISTS (SELECT 1 FROM dbo.KhuyenMai WHERE MaKhuyenMai = N'KM-BOUND-TODAY')
BEGIN
    INSERT INTO dbo.KhuyenMai (
        MaKhuyenMai, TenChuongTrinh, MoTa, LoaiGiamGia, GiaTriGiam,
        DonHangToiThieu, GiamToiDa, NgayBatDau, NgayKetThuc, DangHoatDong, NgayTao
    )
    VALUES (
        N'KM-BOUND-TODAY', N'Ưu đãi ngày cuối cùng (Hết hạn hôm nay)',
        N'Test điều kiện biên ngày kết thúc = hôm nay', 1, 10.00,
        100000.00, 50000.00, DATEADD(DAY, -7, @HomNayKm), @HomNayKm, 1, SYSDATETIME()
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.KhuyenMai WHERE MaKhuyenMai = N'KM-BOUND-EXPIRED')
BEGIN
    DECLARE @HomQuaKm DATE = DATEADD(DAY, -1, CAST(GETDATE() AS DATE));
    INSERT INTO dbo.KhuyenMai (
        MaKhuyenMai, TenChuongTrinh, MoTa, LoaiGiamGia, GiaTriGiam,
        DonHangToiThieu, GiamToiDa, NgayBatDau, NgayKetThuc, DangHoatDong, NgayTao
    )
    VALUES (
        N'KM-BOUND-EXPIRED', N'Ưu đãi đã hết hạn hôm qua',
        N'Test điều kiện biên ngày kết thúc = hôm qua (không được áp dụng)', 1, 15.00,
        50000.00, 100000.00, DATEADD(DAY, -10, @HomQuaKm), @HomQuaKm, 1, SYSDATETIME()
    );
END
GO
