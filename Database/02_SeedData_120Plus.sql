-- ==============================================================================
-- BTL MI4090 — HỆ THỐNG QUẢN LÝ NHÀ THUỐC (GPP)
-- File: 02_SeedData_120Plus.sql
-- Mô tả: Dữ liệu mẫu lịch sử 3 tháng (09/2026 – 12/2026) cho 14 bảng 3NF.
--        Phần hiện tại chứa 93 dòng của Phân hệ Dùng chung & TV1 (Kho/FEFO/Nhập/Hủy)
--        và khối giữ chỗ ở cuối để TV2 ghép ~75 dòng cho Khách hàng / Đơn Rx / Hóa đơn.
-- Ngày mốc kiểm chứng báo cáo (ReferenceDate): 2026-12-01
-- ==============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

-- ==============================================================================
-- 1. NGƯỜI DÙNG DÙNG CHUNG (dbo.NguoiDung — 4 dòng)
--    Mật khẩu mẫu (PBKDF2-SHA256, 100.000 iterations):
--      admin     -> Admin@123
--      kho01     -> Kho@123
--      banhang01 -> BanHang@123
--      nv_nghi   -> Locked@123 (IsActive = 0)
-- ==============================================================================
SET IDENTITY_INSERT dbo.NguoiDung ON;
INSERT INTO dbo.NguoiDung
    (NguoiDungId, MaNguoiDung, TenDangNhap, MatKhauHash, HoTen, SoDienThoai, Email, DiaChi, VaiTro, IsActive, CreatedAt)
VALUES
    (1, N'ND001', N'admin',     N'PBKDF2-SHA256$100000$0zmpMArJwifsOIE6BLvFqA==$TNoNANv0qir2T/na7nyzfcFmDbdOepx60aDWdHx8KKI=', N'Nguyễn Quản Trị',  N'0901000001', N'admin@nhathuocgpp.vn',     N'Hai Bà Trưng, Hà Nội', 1, 1, '2026-09-01 08:00:00'),
    (2, N'ND002', N'kho01',     N'PBKDF2-SHA256$100000$7OW1sUt3iMAeSr1KGTXAFA==$u2w6GMIWiXakqNtASsZSmiGdQLX01So9JKVXr5XoZeM=', N'Trần Thủ Kho',     N'0901000002', N'kho01@nhathuocgpp.vn',     N'Đống Đa, Hà Nội',      2, 1, '2026-09-01 08:00:00'),
    (3, N'ND003', N'banhang01', N'PBKDF2-SHA256$100000$t6xe3T8VB8lX2Iosgo/TLQ==$Rca4ah1UX5on1e0jKRN7JVOD9fQy6FnHqTi46OfJ+TE=', N'Lê Dược Sĩ',       N'0901000003', N'banhang01@nhathuocgpp.vn', N'Cầu Giấy, Hà Nội',     3, 1, '2026-09-01 08:00:00'),
    (4, N'ND004', N'nv_nghi',   N'PBKDF2-SHA256$100000$Dly6iUxixsBtnFptnNqfgQ==$OgrETYc/YZQnRBIXBDgzWDNqPIMkazp8qKbn0687cP4=', N'Phạm Nghỉ Việc',   N'0901000004', N'nvnghi@nhathuocgpp.vn',    N'Thanh Xuân, Hà Nội',   3, 0, '2026-09-01 08:00:00');
SET IDENTITY_INSERT dbo.NguoiDung OFF;

-- ==============================================================================
-- 2. NHÓM THUỐC (dbo.NhomThuoc — 6 dòng)
-- ==============================================================================
SET IDENTITY_INSERT dbo.NhomThuoc ON;
INSERT INTO dbo.NhomThuoc (NhomThuocId, MaNhom, TenNhom, MoTa, IsActive, CreatedAt)
VALUES
    (1, N'NT01', N'Giảm đau - Hạ sốt',      N'Thuốc giảm đau, hạ sốt, kháng viêm thông dụng',        1, '2026-09-01 08:10:00'),
    (2, N'NT02', N'Kháng sinh (Rx)',         N'Kháng sinh điều trị nhiễm khuẩn bắt buộc có đơn',      1, '2026-09-01 08:10:00'),
    (3, N'NT03', N'Tim mạch - Huyết áp',     N'Thuốc điều trị tăng huyết áp và bệnh lý tim mạch',     1, '2026-09-01 08:10:00'),
    (4, N'NT04', N'Tiêu hóa',                N'Thuốc dạ dày, men tiêu hóa, bù nước điện giải',        1, '2026-09-01 08:10:00'),
    (5, N'NT05', N'Vitamin & Khoáng chất',   N'Vitamin tổng hợp và thực phẩm bổ sung đề kháng',       1, '2026-09-01 08:10:00'),
    (6, N'NT06', N'Da liễu & Sát khuẩn',     N'Dung dịch sát khuẩn ngoài da và thuốc bôi da liễu',    1, '2026-09-01 08:10:00');
SET IDENTITY_INSERT dbo.NhomThuoc OFF;

-- ==============================================================================
-- 3. NHÀ CUNG CẤP (dbo.NhaCungCap — 5 dòng; CongNoHienTai khớp tổng PN Completed)
-- ==============================================================================
SET IDENTITY_INSERT dbo.NhaCungCap ON;
INSERT INTO dbo.NhaCungCap
    (NhaCungCapId, MaNCC, TenNCC, MaSoThue, SoDienThoai, Email, DiaChi, CongNoHienTai, IsActive, CreatedAt)
VALUES
    (1, N'NCC01', N'Công ty CP Dược phẩm Hậu Giang (DHG)',      N'1800156801', N'02923891433', N'contact@dhgpharma.com.vn', N'288 Bis Nguyễn Văn Cừ, Cần Thơ',       25160000.00, 1, '2026-09-01 08:15:00'),
    (2, N'NCC02', N'Công ty CP Traphaco Miền Bắc',               N'0100108656', N'02436815068', N'sales@traphaco.com.vn',    N'75 Yên Ninh, Ba Đình, Hà Nội',         11383000.00, 1, '2026-09-01 08:15:00'),
    (3, N'NCC03', N'Công ty TNHH Phân phối Dược Zuellig Pharma', N'0301431187', N'02839102650', N'orders@zuellig.com.vn',    N'Khu Công nghiệp Tân Bình, TP.HCM',      9390000.00, 1, '2026-09-01 08:15:00'),
    (4, N'NCC04', N'Công ty CP Dược phẩm Imexpharm',             N'1400384433', N'02773851941', N'info@imexpharm.com.vn',    N'Số 4 Đường 30/4, Cao Lãnh, Đồng Tháp',  5660000.00, 1, '2026-09-01 08:15:00'),
    (5, N'NCC05', N'Công ty Dược Minh Tâm (Ngừng hợp tác)',      N'0109988776', N'02435556666', N'old@minhtam.vn',           N'Long Biên, Hà Nội',                           0.00, 0, '2026-09-01 08:15:00');
SET IDENTITY_INSERT dbo.NhaCungCap OFF;

-- ==============================================================================
-- 4. THUỐC (dbo.Thuoc — 14 dòng; phủ OTC/Rx, hoạt chất dị ứng BR07, tồn dưới định mức, khóa mềm)
-- ==============================================================================
SET IDENTITY_INSERT dbo.Thuoc ON;
INSERT INTO dbo.Thuoc
    (ThuocId, MaThuoc, TenThuoc, NhomThuocId, HoatChat, DonViTinh, GiaBanNiemYet, DinhMucTonToiThieu, IsPrescriptionOnly, IsActive, CreatedAt)
VALUES
    (1,  N'TH001', N'Paracetamol 500mg (Panadol Extra)',     1, N'Paracetamol, Caffeine',        N'Hộp 12 vỉ',    65000.00, 20, 0, 1, '2026-09-02 09:00:00'),
    (2,  N'TH002', N'Efferalgan 500mg viên sủi',             1, N'Paracetamol',                  N'Tuýp 16 viên', 48000.00, 15, 0, 1, '2026-09-02 09:00:00'),
    (3,  N'TH003', N'Aspirin 81mg bao tan trong ruột',       1, N'Aspirin',                      N'Hộp 30 viên',  35000.00, 25, 0, 1, '2026-09-02 09:00:00'),
    (4,  N'TH004', N'Amoxicillin 500mg DHG',                 2, N'Amoxicillin',                  N'Hộp 10 vỉ',    55000.00, 20, 1, 1, '2026-09-02 09:00:00'),
    (5,  N'TH005', N'Augmentin 625mg (GSK)',                 2, N'Amoxicillin, Clavulanic Acid', N'Hộp 14 viên', 185000.00, 15, 1, 1, '2026-09-02 09:00:00'),
    (6,  N'TH006', N'Penicillin V Kali 1.000.000 IU',        2, N'Penicillin V',                 N'Hộp 2 vỉ',     42000.00, 20, 1, 1, '2026-09-02 09:00:00'),
    (7,  N'TH007', N'Amlodipin 5mg Stella',                  3, N'Amlodipine',                   N'Hộp 3 vỉ',     38000.00, 20, 1, 1, '2026-09-02 09:00:00'),
    (8,  N'TH008', N'Losartan 50mg Stada',                   3, N'Losartan Potassium',           N'Hộp 3 vỉ',     72000.00, 15, 1, 1, '2026-09-02 09:00:00'),
    (9,  N'TH009', N'Omeprazol 20mg Domesco',                4, N'Omeprazole',                   N'Hộp 3 vỉ',     45000.00, 20, 0, 1, '2026-09-02 09:00:00'),
    (10, N'TH010', N'Smecta 3g vị cam',                      4, N'Diosmectite',                  N'Hộp 30 gói',  115000.00, 15, 0, 1, '2026-09-02 09:00:00'),
    (11, N'TH011', N'Enervon-C tăng đề kháng',               5, N'Vitamin C, Vitamin B Complex', N'Hộp 100 viên',135000.00, 15, 0, 1, '2026-09-02 09:00:00'),
    (12, N'TH012', N'Berocca Performance viên sủi',          5, N'Vitamin B, Vitamin C, Kẽm',    N'Tuýp 10 viên', 82000.00, 20, 0, 1, '2026-09-02 09:00:00'),
    (13, N'TH013', N'Betadine 10% dung dịch sát khuẩn',      6, N'Povidone-Iodine',              N'Chai 125ml',   68000.00, 15, 0, 1, '2026-09-02 09:00:00'),
    (14, N'TH014', N'Thuốc mỡ Gentamicin 10g (Ngừng KD)',    6, N'Gentamicin',                   N'Tuýp 10g',     25000.00, 10, 1, 0, '2026-09-02 09:00:00');
SET IDENTITY_INSERT dbo.Thuoc OFF;

-- ==============================================================================
-- 5. PHIẾU NHẬP KHO (dbo.PhieuNhap — 8 dòng: 6 Completed, 1 Draft, 1 Cancelled)
-- ==============================================================================
SET IDENTITY_INSERT dbo.PhieuNhap ON;
INSERT INTO dbo.PhieuNhap
    (PhieuNhapId, MaPhieuNhap, NgayLap, NhaCungCapId, NguoiLapId, TrangThai, TongTienNhap, GhiChu, CreatedAt, UpdatedAt)
VALUES
    (1, N'PN-202609-001', '2026-09-10 09:30:00', 1, 2, 2, 12110000.00, N'Nhập kho đầu kỳ tháng 09 từ DHG',            '2026-09-10 09:30:00', '2026-09-10 10:00:00'),
    (2, N'PN-202609-002', '2026-09-22 14:15:00', 2, 2, 2,  8390000.00, N'Bổ sung kháng sinh & tim mạch tháng 09',     '2026-09-22 14:15:00', '2026-09-22 14:45:00'),
    (3, N'PN-202610-001', '2026-10-08 08:45:00', 1, 2, 2, 13050000.00, N'Nhập lô mới Paracetamol, tiêu hóa, vitamin', '2026-10-08 08:45:00', '2026-10-08 09:15:00'),
    (4, N'PN-202610-002', '2026-10-18 10:00:00', 3, 2, 3,  2470000.00, N'Hủy phiếu: chứng từ NCC sai quy cách đóng',  '2026-10-18 10:00:00', '2026-10-18 11:00:00'),
    (5, N'PN-202610-003', '2026-10-25 15:20:00', 3, 2, 2,  9390000.00, N'Nhập thay thế từ Zuellig Pharma tháng 10',   '2026-10-25 15:20:00', '2026-10-25 15:50:00'),
    (6, N'PN-202611-001', '2026-11-09 09:00:00', 4, 1, 2,  5660000.00, N'Nhập bổ sung Efferalgan, Omeprazol, Betadine','2026-11-09 09:00:00', '2026-11-09 09:20:00'),
    (7, N'PN-202611-002', '2026-11-22 13:30:00', 2, 2, 2,  2993000.00, N'Nhập bổ sung lượng nhỏ Aspirin & Penicillin','2026-11-22 13:30:00', '2026-11-22 14:00:00'),
    (8, N'PN-202611-003', '2026-11-28 16:40:00', 1, 2, 1,  4430000.00, N'Phiếu nháp cuối tháng 11 chờ kiểm hàng',     '2026-11-28 16:40:00', NULL);
SET IDENTITY_INSERT dbo.PhieuNhap OFF;

-- ==============================================================================
-- 6. CHI TIẾT PHIẾU NHẬP (dbo.ChiTietPhieuNhap — 26 dòng; tuân thủ BR01)
-- ==============================================================================
SET IDENTITY_INSERT dbo.ChiTietPhieuNhap ON;
INSERT INTO dbo.ChiTietPhieuNhap
    (ChiTietPhieuNhapId, PhieuNhapId, ThuocId, SoLo, NgaySanXuat, HanSuDung, SoLuong, DonGiaNhap)
VALUES
    -- PN #1 (Completed = 12,110,000)
    (1,  1,  1, N'LOT-PA-2609A',  '2026-01-10', '2027-03-15', 100,  45000.00),
    (2,  1,  2, N'LOT-EF-2609A',  '2025-12-01', '2026-12-18',  50,  32000.00),
    (3,  1,  3, N'LOT-AS-2609A',  '2025-11-15', '2026-11-15',  40,  22000.00),
    (4,  1,  4, N'LOT-AM-2609A',  '2026-02-01', '2026-12-22',  60,  38000.00),
    (5,  1, 11, N'LOT-EN-2609A',  '2025-10-01', '2026-10-25',  30,  95000.00),
    -- PN #2 (Completed = 8,390,000)
    (6,  2,  5, N'LOT-AU-2609A',  '2026-03-01', '2027-06-30',  40, 140000.00),
    (7,  2,  6, N'LOT-PE-2609A',  '2025-12-10', '2026-11-22',  30,  28000.00),
    (8,  2,  7, N'LOT-AML-2609A', '2026-01-15', '2027-05-20',  50,  24000.00),
    (9,  2,  9, N'LOT-OM-2609A',  '2025-11-01', '2026-11-10',  25,  30000.00),
    -- PN #3 (Completed = 13,050,000)
    (10, 3,  1, N'LOT-PA-2610B',  '2026-05-01', '2027-11-30', 120,  46000.00),
    (11, 3,  8, N'LOT-LO-2610A',  '2026-02-20', '2026-12-26',  45,  52000.00),
    (12, 3, 10, N'LOT-SM-2610A',  '2026-03-10', '2027-01-15',  35,  82000.00),
    (13, 3, 12, N'LOT-BE-2610A',  '2026-04-01', '2027-02-10',  40,  58000.00),
    -- PN #4 (Cancelled = 2,470,000 — không sinh LoThuoc)
    (14, 4,  3, N'LOT-AS-CAN',    '2026-04-01', '2027-09-01',  50,  23000.00),
    (15, 4, 13, N'LOT-BT-CAN',    '2026-05-01', '2027-10-01',  30,  44000.00),
    -- PN #5 (Completed = 9,390,000)
    (16, 5,  4, N'LOT-AM-2610B',  '2026-06-01', '2027-08-15',  80,  39000.00),
    (17, 5,  7, N'LOT-AML-2610B', '2026-06-15', '2027-09-30',  60,  24500.00),
    (18, 5, 11, N'LOT-EN-2610B',  '2026-05-20', '2027-10-20',  50,  96000.00),
    -- PN #6 (Completed = 5,660,000)
    (19, 6,  2, N'LOT-EF-2611B',  '2026-07-01', '2027-12-31',  70,  33000.00),
    (20, 6,  9, N'LOT-OM-2611B',  '2026-07-10', '2028-01-15',  50,  31000.00),
    (21, 6, 13, N'LOT-BT-2611A',  '2026-06-01', '2027-07-30',  40,  45000.00),
    -- PN #7 (Completed = 2,993,000)
    (22, 7,  3, N'LOT-AS-2611B',  '2026-08-01', '2028-02-28',  15,  23000.00),
    (23, 7,  6, N'LOT-PE-2611B',  '2026-08-15', '2028-03-15',  12,  29000.00),
    (24, 7, 13, N'LOT-BT-2611B',  '2026-09-01', '2028-06-30',  50,  46000.00),
    -- PN #8 (Draft = 4,430,000 — chưa sinh LoThuoc)
    (25, 8,  5, N'LOT-AU-2611D',  '2026-09-01', '2028-05-01',  20, 142000.00),
    (26, 8,  8, N'LOT-LO-2611D',  '2026-09-10', '2028-04-15',  30,  53000.00);
SET IDENTITY_INSERT dbo.ChiTietPhieuNhap OFF;

-- ==============================================================================
-- 7. LÔ THUỐC (dbo.LoThuoc — 22 dòng từ 6 phiếu nhập Completed)
--    Phân bố tại mốc 2026-12-01:
--      - Active (TrangThai=1): 16 lô (gồm 3 lô cận date <= 30 ngày: #2, #4, #11;
--        2 lô cận date 31–90 ngày: #12, #13; 11 lô hạn dài; đủ lô tách FEFO)
--      - Depleted (TrangThai=2): 2 lô (#8, #19)
--      - Expired (TrangThai=3):  2 lô (#3, #7) — còn tồn để Admin duyệt xuất hủy ở PXH #2
--      - Disposed (TrangThai=4): 2 lô (#5, #9) — đã hủy qua PXH #1
-- ==============================================================================
SET IDENTITY_INSERT dbo.LoThuoc ON;
INSERT INTO dbo.LoThuoc
    (LoThuocId, ThuocId, PhieuNhapId, SoLo, NgaySanXuat, HanSuDung, SoLuongNhapBanDau, SoLuongTon, GiaNhapLichSu, TrangThai, CreatedAt)
VALUES
    (1,   1, 1, N'LOT-PA-2609A',  '2026-01-10', '2027-03-15', 100,  65,  45000.00, 1, '2026-09-10 10:00:00'),
    (2,   2, 1, N'LOT-EF-2609A',  '2025-12-01', '2026-12-18',  50,  22,  32000.00, 1, '2026-09-10 10:00:00'),
    (3,   3, 1, N'LOT-AS-2609A',  '2025-11-15', '2026-11-15',  40,  15,  22000.00, 3, '2026-09-10 10:00:00'),
    (4,   4, 1, N'LOT-AM-2609A',  '2026-02-01', '2026-12-22',  60,  18,  38000.00, 1, '2026-09-10 10:00:00'),
    (5,  11, 1, N'LOT-EN-2609A',  '2025-10-01', '2026-10-25',  30,   0,  95000.00, 4, '2026-09-10 10:00:00'),
    (6,   5, 2, N'LOT-AU-2609A',  '2026-03-01', '2027-06-30',  40,  30, 140000.00, 1, '2026-09-22 14:45:00'),
    (7,   6, 2, N'LOT-PE-2609A',  '2025-12-10', '2026-11-22',  30,  10,  28000.00, 3, '2026-09-22 14:45:00'),
    (8,   7, 2, N'LOT-AML-2609A', '2026-01-15', '2027-05-20',  50,   0,  24000.00, 2, '2026-09-22 14:45:00'),
    (9,   9, 2, N'LOT-OM-2609A',  '2025-11-01', '2026-11-10',  25,   0,  30000.00, 4, '2026-09-22 14:45:00'),
    (10,  1, 3, N'LOT-PA-2610B',  '2026-05-01', '2027-11-30', 120, 120,  46000.00, 1, '2026-10-08 09:15:00'),
    (11,  8, 3, N'LOT-LO-2610A',  '2026-02-20', '2026-12-26',  45,  25,  52000.00, 1, '2026-10-08 09:15:00'),
    (12, 10, 3, N'LOT-SM-2610A',  '2026-03-10', '2027-01-15',  35,  20,  82000.00, 1, '2026-10-08 09:15:00'),
    (13, 12, 3, N'LOT-BE-2610A',  '2026-04-01', '2027-02-10',  40,  12,  58000.00, 1, '2026-10-08 09:15:00'),
    (14,  4, 5, N'LOT-AM-2610B',  '2026-06-01', '2027-08-15',  80,  80,  39000.00, 1, '2026-10-25 15:50:00'),
    (15,  7, 5, N'LOT-AML-2610B', '2026-06-15', '2027-09-30',  60,  48,  24500.00, 1, '2026-10-25 15:50:00'),
    (16, 11, 5, N'LOT-EN-2610B',  '2026-05-20', '2027-10-20',  50,  36,  96000.00, 1, '2026-10-25 15:50:00'),
    (17,  2, 6, N'LOT-EF-2611B',  '2026-07-01', '2027-12-31',  70,  70,  33000.00, 1, '2026-11-09 09:20:00'),
    (18,  9, 6, N'LOT-OM-2611B',  '2026-07-10', '2028-01-15',  50,  42,  31000.00, 1, '2026-11-09 09:20:00'),
    (19, 13, 6, N'LOT-BT-2611A',  '2026-06-01', '2027-07-30',  40,   0,  45000.00, 2, '2026-11-09 09:20:00'),
    (20,  3, 7, N'LOT-AS-2611B',  '2026-08-01', '2028-02-28',  15,  15,  23000.00, 1, '2026-11-22 14:00:00'),
    (21,  6, 7, N'LOT-PE-2611B',  '2026-08-15', '2028-03-15',  12,  12,  29000.00, 1, '2026-11-22 14:00:00'),
    (22, 13, 7, N'LOT-BT-2611B',  '2026-09-01', '2028-06-30',  50,  45,  46000.00, 1, '2026-11-22 14:00:00');
SET IDENTITY_INSERT dbo.LoThuoc OFF;

-- ==============================================================================
-- 8. PHIẾU XUẤT HỦY (dbo.PhieuXuatHuy — 3 dòng: Completed, Draft, Cancelled)
-- ==============================================================================
SET IDENTITY_INSERT dbo.PhieuXuatHuy ON;
INSERT INTO dbo.PhieuXuatHuy
    (PhieuXuatHuyId, MaPhieuXuatHuy, NgayLap, NguoiLapId, NguoiDuyetId, NgayDuyet, LyDoHuy, TrangThai, TongGiaTriThietHai, GhiChu, CreatedAt, UpdatedAt)
VALUES
    (1, N'PXH-202611-001', '2026-11-20 09:00:00', 2, 1,    '2026-11-20 14:30:00', N'Hủy lô thuốc hết hạn tháng 10–11/2026 theo biên bản GPP', 2, 1380000.00, N'Đã tiêu hủy đúng quy trình có Admin duyệt', '2026-11-20 09:00:00', '2026-11-20 14:30:00'),
    (2, N'PXH-202611-002', '2026-11-25 10:15:00', 2, NULL, NULL,                  N'Lô Aspirin & Penicillin V quá hạn giữa tháng 11',          1,  610000.00, N'Phiếu nháp chờ Admin phê duyệt (BR04)',      '2026-11-25 10:15:00', NULL),
    (3, N'PXH-202610-001', '2026-10-30 16:00:00', 2, NULL, NULL,                  N'Kiểm nhầm lô Paracetamol còn hạn dài',                    3,  225000.00, N'Đã hủy phiếu nháp do kiểm nhầm lô',          '2026-10-30 16:00:00', '2026-10-30 16:20:00');
SET IDENTITY_INSERT dbo.PhieuXuatHuy OFF;

-- ==============================================================================
-- 9. CHI TIẾT XUẤT HỦY (dbo.ChiTietXuatHuy — 5 dòng)
-- ==============================================================================
SET IDENTITY_INSERT dbo.ChiTietXuatHuy ON;
INSERT INTO dbo.ChiTietXuatHuy (ChiTietXuatHuyId, PhieuXuatHuyId, LoThuocId, SoLuongHuy, DonGiaVonLichSu)
VALUES
    (1, 1,  5, 12, 95000.00),
    (2, 1,  9,  8, 30000.00),
    (3, 2,  3, 15, 22000.00),
    (4, 2,  7, 10, 28000.00),
    (5, 3,  1,  5, 45000.00);
SET IDENTITY_INSERT dbo.ChiTietXuatHuy OFF;

-- ==============================================================================
-- [PHẦN TV2 — CHỜ GHÉP ~75 DÒNG CHO 5 BẢNG KHÁCH HÀNG, ĐƠN RX & HÓA ĐƠN]
-- Lưu ý đồng bộ FK nối từ TV2 -> TV1:
--   • ThuocId hợp lệ:   1..13 (Active), 14 (Inactive)
--   • LoThuocId hợp lệ: 1..22 (Active còn tồn: 1,2,4,6,10,11,12,13,14,15,16,17,18,20,21,22;
--                              Expired: 3,7; Depleted: 8,19; Disposed: 5,9)
-- ==============================================================================

COMMIT TRANSACTION;
GO
