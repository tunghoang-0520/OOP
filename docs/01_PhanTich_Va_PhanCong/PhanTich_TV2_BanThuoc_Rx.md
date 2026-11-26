# PHÂN TÍCH NGHIỆP VỤ PHÂN HỆ BÁN THUỐC POS, ĐƠN THUỐC Rx, KHÁCH HÀNG & BÁO CÁO TỔNG HỢP (TV2)
## Đề tài: Hệ thống Thông tin Quản lý Nhà thuốc GPP (MI4090 — Nhóm 02 sinh viên)

> **Tài liệu liên kết**:
> - [KhaoSat_5HeThong_Va_MoRong_DacSac.md](KhaoSat_5HeThong_Va_MoRong_DacSac.md) *(Khảo sát 5 hệ thống thực tế, tỷ trọng 60/40, tính năng đột phá)*
> - [NhiemVu_TV2_BanThuoc_DonRx_BaoCaoTongHop.md](NhiemVu_TV2_BanThuoc_DonRx_BaoCaoTongHop.md)
> - [BFD_TongHop.mmd](../Diagrams/BFD_TongHop.mmd) · [ERD_TongHop.mmd](../Diagrams/ERD_TongHop.mmd)
> - **Mục tiêu kiểm định**: Đáp ứng trọn vẹn **Tiêu chí 3.1** (4W+1H, 2 biểu mẫu gốc `BM03` & `BM04`, BFD nhánh `F2.1–F2.4`, đặc tả `UC06–UC11` ↔ Code) cho TV2.

---

## 1. KHẢO SÁT NGHIỆP VỤ QUẦY BÁN THUỐC & ĐƠN Rx (4W + 1H)

| Trục khảo sát | Nội dung thực tế tại Nhà thuốc GPP | Ánh xạ vào Thiết kế `Pharmacy.Sales` |
| :--- | :--- | :--- |
| **Who (Ai?)** | 1. **Dược sĩ bán hàng (`Pharmacist`)**: tiếp đón khách, tra cứu tiền sử dị ứng, kiểm tra đơn bác sĩ Rx, tư vấn tương tác thuốc, lập hóa đơn & thu tiền.<br>2. **Chủ nhà thuốc (`Admin`)**: duyệt hủy hóa đơn đã thanh toán trong 24h, quản trị tài khoản RBAC, xem báo cáo lợi nhuận gộp `BC05` và bảng dự báo nhập hàng.<br>3. **Khách hàng (`KhachHang`)**: khách vãng lai (mua OTC) hoặc khách thành viên tích điểm 4 hạng (`Standard/Silver/Gold/VIP`), có thể mang đơn thuốc bác sĩ (Rx) hoặc có tiền sử dị ứng hoạt chất. | `NguoiDung`, `KhachHang : PersonBase` (LSP #2), `RoleGuard` cưỡng chế RBAC ngay tại dòng đầu mỗi Service. |
| **What (Cái gì?)** | - **Hồ sơ Khách hàng**: mã, họ tên, SĐT, ngày sinh, `TienSuDiUng`, `DiemTichLuy`, `HangThanhVien`.<br>- **Đơn thuốc Bác sĩ (`DonThuoc`)**: mã đơn, bác sĩ kê đơn, cơ sở y tế, chẩn đoán, ngày kê, ngày hết hạn (tối đa 5 ngày theo quy chế kê đơn Bộ Y tế), danh mục thuốc Rx & liều dùng.<br>- **Hóa đơn (`HoaDon` & `ChiTietHoaDon`)**: kênh OTC/Rx, chiến lược giảm giá (`IDiscountStrategy`), `TamTinh`, `TienGiamGia`, `TongThanhToan`, snapshot `DonGiaBanLichSu` & `DonGiaVonLichSu` theo từng lô FEFO. | 5 Rich Domain Entities (`KhachHang`, `DonThuoc`, `ChiTietDonThuoc`, `HoaDon`, `ChiTietHoaDon`) + `ClinicalSafetyAdvisor` (`BR11`). |
| **When (Khi nào?)** | - **Trước khi thanh toán**: kiểm tra dị ứng / dị ứng chéo (`BR07+`), trùng hoạt chất & tương tác thuốc (`BR11`), hiệu lực đơn Rx 5 ngày & SL kê (`BR06`).<br>- **Khi bấm Thanh toán**: trừ kho FEFO bên TV1 + lưu hóa đơn + tích điểm KH trong **1 ACID Transaction**.<br>- **Trong vòng 24 giờ sau khi bán**: chỉ `Admin` được phép hủy hóa đơn & hoàn kho đúng lô gốc (`BR09`). | `PharmacyCheckoutFacade.CompleteSale` & `CancelInvoice` dùng chung `SqlUnitOfWork` với TV1. |
| **Where (Ở đâu?)** | Quầy bán lẻ POS (`frm_nv_BanThuocHoaDon`), bàn tiếp nhận đơn (`frm_nv_DonThuocRx`), khu vực tư vấn dược lâm sàng (`frm_nv_TroLyLamSangVaDuBao`) và phòng quản trị (`frm_bc_DoanhThuLoiNhuan`, `frm_nv_QuanLyNguoiDung`). | 6 Form TV2 + `frm000_Login` tích hợp thống nhất trên `frm000_MainShell`. |
| **Why (Tại sao?)** | Khắc phục 5 rủi ro lớn tại quầy thuốc: (1) bán thuốc kê đơn Rx không có đơn/đơn hết hạn/quá SL; (2) bán nhầm hoạt chất khách dị ứng hoặc trùng hoạt chất gây ngộ độc; (3) sai giá vốn khi 1 dòng bán tách nhiều lô FEFO; (4) gian lận tự hủy hóa đơn sau khi thu tiền; (5) thất thoát do không tính trừ thiệt hại xuất hủy vào lợi nhuận thực. | Cưỡng chế `BR06–BR12`, snapshot giá bán/vốn lịch sử, RBAC tầng Service và báo cáo `BC05` nối thật TV1↔TV2. |
| **How (Thế nào?)** | Phân hệ `Pharmacy.Sales` hoàn toàn độc lập (`0 ref` `Pharmacy.Inventory`, `SqlClient`, `WinForms`), giao tiếp TV1 qua `IInventoryService`, `IInventoryQueryService`, `IUnitOfWork`, `IPharmacyEventBus` và lắp ráp DI duy nhất tại `CompositionRoot.cs`. | 4 GoF Patterns (`Strategy`, `Facade`, `Observer`, `Factory Method`) + 100% ADO.NET `SqlParameter`. |

---

## 2. MÔ PHỎNG CHI TIẾT 02 BIỂU MẪU GỐC GPP (PHẦN TV2)

### 2.1. Biểu mẫu `BM03` — Đơn Thuốc Bác Sĩ (Chuẩn Thông tư Bộ Y tế — Thuốc Kê Đơn Rx)

```text
SỞ Y TẾ HÀ NỘI — BỆNH VIỆN BẠCH MAI                  Mẫu số: BM03-BYT (Rx)
Cơ sở y tế: Bệnh viện Bạch Mai                       Mã đơn: DT-202611-002
                                                     Ngày kê: 28/11/2026
                                                     Hạn lĩnh thuốc (5 ngày): 03/12/2026
                          ĐƠN THUỐC BÁC SĨ (Rx)

Họ tên bệnh nhân : [KH008] Bùi Quang Minh            SĐT: 0911000008
Tiền sử dị ứng   : Không                             Bác sĩ kê đơn: BS. Phạm Văn Khoa
Chẩn đoán        : Theo dõi tăng huyết áp định kỳ    Trạng thái: Pending / Fulfilled / Expired

+-----+----------+---------------------+--------------------+-----+--------+--------------------------------+
| STT | Mã thuốc | Tên thuốc (Rx)      | Hoạt chất          | ĐVT | SL kê  | Liều dùng & Cách dùng          |
+-----+----------+---------------------+--------------------+-----+--------+--------------------------------+
|  1  | TH007    | Amlodipin 5mg Stella| Amlodipine         | Hộp |      6 | Uống 1 viên buổi sáng          |
|  2  | TH008    | Losartan 50mg Stada | Losartan Potassium | Hộp |      4 | Uống 1 viên buổi sáng          |
+-----+----------+---------------------+--------------------+-----+--------+--------------------------------+

   Dược sĩ tiếp nhận (TV2)                               Bác sĩ khám bệnh kê đơn
   (Ký, kiểm tra BR06 & BR07)                              (Ký, ghi rõ họ tên)
```

| Vùng biểu mẫu | Trường trên `BM03` | Kiểu dữ liệu & Định dạng | Bảng / Cột CSDL ánh xạ | Quy tắc kiểm tra |
| :--- | :--- | :--- | :--- | :--- |
| Header | Mã đơn thuốc | `string` (`DT-YYYYMM-XXX`) | `DonThuoc.MaDonThuoc` | Không rỗng, duy nhất (`UQ`) |
| Header | Bệnh nhân / Tiền sử dị ứng | `int` + Hiển thị `HoTen`, `TienSuDiUng` | `DonThuoc.KhachHangId` → `KhachHang` | Khách hàng đang `IsActive = 1`; kiểm `BR07+` |
| Header | Bác sĩ / Cơ sở y tế / Chẩn đoán | `string` (`NVARCHAR`) | `DonThuoc.BacSiKeDon`, `CoSoYTe`, `ChanDoan` | Bắt buộc nhập trước khi lưu |
| Header | Ngày kê / Hạn lĩnh thuốc | `DateTime` (`dd/MM/yyyy`) | `DonThuoc.NgayKeDon`, `NgayHetHanDon` | `NgayHetHanDon = NgayKeDon + 5 ngày` (`BR06`) |
| Header | Trạng thái đơn | `PrescriptionStatus` (`tinyint`) | `DonThuoc.TrangThai` | `Pending` → `Fulfilled` / `Expired` / `Cancelled` |
| Grid | Thuốc Rx / Hoạt chất / ĐVT | `int` + chỉ đọc từ `Thuoc` | `ChiTietDonThuoc.ThuocId` → `Thuoc` | Bắt buộc `Thuoc.IsPrescriptionOnly = 1` (`BR06`) |
| Grid | SL kê / Liều dùng / Cách dùng | `int` / `string` | `ChiTietDonThuoc.SoLuongKe`, `LieuDung`, `GhiChuCachDung` | `SoLuongKe > 0`, liều dùng không rỗng |

### 2.2. Biểu mẫu `BM04` — Hóa Đơn Bán Lẻ Thuốc Nhà Thuốc GPP

```text
NHÀ THUỐC THỰC HÀNH TỐT GPP                          Mẫu số: BM04-GPP
Địa chỉ: Số 1 Đại Cồ Việt, Hai Bà Trưng, Hà Nội      Số HĐ: HD-202611-002
                                                     Ngày lập: 12/11/2026 10:30
                     HÓA ĐƠN BÁN LẺ THUỐC (OTC / Rx)

Khách hàng       : [KH011] Dương Thị Phương          Hạng: VIP (1,480 điểm)
Đơn thuốc Rx kèm : DT-202611-001 (BS. Lê Thanh Tùng) Thu ngân: banhang01 (Lê Dược Sĩ)
Chiến lược giảm  : MEMBER_TIER (VIP -8%)             Thanh toán: Chuyển khoản

+-----+----------+------------------------+--------------+------------+-----+-----------+------------+
| STT | Mã thuốc | Tên thuốc              | Số lô FEFO   | HSD lô     | SL  | Đơn giá   | Thành tiền |
+-----+----------+------------------------+--------------+------------+-----+-----------+------------+
|  1  | TH004    | Amoxicillin 500mg DHG  | LOT-AM-2609A | 22/12/2026 |  20 |    55,000 |  1,100,000 |
|  2  | TH008    | Losartan 50mg Stada    | LOT-LO-2610A | 26/12/2026 |  20 |    72,000 |  1,440,000 |
+-----+----------+------------------------+--------------+------------+-----+-----------+------------+
                                                          TẠM TÍNH       :  2,540,000 VNĐ
                                                          GIẢM GIÁ (-8%) :   -203,200 VNĐ
                                                          TỔNG THANH TOÁN:  2,336,800 VNĐ
                                                          ĐIỂM TÍCH LŨY  :       +233 điểm
```

| Vùng biểu mẫu | Trường trên `BM04` | Kiểu dữ liệu & Định dạng | Bảng / Cột CSDL ánh xạ | Quy tắc kiểm tra |
| :--- | :--- | :--- | :--- | :--- |
| Header | Số hóa đơn / Ngày lập | `string` / `DateTime` (`dd/MM/yyyy HH:mm`) | `HoaDon.MaHoaDon`, `NgayLap` | Duy nhất (`UQ`), lập tức tại thời điểm bán |
| Header | Khách hàng / Hạng / Điểm | `int?` + Hiển thị | `HoaDon.KhachHangId` → `KhachHang` | `NULL` nếu khách vãng lai OTC; kiểm `BR07+` |
| Header | Đơn thuốc Rx kèm theo | `int?` | `HoaDon.DonThuocId` → `DonThuoc` | Bắt buộc có & còn hạn 5 ngày nếu giỏ có thuốc Rx (`BR06`) |
| Header | Chiến lược giảm / Thanh toán | `string` / `PaymentMethod` | `HoaDon.MaChienLuocGiamGia`, `PhuongThucThanhToan` | Nạp động từ `DiscountStrategyResolver` (4 strategies) |
| Grid | Thuốc / Số lô FEFO / HSD | `int` (`ThuocId`, `LoThuocId`) | `ChiTietHoaDon.ThuocId`, `LoThuocId` → `LoThuoc` | Tự động phân bổ FEFO (`BR03`), `UQ(HoaDonId, LoThuocId)` |
| Grid | SL / Đơn giá bán / Giá vốn | `int` / `decimal` (`#,##0`) | `ChiTietHoaDon.SoLuong`, `DonGiaBanLichSu`, `DonGiaVonLichSu` | Snapshot giá bán & giá vốn lô (`BR08`), `SL > 0` |
| Footer | Tạm tính / Giảm giá / Tổng TT / Điểm | `decimal` (`#,##0` VNĐ) / `int` | `HoaDon.TamTinh`, `TienGiamGia`, `TongThanhToan`, `DiemTichLuyCong` | `0 <= TienGiamGia <= TamTinh`; `TongThanhToan = TamTinh - TienGiamGia` |

---

## 3. ĐẶC TẢ CHI TIẾT 06 USE CASES PHẦN TV2 (`UC06–UC11`)

| Mã UC | Tên Use Case | Nút BFD | Form WinForms | Actor hợp lệ (RBAC) | Quy tắc & Ngoại lệ cốt lõi |
| :---: | :--- | :---: | :--- | :--- | :--- |
| **`UC06`** | Quản lý Khách hàng & Tiếp nhận Đơn Rx | `F2.1.1`, `F2.1.2` | `frm_dm_KhachHang`, `frm_nv_DonThuocRx` **[M-D #3]** | `Admin`, `Pharmacist` | `BR06` (chỉ chọn thuốc `IsPrescriptionOnly=true`, hạn 5 ngày), `BR07+` (chặn dị ứng & dị ứng chéo), `BR10` (4 hạng thành viên). |
| **`UC07`** | Bán thuốc POS OTC/Rx *(phức hợp + liên PH)* | `F2.2.1` | `frm_nv_BanThuocHoaDon` **[M-D #4]** | `Admin`, `Pharmacist` | Gọi `PharmacyCheckoutFacade.CompleteSale` + `IInventoryService.AllocateAndDeductFefo` (TV1) trong 1 `SqlUnitOfWork`, áp `IDiscountStrategy` (`BR08`, `BR12`), kiểm `BR06/BR07/BR11`, `Commit()` rồi mới `Publish()`. |
| **`UC08`** | Hủy Hóa đơn & Hoàn kho ACID *(phức hợp + liên PH)* | `F2.2.2` | `frm_nv_BanThuocHoaDon` | **Chỉ `Admin`** | `RoleGuard(Admin)` + State Guard `BR09` (cấm hủy lặp, hạn ≤ 24h) → `RestoreBatchStock` (TV1) + `DeductPoints` (KH) nguyên tử. |
| **`UC09`** | Quản trị Tài khoản & Phân quyền RBAC | `F2.3.1` | `frm000_Login`, `frm_nv_QuanLyNguoiDung` | **Chỉ `Admin`** (trừ `Login`/`ChangeOwnPassword`) | Băm `PBKDF2-SHA256` kèm 16-byte Salt (`Pbkdf2PasswordHasher`), cấm tự khóa/tự hạ quyền Admin đang đăng nhập. |
| **`UC10`** | Báo cáo Doanh thu, Đơn Rx & Lợi nhuận Gộp *(liên PH)* | `F2.3.2`, `F2.3.3` | `frm_bc_DoanhThuLoiNhuan` | `Admin` (`BC03–05`), `Pharmacist` (`BC03–04`) | CTE+JOIN tối ưu (0 N+1), loại trừ 100% đơn `Cancelled`/`Draft`, xuất Excel/PDF qua `ReportExporterFactory`, tự refresh qua `DashboardMetricsObserver`. |
| **`UC11` ★** | **Trợ lý An toàn Lâm sàng & Dự báo Nhập hàng Thông minh** *(Độc quyền)* | `F2.4.1`, `F2.4.2` | `frm_nv_TroLyLamSangVaDuBao` + banner trên `frm_nv_BanThuocHoaDon` | `Admin` (đủ 3 tab), `Pharmacist` (An toàn lâm sàng), `WarehouseManager` (Dự báo nhập & Cứu cận date) | `ClinicalSafetyAdvisor` (`BR11`: trùng hoạt chất, tương tác thuốc, dị ứng chéo Beta-lactam/NSAID) + `SmartReorderForecastService` (`DaysOfSupply`, `SuggestedReorderQty`, vốn rủi ro cận date `BR12`). |
