# BẢNG TÍNH TAY ĐỐI CHỨNG SEED DATA — PHÂN HỆ KHO THUỐC (TV1)

> **File SQL nguồn**: [02_SeedData_120Plus.sql](../Database/02_SeedData_120Plus.sql)  
> **Ngày mốc kiểm chứng (`ReferenceDate`)**: `01/12/2026` · **Kỳ báo cáo nhập hàng (`BC02`)**: `01/09/2026 – 01/12/2026`  
> **Trạng thái**: Đã chạy `ResetDatabase.ps1` và đối chiếu khớp **100%** với truy vấn SQL trên `.\SQLEXPRESS` (`PharmacyManagementDB`).

---

## 1. TÀI KHOẢN ĐĂNG NHẬP MẪU (`dbo.NguoiDung`)

Mật khẩu được băm bằng `Pbkdf2PasswordHasher` (`PBKDF2-SHA256`, `100.000` vòng lặp, salt ngẫu nhiên 16 bytes):

| ID | Mã ND | Tên đăng nhập | Mật khẩu gốc | Vai trò (`VaiTro`) | Trạng thái (`IsActive`) |
| :---: | :--- | :--- | :--- | :--- | :---: |
| `1` | `ND001` | `admin` | `Admin@123` | `Admin (1)` | Hoạt động (`1`) |
| `2` | `ND002` | `kho01` | `Kho@123` | `WarehouseManager (2)` | Hoạt động (`1`) |
| `3` | `ND003` | `banhang01` | `BanHang@123` | `Pharmacist (3)` | Hoạt động (`1`) |
| `4` | `ND004` | `nv_nghi` | `Locked@123` | `Pharmacist (3)` | Đã khóa (`0`) |

---

## 2. THỐNG KÊ SỐ DÒNG DỮ LIỆU SEED HIỆN TẠI

| Bảng CSDL | Thuộc phần | Số dòng | Ghi chú trạng thái phủ |
| :--- | :--- | :---: | :--- |
| `dbo.NguoiDung` | Dùng chung | `4` | Đủ 3 vai trò RBAC + 1 tài khoản khóa mềm (`IsActive = 0`) |
| `dbo.NhomThuoc` | TV1 | `6` | `NT01–NT06` |
| `dbo.NhaCungCap` | TV1 | `5` | 4 NCC hoạt động có công nợ khớp `PhieuNhap` Completed + 1 NCC ngừng hợp tác |
| `dbo.Thuoc` | TV1 (cha chung) | `14` | Phủ OTC/Rx, hoạt chất dị ứng (`Aspirin`, `Amoxicillin`, `Penicillin`), 3 thuốc dưới định mức, 1 thuốc khóa mềm (`TH014`) |
| `dbo.PhieuNhap` | TV1 | `8` | 6 `Completed`, 1 `Draft`, 1 `Cancelled` |
| `dbo.ChiTietPhieuNhap` | TV1 (`n-n #1`) | `26` | 100% thỏa `BR01` tại thời điểm nhập (`HSD > NSX` và `HSD > NgayLap + 30 ngày`) |
| `dbo.LoThuoc` | TV1 | `22` | 16 `Active` (gồm 3 cận date ≤30n, 2 cận date 31–90n), 2 `Depleted`, 2 `Expired` còn tồn, 2 `Disposed` |
| `dbo.PhieuXuatHuy` | TV1 | `3` | 1 `Completed` (`Admin` duyệt), 1 `Draft` (chờ `Admin`), 1 `Cancelled` |
| `dbo.ChiTietXuatHuy` | TV1 (`n-n #2`) | `5` | Khớp đúng `DonGiaVonLichSu` theo từng lô |
| **Tổng TV1 + Dùng chung** | **9 bảng** | **`93`** | **Chờ TV2 ghép tiếp ~75 dòng (5 bảng Bán hàng) → Tổng ~168 dòng ≥ 120** |

---

## 3. BẢNG TÍNH TAY BÁO CÁO `BC01` — TỒN KHO THEO LÔ & CẬN DATE

Mốc đối chiếu: **`ReferenceDate = 01/12/2026`**.  
Quy tắc khớp `InventoryReportService.GetStockAndNearExpiryReport`:
- `IsExpired`: `TrangThai != Disposed (4)` **VÀ** `HanSuDung <= 2026-12-01`
- `IsNearExpiry`: `TrangThai == Active (1)` **VÀ** `SoLuongTon > 0` **VÀ** `NOT IsExpired` **VÀ** `DaysRemaining <= WarningDays`
- `TotalUnitsInStock` & `TotalStockCostValue`: cộng trên các lô có `TrangThai != Disposed (4)` **VÀ** `SoLuongTon > 0`

### 3.1. Chi tiết tính giá trị vốn từng lô (`LoThuocId 1..22`)

| ID | Mã thuốc | Số lô | HSD | Còn (ngày tại 01/12) | Trạng thái | Tồn (`SoLuongTon`) | Giá vốn (`GiaNhapLichSu`) | Giá trị tồn (`VNĐ`) | Phân loại tại ngưỡng `30 ngày` |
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

| ThuocId | Mã thuốc | Tên thuốc | Định mức tối thiểu | Tồn khả dụng (`Active`, `HSD > 01/12`) |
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

| Mã NCC | Tên nhà cung cấp | Số phiếu `Completed` trong kỳ | Tổng nhập kỳ (`VNĐ`) | Công nợ hiện tại (`VNĐ`) |
| :--- | :--- | :---: | :---: | :---: |
| `NCC01` | `Công ty CP Dược phẩm Hậu Giang (DHG)` | `2` | `25,160,000` | `25,160,000` |
| `NCC02` | `Công ty CP Traphaco Miền Bắc` | `2` | `11,383,000` | `11,383,000` |
| `NCC03` | `Công ty TNHH Phân phối Dược Zuellig Pharma` | `1` | `9,390,000` | `9,390,000` |
| `NCC04` | `Công ty CP Dược phẩm Imexpharm` | `1` | `5,660,000` | `5,660,000` |
| `NCC05` | `Công ty Dược Minh Tâm (Ngừng hợp tác)` | `0` | `0` | `0` |
| **TỔNG CỘNG `BC02`** | **5 NCC** | **`6` phiếu hoàn thành** | **`51,593,000`** | **`51,593,000`** |

---

## 5. ĐỐI CHIẾU GIÁ BÁN / GIÁ VỐN CHO TV2 (`BC05` LỢI NHUẬN GỘP)

Khi TV2 viết Seed Data cho `ChiTietHoaDon`, cần gắn đúng cặp `(ThuocId, LoThuocId)` và copy chính xác snapshot `DonGiaBanLichSu` (từ `Thuoc.GiaBanNiemYet`) & `DonGiaVonLichSu` (từ `LoThuoc.GiaNhapLichSu`):
- VD bán lô `1` (`TH001`, `LOT-PA-2609A`): `DonGiaBanLichSu = 65,000`, `DonGiaVonLichSu = 45,000` → Lãi gộp/đơn vị = `20,000 VNĐ`.
- VD bán lô `6` (`TH005`, `LOT-AU-2609A`, thuốc **Rx**, hoạt chất **Amoxicillin**): `DonGiaBanLichSu = 185,000`, `DonGiaVonLichSu = 140,000` → Lãi gộp/đơn vị = `45,000 VNĐ`.
- Lưu ý **3 lô dùng riêng cho test xuất hủy / cấm bán**:
  - Lô `3`, `7` (`Expired`) → TV2 **không được** đưa vào `ChiTietHoaDon` đã hoàn thành; giữ tồn `15` và `10` để test `PXH #2` hoặc kiểm tra chặn `BR03` / `IT03`.
  - Lô `5`, `9` (`Disposed`, `SoLuongTon = 0`) → đã xuất hủy ở `PXH #1` (`TongGiaTriThietHai = 1,380,000 VNĐ`).
