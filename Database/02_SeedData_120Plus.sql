-- ==============================================================================
-- BTL MI4090 — PHARMACY MANAGEMENT SYSTEM (GPP)
-- File: 02_SeedData_120Plus.sql
-- Description: Crawled dataset from nhathuoclongchau.com.vn (100 drugs, 10 categories, 100 active FEFO batches).
-- ==============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

-- 1. USERS (dbo.[User] — 5 rows)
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

-- 2. DRUG CATEGORIES (dbo.DrugCategory — 10 rows)
SET IDENTITY_INSERT dbo.DrugCategory ON;
INSERT INTO dbo.DrugCategory (DrugCategoryId, GroupCode, GroupName, Description, IsActive, CreatedAt)
VALUES
    (1, N'NT01', N'Thuốc dị ứng', N'Danh mục Thuốc dị ứng crawl từ Nhà thuốc Long Châu', 1, '2026-12-01 08:00:00'),
    (2, N'NT02', N'Thuốc giải độc, khử độc và hỗ trợ cai nghiện', N'Danh mục Thuốc giải độc, khử độc và hỗ trợ cai nghiện crawl từ Nhà thuốc Long Châu', 1, '2026-12-01 08:00:00'),
    (3, N'NT03', N'Thuốc da liễu', N'Danh mục Thuốc da liễu crawl từ Nhà thuốc Long Châu', 1, '2026-12-01 08:00:00'),
    (4, N'NT04', N'Miếng dán, cao xoa, dầu', N'Danh mục Miếng dán, cao xoa, dầu crawl từ Nhà thuốc Long Châu', 1, '2026-12-01 08:00:00'),
    (5, N'NT05', N'Cơ - xương - khớp', N'Danh mục Cơ - xương - khớp crawl từ Nhà thuốc Long Châu', 1, '2026-12-01 08:00:00'),
    (6, N'NT06', N'Thuốc bổ & vitamin', N'Danh mục Thuốc bổ & vitamin crawl từ Nhà thuốc Long Châu', 1, '2026-12-01 08:00:00'),
    (7, N'NT07', N'Thuốc giảm đau, hạ sốt, kháng viêm', N'Danh mục Thuốc giảm đau, hạ sốt, kháng viêm crawl từ Nhà thuốc Long Châu', 1, '2026-12-01 08:00:00'),
    (8, N'NT08', N'Thuốc hô hấp', N'Danh mục Thuốc hô hấp crawl từ Nhà thuốc Long Châu', 1, '2026-12-01 08:00:00'),
    (9, N'NT09', N'Thuốc kháng sinh, kháng nấm', N'Danh mục Thuốc kháng sinh, kháng nấm crawl từ Nhà thuốc Long Châu', 1, '2026-12-01 08:00:00'),
    (10, N'NT10', N'Thuốc Mắt, Tai, Mũi, Họng', N'Danh mục Thuốc Mắt, Tai, Mũi, Họng crawl từ Nhà thuốc Long Châu', 1, '2026-12-01 08:00:00');
SET IDENTITY_INSERT dbo.DrugCategory OFF;

-- 3. SUPPLIERS (dbo.Supplier — 5 rows)
SET IDENTITY_INSERT dbo.Supplier ON;
INSERT INTO dbo.Supplier
    (SupplierId, SupplierCode, SupplierName, TaxCode, PhoneNumber, Email, Address, CurrentDebt, IsActive, CreatedAt)
VALUES
    (1, N'NCC01', N'Công ty CP Dược phẩm Hậu Giang (DHG)',      N'1800156801', N'02923891433', N'contact@dhgpharma.com.vn', N'288 Bis Nguyễn Văn Cừ, Cần Thơ',       93565500.00, 1, '2026-09-01 08:15:00'),
    (2, N'NCC02', N'Công ty CP Traphaco Miền Bắc',               N'0100108656', N'02436815068', N'sales@traphaco.com.vn',    N'75 Yên Ninh, Ba Đình, Hà Nội',          76180125.00, 1, '2026-09-01 08:15:00'),
    (3, N'NCC03', N'Công ty TNHH Phân phối Dược Zuellig Pharma', N'0301431187', N'02839102650', N'orders@zuellig.com.vn',    N'Khu Công nghiệp Tân Bình, TP.HCM',      109291500.00, 1, '2026-09-01 08:15:00'),
    (4, N'NCC04', N'Công ty CP Dược phẩm Imexpharm',             N'1400384433', N'02773851941', N'info@imexpharm.com.vn',    N'Số 4 Đường 30/4, Cao Lãnh, Đồng Tháp',  106926000.00, 1, '2026-09-01 08:15:00'),
    (5, N'NCC05', N'Công ty Dược Minh Tâm (Ngừng hợp tác)',      N'0109988776', N'02435556666', N'old@minhtam.vn',           N'Long Biên, Hà Nội',                           0.00, 0, '2026-09-01 08:15:00');
SET IDENTITY_INSERT dbo.Supplier OFF;

-- 4. DRUGS (dbo.Drug — 100 rows crawled from Long Chau)
SET IDENTITY_INSERT dbo.Drug ON;
INSERT INTO dbo.Drug
    (DrugId, DrugCode, Barcode, DrugName, DrugCategoryId, ActiveIngredient, Unit, ListPrice, MinimumStockLevel, StorageCondition, IsReturnable, IsActive, CreatedAt)
VALUES
    (1, N'TH001', N'00033509', N'CLORPHENIRAMIN 4MG KHÁNH HÒA 10X20', 1, N'Clorpheniramin maleat 4mg', N'Hộp', 20000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (2, N'TH002', N'00000614', N'ALLERPHAST 180MG MEBIPHAR 1X10', 1, N'Fexofenadin Hydroclorid 180mg', N'Hộp', 27000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (3, N'TH003', N'00030191', N'HISTALONG - L 5MG DR.REDDY''S 2X10', 1, N'Levocetirizine 5mg', N'Hộp', 38000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (4, N'TH004', N'A042300000187', N'EXOPADIN 60MG TRƯỜNG THỌ 3X10', 1, N'Fexofenadin Hydroclorid 60mg', N'Hộp', 60000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (5, N'TH005', N'00033571', N'CETIRIZIN 10MG TRƯỜNG THỌ 10X10', 1, N'Cetirizin 10mg', N'Hộp', 40000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (6, N'TH006', N'00033097', N'CETIRIZINE STADA 10MG 10X10', 1, N'Cetirizin 10mg', N'Hộp', 47000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (7, N'TH007', N'00051747', N'A.T LORATADIN 10MG AN THIÊN 10X10', 1, N'Loratadine 10mg', N'Hộp', 40000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (8, N'TH008', N'00051017', N'TELFOR 30MG DHG 2X10', 1, N'Fexofenadin Hydroclorid 30mg', N'Hộp', 34000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (9, N'TH009', N'00500832', N'VOMINA PLUS 50MG MEDIPHARCO 25X4', 1, N'Dimenhydrinate 50mg', N'Hộp', 100000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (10, N'TH010', N'00028530', N'FEFASDIN 60 KHAPHARCO 10X10', 1, N'Fexofenadin Hydroclorid 60mg', N'Hộp', 85000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (11, N'TH011', N'00053912', N'DESLOTID 5MG OPV 10X10', 1, N'Desloratadine 5mg', N'Hộp', 170000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (12, N'TH012', N'00048141', N'FEXOFENADINE HYDROCHLORIDE 180MG AN THIÊN 3X10', 1, N'Fexofenadin Hydroclorid 180mg', N'Hộp', 75000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (13, N'TH013', N'00005497', N'OHNO 12V - VIÊN NHAI CAI NGHIỆN THUỐC LÁ', 2, N'Nicotine 2mg, Natri hydro carbonat 30mg, Sorbitol 65mg, Aspartame 1.5mg, Menthol natural 2.5mg, Magnesium chloride 63mg', N'Hộp', 43500.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (14, N'TH014', N'00051045', N'POVIDON IODIN 10% S.PHARM 20ML', 3, N'Povidon iodin 10% w/v', N'Hộp', 8500.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (15, N'TH015', N'00502568', N'KETOCONAZOL 2% MEDIPHARCO 10G', 3, N'Ketoconazol 20mg', N'Hộp', 11000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (16, N'TH016', N'00500237', N'PROMETHAZIN CREAM 2% MEDIPHARCO 10G', 3, N'Promethazine 100mg', N'Hộp', 11000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (17, N'TH017', N'00033149', N'LIFEDOVATE CREAM 0.05% HADIPHAR 10G', 3, N'Clobetasone butyrate 0.05% (kl/kl)', N'Tuýp', 35000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (18, N'TH018', N'00032608', N'BIROXIME CREAM 1% Y-MED 20G', 3, N'Clotrimazol 10mg', N'Tuýp', 27000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (19, N'TH019', N'00029311', N'LEOPOVIDONE 10% LEOPARD 15ML', 3, N'Povidone-iodine 10%', N'Chai', 16000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (20, N'TH020', N'00029312', N'PVP - IODINE 10% DANAPHA 1 CHAI 20ML', 3, N'Povidone-iodine 10%', N'Chai', 8500.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (21, N'TH021', N'00053146', N'NƯỚC OXY GIÀ 3% HD PHARMA 50ML', 3, N'Hydrogen peroxyd (50%) 3g', N'Chai', 3000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (22, N'TH022', N'00050986', N'NIZORAL CREAM STADA 15G', 3, N'Ketoconazole 20mg', N'Hộp', 78750.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (23, N'TH023', N'00050108', N'POVIDONE 10% AGIMEXPHARM 20ML', 3, N'Povidon Iod 10%', N'Hộp', 6000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (24, N'TH024', N'00040640', N'SULFADIAZIN BẠC 1% MEDIPHARCO 20G', 3, N'Sulfadiazin bạc 1% w/w', N'Hộp', 25000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (25, N'TH025', N'00038969', N'XANH METHYLEN 1% HÓA DƯỢC 17ML', 3, N'Xanh Methylen 0.1g', N'Lọ', 15500.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (26, N'TH026', N'00053402', N'DUNG DỊCH VOLTOGEL PAIN RELIEF GIÚP GIẢM ĐAU, BẦM TÍM, BONG GÂN 100ML', 4, N'Menthol 7.5g, Camphor 3g, Methyl salicylate 2.25g, Panthenol 375mg, Tinh dầu ngải cứu , Tinh dầu thiên niên kiện , Ethanol , Nước tinh khiết', N'Hộp', 86000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (27, N'TH027', N'00052820', N'GEL NÓNG CON LĂN MASSAGE GỪNG - NGẢI - QUẾ LIGPRO 100ML', 4, N'Tinh dầu gừng , Tinh dầu ngải cứu , Tinh dầu quế , Tinh dầu ớt , Tinh dầu dừa , Tinh dầu đinh hương , Bạc hà , Methyl salicylate , Menthol , Nước', N'Hộp', 169000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (28, N'TH028', N'00033095', N'CAO XOA SAO VÀNG DANAPHA 16G', 4, N'Camphor 4.128 , Menthol 0.656 , Tinh dầu bạc hà 2 , Tinh dầu tràm 1.408 , Tinh dầu đinh hương 0.144 , Tinh dầu quế 0.224, Tá dược vừa đủ 16', N'Hộp', 29000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (29, N'TH029', N'00002233', N'DẦU GỪNG THÁI DƯƠNG 24ML', 4, N'Gừng 12g, Tinh dầu bạc hà 0.96ml, Methyl salicylate 4.8g, Long não 0.48ml, Tinh dầu quế 0.48ml, Tinh dầu hương nhu 0.24ml, Menthol 6.96g, Tinh dầu tràm 0.96ml', N'Chai', 80000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (30, N'TH030', N'00050178', N'CAO SAO VÀNG TW3 6 LỌ X 17G', 4, N'Long não 584.16mg, Menthol 33.66mg, Tinh dầu bạc hà 178.22mg, Tinh dầu tràm 643.56mg, Hương nhu trắng 56.44mg, Tinh dầu quế 56.44mg', N'Hộp', 228000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (31, N'TH031', N'00049164', N'SALONPAS DICLOFENAC PATCH HISAMITSU 15 GÓI X 2 MIẾNG', 4, N'Diclofenac Sodium 15mg', N'Hộp', 675000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (32, N'TH032', N'00002249', N'DẦU KHUYNH DIỆP OPC 12 CHAI X 25ML', 4, N'Eucalyptol 12.44g', N'Hộp', 996000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (33, N'TH033', N'00009920', N'SALONPAS LINIMENT HISAMITSU 50ML - LĂN', 4, N'Methyl salicylate 2640mg, Thymol 250mg, Vitamin E 50mg, Nonoyl vanillylamide 6mg, Tinh dầu bạc hà 50mg, Menthol 200mg, Camphor 1500mg', N'Chai', 34000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (34, N'TH034', N'00009915', N'SALONPAS PAIN RELIEF PATCH HISAMITSU 5 MIẾNG', 4, N'Methyl salicylate 10%, L-menthol 3%', N'Hộp', 45000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (35, N'TH035', N'00009602', N'SALONPAS GEL HISAMITSU 30G', 4, N'Menthol 7%, Methyl salicylate 15%', N'Tuýp', 46000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (36, N'TH036', N'00002254', N'DẦU NÓNG MẶT TRỜI OPC 60ML', 4, N'Methyl salicylate 6.21, Tinh dầu quế 0.11, Tinh dầu bạc hà 2.48, Gừng 0.63, Camphor 2.1', N'Chai', 68000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (37, N'TH037', N'00002226', N'CỒN XOA BÓP AN TRIỆU 60ML', 4, N'Đinh hương 4.5g, Bạc hà 0.9g, Đại hồi 2.7g, Quế 3.6g, Nhũ hương 2.34g, Huyết Giác 1.8g', N'Chai', 26000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (38, N'TH038', N'00053034', N'CALCI-D USA-NIC 10X10', 5, N'Calci carbonat 518mg, Vitamin D3 100iu', N'Hộp', 185000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (39, N'TH039', N'00047373', N'THUỐC VIÊN VAI GÁY ABIPHA 3X10', 5, N'Hoàng kỳ 720mg, Xích thược 720mg, Khương hoạt 720mg, Khương hoàng 720mg, Phòng phong 720mg, Đương quy 720mg, Cam thảo 240mg, Can khương 400mg', N'Hộp', 180000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (40, N'TH040', N'00501891', N'XƯƠNG KHỚP TRƯỜNG PHÚC 2X10', 5, N'Phòng phong 400mg, Độc hoạt 600mg, Tang ký sinh 400mg, Tần giao 400mg, Tế tân 400mg, Bạch linh 400mg, Ngưu tất (Rễ) 400mg, Đỗ trọng 400mg, Bạch thược 400mg, Quế chi 400mg, Đảng Sâm 400mg, Sinh Địa...', N'Hộp', 105000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (41, N'TH041', N'00022043', N'CALCID SOFT USA - NIC PHARMA 10X10', 5, N'Calci carbonat 518mg, Vitamin D3 100iu', N'Hộp', 185000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (42, N'TH042', N'00018614', N'NATECAL D3 ITALFARMACO 60V', 5, N'Calcium 600mg, Cholecalciferol 400IU', N'Hộp', 260000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (43, N'TH043', N'00007853', N'VIARTRILS 1.5G ROTTAPHARM 30 GÓI', 5, N'Glucosamin sulfate 1500mg', N'Hộp', 480000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (44, N'TH044', N'00001518', N'CALCIUM 500MG HASAN 20V', 5, N'Calci lactat 2940mg, Calci carbonat 300mg', N'Tuýp', 46000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (45, N'TH045', N'00001431', N'BRIOZCAL 3X10', 5, N'Calci carbonat 1.25g, Cholecalciferol 125iu', N'Hộp', 117900.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (46, N'TH046', N'00001403', N'BONLUTIN 4X15', 5, N'Fish oil 500mg, Glucosamine 500mg, Chondroitin sulfate 11.1mg', N'Hộp', 360000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (47, N'TH047', N'00016477', N'PHONG TÊ THẤP BÀ GIẰNG 400V', 5, N'Ngưu tất (Rễ) 12mg, Đỗ trọng 14mg, Đương quy 14mg, Mã tiền chế 14mg, Quế chi 0.8mg, Thương truật 16mg, Độc hoạt 16mg, Thổ phục linh 20mg', N'Hộp', 100000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (48, N'TH048', N'00014728', N'CALCIUM 500MG STELLA 20V', 5, N'Calcium 500mg', N'Tuýp', 70000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (49, N'TH049', N'00013776', N'CALDIHASAN 1250MG/125IU HASAN 3X10', 5, N'Calci carbonat 1250mg, Cholecalciferol 125IU', N'Hộp', 27000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (50, N'TH050', N'00049483', N'CEELIN + Z UNITED 60ML', 6, N'Kẽm 10mg, Vitamin C 100mg', N'Hộp', 72000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (51, N'TH051', N'00029004', N'POKEMINE MEDISUN 20X10ML', 6, N'Sắt 50mg', N'Hộp', 150000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (52, N'TH052', N'00002794', N'ENERVON C UNITED 10X10', 6, N'Vitamin B12 5mcg, Vitamin B1 50mg, Vitamin B2 20mg, Vitamin B3 50mg, Vitamin B5 20mg, Vitamin B6 5mg, Vitamin C 500mg', N'Hộp', 229500.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (53, N'TH053', N'00047080', N'MYHEMO RELIV 3X10', 6, N'Acid folic 0.35mg, Sắt 100mg', N'Hộp', 165000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (54, N'TH054', N'00049621', N'VITAMIN A-D HDPHARMA 10X10', 6, N'Vitamin A 5000iu, Vitamin D3 400iu', N'Hộp', 32000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (55, N'TH055', N'00049065', N'MAZZGIN DHG PHARMA 10X10', 6, N'Magnesi lactat dihydrat 470mg, Vitamin B6 5mg', N'Hộp', 53550.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (56, N'TH056', N'00041155', N'CARDIOTON LIPA 6X10', 6, N'Ubidecarenone 30mg, D-alpha tocopherol 6.71mg', N'Hộp', 460000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (57, N'TH057', N'00500658', N'ZY-10 FORTE 100MG Y-MED 3X10', 6, N'Ubidecarenone 100mg', N'Hộp', 468000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (58, N'TH058', N'00033504', N'ORESOL 245 DOMESCO 20 GÓI', 6, N'Natri clorid 520mg, Natri citract dihydrat 580mg, Kali clorid 300mg, Glucose 2700mg', N'Hộp', 30000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (59, N'TH059', N'00009723', N'BEROCCA BAYER 10V', 6, N'Vitamin B1 15mg, Vitamin B2 15mg, Vitamin B6 10mg, Vitamin B12 0.01mg, Vitamin B3 50mg, Vitamin B5 23mg, Magnesia 100mg, Vitamin C 500mg, Calcium 100mg, Vitamin B8 0.15mg, Kẽm 10mg', N'Tuýp', 75000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (60, N'TH060', N'00008451', N'LONG HUYẾT PH 2X12 - TAN BẦM TÍM GIẢM PHÙ NỀ', 6, N'Cao khô huyết giác 280mg', N'Hộp', 47000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (61, N'TH061', N'00007678', N'UPSA-C 10V', 6, N'Vitamin C 1000mg', N'Tuýp', 37000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (62, N'TH062', N'00033763', N'ACTADOL 500MG MEDIPHARCO 10X10', 7, N'Paracetamol 500mg', N'Hộp', 50000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (63, N'TH063', N'00030902', N'TOVALGAN EF 500MG TRƯỜNG THỌ 5X4 SỦI', 7, N'Paracetamol 500mg', N'Hộp', 40000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (64, N'TH064', N'00030828', N'GLOTADOL 250MG ABBOTT 20 GÓI X 2.5G', 7, N'Paracetamol 250mg', N'Hộp', 48000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (65, N'TH065', N'00030829', N'GLOTADOL 150MG ABBOTT 20 GÓI X 2G', 7, N'Paracetamol 150mg', N'Hộp', 44000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (66, N'TH066', N'00051542', N'ALAXAN FR 325MG/200MG UNITED 10X10', 7, N'Paracetamol micronized 325mg, Ibuprofen 200mg', N'Hộp', 150000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (67, N'TH067', N'00050166', N'HAPACOL EVA GIẢM ĐAU BỤNG KINH DHG PHARMA 10X5', 7, N'Paracetamol 325mg, Ibuprofen 200mg', N'Hộp', 42000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (68, N'TH068', N'00049475', N'AMEFLU KHÔNG GÂY BUỒN NGỦ OPV 10X10', 7, N'Paracetamol 500mg, Phenylephrine hydrochloride 5mg, Caffeine 25mg', N'Hộp', 110000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (69, N'TH069', N'00503072', N'PANACTOL 150MG KHAPHARCO 48 GÓI X 1.5G', 7, N'Paracetamol 150mg', N'Hộp', 72000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (70, N'TH070', N'00033576', N'PANACTOL 500MG KHÁNH HÒA 10X10', 7, N'Paracetamol 500mg', N'Hộp', 40000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (71, N'TH071', N'00018235', N'GLOTADOL 650 ABBOTT 200V', 7, N'Acetaminophen 650mg', N'Hộp', 130000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (72, N'TH072', N'00503075', N'PANACTOL 250MG KHAPHARCO 48 GÓI X 1.5G', 7, N'Paracetamol 250mg', N'Hộp', 81600.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (73, N'TH073', N'00033094', N'ACETAB EXTRA AGIMEXPHARM 10X10', 7, N'Paracetamol 500mg, Cafein 65mg', N'Hộp', 51000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (74, N'TH074', N'00050548', N'HOASTEX-S OPC 30 GÓI X 5ML', 8, N'Húng chanh 2.5g, Núc nác 0.625g, Tinh dầu bạch đàn 6.64mg', N'Hộp', 102000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (75, N'TH075', N'00047186', N'ATILENE 2.5MG/5ML AN THIÊN 100ML', 8, N'Alimemazin tartrat 2.5mg', N'Hộp', 34000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (76, N'TH076', N'00046168', N'SIRO HOASTEX-S OPC 90ML', 8, N'Húng chanh 45.00g, Núc nác 11.25g, Tinh dầu bạch đàn 119.52mg', N'Chai', 53000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (77, N'TH077', N'00041206', N'DESLOTID OPV 60ML', 8, N'Desloratadin 0.5mg', N'Hộp', 65000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (78, N'TH078', N'00038628', N'SYNATURA SYRUP AHNGOOK 9 GÓI X 10ML', 8, N'Cao lá thường xuân 262.5mg, Hoàng liên (Thân rễ) 87.5mg', N'Hộp', 94500.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (79, N'TH079', N'00003786', N'HOASTEX OPC 90ML', 8, N'cineol 0.08, Húng chanh 45.00', N'Chai', 48000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (80, N'TH080', N'00007325', N'THUỐC HO NGƯỜI LỚN OPC 90ML', 8, N'cineol 18.00mg, Hoàng cầm 1.80 , Bạch linh 1.80 , Thiên môn đông 2.70 , Tang bạch bì 1.80 , Tiền hồ 1.80 , Bách bộ 2.79 , Cát cánh 1.80 , Tỳ bà lá 16.20 , Menthol 18.00mg, Cam thảo', N'Chai', 38000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (81, N'TH081', N'00014017', N'VIÊN NGẬM STREPSILS THROAT AND COUGH 2X12', 8, N'Ambroxol 15mg', N'Hộp', 55000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (82, N'TH082', N'00002353', N'DESLOTID OPV 30ML', 8, N'Desloratadin 0.5mg', N'Chai', 45000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (83, N'TH083', N'00016250', N'STAR BENKO OPV 2X12', 8, N'Benzalkonium 1mg', N'Hộp', 48000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (84, N'TH084', N'00021378', N'HOASTEX OPC 30 GÓI X 5ML', 8, N'Húng chanh 2.5g, cineol 4.625mg, Núc nác 0.625g', N'Hộp', 94000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (85, N'TH085', N'00029309', N'AMBROXOL DANAPHA 60ML', 8, N'Ambroxol hydroclorid 0.3% (kl/tt)', N'Hộp', 30000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (86, N'TH086', N'00049481', N'FUCAGI 500MG AGIMEXPHARM 1V', 9, N'Mebendazol 500mg', N'Hộp', 8000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (87, N'TH087', N'00030185', N'AGICLOVIR 5% AGIMEXPHARM', 9, N'Aciclovir 0.25g, Excipients q.s 5g', N'Tuýp', 10000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (88, N'TH088', N'00047190', N'FUGACAR 500MG LUSOMEDICAMENTA 1V', 9, N'Mebendazole 500mg', N'Hộp', 22000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (89, N'TH089', N'00500743', N'ATSIROX 1% AN THIEN 15G', 9, N'Ciclopiroxolamine 100mg', N'Hộp', 65000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (90, N'TH090', N'00008367', N'MEBENDAZOLE 500MG MEKOPHAR 1V', 9, N'Mebendazole 500mg', N'Hộp', 2200.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (91, N'TH091', N'00005450', N'NYST 25000IU OPC 10 GÓI', 9, N'Nystatin 25000iu', N'Hộp', 19000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (92, N'TH092', N'00003199', N'FUGACAR 500MG OLIC 1V', 9, N'Mebendazole 500mg', N'Hộp', 22000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (93, N'TH093', N'00021512', N'ALZENTAL 400MG SHINPOONG 1X1 - THUỐC TRỊ GIUN', 9, N'Albendazol 400mg', N'Hộp', 4000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (94, N'TH094', N'00021597', N'FUBENZON 500MG DHG 1X1', 9, N'Mebendazol 500mg', N'Hộp', 4500.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (95, N'TH095', N'00022092', N'MEBENDAZOL 500MG NAM HÀ 1V - GIUN NÚI', 9, N'Mebendazole 500mg', N'Hộp', 7000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (96, N'TH096', N'00031514', N'AZOLTEL 400MG STELLA 1X1', 9, N'Albendazol 400mg', N'Hộp', 5000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (97, N'TH097', N'00500102', N'SHAMPOO CICLOPIROX VCP 100ML - DẦU GỘI TRỊ NẤM', 9, N'Ciclopirox 1g', N'Hộp', 230000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (98, N'TH098', N'00048773', N'OTRERA 0.1% AN THIÊN 10ML', 10, N'Xylometazoline hydrochloride 0.1%', N'Hộp', 25000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (99, N'TH099', N'00047549', N'THUỐC VIÊM XOANG CAP ABIPHA 3X10', 10, N'Bạch chỉ 225mg, Thương nhĩ tử 300mg, Phòng phong 225mg, Hoàng kỳ 375mg, Tân di hoa 225mg, Bạc hà 75mg', N'Hộp', 105000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (100, N'TH100', N'00007748', N'V.ROHTO VITAMIN 13ML', 10, N'Natri chondroitin sulfat 13.0mg, Chlorphenamine 3.9mg, Vitamin B6 13.0mg, Vitamin E 6.5mg', N'Chai', 55000.00, 20, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (101, N'TH101', N'00033991', N'AMOXICILLIN 500MG DHG 10X10', 9, N'Amoxicillin 500mg', N'Hộp', 65000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00'),
    (102, N'TH102', N'00033992', N'SMECTA DIOSMECTITE 3G IPSEN 30 GÓI', 8, N'Diosmectite 3g', N'Hộp', 120000.00, 10, N'Thường', 1, 1, '2026-12-01 08:00:00');
SET IDENTITY_INSERT dbo.Drug OFF;

-- 5. IMPORT RECEIPTS (dbo.ImportReceipt — 5 Completed + 1 Draft)
SET IDENTITY_INSERT dbo.ImportReceipt ON;
INSERT INTO dbo.ImportReceipt
    (ImportReceiptId, ImportReceiptCode, DocumentDate, SupplierId, CreatedByUserId, Status, TotalImportAmount, Notes, CreatedAt, UpdatedAt)
VALUES
    (1, N'PN-202612-001', '2026-12-01 08:00:00', 1, 2, 2, 96445500.00, N'Nhập kho lô hàng ban đầu từ nhà cung cấp NCC01 (dữ liệu Long Châu + Amoxicillin)', '2026-12-01 08:00:00', '2026-12-01 08:00:00'),
    (2, N'PN-202612-002', '2026-12-01 09:00:00', 2, 2, 2, 80680125.00, N'Nhập kho lô hàng ban đầu từ nhà cung cấp NCC02 (dữ liệu Long Châu + Diosmectite)', '2026-12-01 09:00:00', '2026-12-01 09:00:00'),
    (3, N'PN-202612-003', '2026-12-01 10:00:00', 3, 2, 2, 109291500.00, N'Nhập kho lô hàng ban đầu từ nhà cung cấp NCC03 (dữ liệu Long Châu)', '2026-12-01 10:00:00', '2026-12-01 10:00:00'),
    (4, N'PN-202612-004', '2026-12-01 11:00:00', 4, 2, 2, 106926000.00, N'Nhập kho lô hàng ban đầu từ nhà cung cấp NCC04 (dữ liệu Long Châu)', '2026-12-01 11:00:00', '2026-12-01 11:00:00'),
    (5, N'PN-202612-005', '2026-12-01 14:00:00', 1, 2, 1, 300000.00, N'Phiếu nhập nháp chờ duyệt bổ sung lô TH001', '2026-12-01 14:00:00', '2026-12-01 14:00:00'),
    (6, N'PN-202609-001', '2026-09-05 08:00:00', 1, 2, 2, 930000.00, N'Nhập kho kỳ tháng 09/2026 (phục vụ theo dõi lô cận/hết hạn)', '2026-09-05 08:00:00', '2026-09-05 08:00:00');
SET IDENTITY_INSERT dbo.ImportReceipt OFF;

-- 6. IMPORT RECEIPT ITEMS (dbo.ImportReceiptItem — 100 rows)
SET IDENTITY_INSERT dbo.ImportReceiptItem ON;
INSERT INTO dbo.ImportReceiptItem
    (ImportReceiptItemId, ImportReceiptId, DrugId, BatchNumber, ManufactureDate, ExpiryDate, Quantity, UnitImportPrice)
VALUES
    (1, 1, 1, N'LC26-001', '2026-06-02', '2028-06-01', 40, 15000.00),
    (2, 2, 2, N'LC26-002', '2026-06-03', '2028-06-02', 50, 20250.00),
    (3, 3, 3, N'LC26-003', '2026-06-04', '2028-06-03', 60, 28500.00),
    (4, 4, 4, N'LC26-004', '2026-06-05', '2028-06-04', 70, 45000.00),
    (5, 1, 5, N'LC26-005', '2026-06-06', '2028-06-05', 80, 30000.00),
    (6, 2, 6, N'LC26-006', '2026-06-07', '2028-06-06', 30, 35250.00),
    (7, 3, 7, N'LC26-007', '2026-06-08', '2028-06-07', 40, 30000.00),
    (8, 4, 8, N'LC26-008', '2026-06-09', '2028-06-08', 50, 25500.00),
    (9, 1, 9, N'LC26-009', '2026-06-10', '2028-06-09', 60, 75000.00),
    (10, 2, 10, N'LC26-010', '2026-06-11', '2028-06-10', 70, 63750.00),
    (11, 3, 11, N'LC26-011', '2026-06-12', '2028-06-11', 80, 127500.00),
    (12, 4, 12, N'LC26-012', '2026-06-13', '2028-06-12', 30, 56250.00),
    (13, 1, 13, N'LC26-013', '2026-06-14', '2028-06-13', 40, 32625.00),
    (14, 2, 14, N'LC26-014', '2026-06-15', '2028-06-14', 50, 6375.00),
    (15, 3, 15, N'LC26-015', '2026-06-16', '2028-06-15', 60, 8250.00),
    (16, 4, 16, N'LC26-016', '2026-06-17', '2028-06-16', 70, 8250.00),
    (17, 1, 17, N'LC26-017', '2026-06-18', '2028-06-17', 80, 26250.00),
    (18, 2, 18, N'LC26-018', '2026-06-19', '2028-06-18', 30, 20250.00),
    (19, 3, 19, N'LC26-019', '2026-06-20', '2028-06-19', 40, 12000.00),
    (20, 4, 20, N'LC26-020', '2026-06-21', '2028-06-20', 50, 6375.00),
    (21, 1, 21, N'LC26-021', '2026-06-22', '2028-06-21', 60, 2250.00),
    (22, 2, 22, N'LC26-022', '2026-06-23', '2028-06-22', 70, 59062.50),
    (23, 3, 23, N'LC26-023', '2026-06-24', '2028-06-23', 80, 4500.00),
    (24, 4, 24, N'LC26-024', '2026-06-25', '2028-06-24', 30, 18750.00),
    (25, 1, 25, N'LC26-025', '2026-06-26', '2028-06-25', 40, 11625.00),
    (26, 2, 26, N'LC26-026', '2026-06-27', '2028-06-26', 50, 64500.00),
    (27, 3, 27, N'LC26-027', '2026-06-28', '2028-06-27', 60, 126750.00),
    (28, 4, 28, N'LC26-028', '2026-06-29', '2028-06-28', 70, 21750.00),
    (29, 1, 29, N'LC26-029', '2026-06-30', '2028-06-29', 80, 60000.00),
    (30, 2, 30, N'LC26-030', '2026-07-01', '2028-06-30', 30, 171000.00),
    (31, 3, 31, N'LC26-031', '2026-07-02', '2028-07-01', 40, 506250.00),
    (32, 4, 32, N'LC26-032', '2026-07-03', '2028-07-02', 50, 747000.00),
    (33, 1, 33, N'LC26-033', '2026-07-04', '2028-07-03', 60, 25500.00),
    (34, 2, 34, N'LC26-034', '2026-07-05', '2028-07-04', 70, 33750.00),
    (35, 3, 35, N'LC26-035', '2026-07-06', '2028-07-05', 80, 34500.00),
    (36, 4, 36, N'LC26-036', '2026-07-07', '2028-07-06', 30, 51000.00),
    (37, 1, 37, N'LC26-037', '2026-07-08', '2028-07-07', 40, 19500.00),
    (38, 2, 38, N'LC26-038', '2026-07-09', '2028-07-08', 50, 138750.00),
    (39, 3, 39, N'LC26-039', '2026-07-10', '2028-07-09', 60, 135000.00),
    (40, 4, 40, N'LC26-040', '2026-07-11', '2028-07-10', 70, 78750.00),
    (41, 1, 41, N'LC26-041', '2026-07-12', '2028-07-11', 80, 138750.00),
    (42, 2, 42, N'LC26-042', '2026-07-13', '2028-07-12', 30, 195000.00),
    (43, 3, 43, N'LC26-043', '2026-07-14', '2028-07-13', 40, 360000.00),
    (44, 4, 44, N'LC26-044', '2026-07-15', '2028-07-14', 50, 34500.00),
    (45, 1, 45, N'LC26-045', '2026-07-16', '2028-07-15', 60, 88425.00),
    (46, 2, 46, N'LC26-046', '2026-07-17', '2028-07-16', 70, 270000.00),
    (47, 3, 47, N'LC26-047', '2026-07-18', '2028-07-17', 80, 75000.00),
    (48, 4, 48, N'LC26-048', '2026-07-19', '2028-07-18', 30, 52500.00),
    (49, 1, 49, N'LC26-049', '2026-07-20', '2028-07-19', 40, 20250.00),
    (50, 2, 50, N'LC26-050', '2026-07-21', '2028-07-20', 50, 54000.00),
    (51, 3, 51, N'LC26-051', '2026-07-22', '2028-07-21', 60, 112500.00),
    (52, 4, 52, N'LC26-052', '2026-07-23', '2028-07-22', 70, 172125.00),
    (53, 1, 53, N'LC26-053', '2026-07-24', '2028-07-23', 80, 123750.00),
    (54, 2, 54, N'LC26-054', '2026-07-25', '2028-07-24', 30, 24000.00),
    (55, 3, 55, N'LC26-055', '2026-07-26', '2028-07-25', 40, 40162.50),
    (56, 4, 56, N'LC26-056', '2026-07-27', '2028-07-26', 50, 345000.00),
    (57, 1, 57, N'LC26-057', '2026-07-28', '2028-07-27', 60, 351000.00),
    (58, 2, 58, N'LC26-058', '2026-07-29', '2028-07-28', 70, 22500.00),
    (59, 3, 59, N'LC26-059', '2026-07-30', '2028-07-29', 80, 56250.00),
    (60, 4, 60, N'LC26-060', '2026-07-31', '2028-07-30', 30, 35250.00),
    (61, 1, 61, N'LC26-061', '2026-08-01', '2028-07-31', 40, 27750.00),
    (62, 2, 62, N'LC26-062', '2026-08-02', '2028-08-01', 50, 37500.00),
    (63, 3, 63, N'LC26-063', '2026-08-03', '2028-08-02', 60, 30000.00),
    (64, 4, 64, N'LC26-064', '2026-08-04', '2028-08-03', 70, 36000.00),
    (65, 1, 65, N'LC26-065', '2026-08-05', '2028-08-04', 80, 33000.00),
    (66, 2, 66, N'LC26-066', '2026-08-06', '2028-08-05', 30, 112500.00),
    (67, 3, 67, N'LC26-067', '2026-08-07', '2028-08-06', 40, 31500.00),
    (68, 4, 68, N'LC26-068', '2026-08-08', '2028-08-07', 50, 82500.00),
    (69, 1, 69, N'LC26-069', '2026-08-09', '2028-08-08', 60, 54000.00),
    (70, 2, 70, N'LC26-070', '2026-08-10', '2028-08-09', 70, 30000.00),
    (71, 3, 71, N'LC26-071', '2026-08-11', '2028-08-10', 80, 97500.00),
    (72, 4, 72, N'LC26-072', '2026-08-12', '2028-08-11', 30, 61200.00),
    (73, 1, 73, N'LC26-073', '2026-08-13', '2028-08-12', 40, 38250.00),
    (74, 2, 74, N'LC26-074', '2026-08-14', '2028-08-13', 50, 76500.00),
    (75, 3, 75, N'LC26-075', '2026-08-15', '2028-08-14', 60, 25500.00),
    (76, 4, 76, N'LC26-076', '2026-08-16', '2028-08-15', 70, 39750.00),
    (77, 1, 77, N'LC26-077', '2026-08-17', '2028-08-16', 80, 48750.00),
    (78, 2, 78, N'LC26-078', '2026-08-18', '2028-08-17', 30, 70875.00),
    (79, 3, 79, N'LC26-079', '2026-08-19', '2028-08-18', 40, 36000.00),
    (80, 4, 80, N'LC26-080', '2026-08-20', '2028-08-19', 50, 28500.00),
    (81, 1, 81, N'LC26-081', '2026-08-21', '2028-08-20', 60, 41250.00),
    (82, 2, 82, N'LC26-082', '2026-08-22', '2028-08-21', 70, 33750.00),
    (83, 3, 83, N'LC26-083', '2026-08-23', '2028-08-22', 80, 36000.00),
    (84, 4, 84, N'LC26-084', '2026-08-24', '2028-08-23', 30, 70500.00),
    (85, 1, 85, N'LC26-085', '2026-08-25', '2028-08-24', 40, 22500.00),
    (86, 2, 86, N'LC26-086', '2026-08-26', '2028-08-25', 50, 6000.00),
    (87, 3, 87, N'LC26-087', '2026-08-27', '2028-08-26', 60, 7500.00),
    (88, 4, 88, N'LC26-088', '2026-08-28', '2028-08-27', 70, 16500.00),
    (89, 1, 89, N'LC26-089', '2026-08-29', '2028-08-28', 80, 48750.00),
    (90, 2, 90, N'LC26-090', '2026-06-01', '2028-05-31', 30, 1650.00),
    (91, 3, 91, N'LC26-091', '2026-06-02', '2028-06-01', 40, 14250.00),
    (92, 4, 92, N'LC26-092', '2026-06-03', '2028-06-02', 50, 16500.00),
    (93, 1, 93, N'LC26-093', '2026-06-04', '2028-06-03', 60, 3000.00),
    (94, 2, 94, N'LC26-094', '2026-06-05', '2028-06-04', 70, 3375.00),
    (95, 3, 95, N'LC26-095', '2026-06-06', '2028-06-05', 80, 5250.00),
    (96, 4, 96, N'LC26-096', '2026-06-07', '2028-06-06', 30, 3750.00),
    (97, 1, 97, N'LC26-097', '2026-06-08', '2028-06-07', 40, 172500.00),
    (98, 2, 98, N'LC26-098', '2026-06-09', '2028-06-08', 50, 18750.00),
    (99, 3, 99, N'LC26-099', '2026-06-10', '2028-06-09', 60, 78750.00),
    (100, 4, 100, N'LC26-100', '2026-06-11', '2028-06-10', 70, 41250.00),
    (101, 1, 101, N'LC26-101', '2026-06-15', '2028-06-15', 60, 48000.00),
    (102, 2, 102, N'LC26-102', '2026-06-20', '2028-06-20', 50, 90000.00),
    (103, 5, 1, N'LC26-DRAFT-01', '2026-06-01', '2028-06-01', 20, 15000.00),
    (104, 6, 101, N'LC26-EXP-01', '2024-11-01', '2026-11-15', 10, 48000.00),
    (105, 6, 102, N'LC26-EXP-02', '2024-10-01', '2026-10-20', 5, 90000.00);
SET IDENTITY_INSERT dbo.ImportReceiptItem OFF;

-- 7. DRUG BATCHES (dbo.DrugBatch — 100 Active FEFO batches)
SET IDENTITY_INSERT dbo.DrugBatch ON;
INSERT INTO dbo.DrugBatch
    (DrugBatchId, DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate, InitialQuantity, QuantityOnHand, HistoricalCostPrice, Status, CreatedAt)
VALUES
    (1, 1, 1, N'LC26-001', '2026-06-02', '2028-06-01', 40, 40, 15000.00, 1, '2026-12-01 08:30:00'),
    (2, 2, 2, N'LC26-002', '2026-06-03', '2028-06-02', 50, 50, 20250.00, 1, '2026-12-01 08:30:00'),
    (3, 3, 3, N'LC26-003', '2026-06-04', '2028-06-03', 60, 60, 28500.00, 1, '2026-12-01 08:30:00'),
    (4, 4, 4, N'LC26-004', '2026-06-05', '2028-06-04', 70, 70, 45000.00, 1, '2026-12-01 08:30:00'),
    (5, 5, 1, N'LC26-005', '2026-06-06', '2028-06-05', 80, 80, 30000.00, 1, '2026-12-01 08:30:00'),
    (6, 6, 2, N'LC26-006', '2026-06-07', '2028-06-06', 30, 30, 35250.00, 1, '2026-12-01 08:30:00'),
    (7, 7, 3, N'LC26-007', '2026-06-08', '2028-06-07', 40, 40, 30000.00, 1, '2026-12-01 08:30:00'),
    (8, 8, 4, N'LC26-008', '2026-06-09', '2028-06-08', 50, 50, 25500.00, 1, '2026-12-01 08:30:00'),
    (9, 9, 1, N'LC26-009', '2026-06-10', '2028-06-09', 60, 60, 75000.00, 1, '2026-12-01 08:30:00'),
    (10, 10, 2, N'LC26-010', '2026-06-11', '2028-06-10', 70, 70, 63750.00, 1, '2026-12-01 08:30:00'),
    (11, 11, 3, N'LC26-011', '2026-06-12', '2028-06-11', 80, 80, 127500.00, 1, '2026-12-01 08:30:00'),
    (12, 12, 4, N'LC26-012', '2026-06-13', '2028-06-12', 30, 30, 56250.00, 1, '2026-12-01 08:30:00'),
    (13, 13, 1, N'LC26-013', '2026-06-14', '2028-06-13', 40, 40, 32625.00, 1, '2026-12-01 08:30:00'),
    (14, 14, 2, N'LC26-014', '2026-06-15', '2028-06-14', 50, 50, 6375.00, 1, '2026-12-01 08:30:00'),
    (15, 15, 3, N'LC26-015', '2026-06-16', '2028-06-15', 60, 60, 8250.00, 1, '2026-12-01 08:30:00'),
    (16, 16, 4, N'LC26-016', '2026-06-17', '2028-06-16', 70, 70, 8250.00, 1, '2026-12-01 08:30:00'),
    (17, 17, 1, N'LC26-017', '2026-06-18', '2028-06-17', 80, 80, 26250.00, 1, '2026-12-01 08:30:00'),
    (18, 18, 2, N'LC26-018', '2026-06-19', '2028-06-18', 30, 30, 20250.00, 1, '2026-12-01 08:30:00'),
    (19, 19, 3, N'LC26-019', '2026-06-20', '2028-06-19', 40, 40, 12000.00, 1, '2026-12-01 08:30:00'),
    (20, 20, 4, N'LC26-020', '2026-06-21', '2028-06-20', 50, 50, 6375.00, 1, '2026-12-01 08:30:00'),
    (21, 21, 1, N'LC26-021', '2026-06-22', '2028-06-21', 60, 60, 2250.00, 1, '2026-12-01 08:30:00'),
    (22, 22, 2, N'LC26-022', '2026-06-23', '2028-06-22', 70, 70, 59062.50, 1, '2026-12-01 08:30:00'),
    (23, 23, 3, N'LC26-023', '2026-06-24', '2028-06-23', 80, 80, 4500.00, 1, '2026-12-01 08:30:00'),
    (24, 24, 4, N'LC26-024', '2026-06-25', '2028-06-24', 30, 30, 18750.00, 1, '2026-12-01 08:30:00'),
    (25, 25, 1, N'LC26-025', '2026-06-26', '2028-06-25', 40, 40, 11625.00, 1, '2026-12-01 08:30:00'),
    (26, 26, 2, N'LC26-026', '2026-06-27', '2028-06-26', 50, 50, 64500.00, 1, '2026-12-01 08:30:00'),
    (27, 27, 3, N'LC26-027', '2026-06-28', '2028-06-27', 60, 60, 126750.00, 1, '2026-12-01 08:30:00'),
    (28, 28, 4, N'LC26-028', '2026-06-29', '2028-06-28', 70, 70, 21750.00, 1, '2026-12-01 08:30:00'),
    (29, 29, 1, N'LC26-029', '2026-06-30', '2028-06-29', 80, 80, 60000.00, 1, '2026-12-01 08:30:00'),
    (30, 30, 2, N'LC26-030', '2026-07-01', '2028-06-30', 30, 30, 171000.00, 1, '2026-12-01 08:30:00'),
    (31, 31, 3, N'LC26-031', '2026-07-02', '2028-07-01', 40, 40, 506250.00, 1, '2026-12-01 08:30:00'),
    (32, 32, 4, N'LC26-032', '2026-07-03', '2028-07-02', 50, 50, 747000.00, 1, '2026-12-01 08:30:00'),
    (33, 33, 1, N'LC26-033', '2026-07-04', '2028-07-03', 60, 60, 25500.00, 1, '2026-12-01 08:30:00'),
    (34, 34, 2, N'LC26-034', '2026-07-05', '2028-07-04', 70, 70, 33750.00, 1, '2026-12-01 08:30:00'),
    (35, 35, 3, N'LC26-035', '2026-07-06', '2028-07-05', 80, 80, 34500.00, 1, '2026-12-01 08:30:00'),
    (36, 36, 4, N'LC26-036', '2026-07-07', '2028-07-06', 30, 30, 51000.00, 1, '2026-12-01 08:30:00'),
    (37, 37, 1, N'LC26-037', '2026-07-08', '2028-07-07', 40, 40, 19500.00, 1, '2026-12-01 08:30:00'),
    (38, 38, 2, N'LC26-038', '2026-07-09', '2028-07-08', 50, 50, 138750.00, 1, '2026-12-01 08:30:00'),
    (39, 39, 3, N'LC26-039', '2026-07-10', '2028-07-09', 60, 60, 135000.00, 1, '2026-12-01 08:30:00'),
    (40, 40, 4, N'LC26-040', '2026-07-11', '2028-07-10', 70, 70, 78750.00, 1, '2026-12-01 08:30:00'),
    (41, 41, 1, N'LC26-041', '2026-07-12', '2028-07-11', 80, 80, 138750.00, 1, '2026-12-01 08:30:00'),
    (42, 42, 2, N'LC26-042', '2026-07-13', '2028-07-12', 30, 30, 195000.00, 1, '2026-12-01 08:30:00'),
    (43, 43, 3, N'LC26-043', '2026-07-14', '2028-07-13', 40, 40, 360000.00, 1, '2026-12-01 08:30:00'),
    (44, 44, 4, N'LC26-044', '2026-07-15', '2028-07-14', 50, 50, 34500.00, 1, '2026-12-01 08:30:00'),
    (45, 45, 1, N'LC26-045', '2026-07-16', '2028-07-15', 60, 60, 88425.00, 1, '2026-12-01 08:30:00'),
    (46, 46, 2, N'LC26-046', '2026-07-17', '2028-07-16', 70, 70, 270000.00, 1, '2026-12-01 08:30:00'),
    (47, 47, 3, N'LC26-047', '2026-07-18', '2028-07-17', 80, 80, 75000.00, 1, '2026-12-01 08:30:00'),
    (48, 48, 4, N'LC26-048', '2026-07-19', '2028-07-18', 30, 30, 52500.00, 1, '2026-12-01 08:30:00'),
    (49, 49, 1, N'LC26-049', '2026-07-20', '2028-07-19', 40, 40, 20250.00, 1, '2026-12-01 08:30:00'),
    (50, 50, 2, N'LC26-050', '2026-07-21', '2028-07-20', 50, 50, 54000.00, 1, '2026-12-01 08:30:00'),
    (51, 51, 3, N'LC26-051', '2026-07-22', '2028-07-21', 60, 60, 112500.00, 1, '2026-12-01 08:30:00'),
    (52, 52, 4, N'LC26-052', '2026-07-23', '2028-07-22', 70, 70, 172125.00, 1, '2026-12-01 08:30:00'),
    (53, 53, 1, N'LC26-053', '2026-07-24', '2028-07-23', 80, 80, 123750.00, 1, '2026-12-01 08:30:00'),
    (54, 54, 2, N'LC26-054', '2026-07-25', '2028-07-24', 30, 30, 24000.00, 1, '2026-12-01 08:30:00'),
    (55, 55, 3, N'LC26-055', '2026-07-26', '2028-07-25', 40, 40, 40162.50, 1, '2026-12-01 08:30:00'),
    (56, 56, 4, N'LC26-056', '2026-07-27', '2028-07-26', 50, 50, 345000.00, 1, '2026-12-01 08:30:00'),
    (57, 57, 1, N'LC26-057', '2026-07-28', '2028-07-27', 60, 60, 351000.00, 1, '2026-12-01 08:30:00'),
    (58, 58, 2, N'LC26-058', '2026-07-29', '2028-07-28', 70, 70, 22500.00, 1, '2026-12-01 08:30:00'),
    (59, 59, 3, N'LC26-059', '2026-07-30', '2028-07-29', 80, 80, 56250.00, 1, '2026-12-01 08:30:00'),
    (60, 60, 4, N'LC26-060', '2026-07-31', '2028-07-30', 30, 30, 35250.00, 1, '2026-12-01 08:30:00'),
    (61, 61, 1, N'LC26-061', '2026-08-01', '2028-07-31', 40, 40, 27750.00, 1, '2026-12-01 08:30:00'),
    (62, 62, 2, N'LC26-062', '2026-08-02', '2028-08-01', 50, 50, 37500.00, 1, '2026-12-01 08:30:00'),
    (63, 63, 3, N'LC26-063', '2026-08-03', '2028-08-02', 60, 60, 30000.00, 1, '2026-12-01 08:30:00'),
    (64, 64, 4, N'LC26-064', '2026-08-04', '2028-08-03', 70, 70, 36000.00, 1, '2026-12-01 08:30:00'),
    (65, 65, 1, N'LC26-065', '2026-08-05', '2028-08-04', 80, 80, 33000.00, 1, '2026-12-01 08:30:00'),
    (66, 66, 2, N'LC26-066', '2026-08-06', '2028-08-05', 30, 30, 112500.00, 1, '2026-12-01 08:30:00'),
    (67, 67, 3, N'LC26-067', '2026-08-07', '2028-08-06', 40, 40, 31500.00, 1, '2026-12-01 08:30:00'),
    (68, 68, 4, N'LC26-068', '2026-08-08', '2028-08-07', 50, 50, 82500.00, 1, '2026-12-01 08:30:00'),
    (69, 69, 1, N'LC26-069', '2026-08-09', '2028-08-08', 60, 60, 54000.00, 1, '2026-12-01 08:30:00'),
    (70, 70, 2, N'LC26-070', '2026-08-10', '2028-08-09', 70, 70, 30000.00, 1, '2026-12-01 08:30:00'),
    (71, 71, 3, N'LC26-071', '2026-08-11', '2028-08-10', 80, 80, 97500.00, 1, '2026-12-01 08:30:00'),
    (72, 72, 4, N'LC26-072', '2026-08-12', '2028-08-11', 30, 30, 61200.00, 1, '2026-12-01 08:30:00'),
    (73, 73, 1, N'LC26-073', '2026-08-13', '2028-08-12', 40, 40, 38250.00, 1, '2026-12-01 08:30:00'),
    (74, 74, 2, N'LC26-074', '2026-08-14', '2028-08-13', 50, 50, 76500.00, 1, '2026-12-01 08:30:00'),
    (75, 75, 3, N'LC26-075', '2026-08-15', '2028-08-14', 60, 60, 25500.00, 1, '2026-12-01 08:30:00'),
    (76, 76, 4, N'LC26-076', '2026-08-16', '2028-08-15', 70, 70, 39750.00, 1, '2026-12-01 08:30:00'),
    (77, 77, 1, N'LC26-077', '2026-08-17', '2028-08-16', 80, 80, 48750.00, 1, '2026-12-01 08:30:00'),
    (78, 78, 2, N'LC26-078', '2026-08-18', '2028-08-17', 30, 30, 70875.00, 1, '2026-12-01 08:30:00'),
    (79, 79, 3, N'LC26-079', '2026-08-19', '2028-08-18', 40, 40, 36000.00, 1, '2026-12-01 08:30:00'),
    (80, 80, 4, N'LC26-080', '2026-08-20', '2028-08-19', 50, 50, 28500.00, 1, '2026-12-01 08:30:00'),
    (81, 81, 1, N'LC26-081', '2026-08-21', '2028-08-20', 60, 60, 41250.00, 1, '2026-12-01 08:30:00'),
    (82, 82, 2, N'LC26-082', '2026-08-22', '2028-08-21', 70, 70, 33750.00, 1, '2026-12-01 08:30:00'),
    (83, 83, 3, N'LC26-083', '2026-08-23', '2028-08-22', 80, 80, 36000.00, 1, '2026-12-01 08:30:00'),
    (84, 84, 4, N'LC26-084', '2026-08-24', '2028-08-23', 30, 30, 70500.00, 1, '2026-12-01 08:30:00'),
    (85, 85, 1, N'LC26-085', '2026-08-25', '2028-08-24', 40, 40, 22500.00, 1, '2026-12-01 08:30:00'),
    (86, 86, 2, N'LC26-086', '2026-08-26', '2028-08-25', 50, 50, 6000.00, 1, '2026-12-01 08:30:00'),
    (87, 87, 3, N'LC26-087', '2026-08-27', '2028-08-26', 60, 60, 7500.00, 1, '2026-12-01 08:30:00'),
    (88, 88, 4, N'LC26-088', '2026-08-28', '2028-08-27', 70, 70, 16500.00, 1, '2026-12-01 08:30:00'),
    (89, 89, 1, N'LC26-089', '2026-08-29', '2028-08-28', 80, 80, 48750.00, 1, '2026-12-01 08:30:00'),
    (90, 90, 2, N'LC26-090', '2026-06-01', '2028-05-31', 30, 30, 1650.00, 1, '2026-12-01 08:30:00'),
    (91, 91, 3, N'LC26-091', '2026-06-02', '2028-06-01', 40, 40, 14250.00, 1, '2026-12-01 08:30:00'),
    (92, 92, 4, N'LC26-092', '2026-06-03', '2028-06-02', 50, 50, 16500.00, 1, '2026-12-01 08:30:00'),
    (93, 93, 1, N'LC26-093', '2026-06-04', '2028-06-03', 60, 60, 3000.00, 1, '2026-12-01 08:30:00'),
    (94, 94, 2, N'LC26-094', '2026-06-05', '2028-06-04', 70, 70, 3375.00, 1, '2026-12-01 08:30:00'),
    (95, 95, 3, N'LC26-095', '2026-06-06', '2028-06-05', 80, 80, 5250.00, 1, '2026-12-01 08:30:00'),
    (96, 96, 4, N'LC26-096', '2026-06-07', '2028-06-06', 30, 30, 3750.00, 1, '2026-12-01 08:30:00'),
    (97, 97, 1, N'LC26-097', '2026-06-08', '2028-06-07', 40, 40, 172500.00, 1, '2026-12-01 08:30:00'),
    (98, 98, 2, N'LC26-098', '2026-06-09', '2028-06-08', 50, 50, 18750.00, 1, '2026-12-01 08:30:00'),
    (99, 99, 3, N'LC26-099', '2026-06-10', '2028-06-09', 60, 60, 78750.00, 1, '2026-12-01 08:30:00'),
    (100, 100, 4, N'LC26-100', '2026-06-11', '2028-06-10', 70, 70, 41250.00, 1, '2026-12-01 08:30:00'),
    (101, 101, 1, N'LC26-101', '2026-06-15', '2028-06-15', 60, 57, 48000.00, 1, '2026-12-01 08:30:00'),
    (102, 102, 2, N'LC26-102', '2026-06-20', '2028-06-20', 50, 48, 90000.00, 1, '2026-12-01 08:30:00'),
    (103, 101, 6, N'LC26-EXP-01', '2024-11-01', '2026-11-15', 10, 10, 48000.00, 1, '2026-09-05 08:30:00'),
    (104, 102, 6, N'LC26-EXP-02', '2024-10-01', '2026-10-20', 5, 0, 90000.00, 3, '2026-09-05 08:30:00');
SET IDENTITY_INSERT dbo.DrugBatch OFF;

-- 8. CUSTOMERS (dbo.Customer — 12 rows)
SET IDENTITY_INSERT dbo.Customer ON;
INSERT INTO dbo.Customer
    (CustomerId, CustomerCode, FullName, PhoneNumber, LoyaltyPoints, MemberTier, CreatedAt)
VALUES
    ( 1, N'KH001', N'Nguyễn Minh Anh', N'0911000001',   45, 1, '2026-09-01 09:00:00'),
    ( 2, N'KH002', N'Trần Quốc Bảo', N'0911000002',  240, 2, '2026-09-01 09:05:00'),
    ( 3, N'KH003', N'Lê Thị Cẩm Vân', N'0911000003',   60, 1, '2026-09-02 09:10:00'),
    ( 4, N'KH004', N'Phạm Hoàng Dũng', N'0911000004',   99, 1, '2026-09-02 09:15:00'),
    ( 5, N'KH005', N'Hoàng Thu Hà', N'0911000005',  310, 2, '2026-09-03 10:00:00'),
    ( 6, N'KH006', N'Vũ Đức Huy', N'0911000006',  620, 3, '2026-09-04 10:10:00'),
    ( 7, N'KH007', N'Đặng Thị Lan Anh', N'0911000007',  180, 2, '2026-09-05 10:20:00'),
    ( 8, N'KH008', N'Bùi Quang Minh', N'0911000008',  740, 3, '2026-09-06 10:30:00'),
    ( 9, N'KH009', N'Đỗ Thị Ngọc Mai', N'0911000009',  850, 3, '2026-09-07 11:00:00'),
    (10, N'KH010', N'Ngô Thành Nam', N'0911000010', 1250, 4, '2026-09-08 11:10:00'),
    (11, N'KH011', N'Dương Thị Phương', N'0911000011', 1480, 4, '2026-09-09 11:20:00'),
    (12, N'KH012', N'Tạ Văn Sơn', N'0911000012',   30, 1, '2026-09-10 11:30:00');
SET IDENTITY_INSERT dbo.Customer OFF;

-- 9. PROMOTIONS (dbo.Promotion — 4 rows)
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

-- 10. VIETQR SETTING (dbo.VietQrSetting — 1 singleton default row)
INSERT INTO dbo.VietQrSetting
    (SingletonKey, BankBin, BankShortName, AccountNumber, AccountName, TransferPrefix, UpdatedByUserId, CreatedAt)
VALUES
    (1, '970436', N'Vietcombank', '0123456789', N'NHA THUOC PHARMCARE PRO', N'PHARMCARE', 1, '2026-11-01 08:00:00');

-- 11. SUPPLIER GROUPS & SUPPLIER EXTENSIONS (Branch 2 Catalog Upgrade)
SET IDENTITY_INSERT dbo.SupplierGroup ON;
INSERT INTO dbo.SupplierGroup (SupplierGroupId, GroupCode, GroupName, Description, IsActive, CreatedAt)
VALUES
    (1, N'NNCC01', N'Nhà sản xuất & phân phối trong nước', N'Công ty dược phẩm nội địa đạt chuẩn GMP-WHO', 1, '2026-09-01 08:00:00'),
    (2, N'NNCC02', N'Nhà phân phối nhập khẩu',               N'Đối tác phân phối thuốc ngoại nhập chính hãng', 1, '2026-09-01 08:00:00'),
    (3, N'NNCC03', N'Nhà cung cấp ngừng hợp tác',            N'Nhóm lưu trữ lịch sử NCC đã tạm ngưng',         0, '2026-09-01 08:00:00');
SET IDENTITY_INSERT dbo.SupplierGroup OFF;

UPDATE dbo.Supplier SET SupplierGroupId = 1, ContactPerson = N'Nguyễn Văn Hùng',  PaymentTermDays = 30 WHERE SupplierId = 1;
UPDATE dbo.Supplier SET SupplierGroupId = 1, ContactPerson = N'Trần Thị Thu Hà',  PaymentTermDays = 45 WHERE SupplierId = 2;
UPDATE dbo.Supplier SET SupplierGroupId = 2, ContactPerson = N'Lê Minh Tuấn',     PaymentTermDays = 30 WHERE SupplierId = 3;
UPDATE dbo.Supplier SET SupplierGroupId = 1, ContactPerson = N'Phạm Quốc Bảo',    PaymentTermDays = 30 WHERE SupplierId = 4;
UPDATE dbo.Supplier SET SupplierGroupId = 3, ContactPerson = N'Vũ Hoàng Long',    PaymentTermDays = 15 WHERE SupplierId = 5;

-- 12. DRUG GPP METADATA (Keep DrugId 1,2,3,7,8,12 OTC for sales tests)
UPDATE dbo.Drug
SET NationalDrugCode = N'VD-21912-14', RegistrationNumber = N'VD-21912-14',
    DosageForm = N'Viên nén bao phim', Concentration = N'500mg',
    Manufacturer = N'Dược Hậu Giang', CountryOfOrigin = N'Việt Nam',
    ShortName = N'PARA500', StorageLocation = N'Kệ A1 - Tầng 1'
WHERE DrugId = 1;

UPDATE dbo.Drug
SET NationalDrugCode = N'VN-18432-14', RegistrationNumber = N'VN-18432-14',
    DosageForm = N'Viên nang cứng', Concentration = N'500mg',
    Manufacturer = N'GSK', CountryOfOrigin = N'Pháp',
    ShortName = N'AMOX500', StorageLocation = N'Kệ B2 - Tầng 1'
WHERE DrugId = 5;

UPDATE dbo.Drug
SET NationalDrugCode = N'VD-29811-18', RegistrationNumber = N'VD-29811-18',
    DosageForm = N'Viên nén', Concentration = N'10mg',
    Manufacturer = N'Traphaco', CountryOfOrigin = N'Việt Nam',
    ShortName = N'LORAT10', StorageLocation = N'Kệ A3 - Tầng 2'
WHERE DrugId = 38;

UPDATE dbo.Drug
SET NationalDrugCode = N'VD-31045-19', RegistrationNumber = N'VD-31045-19',
    DosageForm = N'Viên sủi', Concentration = N'1000mg',
    Manufacturer = N'Imexpharm', CountryOfOrigin = N'Việt Nam',
    ShortName = N'VITC1000', StorageLocation = N'Kệ C1 - Tầng 1'
WHERE DrugId = 62;

UPDATE dbo.Drug
SET IsPrescriptionDrug = 1,
    RegistrationNumber = N'VN-22019-19',
    StorageLocation = N'Tủ Rx - Ngăn 01'
WHERE DrugId IN (86, 87, 98);

-- 13. CUSTOMER GROUPS & CUSTOMER GPP PROFILE EXTENSIONS
SET IDENTITY_INSERT dbo.CustomerGroup ON;
INSERT INTO dbo.CustomerGroup (CustomerGroupId, GroupCode, GroupName, Description, IsActive, CreatedAt)
VALUES
    (1, N'NKH01', N'Khách hàng phổ thông',    N'Khách mua lẻ tại quầy',                         1, '2026-09-01 08:00:00'),
    (2, N'NKH02', N'Khách hàng thân thiết',   N'Khách hàng hạng Silver / Gold tích điểm',       1, '2026-09-01 08:00:00'),
    (3, N'NKH03', N'Khách VIP & Bệnh mãn tính', N'Khách hàng hạng VIP cần theo dõi hồ sơ bệnh', 1, '2026-09-01 08:00:00');
SET IDENTITY_INSERT dbo.CustomerGroup OFF;

UPDATE dbo.Customer SET CustomerGroupId = 1, Gender = 1, Address = N'Hai Bà Trưng, Hà Nội' WHERE MemberTier = 1;
UPDATE dbo.Customer SET CustomerGroupId = 2, Gender = 2, Address = N'Đống Đa, Hà Nội'      WHERE MemberTier IN (2, 3);
UPDATE dbo.Customer SET CustomerGroupId = 3, Gender = 1, Address = N'Cầu Giấy, Hà Nội'     WHERE MemberTier = 4;
UPDATE dbo.Customer SET DateOfBirth = '1988-05-14', CitizenId = N'001088012345', HealthInsuranceNumber = N'DN4010012345678', AllergyNotes = N'Dị ứng Penicillin' WHERE CustomerId = 2;
UPDATE dbo.Customer SET DateOfBirth = '1975-11-20', CitizenId = N'001075098765', AllergyNotes = N'Dị ứng Aspirin' WHERE CustomerId = 10;

-- 14. PROMOTION SCOPE & TIER CONFIGURATION
UPDATE dbo.Promotion
SET ApplicableScope = 2, TargetCategoryId = 1, MinMemberTier = 2, UsageLimit = 100
WHERE PromotionId = 4;

-- 15. PRESCRIPTION TEMPLATES & ITEMS (dbo.PrescriptionTemplate + dbo.PrescriptionTemplateItem)
SET IDENTITY_INSERT dbo.PrescriptionTemplate ON;
INSERT INTO dbo.PrescriptionTemplate (PrescriptionTemplateId, TemplateCode, TemplateName, Diagnosis, Notes, IsActive, CreatedAt)
VALUES
    (1, N'DT-MAU-01', N'Đơn mẫu cảm sốt thông thường', N'Cảm cúm / Sốt nhẹ (J00)',       N'Uống nhiều nước, nghỉ ngơi', 1, '2026-09-01 08:00:00'),
    (2, N'DT-MAU-02', N'Đơn mẫu viêm mũi dị ứng',      N'Viêm mũi dị ứng theo mùa (J30)', N'Tránh bụi phấn, uống sau ăn', 1, '2026-09-01 08:00:00'),
    (3, N'DT-MAU-03', N'Đơn mẫu bổ sung vitamin',      N'Suy nhược nhẹ / Tăng đề kháng', N'Dùng vào buổi sáng',          1, '2026-09-01 08:00:00');
SET IDENTITY_INSERT dbo.PrescriptionTemplate OFF;

SET IDENTITY_INSERT dbo.PrescriptionTemplateItem ON;
INSERT INTO dbo.PrescriptionTemplateItem (PrescriptionTemplateItemId, PrescriptionTemplateId, DrugId, Quantity, DosageInstruction)
VALUES
    (1, 1,  1, 1, N'Uống 1 viên/lần khi sốt >= 38.5 độ C, cách nhau 4–6 giờ'),
    (2, 1, 62, 1, N'Hòa tan 1 viên sủi vào 200ml nước, uống 1 lần/ngày vào buổi sáng'),
    (3, 2, 38, 1, N'Uống 1 viên/lần/ngày vào buổi tối'),
    (4, 2,  1, 1, N'Uống 1 viên khi đau đầu hoặc sốt nhẹ'),
    (5, 3, 62, 1, N'Uống 1 viên sủi mỗi sáng sau ăn'),
    (6, 3,  2, 1, N'Dùng theo hướng dẫn trên bao bì sản phẩm');
SET IDENTITY_INSERT dbo.PrescriptionTemplateItem OFF;

-- 16. PRICE BOOKS & SAMPLE CUSTOMER DEBT (Commercial Gaps Upgrade)
SET IDENTITY_INSERT dbo.PriceBook ON;
INSERT INTO dbo.PriceBook (PriceBookId, PriceBookCode, PriceBookName, CustomerGroupId, MinMemberTier, StartDate, EndDate, IsDefault, IsActive, Description, CreatedAt)
VALUES
    (1, N'BG-LE',   N'Bảng giá bán lẻ chuẩn',         1, NULL, NULL, NULL, 1, 1, N'Bảng giá niêm yết chuẩn tại quầy bán lẻ',       '2026-09-01 08:00:00'),
    (2, N'BG-VIP',  N'Bảng giá ưu đãi Khách VIP',      3,    4, '2026-09-01', '2026-12-31', 0, 1, N'Giá ưu đãi riêng cho khách hàng VIP', '2026-09-01 08:00:00'),
    (3, N'BG-BUON', N'Bảng giá bán buôn / Phòng khám', NULL, NULL, NULL, NULL, 0, 1, N'Áp dụng cho đối tác phòng khám / mua số lượng', '2026-09-01 08:00:00');
SET IDENTITY_INSERT dbo.PriceBook OFF;

SET IDENTITY_INSERT dbo.PriceBookItem ON;
INSERT INTO dbo.PriceBookItem (PriceBookItemId, PriceBookId, DrugId, CustomPrice, UpdatedAt)
VALUES
    (1, 2,  1, 142000.00, '2026-09-01 08:00:00'),
    (2, 2, 62,  63000.00, '2026-09-01 08:00:00'),
    (3, 3,  1, 135000.00, '2026-09-01 08:00:00'),
    (4, 3,  5, 108000.00, '2026-09-01 08:00:00');
SET IDENTITY_INSERT dbo.PriceBookItem OFF;

UPDATE dbo.Customer SET CurrentDebt = 250000.00 WHERE CustomerId = 10;

-- 17. STOCK ADJUSTMENT, DISPOSAL RECEIPTS, SUPPLIER DEBT PAYMENTS, INVOICES & RETURNS (Multi-month 3NF Seed)
SET IDENTITY_INSERT dbo.StockAdjustmentReceipt ON;
INSERT INTO dbo.StockAdjustmentReceipt
    (StockAdjustmentReceiptId, AdjustmentCode, DocumentDate, CreatedByUserId, Reason, Status, Notes, CreatedAt)
VALUES
    (1, N'KKDC-202612-001', '2026-12-01 11:00:00', 2, N'Kiểm kê định kỳ đầu tháng 12/2026', 1, N'Phiếu nháp cân bằng kiểm kê mẫu', '2026-12-01 11:00:00');
SET IDENTITY_INSERT dbo.StockAdjustmentReceipt OFF;

SET IDENTITY_INSERT dbo.StockAdjustmentItem ON;
INSERT INTO dbo.StockAdjustmentItem
    (StockAdjustmentItemId, StockAdjustmentReceiptId, DrugId, DrugBatchId, SystemQuantity, ActualQuantity, QuantityDelta, UnitCostPrice)
VALUES
    (1, 1, 5, 5, 75, 77, 2, 30000.00);
SET IDENTITY_INSERT dbo.StockAdjustmentItem OFF;

-- 18. DISPOSAL RECEIPTS (1 Completed + 1 Draft)
SET IDENTITY_INSERT dbo.DisposalReceipt ON;
INSERT INTO dbo.DisposalReceipt
    (DisposalReceiptId, DisposalReceiptCode, DocumentDate, CreatedByUserId, ApprovedByUserId, DisposalType, DisposalReason, Status, TotalLossAmount, CreatedAt)
VALUES
    (1, N'XH-202610-001', '2026-10-25 15:00:00', 2, 1, 1, N'Xuất hủy lô thuốc Smecta hết hạn sử dụng tháng 10/2026', 2, 450000.00, '2026-10-25 15:00:00'),
    (2, N'XH-202612-001', '2026-12-01 10:00:00', 2, NULL, 1, N'Phiếu nháp xuất hủy lô Amoxicillin LC26-EXP-01 hết hạn 15/11/2026', 1, 480000.00, '2026-12-01 10:00:00');
SET IDENTITY_INSERT dbo.DisposalReceipt OFF;

SET IDENTITY_INSERT dbo.DisposalReceiptItem ON;
INSERT INTO dbo.DisposalReceiptItem
    (DisposalReceiptItemId, DisposalReceiptId, DrugBatchId, DisposedQuantity, HistoricalCostPrice)
VALUES
    (1, 1, 104, 5, 90000.00),
    (2, 2, 103, 10, 48000.00);
SET IDENTITY_INSERT dbo.DisposalReceiptItem OFF;

-- 19. SUPPLIER DEBT PAYMENTS (2 Completed + 1 Cancelled) & DEBT RECONCILIATION
SET IDENTITY_INSERT dbo.SupplierDebtPayment ON;
INSERT INTO dbo.SupplierDebtPayment
    (SupplierDebtPaymentId, PaymentCode, SupplierId, CreatedByUserId, PaymentDate, PaymentAmount, PaymentMethod, Status, CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt)
VALUES
    (1, N'PCNCC-202610-001', 1, 2, '2026-10-15 10:00:00', 20000000.00, 2, 2, NULL, NULL, NULL, N'Thanh toán công nợ kỳ 1 cho DHG', '2026-10-15 10:00:00'),
    (2, N'PCNCC-202611-001', 2, 2, '2026-11-15 10:00:00', 15000000.00, 2, 2, NULL, NULL, NULL, N'Thanh toán công nợ kỳ 1 cho Traphaco', '2026-11-15 10:00:00'),
    (3, N'PCNCC-202611-002', 1, 2, '2026-11-20 10:00:00',  5000000.00, 1, 3, N'Nhập nhầm số tiền', 1, '2026-11-20 10:30:00', N'Phiếu chi đã hủy', '2026-11-20 10:00:00');
SET IDENTITY_INSERT dbo.SupplierDebtPayment OFF;

UPDATE dbo.Supplier SET CurrentDebt =  77375500.00 WHERE SupplierId = 1;
UPDATE dbo.Supplier SET CurrentDebt =  65680125.00 WHERE SupplierId = 2;
UPDATE dbo.Supplier SET CurrentDebt = 109291500.00 WHERE SupplierId = 3;
UPDATE dbo.Supplier SET CurrentDebt = 106926000.00 WHERE SupplierId = 4;

-- 20. INVOICES & ITEMS (8 Invoices across Sep-Dec 2026: Completed + Cancelled, OTC + Rx)
SET IDENTITY_INSERT dbo.Invoice ON;
INSERT INTO dbo.Invoice
    (InvoiceId, InvoiceCode, DocumentDate, CustomerId, CreatedByUserId,
     PaymentMethod, DiscountStrategyCode, Subtotal, DiscountAmount, TotalAmount,
     EarnedPoints, Status, CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt)
VALUES
    (1, N'HD-202609-001', '2026-09-15 09:30:00', 1, 3, 1, N'NONE', 100000.00, 0.00, 100000.00, 10, 2, NULL, NULL, NULL, N'Bán lẻ OTC tháng 09', '2026-09-15 09:30:00'),
    (2, N'HD-202609-002', '2026-09-25 14:15:00', 2, 3, 2, N'NONE', 135000.00, 0.00, 135000.00, 13, 2, NULL, NULL, NULL, N'Bán lẻ chuyển khoản tháng 09', '2026-09-25 14:15:00'),
    (3, N'HD-202610-001', '2026-10-10 10:20:00', 2, 5, 1, N'NONE', 195000.00, 0.00, 195000.00, 19, 2, NULL, NULL, NULL, N'Bán kháng sinh tháng 10', '2026-10-10 10:20:00'),
    (4, N'HD-202610-002', '2026-10-20 16:00:00', 3, 5, 2, N'NONE', 240000.00, 0.00, 240000.00, 24, 2, NULL, NULL, NULL, N'Bán lẻ Smecta tháng 10', '2026-10-20 16:00:00'),
    (5, N'HD-202611-001', '2026-11-05 11:00:00', 4, 3, 1, N'NONE', 150000.00, 0.00, 150000.00, 0, 3, N'Khách đổi ý không lấy thuốc', 1, '2026-11-05 11:15:00', N'Hóa đơn đã hủy mẫu', '2026-11-05 11:00:00'),
    (6, N'HD-202611-002', '2026-11-18 15:30:00', 5, 3, 1, N'CATALOG_PROMOTION', 300000.00, 30000.00, 270000.00, 27, 2, NULL, NULL, NULL, N'Áp dụng KM-THANG11-10', '2026-11-18 15:30:00'),
    (7, N'HD-202611-003', '2026-11-28 09:45:00', 6, 1, 1, N'NONE', 200000.00, 0.00, 200000.00, 20, 2, NULL, NULL, NULL, N'Admin bán kiểm tra quầy', '2026-11-28 09:45:00'),
    (8, N'HD-202612-001', '2026-12-01 09:00:00', 2, 3, 2, N'CATALOG_PROMOTION', 250000.00, 25000.00, 225000.00, 22, 2, NULL, NULL, NULL, N'Hóa đơn trong 24h phục vụ kiểm thử hủy/đổi trả', '2026-12-01 09:00:00');
SET IDENTITY_INSERT dbo.Invoice OFF;

SET IDENTITY_INSERT dbo.InvoiceItem ON;
INSERT INTO dbo.InvoiceItem
    (InvoiceItemId, InvoiceId, DrugId, DrugBatchId, Quantity, HistoricalUnitPrice, HistoricalCostPrice)
VALUES
    (1, 1,   1,   1, 5,  20000.00, 15000.00),
    (2, 2,   2,   2, 5,  27000.00, 20250.00),
    (3, 3, 101, 101, 3,  65000.00, 48000.00),
    (4, 4, 102, 102, 2, 120000.00, 90000.00),
    (5, 5,  62,  62, 3,  50000.00, 37500.00),
    (6, 6,   4,   4, 5,  60000.00, 45000.00),
    (7, 7,   5,   5, 5,  40000.00, 30000.00),
    (8, 8,  62,  62, 5,  50000.00, 37500.00);
SET IDENTITY_INSERT dbo.InvoiceItem OFF;

-- Sync Batch QuantityOnHand after net completed sales & returns
UPDATE dbo.DrugBatch SET QuantityOnHand = 35 WHERE DrugBatchId = 1;
UPDATE dbo.DrugBatch SET QuantityOnHand = 45 WHERE DrugBatchId = 2;
UPDATE dbo.DrugBatch SET QuantityOnHand = 66 WHERE DrugBatchId = 4;
UPDATE dbo.DrugBatch SET QuantityOnHand = 75 WHERE DrugBatchId = 5;
UPDATE dbo.DrugBatch SET QuantityOnHand = 45 WHERE DrugBatchId = 62;

-- 21. RETURN RECEIPTS & ITEMS (1 Completed + 1 Cancelled)
SET IDENTITY_INSERT dbo.ReturnReceipt ON;
INSERT INTO dbo.ReturnReceipt
    (ReturnReceiptId, ReturnDocumentCode, OriginalInvoiceId, CustomerId, CreatedByUserId,
     DocumentDate, TransactionType, Reason, TotalRefundAmount, Status, Notes, CreatedAt)
VALUES
    (1, N'TH-202611-001', 6, 5, 3, '2026-11-20 10:00:00', 1, N'Khách trả bớt 1 hộp Exopadin dư liều', 60000.00, 2, N'Hoàn tiền mặt & hoàn tồn kho lô 4', '2026-11-20 10:00:00'),
    (2, N'TH-202611-002', 7, 6, 3, '2026-11-29 11:00:00', 1, N'Phiếu trả lập nhầm đã hủy', 40000.00, 3, N'Đã hủy phiếu đổi trả', '2026-11-29 11:00:00');
SET IDENTITY_INSERT dbo.ReturnReceipt OFF;

SET IDENTITY_INSERT dbo.ReturnReceiptItem ON;
INSERT INTO dbo.ReturnReceiptItem
    (ReturnReceiptItemId, ReturnReceiptId, DrugId, DrugBatchId, ReturnedQuantity, HistoricalRefundUnitPrice, RestockToInventory)
VALUES
    (1, 1, 4, 4, 1, 60000.00, 1),
    (2, 2, 5, 5, 1, 40000.00, 1);
SET IDENTITY_INSERT dbo.ReturnReceiptItem OFF;

COMMIT TRANSACTION;
GO
