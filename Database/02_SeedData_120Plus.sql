-- ==============================================================================
-- BTL MI4090 — PHARMACY MANAGEMENT SYSTEM (GPP)
-- File: 02_SeedData_120Plus.sql
-- Description: Historical 3-month seed data (09/2026 - 12/2026) across 18 3NF tables.
--              Unified file: 190 rows total matching hand-calculated BC01-BC05 reports.
-- ReferenceDate for report verification: 2026-12-01
-- ==============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

-- ==============================================================================
-- 1. USERS (dbo.[User] — 5 rows: 4 TV1 + 1 TV2)
--    Sample credentials (PBKDF2-SHA256, 100,000 iterations):
--      admin     -> Admin@123
--      kho01     -> Kho@123
--      banhang01 -> BanHang@123
--      nv_nghi   -> Locked@123 (IsActive = 0 — test locked account guard)
--      banhang02 -> BanHang@123
-- ==============================================================================
SET IDENTITY_INSERT dbo.[User] ON;
INSERT INTO dbo.[User]
    (UserId, UserCode, Username, PasswordHash, FullName, PhoneNumber, Email, Address, Role, IsActive, CreatedAt)
VALUES
    (1, N'ND001', N'admin',     N'PBKDF2-SHA256$100000$0zmpMArJwifsOIE6BLvFqA==$TNoNANv0qir2T/na7nyzfcFmDbdOepx60aDWdHx8KKI=', N'Nguyễn Quản Trị',  N'0901000001', N'admin@nhathuocgpp.vn',     N'Hai Bà Trưng, Hà Nội', 1, 1, '2026-09-01 08:00:00'),
    (2, N'ND002', N'kho01',     N'PBKDF2-SHA256$100000$7OW1sUt3iMAeSr1KGTXAFA==$u2w6GMIWiXakqNtASsZSmiGdQLX01So9JKVXr5XoZeM=', N'Trần Thủ Kho',     N'0901000002', N'kho01@nhathuocgpp.vn',     N'Đống Đa, Hà Nội',      2, 1, '2026-09-01 08:00:00'),
    (3, N'ND003', N'banhang01', N'PBKDF2-SHA256$100000$t6xe3T8VB8lX2Iosgo/TLQ==$Rca4ah1UX5on1e0jKRN7JVOD9fQy6FnHqTi46OfJ+TE=', N'Lê Dược Sĩ',       N'0901000003', N'banhang01@nhathuocgpp.vn', N'Cầu Giấy, Hà Nội',     3, 1, '2026-09-01 08:00:00'),
    (4, N'ND004', N'nv_nghi',   N'PBKDF2-SHA256$100000$Dly6iUxixsBtnFptnNqfgQ==$OgrETYc/YZQnRBIXBDgzWDNqPIMkazp8qKbn0687cP4=', N'Phạm Nghỉ Việc',   N'0901000004', N'nvnghi@nhathuocgpp.vn',    N'Thanh Xuân, Hà Nội',   3, 0, '2026-09-01 08:00:00'),
    (5, N'ND005', N'banhang02', N'PBKDF2-SHA256$100000$/eNxQin5C4zCS+V/Wo9x1A==$DWt0yQP4h4t2QhHPaR+NdRQA7P3Im4W2rt5dtnFFxoA=', N'Phạm Dược Sĩ Nam', N'0901000005', N'banhang02@nhathuocgpp.vn', N'Đống Đa, Hà Nội',      3, 1, '2026-09-01 08:00:00');
SET IDENTITY_INSERT dbo.[User] OFF;

-- ==============================================================================
-- 2. DRUG CATEGORIES (dbo.DrugCategory — 6 rows)
-- ==============================================================================
SET IDENTITY_INSERT dbo.DrugCategory ON;
INSERT INTO dbo.DrugCategory (DrugCategoryId, GroupCode, GroupName, Description, IsActive, CreatedAt)
VALUES
    (1, N'NT01', N'Giảm đau - Hạ sốt',      N'Thuốc giảm đau, hạ sốt, kháng viêm thông dụng',        1, '2026-09-01 08:10:00'),
    (2, N'NT02', N'Kháng sinh (Rx)',         N'Kháng sinh điều trị nhiễm khuẩn bắt buộc có đơn',      1, '2026-09-01 08:10:00'),
    (3, N'NT03', N'Tim mạch - Huyết áp',     N'Thuốc điều trị tăng huyết áp và bệnh lý tim mạch',     1, '2026-09-01 08:10:00'),
    (4, N'NT04', N'Tiêu hóa',                N'Thuốc dạ dày, men tiêu hóa, bù nước điện giải',        1, '2026-09-01 08:10:00'),
    (5, N'NT05', N'Vitamin & Khoáng chất',   N'Vitamin tổng hợp và thực phẩm bổ sung đề kháng',       1, '2026-09-01 08:10:00'),
    (6, N'NT06', N'Da liễu & Sát khuẩn',     N'Dung dịch sát khuẩn ngoài da và thuốc bôi da liễu',    1, '2026-09-01 08:10:00');
SET IDENTITY_INSERT dbo.DrugCategory OFF;

-- ==============================================================================
-- 3. SUPPLIERS (dbo.Supplier — 5 rows; CurrentDebt = Completed Imports - Completed Debt Payments)
-- ==============================================================================
SET IDENTITY_INSERT dbo.Supplier ON;
INSERT INTO dbo.Supplier
    (SupplierId, SupplierCode, SupplierName, TaxCode, PhoneNumber, Email, Address, CurrentDebt, IsActive, CreatedAt)
VALUES
    (1, N'NCC01', N'Công ty CP Dược phẩm Hậu Giang (DHG)',      N'1800156801', N'02923891433', N'contact@dhgpharma.com.vn', N'288 Bis Nguyễn Văn Cừ, Cần Thơ',       15160000.00, 1, '2026-09-01 08:15:00'),
    (2, N'NCC02', N'Công ty CP Traphaco Miền Bắc',               N'0100108656', N'02436815068', N'sales@traphaco.com.vn',    N'75 Yên Ninh, Ba Đình, Hà Nội',          6383000.00, 1, '2026-09-01 08:15:00'),
    (3, N'NCC03', N'Công ty TNHH Phân phối Dược Zuellig Pharma', N'0301431187', N'02839102650', N'orders@zuellig.com.vn',    N'Khu Công nghiệp Tân Bình, TP.HCM',      5390000.00, 1, '2026-09-01 08:15:00'),
    (4, N'NCC04', N'Công ty CP Dược phẩm Imexpharm',             N'1400384433', N'02773851941', N'info@imexpharm.com.vn',    N'Số 4 Đường 30/4, Cao Lãnh, Đồng Tháp',  5660000.00, 1, '2026-09-01 08:15:00'),
    (5, N'NCC05', N'Công ty Dược Minh Tâm (Ngừng hợp tác)',      N'0109988776', N'02435556666', N'old@minhtam.vn',           N'Long Biên, Hà Nội',                           0.00, 0, '2026-09-01 08:15:00');
SET IDENTITY_INSERT dbo.Supplier OFF;

-- ==============================================================================
-- 4. DRUGS (dbo.Drug — 14 rows; covers OTC/Rx, allergens BR07, low stock, inactive)
-- ==============================================================================
SET IDENTITY_INSERT dbo.Drug ON;
INSERT INTO dbo.Drug
    (DrugId, DrugCode, DrugName, DrugCategoryId, ActiveIngredient, Unit, ListPrice, MinimumStockLevel, IsPrescriptionOnly, IsActive, CreatedAt)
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
SET IDENTITY_INSERT dbo.Drug OFF;

-- ==============================================================================
-- 5. IMPORT RECEIPTS (dbo.ImportReceipt — 8 rows: 6 Completed, 1 Draft, 1 Cancelled)
-- ==============================================================================
SET IDENTITY_INSERT dbo.ImportReceipt ON;
INSERT INTO dbo.ImportReceipt
    (ImportReceiptId, ImportReceiptCode, DocumentDate, SupplierId, CreatedByUserId, Status, TotalImportAmount, Notes, CreatedAt, UpdatedAt)
VALUES
    (1, N'PN-202609-001', '2026-09-10 09:30:00', 1, 2, 2, 12110000.00, N'Nhập kho đầu kỳ tháng 09 từ DHG',            '2026-09-10 09:30:00', '2026-09-10 10:00:00'),
    (2, N'PN-202609-002', '2026-09-22 14:15:00', 2, 2, 2,  8390000.00, N'Bổ sung kháng sinh & tim mạch tháng 09',     '2026-09-22 14:15:00', '2026-09-22 14:45:00'),
    (3, N'PN-202610-001', '2026-10-08 08:45:00', 1, 2, 2, 13050000.00, N'Nhập lô mới Paracetamol, tiêu hóa, vitamin', '2026-10-08 08:45:00', '2026-10-08 09:15:00'),
    (4, N'PN-202610-002', '2026-10-18 10:00:00', 3, 2, 3,  2470000.00, N'Hủy phiếu: chứng từ NCC sai quy cách đóng',  '2026-10-18 10:00:00', '2026-10-18 11:00:00'),
    (5, N'PN-202610-003', '2026-10-25 15:20:00', 3, 2, 2,  9390000.00, N'Nhập thay thế từ Zuellig Pharma tháng 10',   '2026-10-25 15:20:00', '2026-10-25 15:50:00'),
    (6, N'PN-202611-001', '2026-11-09 09:00:00', 4, 1, 2,  5660000.00, N'Nhập bổ sung Efferalgan, Omeprazol, Betadine','2026-11-09 09:00:00', '2026-11-09 09:20:00'),
    (7, N'PN-202611-002', '2026-11-22 13:30:00', 2, 2, 2,  2993000.00, N'Nhập bổ sung lượng nhỏ Aspirin & Penicillin','2026-11-22 13:30:00', '2026-11-22 14:00:00'),
    (8, N'PN-202611-003', '2026-11-28 16:40:00', 1, 2, 1,  4430000.00, N'Phiếu nháp cuối tháng 11 chờ kiểm hàng',     '2026-11-28 16:40:00', NULL);
SET IDENTITY_INSERT dbo.ImportReceipt OFF;

-- ==============================================================================
-- 6. IMPORT RECEIPT ITEMS (dbo.ImportReceiptItem — 26 rows; satisfies BR01)
-- ==============================================================================
SET IDENTITY_INSERT dbo.ImportReceiptItem ON;
INSERT INTO dbo.ImportReceiptItem
    (ImportReceiptItemId, ImportReceiptId, DrugId, BatchNumber, ManufactureDate, ExpiryDate, Quantity, UnitImportPrice)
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
    -- PN #4 (Cancelled = 2,470,000 — does not generate DrugBatch)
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
    -- PN #8 (Draft = 4,430,000 — no DrugBatch yet)
    (25, 8,  5, N'LOT-AU-2611D',  '2026-09-01', '2028-05-01',  20, 142000.00),
    (26, 8,  8, N'LOT-LO-2611D',  '2026-09-10', '2028-04-15',  30,  53000.00);
SET IDENTITY_INSERT dbo.ImportReceiptItem OFF;

-- ==============================================================================
-- 7. DRUG BATCHES (dbo.DrugBatch — 22 rows from 6 Completed ImportReceipts)
--    Snapshot at 2026-12-01:
--      - Active (Status=1):   16 batches (3 near-expiry <= 30d: #2, #4, #11;
--                             2 near-expiry 31-90d: #12, #13; 11 long-shelf-life)
--      - Depleted (Status=2): 2 batches (#8, #19)
--      - Expired (Status=3):  2 batches (#3, #7) — awaiting Admin disposal in PXH #2
--      - Disposed (Status=4): 2 batches (#5, #9) — disposed in PXH #1
-- ==============================================================================
SET IDENTITY_INSERT dbo.DrugBatch ON;
INSERT INTO dbo.DrugBatch
    (DrugBatchId, DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate, InitialQuantity, QuantityOnHand, HistoricalCostPrice, Status, CreatedAt)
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
SET IDENTITY_INSERT dbo.DrugBatch OFF;

-- ==============================================================================
-- 8. DISPOSAL RECEIPTS (dbo.DisposalReceipt — 3 rows: Completed, Draft, Cancelled)
-- ==============================================================================
SET IDENTITY_INSERT dbo.DisposalReceipt ON;
INSERT INTO dbo.DisposalReceipt
    (DisposalReceiptId, DisposalReceiptCode, DocumentDate, CreatedByUserId, ApprovedByUserId, ApprovedAt, DisposalReason, Status, TotalLossAmount, Notes, CreatedAt, UpdatedAt)
VALUES
    (1, N'PXH-202611-001', '2026-11-20 09:00:00', 2, 1,    '2026-11-20 14:30:00', N'Hủy lô thuốc hết hạn tháng 10–11/2026 theo biên bản GPP', 2, 1380000.00, N'Đã tiêu hủy đúng quy trình có Admin duyệt', '2026-11-20 09:00:00', '2026-11-20 14:30:00'),
    (2, N'PXH-202611-002', '2026-11-25 10:15:00', 2, NULL, NULL,                  N'Lô Aspirin & Penicillin V quá hạn giữa tháng 11',          1,  610000.00, N'Phiếu nháp chờ Admin phê duyệt (BR04)',      '2026-11-25 10:15:00', NULL),
    (3, N'PXH-202610-001', '2026-10-30 16:00:00', 2, NULL, NULL,                  N'Kiểm nhầm lô Paracetamol còn hạn dài',                    3,  225000.00, N'Đã hủy phiếu nháp do kiểm nhầm lô',          '2026-10-30 16:00:00', '2026-10-30 16:20:00');
SET IDENTITY_INSERT dbo.DisposalReceipt OFF;

-- ==============================================================================
-- 9. DISPOSAL RECEIPT ITEMS (dbo.DisposalReceiptItem — 5 rows)
-- ==============================================================================
SET IDENTITY_INSERT dbo.DisposalReceiptItem ON;
INSERT INTO dbo.DisposalReceiptItem (DisposalReceiptItemId, DisposalReceiptId, DrugBatchId, DisposedQuantity, HistoricalCostPrice)
VALUES
    (1, 1,  5, 12, 95000.00),
    (2, 1,  9,  8, 30000.00),
    (3, 2,  3, 15, 22000.00),
    (4, 2,  7, 10, 28000.00),
    (5, 3,  1,  5, 45000.00);
SET IDENTITY_INSERT dbo.DisposalReceiptItem OFF;

-- ==============================================================================
-- 9B. SUPPLIER DEBT PAYMENTS (dbo.SupplierDebtPayment — 4 rows: 3 Completed, 1 Cancelled)
-- ==============================================================================
SET IDENTITY_INSERT dbo.SupplierDebtPayment ON;
INSERT INTO dbo.SupplierDebtPayment
    (SupplierDebtPaymentId, PaymentCode, SupplierId, CreatedByUserId, PaymentDate, PaymentAmount,
     PaymentMethod, ReferenceNumber, Status, CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt)
VALUES
    (1, N'PCN-202609-001', 1, 2, '2026-09-25 10:00:00', 10000000.00, 2, N'UNC-DHG-260925', 2, NULL, NULL, NULL, N'Thanh toán đợt 1 cho PN-202609-001', '2026-09-25 10:00:00', NULL),
    (2, N'PCN-202610-001', 2, 2, '2026-10-15 14:30:00',  5000000.00, 2, N'UNC-TRA-261015', 2, NULL, NULL, NULL, N'Thanh toán một phần công nợ tháng 09', '2026-10-15 14:30:00', NULL),
    (3, N'PCN-202611-001', 3, 1, '2026-11-18 09:15:00',  4000000.00, 1, N'PT-ZUE-261118',  2, NULL, NULL, NULL, N'Thanh toán tiền mặt công nợ Zuellig', '2026-11-18 09:15:00', NULL),
    (4, N'PCN-202611-002', 4, 2, '2026-11-26 16:00:00',  2000000.00, 2, N'UNC-IMP-ERR',    3, N'Nhập nhầm số tài khoản thụ hưởng', 1, '2026-11-26 16:30:00', N'Phiếu đã hủy trong 24h', '2026-11-26 16:00:00', '2026-11-26 16:30:00');
SET IDENTITY_INSERT dbo.SupplierDebtPayment OFF;

-- ==============================================================================
-- 10. CUSTOMERS (dbo.Customer — 12 rows; all 4 tiers, KH004=99pts BVA, 2 allergens BR07)
-- ==============================================================================
SET IDENTITY_INSERT dbo.Customer ON;
INSERT INTO dbo.Customer
    (CustomerId, CustomerCode, FullName, PhoneNumber, Email, Address, DateOfBirth, LoyaltyPoints, MemberTier, AllergyHistory, CreatedAt)
VALUES
    ( 1, N'KH001', N'Nguyễn Minh Anh', N'0911000001', N'minhanh@gmail.com', N'Hai Bà Trưng, Hà Nội', '1995-03-14',   45, 1, NULL, '2026-09-01 09:00:00'),
    ( 2, N'KH002', N'Trần Quốc Bảo', N'0911000002', N'quocbao@gmail.com', N'Đống Đa, Hà Nội', '1988-07-22',  240, 2, NULL, '2026-09-01 09:05:00'),
    ( 3, N'KH003', N'Lê Thị Cẩm Vân', N'0911000003', N'camvan@gmail.com', N'Cầu Giấy, Hà Nội', '1992-11-05',   60, 1, N'Penicillin', '2026-09-02 09:10:00'),
    ( 4, N'KH004', N'Phạm Hoàng Dũng', N'0911000004', N'hoangdung@gmail.com', N'Thanh Xuân, Hà Nội', '1990-01-19',   99, 1, NULL, '2026-09-02 09:15:00'),
    ( 5, N'KH005', N'Hoàng Thu Hà', N'0911000005', N'thuha@gmail.com', N'Hoàn Kiếm, Hà Nội', '1985-05-30',  310, 2, NULL, '2026-09-03 10:00:00'),
    ( 6, N'KH006', N'Vũ Đức Huy', N'0911000006', N'duchuy@gmail.com', N'Ba Đình, Hà Nội', '1980-09-12',  620, 3, NULL, '2026-09-04 10:10:00'),
    ( 7, N'KH007', N'Đặng Thị Lan Anh', N'0911000007', N'lananh@gmail.com', N'Tây Hồ, Hà Nội', '1994-12-08',  180, 2, N'Aspirin', '2026-09-05 10:20:00'),
    ( 8, N'KH008', N'Bùi Quang Minh', N'0911000008', N'quangminh@gmail.com', N'Long Biên, Hà Nội', '1978-04-25',  740, 3, NULL, '2026-09-06 10:30:00'),
    ( 9, N'KH009', N'Đỗ Thị Ngọc Mai', N'0911000009', N'ngocmai@gmail.com', N'Hoàng Mai, Hà Nội', '1983-08-17',  850, 3, NULL, '2026-09-07 11:00:00'),
    (10, N'KH010', N'Ngô Thành Nam', N'0911000010', N'thanhnam@gmail.com', N'Nam Từ Liêm, Hà Nội', '1975-02-03', 1250, 4, NULL, '2026-09-08 11:10:00'),
    (11, N'KH011', N'Dương Thị Phương', N'0911000011', N'phuongduong@gmail.com', N'Bắc Từ Liêm, Hà Nội', '1982-06-21', 1480, 4, NULL, '2026-09-09 11:20:00'),
    (12, N'KH012', N'Tạ Văn Sơn', N'0911000012', N'vanson@gmail.com', N'Hà Đông, Hà Nội', '1996-10-11',   30, 1, NULL, '2026-09-10 11:30:00');
SET IDENTITY_INSERT dbo.Customer OFF;

-- ==============================================================================
-- 11. PRESCRIPTIONS (dbo.Prescription — 6 rows: 3 Fulfilled, 2 Pending valid, 1 Expired)
-- ==============================================================================
SET IDENTITY_INSERT dbo.Prescription ON;
INSERT INTO dbo.Prescription
    (PrescriptionId, PrescriptionCode, CustomerId, CreatedByUserId, PrescribingDoctor, MedicalFacility, Diagnosis, PrescriptionDate, ExpiryDate, DocumentDate, Status, Notes, CreatedAt, UpdatedAt)
VALUES
    (1, N'DT-202609-001',  2, 3, N'BS. Nguyễn Hùng Cường', N'Bệnh viện Bạch Mai', N'Viêm họng cấp nhiễm khuẩn', '2026-09-23', '2026-09-28', '2026-09-23 09:00:00', 2, N'Đã cấp phát theo HD-202609-002', '2026-09-23 09:00:00', '2026-09-24 10:15:00'),
    (2, N'DT-202610-001',  6, 3, N'BS. Trần Minh Đức', N'Bệnh viện Tim Hà Nội', N'Tăng huyết áp nguyên phát độ 1', '2026-10-26', '2026-10-31', '2026-10-26 10:00:00', 2, N'Đã cấp phát theo HD-202610-002', '2026-10-26 10:00:00', '2026-10-27 14:10:00'),
    (3, N'DT-202611-001', 11, 3, N'BS. Lê Thanh Tùng', N'Bệnh viện Hữu Nghị Việt Đức', N'Viêm xoang cấp & tăng huyết áp', '2026-11-10', '2026-11-15', '2026-11-10 09:30:00', 2, N'Đã cấp phát theo HD-202611-002', '2026-11-10 09:30:00', '2026-11-12 10:30:00'),
    (4, N'DT-202611-002',  8, 5, N'BS. Phạm Văn Khoa', N'PK Đa khoa Medlatec', N'Theo dõi tăng huyết áp định kỳ', '2026-11-28', '2026-12-03', '2026-11-28 08:45:00', 1, N'Còn hạn tại mốc 01/12/2026 — chờ cấp', '2026-11-28 08:45:00', NULL),
    (5, N'DT-202611-003',  9, 3, N'BS. Hoàng Mai Anh', N'Bệnh viện E Trung ương', N'Viêm phế quản cấp', '2026-11-30', '2026-12-05', '2026-11-30 14:20:00', 1, N'Còn hạn tại mốc 01/12/2026 — chờ cấp', '2026-11-30 14:20:00', NULL),
    (6, N'DT-202611-004',  5, 5, N'BS. Vũ Hải Nam', N'Bệnh viện Thanh Nhàn', N'Viêm tai giữa cấp (đã quá hạn)', '2026-11-10', '2026-11-15', '2026-11-10 11:00:00', 3, N'Hết hạn sau 5 ngày — dùng test BR06', '2026-11-10 11:00:00', '2026-11-16 08:00:00');
SET IDENTITY_INSERT dbo.Prescription OFF;

-- ==============================================================================
-- 12. PRESCRIPTION ITEMS (dbo.PrescriptionItem — 12 rows; 100% IsPrescriptionOnly=1)
-- ==============================================================================
SET IDENTITY_INSERT dbo.PrescriptionItem ON;
INSERT INTO dbo.PrescriptionItem (PrescriptionItemId, PrescriptionId, DrugId, PrescribedQuantity, Dosage)
VALUES
    ( 1, 1, 4, 22, N'Uống 1 viên x 3 lần/ngày sau ăn'),
    ( 2, 1, 5, 10, N'Uống 1 viên x 2 lần/ngày sau ăn'),
    ( 3, 2, 7, 62, N'Uống 1 viên buổi sáng mỗi ngày'),
    ( 4, 2, 8, 10, N'Uống 1 viên buổi tối nếu huyết áp tăng'),
    ( 5, 3, 4, 20, N'Uống 1 viên x 3 lần/ngày trong 7 ngày'),
    ( 6, 3, 8, 20, N'Uống 1 viên/ngày cố định buổi sáng'),
    ( 7, 4, 7,  6, N'Uống 1 viên buổi sáng'),
    ( 8, 4, 8,  4, N'Uống 1 viên buổi sáng'),
    ( 9, 5, 4,  8, N'Uống 1 viên x 2 lần/ngày sau ăn'),
    (10, 5, 5,  4, N'Uống 1 viên x 2 lần/ngày sau ăn'),
    (11, 6, 5,  3, N'Uống 1 viên x 2 lần/ngày'),
    (12, 6, 6,  4, N'Uống trước ăn 30 phút x 2 lần/ngày');
SET IDENTITY_INSERT dbo.PrescriptionItem OFF;

-- ==============================================================================
-- 13. INVOICES (dbo.Invoice — 18 rows: 14 Completed, 2 Draft, 2 Cancelled)
-- ==============================================================================
SET IDENTITY_INSERT dbo.Invoice ON;
INSERT INTO dbo.Invoice
    (InvoiceId, InvoiceCode, DocumentDate, CreatedByUserId, CustomerId, PrescriptionId, Subtotal, DiscountAmount, TotalAmount,
     DiscountStrategyCode, PaymentMethod, EarnedPoints, Status, CancelledByUserId, CancelledAt, CancelReason, Notes, CreatedAt, UpdatedAt)
VALUES
    ( 1, N'HD-202609-001', '2026-09-12 09:30:00', 3, 1, NULL, 1034000.00, 0.00, 1034000.00, N'NONE', 1, 103, 2, NULL, NULL, NULL, N'Bán lẻ OTC Paracetamol & Efferalgan', '2026-09-12 09:30:00', '2026-09-12 09:30:00'),
    ( 2, N'HD-202609-002', '2026-09-24 10:15:00', 3, 2, 1, 3060000.00, 91800.00, 2968200.00, N'MEMBER_TIER', 2, 296, 2, NULL, NULL, NULL, N'Cấp phát thuốc kê đơn theo DT-202609-001', '2026-09-24 10:15:00', '2026-09-24 10:15:00'),
    ( 3, N'HD-202609-003', '2026-09-26 15:00:00', 5, 5, NULL, 1034000.00, 31020.00, 1002980.00, N'MEMBER_TIER', 1, 100, 2, NULL, NULL, NULL, N'Bán lẻ OTC khách Silver', '2026-09-26 15:00:00', '2026-09-26 15:00:00'),
    ( 4, N'HD-202609-004', '2026-09-29 11:20:00', 3, NULL, NULL, 969000.00, 0.00, 969000.00, N'NONE', 1, 0, 2, NULL, NULL, NULL, N'Bán lẻ OTC khách vãng lai', '2026-09-29 11:20:00', '2026-09-29 11:20:00'),
    ( 5, N'HD-202609-005', '2026-09-28 11:00:00', 3, 4, NULL, 291000.00, 0.00, 291000.00, N'NONE', 1, 29, 3, 1, '2026-09-28 13:00:00', N'Khách đổi ý không lấy hàng trong 2h', N'Đã hủy — loại khỏi BC03/BC05', '2026-09-28 11:00:00', '2026-09-28 13:00:00'),
    ( 6, N'HD-202610-001', '2026-10-10 09:45:00', 3, 3, NULL, 1231000.00, 0.00, 1231000.00, N'NONE', 1, 123, 2, NULL, NULL, NULL, N'Bán OTC an toàn cho KH dị ứng Penicillin', '2026-10-10 09:45:00', '2026-10-10 09:45:00'),
    ( 7, N'HD-202610-002', '2026-10-27 14:10:00', 3, 6, 2, 2356000.00, 117800.00, 2238200.00, N'MEMBER_TIER', 2, 223, 2, NULL, NULL, NULL, N'Cấp phát Rx DT-202610-001 — tách 2 lô FEFO (#8 & #15)', '2026-10-27 14:10:00', '2026-10-27 14:10:00'),
    ( 8, N'HD-202610-003', '2026-10-28 10:30:00', 5, 8, NULL, 1510000.00, 75500.00, 1434500.00, N'MEMBER_TIER', 3, 143, 2, NULL, NULL, NULL, N'Bán lẻ OTC khách Gold', '2026-10-28 10:30:00', '2026-10-28 10:30:00'),
    ( 9, N'HD-202610-004', '2026-10-29 16:00:00', 1, 9, NULL, 1302000.00, 65100.00, 1236900.00, N'BULK_ORDER', 2, 123, 2, NULL, NULL, NULL, N'Đơn lớn OTC áp BulkOrder 5% (>= 1.000.000đ)', '2026-10-29 16:00:00', '2026-10-29 16:00:00'),
    (10, N'HD-202610-005', '2026-10-31 11:15:00', 5, 10, NULL, 1540000.00, 123200.00, 1416800.00, N'MEMBER_TIER', 2, 141, 2, NULL, NULL, NULL, N'Bán OTC khách VIP giảm 8%', '2026-10-31 11:15:00', '2026-10-31 11:15:00'),
    (11, N'HD-202610-006', '2026-10-30 17:00:00', 5, 4, NULL, 360000.00, 0.00, 360000.00, N'NONE', 1, 0, 1, NULL, NULL, NULL, N'Hóa đơn nháp cuối tháng 10 — loại khỏi BC03/BC05', '2026-10-30 17:00:00', NULL),
    (12, N'HD-202611-001', '2026-11-11 09:00:00', 3, 7, NULL, 1540000.00, 46200.00, 1493800.00, N'MEMBER_TIER', 1, 149, 2, NULL, NULL, NULL, N'Bán OTC an toàn cho KH dị ứng Aspirin', '2026-11-11 09:00:00', '2026-11-11 09:00:00'),
    (13, N'HD-202611-002', '2026-11-12 10:30:00', 3, 11, 3, 2540000.00, 203200.00, 2336800.00, N'MEMBER_TIER', 2, 233, 2, NULL, NULL, NULL, N'Cấp phát thuốc Rx theo DT-202611-001 (VIP 8%)', '2026-11-12 10:30:00', '2026-11-12 10:30:00'),
    (14, N'HD-202611-003', '2026-11-24 15:40:00', 5, 12, NULL, 1700000.00, 85000.00, 1615000.00, N'BULK_ORDER', 2, 161, 2, NULL, NULL, NULL, N'Đơn lớn OTC tách 2 lô FEFO (#19 & #22), BulkOrder 5%', '2026-11-24 15:40:00', '2026-11-24 15:40:00'),
    (15, N'HD-202611-004', '2026-11-27 14:00:00', 3, NULL, NULL, 508000.00, 0.00, 508000.00, N'NONE', 1, 0, 2, NULL, NULL, NULL, N'Bán lẻ OTC khách vãng lai cuối tháng 11', '2026-11-27 14:00:00', '2026-11-27 14:00:00'),
    (16, N'HD-202611-005', '2026-11-20 10:00:00', 5, 5, NULL, 530000.00, 15900.00, 514100.00, N'MEMBER_TIER', 1, 51, 3, 1, '2026-11-20 14:00:00', N'Lập nhầm số lượng thuốc — Admin hủy trong 4h', N'Đã hủy — loại khỏi BC03/BC05', '2026-11-20 10:00:00', '2026-11-20 14:00:00'),
    (17, N'HD-202611-006', '2026-11-29 16:45:00', 3, 1, NULL, 234000.00, 0.00, 234000.00, N'NONE', 1, 0, 1, NULL, NULL, NULL, N'Hóa đơn nháp chờ khách xác nhận — loại khỏi BC03/BC05', '2026-11-29 16:45:00', NULL),
    (18, N'HD-202611-007', '2026-11-30 22:00:00', 5, 2, NULL, 582000.00, 17460.00, 564540.00, N'MEMBER_TIER', 2, 56, 2, NULL, NULL, NULL, N'HĐ hoàn tất trong 24h tính tại mốc 01/12 (dùng cho IT02/IT06)', '2026-11-30 22:00:00', '2026-11-30 22:00:00');
SET IDENTITY_INSERT dbo.Invoice OFF;

-- ==============================================================================
-- 14. INVOICE ITEMS (dbo.InvoiceItem — 36 rows; exact match with DrugId, DrugBatchId & HistoricalCostPrice)
--     Stock conservation: SUM(Completed Quantity) == InitialQuantity - QuantityOnHand across all 13 sold batches!
-- ==============================================================================
SET IDENTITY_INSERT dbo.InvoiceItem ON;
INSERT INTO dbo.InvoiceItem
    (InvoiceItemId, InvoiceId, DrugId, DrugBatchId, Quantity, HistoricalUnitPrice, HistoricalCostPrice)
VALUES
    ( 1,  1,  1,  1, 10,  65000.00,  45000.00),
    ( 2,  1,  2,  2,  8,  48000.00,  32000.00),
    ( 3,  2,  4,  4, 22,  55000.00,  38000.00),
    ( 4,  2,  5,  6, 10, 185000.00, 140000.00),
    ( 5,  3,  1,  1, 10,  65000.00,  45000.00),
    ( 6,  3,  2,  2,  8,  48000.00,  32000.00),
    ( 7,  4,  1,  1,  9,  65000.00,  45000.00),
    ( 8,  4,  2,  2,  8,  48000.00,  32000.00),
    ( 9,  5,  1,  1,  3,  65000.00,  45000.00),
    (10,  5,  2,  2,  2,  48000.00,  32000.00),
    (11,  6, 10, 12,  5, 115000.00,  82000.00),
    (12,  6, 12, 13,  8,  82000.00,  58000.00),
    (13,  7,  7,  8, 50,  38000.00,  24000.00),
    (14,  7,  7, 15, 12,  38000.00,  24500.00),
    (15,  8, 10, 12,  6, 115000.00,  82000.00),
    (16,  8, 12, 13, 10,  82000.00,  58000.00),
    (17,  9, 11, 16,  6, 135000.00,  96000.00),
    (18,  9, 12, 13,  6,  82000.00,  58000.00),
    (19, 10, 11, 16,  8, 135000.00,  96000.00),
    (20, 10, 10, 12,  4, 115000.00,  82000.00),
    (21, 11,  1, 10,  2,  65000.00,  46000.00),
    (22, 11, 10, 12,  2, 115000.00,  82000.00),
    (23, 12,  9, 18,  4,  45000.00,  31000.00),
    (24, 12, 13, 19, 20,  68000.00,  45000.00),
    (25, 13,  4,  4, 20,  55000.00,  38000.00),
    (26, 13,  8, 11, 20,  72000.00,  52000.00),
    (27, 14, 13, 19, 20,  68000.00,  45000.00),
    (28, 14, 13, 22,  5,  68000.00,  46000.00),
    (29, 15, 12, 13,  4,  82000.00,  58000.00),
    (30, 15,  9, 18,  4,  45000.00,  31000.00),
    (31, 16,  1, 10,  4,  65000.00,  46000.00),
    (32, 16, 11, 16,  2, 135000.00,  96000.00),
    (33, 17,  2, 17,  3,  48000.00,  33000.00),
    (34, 17,  9, 18,  2,  45000.00,  31000.00),
    (35, 18,  1,  1,  6,  65000.00,  45000.00),
    (36, 18,  2,  2,  4,  48000.00,  32000.00);
SET IDENTITY_INSERT dbo.InvoiceItem OFF;

-- ==============================================================================
-- 16. PROMOTIONS (dbo.Promotion — 4 rows — BFD 2.4, BR14)
-- Covers active (% capped & fixed), expired, and soft-locked promotions
-- ==============================================================================
SET IDENTITY_INSERT dbo.Promotion ON;
INSERT INTO dbo.Promotion
    (PromotionId, PromotionCode, ProgramName, DiscountType, DiscountValue, MaxDiscountAmount, MinOrderAmount,
     StartDate, EndDate, IsActive, Description, CreatedAt)
VALUES
    (1, N'KM-THANG11-10',  N'Ưu đãi sức khỏe cuối năm (-10%, tối đa 120.000đ)', 1,    10.00, 120000.00, 200000.00, '2026-11-01', '2026-12-31', 1, N'Áp dụng hóa đơn từ 200.000đ trong tháng 11–12/2026.',       '2026-11-01 08:00:00'),
    (2, N'KM-GIAM50K',     N'Giảm trực tiếp 50.000đ cho đơn từ 500.000đ',       2, 50000.00,      NULL, 500000.00, '2026-10-15', '2026-12-31', 1, N'Khuyến mãi giảm tiền cố định cho hóa đơn mua lẻ lớn.',     '2026-10-15 08:00:00'),
    (3, N'KM-TRUNGTHU-15', N'Khuyến mãi Trung Thu 2026 (-15%, tối đa 150.000đ)',1,    15.00, 150000.00, 300000.00, '2026-09-01', '2026-09-30', 1, N'Chương trình đã hết hiệu lực cuối tháng 09/2026.',         '2026-09-01 08:00:00'),
    (4, N'KM-NOIBO-20',    N'Ưu đãi nội bộ tạm ngừng (-20%, tối đa 200.000đ)',  1,    20.00, 200000.00, 100000.00, '2026-11-01', '2026-12-31', 0, N'Chương trình đang khóa mềm để kiểm thử BR14.',             '2026-11-01 08:00:00');
SET IDENTITY_INSERT dbo.Promotion OFF;

-- ==============================================================================
-- 17 & 18. RETURN RECEIPTS & ITEMS (dbo.ReturnReceipt & dbo.ReturnReceiptItem — 4 rows — BR15)
-- PDT-202611-001 (Completed, RestockToInventory=0) & PDT-202611-002 (Draft, RestockToInventory=1):
-- Preserves 100% TV1 DrugBatch stock balance and covers both Return & Exchange types
-- ==============================================================================
SET IDENTITY_INSERT dbo.ReturnReceipt ON;
INSERT INTO dbo.ReturnReceipt
    (ReturnReceiptId, ReturnDocumentCode, OriginalInvoiceId, CustomerId, CreatedByUserId, DocumentDate,
     TransactionType, Reason, TotalRefundAmount, Status, Notes, CreatedAt, UpdatedAt)
VALUES
    (1, N'PDT-202611-001', 15, NULL, 3, '2026-11-29 10:00:00', 1, N'Vỏ hộp móp nhẹ, khách trả 1 hộp trong vòng 2 ngày (không nhập lại kho bán)', 45000.00, 2, N'Hoàn tiền mặt trực tiếp cho khách vãng lai (RestockToInventory = 0)', '2026-11-29 10:00:00', '2026-11-29 10:00:00'),
    (2, N'PDT-202611-002', 14,   12, 5, '2026-11-26 09:30:00', 2, N'Khách đề nghị đổi 2 hộp nguyên tem sang quy cách mới',                       136000.00, 1, N'Phiếu nháp chờ xác nhận (loại khỏi BC03/BC05)',                       '2026-11-26 09:30:00', NULL);
SET IDENTITY_INSERT dbo.ReturnReceipt OFF;

SET IDENTITY_INSERT dbo.ReturnReceiptItem ON;
INSERT INTO dbo.ReturnReceiptItem
    (ReturnReceiptItemId, ReturnReceiptId, DrugId, DrugBatchId, ReturnedQuantity, HistoricalRefundUnitPrice, RestockToInventory)
VALUES
    (1, 1,  9, 18, 1, 45000.00, 0),
    (2, 2, 13, 22, 2, 68000.00, 1);
SET IDENTITY_INSERT dbo.ReturnReceiptItem OFF;

COMMIT TRANSACTION;
GO
