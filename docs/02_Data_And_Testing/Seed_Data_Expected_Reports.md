# BẢNG TÍNH TAY ĐỐI CHỨNG SEED DATA — TOÀN HỆ THỐNG (TV1: BC01–BC02 & TV2: BC03–BC05)

> **File SQL nguồn**: [02_SeedData_120Plus.sql](../../Database/02_SeedData_120Plus.sql)  
> **Ngày mốc kiểm chứng (`ReferenceDate`)**: `01/12/2026` · **Kỳ báo cáo nhập hàng (`BC02`)**: `01/09/2026 – 01/12/2026`  
> **Trạng thái**: Đã chạy `ResetDatabase.ps1` và đối chiếu khớp **100%** với truy vấn SQL trên `.\SQLEXPRESS` (`PharmacyManagementDB`).

---

## 1. TÀI KHOẢN ĐĂNG NHẬP MẪU (`dbo.[User]`)

Mật khẩu được băm bằng `Pbkdf2PasswordHasher` (`PBKDF2-SHA256`, `100.000` vòng lặp, salt ngẫu nhiên 16 bytes):

| ID | Mã ND | Tên đăng nhập | Mật khẩu gốc | Vai trò (`Role`) | Trạng thái (`IsActive`) |
| :---: | :--- | :--- | :--- | :--- | :---: |
| `1` | `ND001` | `admin` | `Admin@123` | `Admin (1)` | Hoạt động (`1`) |
| `2` | `ND002` | `kho01` | `Kho@123` | `WarehouseManager (2)` | Hoạt động (`1`) |
| `3` | `ND003` | `banhang01` | `BanHang@123` | `Pharmacist (3)` | Hoạt động (`1`) |
| `4` | `ND004` | `nv_nghi` | `Locked@123` | `Pharmacist (3)` | Đã khóa (`0`) |
| `5` | `ND005` | `banhang02` | `BanHang@123` | `Pharmacist (3)` | Hoạt động (`1`) |

---

## 2. THỐNG KÊ SỐ DÒNG DỮ LIỆU SEED HIỆN TẠI

| Bảng CSDL | Thuộc phần | Số dòng | Ghi chú trạng thái phủ |
| :--- | :--- | :---: | :--- |
| `dbo.[User]` | Dùng chung | `5` | Đủ 3 vai trò RBAC (`admin`, `kho01`, `banhang01`, `banhang02`) + 1 tài khoản khóa mềm (`nv_nghi`) |
| `dbo.DrugCategory` | TV1 | `6` | `NT01–NT06` |
| `dbo.Supplier` | TV1 | `5` | 4 NCC hoạt động có công nợ khớp `ImportReceipt Completed − SupplierDebtPayment Completed` + 1 NCC ngừng hợp tác |
| `dbo.Drug` | TV1 (cha chung) | `14` | Phủ OTC/Rx, hoạt chất dị ứng (`Aspirin`, `Amoxicillin`, `Penicillin`), 3 thuốc dưới định mức, 1 thuốc khóa mềm (`TH014`) |
| `dbo.ImportReceipt` | TV1 | `8` | 6 `Completed`, 1 `Draft`, 1 `Cancelled` |
| `dbo.ImportReceiptItem` | TV1 (`n-n #1`) | `26` | 100% thỏa `BR01` tại thời điểm nhập (`ExpiryDate > ManufactureDate` và `ExpiryDate > DocumentDate + 30 ngày`) |
| `dbo.DrugBatch` | TV1 | `22` | 16 `Active` (gồm 3 cận date ≤30n, 2 cận date 31–90n), 2 `Depleted`, 2 `Expired` còn tồn, 2 `Disposed` |
| `dbo.DisposalReceipt` | TV1 | `3` | 1 `Completed` (`Admin` duyệt), 1 `Draft` (chờ `Admin`), 1 `Cancelled` |
| `dbo.DisposalReceiptItem` | TV1 (`n-n #2`) | `5` | Khớp đúng `HistoricalCostPrice` theo từng lô |
| `dbo.SupplierDebtPayment` | TV1 | `4` | 3 `Completed` (`10M`, `5M`, `4M` = `19,000,000 VNĐ`), 1 `Cancelled` (`2M`) |
| `dbo.Customer` | TV2 | `12` | Đủ 4 hạng (`Standard` gồm `KH004 = 99đ` BVA, `Silver`, `Gold`, `VIP`); `KH003` dị ứng `Penicillin`, `KH007` dị ứng `Aspirin` |
| `dbo.Prescription` | TV2 | `6` | 3 `Fulfilled`, 2 `Pending` còn hạn tại `01/12/2026`, 1 `Expired` |
| `dbo.PrescriptionItem` | TV2 (`n-n #3`) | `12` | 100% thuốc kê đơn (`IsPrescriptionOnly = 1`), 2 thuốc/đơn |
| `dbo.Invoice` | TV2 | `18` | **14 `Completed`** (09–11/2026), **2 `Draft`**, **2 `Cancelled`** |
| `dbo.InvoiceItem` | TV2 (`n-n #4`) | `36` | Khớp 100% `DrugId`, `DrugBatchId` & `HistoricalCostPrice` TV1; bảo toàn 100% tồn kho `InitialQuantity - Sold = QuantityOnHand` |
| `dbo.Promotion` | TV2 (`2.4`, `BR14`) | `4` | Đủ 4 trạng thái: đang chạy `%` có trần (`KM-THANG11-10`), giảm tiền cố định (`KM-GIAM50K`), hết hạn (`KM-TRUNGTHU-15`), đang khóa mềm (`KM-NOIBO-20`) |
| `dbo.ReturnReceipt` | TV2 (`4.3`, `BR15`) | `2` | `PDT-202611-001` (`Completed`, `Return`, `RestockToInventory = 0`, `45,000 VNĐ`, HĐ #15 OTC/`banhang01`) & `PDT-202611-002` (`Draft`, `Exchange`, `RestockToInventory = 1`, `136,000 VNĐ` — loại khỏi BC03/BC05) |
| `dbo.ReturnReceiptItem` | TV2 (`n-n #5`, FK #4–#5 TV2→TV1) | `2` | 1 dòng trả `TH009`/Lô `#18` (`RestockToInventory = 0`, bảo toàn cân bằng `dbo.DrugBatch` TV1) + 1 dòng nháp đổi `TH013`/Lô `#22` |
| **TỔNG HỢP NHÓM (TV1 + TV2)** | **18 bảng 3NF** | **`190`** | **97 dòng TV1 + 93 dòng TV2 (`banhang02` + 8 bảng Bán hàng/KM/Đổi trả) — vượt chuẩn ≥ 120 bản ghi** |

---

## 3. BẢNG TÍNH TAY BÁO CÁO `BC01` — TỒN KHO THEO LÔ & CẬN DATE

Mốc đối chiếu: **`ReferenceDate = 01/12/2026`**.  
Quy tắc khớp `InventoryReportService.GetStockAndNearExpiryReport`:
- `IsExpired`: `Status != Disposed (4)` **VÀ** `ExpiryDate <= 2026-12-01`
- `IsNearExpiry`: `Status == Active (1)` **VÀ** `QuantityOnHand > 0` **VÀ** `NOT IsExpired` **VÀ** `DaysRemaining <= WarningDays`
- `TotalUnitsInStock` & `TotalStockCostValue`: cộng trên các lô có `Status != Disposed (4)` **VÀ** `QuantityOnHand > 0`

### 3.1. Chi tiết tính giá trị vốn từng lô (`DrugBatchId 1..22`)

| ID | Mã thuốc | Số lô | HSD | Còn (ngày tại 01/12) | Trạng thái | Tồn (`QuantityOnHand`) | Giá vốn (`HistoricalCostPrice`) | Giá trị tồn (`VNĐ`) | Phân loại tại ngưỡng `30 ngày` |
| :---: | :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| `1` | `TH001` | `LOT-PA-2609A` | `15/03/2027` | `104` | `Active` | `65` | `45,000` | `2,925,000` | Bình thường |
| `2` | `TH002` | `LOT-EF-2609A` | `18/12/2026` | `17` | `Active` | `22` | `32,000` | `704,000` | **Cận date ≤ 30n (#1)** |
| `3` | `TH003` | `LOT-AS-2609A` | `15/11/2026` | `-16` | `Expired` | `15` | `22,000` | `330,000` | **Hết hạn còn tồn (#1)** |
| `4` | `TH004` | `LOT-AM-2609A` | `22/12/2026` | `21` | `Active` | `18` | `38,000` | `684,000` | **Cận date ≤ 30n (#2)** |
| `5` | `TH011` | `LOT-EN-2609A` | `25/10/2026` | `-37` | `Disposed` | `0` | `95,000` | `0` | Đã xuất hủy (PXH #1) |
| `6` | `TH005` | `LOT-AU-2609A` | `30/06/2027` | `211` | `Active` | `30` | `140,000` | `4,200,000` | Bình thường |
| `7` | `TH006` | `LOT-PE-2609A` | `22/11/2026` | `-9` | `Expired` | `10` | `28,000` | `280,000` | **Hết hạn còn tồn (#2)** |
| `8` | `TH007` | `LOT-AML-2609A` | `20/05/2027` | `170` | `Depleted` | `0` | `24,000` | `0` | Đã bán hết |
| `9` | `TH009` | `LOT-OM-2609A` | `10/11/2026` | `-21` | `Disposed` | `0` | `30,000` | `0` | Đã xuất hủy (PXH #1) |
| `10` | `TH001` | `LOT-PA-2610B` | `30/11/2027` | `364` | `Active` | `120` | `46,000` | `5,520,000` | Bình thường (Lô FEFO #2) |
| `11` | `TH008` | `LOT-LO-2610A` | `26/12/2026` | `25` | `Active` | `25` | `52,000` | `1,300,000` | **Cận date ≤ 30n (#3)** |
| `12` | `TH010` | `LOT-SM-2610A` | `15/01/2027` | `45` | `Active` | `20` | `82,000` | `1,640,000` | Cận date mốc `60n` |
| `13` | `TH012` | `LOT-BE-2610A` | `10/02/2027` | `71` | `Active` | `12` | `58,000` | `696,000` | Cận date mốc `90n` |
| `14` | `TH004` | `LOT-AM-2610B` | `15/08/2027` | `257` | `Active` | `80` | `39,000` | `3,120,000` | Bình thường (Lô FEFO #2) |
| `15` | `TH007` | `LOT-AML-2610B` | `30/09/2027` | `303` | `Active` | `48` | `24,500` | `1,176,000` | Bình thường |
| `16` | `TH011` | `LOT-EN-2610B` | `20/10/2027` | `323` | `Active` | `36` | `96,000` | `3,456,000` | Bình thường |
| `17` | `TH002` | `LOT-EF-2611B` | `31/12/2027` | `395` | `Active` | `70` | `33,000` | `2,310,000` | Bình thường (Lô FEFO #2) |
| `18` | `TH009` | `LOT-OM-2611B` | `15/01/2028` | `410` | `Active` | `42` | `31,000` | `1,302,000` | Bình thường |
| `19` | `TH013` | `LOT-BT-2611A` | `30/07/2027` | `241` | `Depleted` | `0` | `45,000` | `0` | Đã bán hết |
| `20` | `TH003` | `LOT-AS-2611B` | `28/02/2028` | `454` | `Active` | `15` | `23,000` | `345,000` | Bình thường (Thuốc dưới ĐM) |
| `21` | `TH006` | `LOT-PE-2611B` | `15/03/2028` | `470` | `Active` | `12` | `29,000` | `348,000` | Bình thường (Thuốc dưới ĐM) |
| `22` | `TH013` | `LOT-BT-2611B` | `30/06/2028` | `577` | `Active` | `45` | `46,000` | `2,070,000` | Bình thường |

### 3.2. Tổng cộng chuẩn `BC01` theo 3 ngưỡng cảnh báo (tại `01/12/2026`)

| Ngưỡng (`WarningDays`) | `TotalBatches` | `NearExpiryBatchCount` | `ExpiredBatchCount` | `TotalUnitsInStock` | `TotalStockCostValue` (`VNĐ`) |
| :---: | :---: | :---: | :---: | :---: | :---: |
| **`30 ngày`** | `22` | **`3`** (`#2, #4, #11`) | **`2`** (`#3, #7`) | **`685`** | **`32,406,000`** |
| **`60 ngày`** | `22` | **`4`** (`#2, #4, #11, #12`) | **`2`** (`#3, #7`) | **`685`** | **`32,406,000`** |
| **`90 ngày`** | `22` | **`5`** (`#2, #4, #11, #12, #13`) | **`2`** (`#3, #7`) | **`685`** | **`32,406,000`** |

*(Ghi chú: Tổng `685` ĐVT và `32,406,000 VNĐ` giữ ổn định trên phần Seed TV1 trước khi TV2 bổ sung hóa đơn làm thay đổi tồn kho — khi TV2 thêm hóa đơn vào `02_SeedData_120Plus.sql`, TV1 và TV2 cần trừ đúng lượng tồn đã bán tương ứng trên các lô `Active`.)*

### 3.3. Danh sách thuốc dưới định mức tồn tối thiểu tại `01/12/2026` (kích hoạt `LowStockAlertObserver`)

| DrugId | Mã thuốc | Tên thuốc | Định mức tối thiểu | Tồn khả dụng (`Active`, `ExpiryDate > 01/12`) |
| :---: | :--- | :--- | :---: | :---: |
| `3` | `TH003` | `Aspirin 81mg bao tan trong ruột` | `25` | `15` *(không tính 15 của lô `#3` đã Expired)* |
| `6` | `TH006` | `Penicillin V Kali 1.000.000 IU` | `20` | `12` *(không tính 10 của lô `#7` đã Expired)* |
| `12` | `TH012` | `Berocca Performance viên sủi` | `20` | `12` |

---

## 4. BẢNG TÍNH TAY BÁO CÁO `BC02` — NHẬP HÀNG THEO KỲ & CÔNG NỢ NCC

Kỳ đối chiếu: **`01/09/2026 – 01/12/2026`**.

### 4.1. Chi tiết 8 phiếu nhập trong kỳ

| ID | Mã phiếu | Ngày lập | NCC | Trạng thái | Tổng tiền nhập (`VNĐ`) | Ghi nhận công nợ? |
| :---: | :--- | :---: | :--- | :--- | :---: | :---: |
| `1` | `PN-202609-001` | `10/09/2026` | `NCC01` | `Completed (2)` | `12,110,000` | Có |
| `2` | `PN-202609-002` | `22/09/2026` | `NCC02` | `Completed (2)` | `8,390,000` | Có |
| `3` | `PN-202610-001` | `08/10/2026` | `NCC01` | `Completed (2)` | `13,050,000` | Có |
| `4` | `PN-202610-002` | `18/10/2026` | `NCC03` | `Cancelled (3)` | `2,470,000` | Không |
| `5` | `PN-202610-003` | `25/10/2026` | `NCC03` | `Completed (2)` | `9,390,000` | Có |
| `6` | `PN-202611-001` | `09/11/2026` | `NCC04` | `Completed (2)` | `5,660,000` | Có |
| `7` | `PN-202611-002` | `22/11/2026` | `NCC02` | `Completed (2)` | `2,993,000` | Có |
| `8` | `PN-202611-003` | `28/11/2026` | `NCC01` | `Draft (1)` | `4,430,000` | Không |

### 4.2. Tổng hợp theo Nhà cung cấp (`SupplierDebtSummary`)

| Mã NCC | Tên nhà cung cấp | Số phiếu `Completed` trong kỳ | Tổng nhập kỳ (`VNĐ`) | Đã thanh toán kỳ (`VNĐ`) | Công nợ hiện tại (`VNĐ`) |
| :--- | :--- | :---: | :---: | :---: | :---: |
| `NCC01` | `Công ty CP Dược phẩm Hậu Giang (DHG)` | `2` | `25,160,000` | `10,000,000` | `15,160,000` |
| `NCC02` | `Công ty CP Traphaco Miền Bắc` | `2` | `11,383,000` | `5,000,000` | `6,383,000` |
| `NCC03` | `Công ty TNHH Phân phối Dược Zuellig Pharma` | `1` | `9,390,000` | `4,000,000` | `5,390,000` |
| `NCC04` | `Công ty CP Dược phẩm Imexpharm` | `1` | `5,660,000` | `0` *(phiếu 2M đã hủy)* | `5,660,000` |
| `NCC05` | `Công ty Dược Minh Tâm (Ngừng hợp tác)` | `0` | `0` | `0` | `0` |
| **TỔNG CỘNG `BC02`** | **5 NCC** | **`6` phiếu hoàn thành** | **`51,593,000`** | **`19,000,000`** | **`32,593,000`** |

---

## 5. ĐỐI CHIẾU GIÁ BÁN / GIÁ VỐN CHO TV2 (`BC05` LỢI NHUẬN GỘP)

Khi TV2 viết Seed Data cho `InvoiceItem`, cần gắn đúng cặp `(DrugId, DrugBatchId)` và copy chính xác snapshot `HistoricalUnitPrice` (từ `Drug.ListPrice`) & `HistoricalCostPrice` (từ `DrugBatch.HistoricalCostPrice`):
- VD bán lô `1` (`TH001`, `LOT-PA-2609A`): `HistoricalUnitPrice = 65,000`, `HistoricalCostPrice = 45,000` → Lãi gộp/đơn vị = `20,000 VNĐ`.
- VD bán lô `6` (`TH005`, `LOT-AU-2609A`, thuốc **Rx**, hoạt chất **Amoxicillin**): `HistoricalUnitPrice = 185,000`, `HistoricalCostPrice = 140,000` → Lãi gộp/đơn vị = `45,000 VNĐ`.
- Lưu ý **3 lô dùng riêng cho test xuất hủy / cấm bán**:
  - Lô `3`, `7` (`Expired`) → TV2 **không được** đưa vào `InvoiceItem` đã hoàn thành; giữ tồn `15` và `10` để test `PXH #2` hoặc kiểm tra chặn `BR03` / `IT03`.
  - Lô `5`, `9` (`Disposed`, `QuantityOnHand = 0`) → đã xuất hủy ở `PXH #1` (`TotalLossAmount = 1,380,000 VNĐ`).

---

## 6. BẢNG TÍNH TAY BÁO CÁO `BC03` (TV2) — DOANH THU THEO KỲ / NHÂN VIÊN / OTC–Rx (ĐỒNG BỘ TRỪ ĐỔI TRẢ)

Kỳ đối chiếu: **`01/09/2026 – 01/12/2026`** (tính **14 hóa đơn `Completed` (`Status = 2`)** và trừ khoản hoàn trả từ **1 phiếu đổi trả `Completed`** `PDT-202611-001` ngày `2026-11-29` trị giá **`45,000 VNĐ`** trên `HD-202611-004`, `RestockToInventory = 0` nên không giảm COGS; loại bỏ hoàn toàn **2 HĐ `Draft`**, **2 HĐ `Cancelled`** và **1 phiếu đổi trả `Draft`** `PDT-202611-002`).

### 6.1. Bảng kê chi tiết 14 Hóa đơn `Completed` (kèm Tiền hoàn đổi trả)

| Mã HĐ | Ngày lập | NV | Kênh | Chiến lược GG | Tạm tính (VNĐ) | Giảm giá (VNĐ) | Hoàn đổi trả (VNĐ) | Doanh thu thuần (VNĐ) | Giá vốn COGS (VNĐ) | Lãi gộp HĐ (VNĐ) |
| :--- | :---: | :---: | :---: | :--- | ---: | ---: | ---: | ---: | ---: | ---: |
| `HD-202609-001` | `2026-09-12` | `banhang01` | OTC | `NONE` | 1,034,000 | 0 | 0 | **1,034,000** | 706,000 | 328,000 |
| `HD-202609-002` | `2026-09-24` | `banhang01` | Rx | `MEMBER_TIER` | 3,060,000 | 91,800 | 0 | **2,968,200** | 2,236,000 | 732,200 |
| `HD-202609-003` | `2026-09-26` | `banhang02` | OTC | `MEMBER_TIER` | 1,034,000 | 31,020 | 0 | **1,002,980** | 706,000 | 296,980 |
| `HD-202609-004` | `2026-09-29` | `banhang01` | OTC | `NONE` | 969,000 | 0 | 0 | **969,000** | 661,000 | 308,000 |
| `HD-202610-001` | `2026-10-10` | `banhang01` | OTC | `NONE` | 1,231,000 | 0 | 0 | **1,231,000** | 874,000 | 357,000 |
| `HD-202610-002` | `2026-10-27` | `banhang01` | Rx | `MEMBER_TIER` | 2,356,000 | 117,800 | 0 | **2,238,200** | 1,494,000 | 744,200 |
| `HD-202610-003` | `2026-10-28` | `banhang02` | OTC | `MEMBER_TIER` | 1,510,000 | 75,500 | 0 | **1,434,500** | 1,072,000 | 362,500 |
| `HD-202610-004` | `2026-10-29` | `admin` | OTC | `BULK_ORDER` | 1,302,000 | 65,100 | 0 | **1,236,900** | 924,000 | 312,900 |
| `HD-202610-005` | `2026-10-31` | `banhang02` | OTC | `MEMBER_TIER` | 1,540,000 | 123,200 | 0 | **1,416,800** | 1,096,000 | 320,800 |
| `HD-202611-001` | `2026-11-11` | `banhang01` | OTC | `MEMBER_TIER` | 1,540,000 | 46,200 | 0 | **1,493,800** | 1,024,000 | 469,800 |
| `HD-202611-002` | `2026-11-12` | `banhang01` | Rx | `MEMBER_TIER` | 2,540,000 | 203,200 | 0 | **2,336,800** | 1,800,000 | 536,800 |
| `HD-202611-003` | `2026-11-24` | `banhang02` | OTC | `BULK_ORDER` | 1,700,000 | 85,000 | 0 | **1,615,000** | 1,130,000 | 485,000 |
| `HD-202611-004` | `2026-11-27` | `banhang01` | OTC | `NONE` | 508,000 | 0 | **45,000** | **463,000** | 356,000 | 107,000 |
| `HD-202611-007` | `2026-11-30` | `banhang02` | OTC | `MEMBER_TIER` | 582,000 | 17,460 | 0 | **564,540** | 398,000 | 166,540 |
| **TỔNG 14 HĐ `Completed`** | **09–11/2026** | **3 NV** | **11 OTC / 3 Rx** | — | **20,906,000** | **856,280** | **45,000** | **20,004,720** | **14,477,000** | **5,527,720** |

### 6.2. Tổng hợp `BC03` theo Tháng, Nhân viên & Kênh OTC/Rx

| Nhóm phân tách | Số HĐ | Tạm tính (VNĐ) | Giảm giá (VNĐ) | Hoàn đổi trả (VNĐ) | Doanh thu thuần (VNĐ) | Giá vốn COGS (VNĐ) | Lãi gộp HĐ (VNĐ) |
| :--- | :---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Tháng `2026-09` | `4` | 6,097,000 | 122,820 | 0 | **5,974,180** | 4,309,000 | 1,665,180 |
| Tháng `2026-10` | `5` | 7,939,000 | 381,600 | 0 | **7,557,400** | 5,460,000 | 2,097,400 |
| Tháng `2026-11` | `5` | 6,870,000 | 351,860 | **45,000** | **6,473,140** | 4,708,000 | 1,765,140 |
| Nhân viên `admin` | `1` | 1,302,000 | 65,100 | 0 | **1,236,900** | 924,000 | 312,900 |
| Nhân viên `banhang01` | `8` | 13,238,000 | 459,000 | **45,000** | **12,734,000** | 9,151,000 | 3,583,000 |
| Nhân viên `banhang02` | `5` | 6,366,000 | 332,180 | 0 | **6,033,820** | 4,402,000 | 1,631,820 |
| Phân loại **OTC** | `11` | 12,950,000 | 443,480 | **45,000** | **12,461,520** | 8,947,000 | 3,514,520 |
| Phân loại **Rx** | `3` | 7,956,000 | 412,800 | 0 | **7,543,200** | 5,530,000 | 2,013,200 |

---

## 7. BẢNG TÍNH TAY BÁO CÁO `BC04` (TV2) — KHÁCH HÀNG & TIÊU THỤ ĐƠN THUỐC Rx

*(Khớp thứ tự sắp xếp `SqlConsolidatedReportRepository.GetCustomerPrescriptionReport`: `TotalSpent DESC, LoyaltyPoints DESC, CustomerCode ASC`; 2 hóa đơn khách vãng lai `CustomerId = NULL` trị giá `969,000 + 508,000 = 1,477,000 VNĐ` không gán vào khách thành viên.)*

| Mã KH | Họ tên | Hạng | Điểm | Dị ứng | Đơn Rx Tổng | Đã cấp | Chờ cấp | Hết hạn | HĐ `Completed` | Tổng chi tiêu (VNĐ) |
| :--- | :--- | :---: | ---: | :--- | :---: | :---: | :---: | :---: | :---: | ---: |
| `KH002` | Trần Quốc Bảo | `Silver` | 240 | — | 1 | 1 | 0 | 0 | 2 | **3,532,740** |
| `KH011` | Dương Thị Phương | `VIP` | 1480 | — | 1 | 1 | 0 | 0 | 1 | **2,336,800** |
| `KH006` | Vũ Đức Huy | `Gold` | 620 | — | 1 | 1 | 0 | 0 | 1 | **2,238,200** |
| `KH012` | Tạ Văn Sơn | `Standard` | 30 | — | 0 | 0 | 0 | 0 | 1 | **1,615,000** |
| `KH007` | Đặng Thị Lan Anh | `Silver` | 180 | Aspirin | 0 | 0 | 0 | 0 | 1 | **1,493,800** |
| `KH008` | Bùi Quang Minh | `Gold` | 740 | — | 1 | 0 | 1 | 0 | 1 | **1,434,500** |
| `KH010` | Ngô Thành Nam | `VIP` | 1250 | — | 0 | 0 | 0 | 0 | 1 | **1,416,800** |
| `KH009` | Đỗ Thị Ngọc Mai | `Gold` | 850 | — | 1 | 0 | 1 | 0 | 1 | **1,236,900** |
| `KH003` | Lê Thị Cẩm Vân | `Standard` | 60 | Penicillin | 0 | 0 | 0 | 0 | 1 | **1,231,000** |
| `KH001` | Nguyễn Minh Anh | `Standard` | 45 | — | 0 | 0 | 0 | 0 | 1 | **1,034,000** |
| `KH005` | Hoàng Thu Hà | `Silver` | 310 | — | 1 | 0 | 0 | 1 | 1 | **1,002,980** |
| `KH004` | Phạm Hoàng Dũng | `Standard` | 99 | — | 0 | 0 | 0 | 0 | 0 | **0** |
| **TỔNG 12 KH** | — | **4 hạng** | — | **2 dị ứng** | **6** | **3** | **2** | **1** | **12** | **18,572,720** |

---

## 8. BẢNG TÍNH TAY BÁO CÁO `BC05` (LIÊN PHÂN HỆ TV1 ↔ TV2) — NHẬP–XUẤT–TỒN & LỢI NHUẬN GỘP

Kỳ kiểm chứng Integration Test `IT07` & `IT14`: **`01/09/2026 – 01/12/2026`**.

| Chỉ tiêu `ConsolidatedProfitSummaryDto` | Nguồn phân hệ | Công thức đối chiếu | Giá trị chuẩn (Expected) |
| :--- | :---: | :--- | ---: |
| `CompletedInvoiceCount` | TV2 | `COUNT(Invoice WHERE Status = 2)` | **`14`** |
| `CancelledInvoiceCount` | TV2 | `COUNT(Invoice WHERE Status = 3)` | **`2`** |
| `TotalSubtotal` | TV2 | `SUM(Invoice.Subtotal)` (14 HĐ `Completed`) | **`20,906,000 VNĐ`** |
| `TotalDiscount` | TV2 | `SUM(Invoice.DiscountAmount)` (14 HĐ `Completed`) | **`856,280 VNĐ`** |
| **`TotalReturnRefund`** | **TV2 (`4.3`)** | `SUM(ReturnReceipt.TotalRefundAmount WHERE Status = 2)` (`PDT-202611-001`) | **`45,000 VNĐ`** |
| **`NetRevenue`** *(sau đổi trả)* | **TV2** | `TotalSubtotal - TotalDiscount - TotalReturnRefund` | **`20,004,720 VNĐ`** |
| **`TotalCogs`** *(thuần)* | **TV2 ↔ TV1** | `SUM(InvoiceItem.Quantity * HistoricalCostPrice) - SUM(ReturnReceiptItem[RestockToInventory=1].ReturnedQuantity * HistoricalCostPrice)` | **`14,477,000 VNĐ`** |
| **`TotalDisposalLoss`** | **TV1** | `SUM(DisposalReceipt.TotalLossAmount WHERE Status = 2)` (`PXH-202611-001`) | **`1,380,000 VNĐ`** |
| `TotalImportValue` | TV1 | `SUM(ImportReceipt.TotalImportAmount WHERE Status = 2)` (6 PN `Completed`) | **`51,593,000 VNĐ`** |
| **`GrossProfit`** | **TV1 ↔ TV2** | `NetRevenue - TotalCogs - TotalDisposalLoss` | **`4,147,720 VNĐ`** |
| **`GrossProfitMarginPercent`** | **TV1 ↔ TV2** | `ROUND(GrossProfit / NetRevenue * 100, 2)` | **`20.73%`** |

> **Kiểm tra công thức `BC05`**: `(20,906,000 − 856,280 − 45,000)` − `14,477,000` − `1,380,000` = **`4,147,720 VNĐ`** (`20.73`%).  
> *(Lưu ý: `PDT-202611-001` có `RestockToInventory = 0` nên không trừ COGS; khi phát sinh phiếu đổi trả có `RestockToInventory = 1` như trong `IT14`, `SqlConsolidatedReportRepository` tự động trừ thêm phần giá vốn hoàn kho ở cả tổng `TotalCogs` lẫn chi tiết `DrugDetails`.)*
