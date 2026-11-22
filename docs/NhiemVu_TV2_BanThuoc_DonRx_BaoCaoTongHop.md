# BẢNG PHÂN CÔNG NHIỆM VỤ CHI TIẾT — THÀNH VIÊN 2 (TV2)
## Phân hệ: Quản lý Bán thuốc (POS), Đơn thuốc Bác sĩ (Rx), Khách hàng & Báo cáo Tổng hợp (`Pharmacy.Sales`)

> **Đề tài**: Xây dựng Hệ thống Thông tin Quản lý Nhà thuốc (MI4090 — Nhóm 02 sinh viên)
> **Mục tiêu cá nhân**: Đạt **Mức A (0.50/0.50)** trên toàn bộ tiêu chí phụ trách & **Hệ số cá nhân 1.00** (đóng góp mã logic **45%–55%**, rải đều 4 tuần, tự vượt qua Live OCP, Live Fault-Injection, Debug Call Stack & Vấn đáp chéo).
> **Tài liệu gốc liên kết**: [PhanTich_Va_PhanCong_QuanLyNhaThuoc_DiemA.md](PhanTich_Va_PhanCong_QuanLyNhaThuoc_DiemA.md) | [Checklist_PhanCong_TV1_TV2.csv](Checklist_PhanCong_TV1_TV2.csv)

---

## 1. TỔNG QUAN PHẠM VI SỞ HỮU DỌC CỦA TV2

| Hạng mục | Chỉ tiêu bắt buộc của TV2 | Chi tiết sản phẩm TV2 sở hữu |
| :--- | :--- | :--- |
| **Project / Namespace** | 1 module lõi độc lập | `Pharmacy.Sales` *(chỉ ref `Pharmacy.Shared`, **0 ref** `Pharmacy.Inventory`, `SqlClient`, `WinForms`)* + phần DAL `Repositories/Sales/*` + phần UI `WinForms/Sales/*` + `CompositionRoot.cs` |
| **Nhánh BFD cấp 2** | ≥ 3 nhánh (đạt **3**) | `F2.1` Khách hàng & Đơn thuốc Rx · `F2.2` Bán thuốc POS & Đổi/Trả HĐ · `F2.3` Quản trị RBAC & BC Doanh thu/Lợi nhuận |
| **Use Cases cốt lõi** | ≥ 4 UC (đạt **5**) | `UC06` Khách hàng & Tiếp nhận Đơn Rx · `UC07` Bán thuốc OTC/Rx *(phức hợp + liên PH)* · `UC08` Hủy Hóa đơn & Hoàn kho *(phức hợp + liên PH)* · `UC09` Quản trị User & RBAC · `UC10` Dashboard & BC Lợi nhuận tổng hợp *(liên PH)* |
| **Form WinForms** | ≥ 4 Form NV (đạt **5 NV + 1 Login**) | 1. `frm000_Login` *(Đăng nhập hash)*<br>2. `frm_dm_KhachHang`<br>3. `frm_nv_DonThuocRx` **[Master-Detail #3]**<br>4. `frm_nv_BanThuocHoaDon` **[Master-Detail #4]**<br>5. `frm_nv_QuanLyNguoiDung` *(RBAC)*<br>6. `frm_bc_DoanhThuLoiNhuan` *(Tổng hợp liên PH)* |
| **Báo cáo thống kê** | ≥ 2 BC + ≥ 1 tổng hợp (đạt **3**) | `BC03` Doanh thu theo Kỳ/NV/OTC-Rx · `BC04` Khách hàng & Tiêu thụ Đơn Rx · **`BC05` Tổng hợp Nhập–Xuất–Tồn & Lợi nhuận Gộp TV1↔TV2** (nối giá vốn lô TV1 với doanh thu TV2) |
| **CSDL 3NF** | 6 bảng (2 bảng n-n, 3 FK nối TV1) | `NguoiDung` *(Shared)*, `KhachHang`, `DonThuoc`, `ChiTietDonThuoc` *(n-n, **FK #1** → `Thuoc`)*, `HoaDon`, `ChiTietHoaDon` *(n-n, **FK #2** → `Thuoc`, **FK #3** → `LoThuoc`)* |
| **Lớp Rich Domain** | 6 lớp Entity + 1 Base | `PersonBase` *(Shared)*, `NguoiDung` *(Shared)*, `KhachHang`, `DonThuoc`, `ChiTietDonThuoc`, `HoaDon`, `ChiTietHoaDon` *(0 Anemic, `private set`, `IReadOnlyList<T>`)* |
| **Quy tắc nghiệp vụ** | ≥ 4 quy tắc (đạt **5**) | `BR06` Bắt buộc Đơn Rx & Hạn 5 ngày *(liên PH)* · `BR07` Cảnh báo/Chặn Dị ứng hoạt chất · `BR08` Bất biến tài chính & Snapshot giá lịch sử · `BR09` State Guard Hủy HĐ + ACID hoàn kho *(liên PH)* · `BR10` Tích điểm & Tự động thăng hạng KH |
| **Sơ đồ hành vi** | ≥ 2 sơ đồ (đạt **3**) | 1. Sequence *(xuyên PH)*: Bán thuốc OTC/Rx FEFO · 2. Sequence *(xuyên PH)*: Hủy Hóa đơn & Rollback · 3. State Machine: `HoaDon` |
| **Cross-Module LSP** | Con tuân thủ + Cây #2 | `HoaDon` & `DonThuoc` kế thừa `BaseDocument` chạy trơn tru trong `DocumentAuditEngine` của TV1 (**0 cast**); sở hữu `PersonBase` (cây kế thừa LSP #2) |
| **Design Pattern GoF** | ≥ 1 sở hữu + 2 cầu nối | • **Strategy**: `IDiscountStrategy` (`NoDiscount`, `MemberTierDiscount`, `BulkOrderDiscount`)<br>• **Facade (cầu nối TV1↔TV2)**: `PharmacyCheckoutFacade`<br>• **Observer (cầu nối)**: `IPharmacyEventBus` + `DashboardMetricsObserver` |
| **Live OCP cá nhân** | Tắt AI, 2–3p, 0 sửa cũ | Tự thêm **`HolidayDiscountStrategy`** (giảm 15% ngày lễ cho đơn ≥ 500k) implement `IDiscountStrategy` + đăng ký 1 dòng tại `CompositionRoot.cs` |
| **Kiểm thử tự động** | ≥ 9 Unit + ≥ 4 Int (đạt **15**) | **10 Unit Tests AAA** *(gồm 2 ca Mock `IInventoryService` của TV1)* + **5 Integration Tests** (`IT02`, `IT04`, `IT06`, `IT07`, `IT10`) |
| **Git cá nhân** | 40%–60% mã logic | **16–20 commits thực chất** rải đều **4 tuần**, tạo **≥ 3 Pull Requests** & review chéo **≥ 3 PR** của TV1 |

---

## 2. HỢP ĐỒNG GIAO TIẾP VỚI TV1 (CHỐNG COUPLING & CHỜ CODE)

### 2.1. Cách TV2 gọi dịch vụ của TV1 (100% qua Interface trong `Pharmacy.Shared/Contracts`)
- TV2 tiêm **`IInventoryService`** và **`IInventoryQueryService`** vào `PharmacyCheckoutFacade` và `SalesService` qua **Constructor Injection**:
  - Khi bán thuốc (`UC07`): gọi `IInventoryService.AllocateAndDeductFefo(thuocId, qty, now, uow)` để TV1 tự phân bổ lô FEFO, trừ tồn trong cùng `uow` Transaction và trả về `LoThuocId` + `GiaNhapLichSu` để TV2 snapshot vào `ChiTietHoaDon`.
  - Khi hủy hóa đơn (`UC08`): gọi `IInventoryService.RestoreBatchStock(items, uow)` trong cùng `uow` Transaction.
  - Khi kiểm tra đơn Rx/dị ứng (`BR06`/`BR07`): gọi `IInventoryQueryService.GetDrugInfo(thuocId)` lấy `IsPrescriptionOnly` và `HoatChat`.
- **Cấm tuyệt đối**: Không thêm `<ProjectReference>` từ `Pharmacy.Sales` sang `Pharmacy.Inventory`; không gọi `new InventoryService()`; không viết SQL `UPDATE LoThuoc` trực tiếp trong `SqlHoaDonRepo`!

### 2.2. Hạ tầng chung TV2 phụ trách cung cấp cho toàn nhóm
1. **`CompositionRoot.cs`**: Điểm lắp ráp DI duy nhất của toàn ứng dụng (đăng ký Repositories, Services, `ReportExporterFactory`, danh sách `IDiscountStrategy`, `IPharmacyEventBus` & các Observer).
2. **`AppConfigLoader.cs` + `appsettings.json` (+ `appsettings.example.json`)**: 01 tệp cấu hình ngoài duy nhất cho cả TV1 và TV2 (0 hard-code chuỗi kết nối!).
3. **`Pbkdf2PasswordHasher.cs`** (`IPasswordHasher`): Băm mật khẩu bằng PBKDF2-SHA256 kèm salt ngẫu nhiên + `frm000_Login.cs` + `Program.cs` Global Exception Handler.
4. **`IPharmacyEventBus`** (Observer cầu nối) + **`PersonBase`** (cây kế thừa LSP #2).

---

## 3. CHECKLIST CÔNG VIỆC CHI TIẾT CỦA TV2 THEO 20 TIÊU CHÍ

### Nhóm 1 & 2 — Trục I: Hoàn thiện Sản phẩm & Chất lượng (`1.1`–`2.4`)
- [ ] **[1.1]** Hoàn thiện `frm000_Login.cs` (xác thực mật khẩu hash, nạp `CurrentUserContext`) và 5 Form phân hệ Bán hàng: `frm_dm_KhachHang`, `frm_nv_DonThuocRx`, `frm_nv_BanThuocHoaDon`, `frm_nv_QuanLyNguoiDung`, `frm_bc_DoanhThuLoiNhuan`.
- [ ] **[1.2]** Cài đặt 2 Form **Master-Detail** nạp chi tiết & tính tổng động:
  - `frm_nv_DonThuocRx`: Header Đơn thuốc (mã đơn, bác sĩ, cơ sở y tế, chẩn đoán, ngày kê, hiệu lực 5 ngày) + Grid thuốc Rx/liều dùng/SL kê.
  - `frm_nv_BanThuocHoaDon`: Header Hóa đơn (KH, gắn `DonThuoc` nếu có thuốc Rx, ComboBox chọn `IDiscountStrategy`, hình thức TT) + Grid chi tiết thuốc (tự hiển thị lô FEFO & HSD từ TV1, tính tạm tính/giảm giá/tổng thanh toán động) + chức năng Hủy hóa đơn (`Admin`).
- [ ] **[1.2]** Hoàn thiện lọc đa tiêu chí Hóa đơn/Khách hàng + 3 Báo cáo (`BC03` Doanh thu, `BC04` Khách hàng & Đơn Rx, **`BC05` Tổng hợp Nhập–Xuất–Tồn & Lợi nhuận Gộp TV1↔TV2** nối thật 2 phân hệ, loại trừ 100% đơn `Cancelled`) gọi bộ xuất Excel/PDF của TV1.
- [ ] **[1.3]** Viết phần Seed Data TV2 (~75 bản ghi phủ `NguoiDung` [4 tài khoản hash thật], `KhachHang` [đủ 4 hạng + 2 KH dị ứng `Penicillin`/`Aspirin`], `DonThuoc` [`Fulfilled`/`Pending`/`Expired`], `HoaDon` [18 đơn trải 3 tháng gồm 14 `Completed`, 2 `Draft`, 2 `Cancelled`] + `ChiTietHoaDon` khớp chính xác `LoThuocId` của TV1) → gộp với phần TV1 thành **1 file duy nhất** `Database/02_SeedData_120Plus.sql` + lập bảng tính tay đối chứng `BC03`, `BC04`, `BC05`.
- [ ] **[1.4]** Hoàn thiện `README.md`, `.gitignore` chuẩn .NET, đóng gói bộ thực thi Release; viết Báo cáo & Slide phần TV2; quay phần thuyết minh Bán hàng/Đơn Rx/Lợi nhuận (2 phút) ghép video nhóm.
- [ ] **[2.1]** Áp dụng 100% `UITheme`, `UIFormatHelper` (`#,##0`, `dd/MM/yyyy`), `FormValidationHelper` của TV1 cho cả 5 Form TV2 + Validation lớp 2 tại Domain/Service; kiểm chéo bảo đảm UI 2 phân hệ đồng nhất như 1 tác giả.
- [ ] **[2.2]** Cài `Pbkdf2PasswordHasher`, Global Exception Handler tại `Program.cs`, 5 Repository SQL Parameterized (`SqlKhachHangRepo`, `SqlDonThuocRepo`, `SqlHoaDonRepo`, `SqlNguoiDungRepo`, `SqlConsolidatedReportRepo`) và ACID Transaction xuyên bảng TV1–TV2 trong `PharmacyCheckoutFacade` (dùng chung `SqlUnitOfWork`).
- [ ] **[2.3]** Xây dựng `AppConfigLoader` đọc duy nhất 1 file `appsettings.json` (+ `appsettings.example.json`); tối ưu truy vấn JOIN cho `BC05` (0 N+1 query, 0 treo UI).
- [ ] **[2.4]** Tuân thủ tuyệt đối chuẩn đặt tên `HuongdanXDHTTTQL` (`frm_dm_`, `frm_nv_`, `frm_bc_`) và review chéo mọi PR của TV1 (để lại comment kỹ thuật thật trên GitHub).

### Nhóm 3 & 4 — Trục II: Phân tích, Thiết kế UML, OOP/SOLID & GoF (`3.1`–`4.6`)
- [ ] **[3.1]** Khảo sát 4W+1H nghiệp vụ bán thuốc/kê đơn nhà thuốc GPP; thu thập/mô phỏng 2 biểu mẫu gốc (*Đơn thuốc bác sĩ chuẩn Bộ Y tế*, *Hóa đơn bán lẻ nhà thuốc*); vẽ nhánh BFD `F2.1–F2.3` & đặc tả `UC06–UC10`.
- [ ] **[3.2]** Cùng TV1 chốt 01 ERD hợp nhất; cài đặt 6 lớp Rich Domain Entity (`NguoiDung`, `KhachHang`, `DonThuoc`, `ChiTietDonThuoc`, `HoaDon`, `ChiTietHoaDon`) bảo đảm lưu thuộc tính lịch sử (`DonGiaBanLichSu`, `DonGiaVonLichSu`).
- [ ] **[3.3]** Cài đặt đủ **5 quy tắc nghiệp vụ** trong Domain/Service + áp dụng `RoleGuard` RBAC 3 vai trò tại tầng Service:
  - `BR06` *(Liên PH)*: Nếu hóa đơn có thuốc `IsPrescriptionOnly == true` (từ TV1) → bắt buộc có `DonThuocId` ở trạng thái `Pending`, chưa quá hạn 5 ngày kể từ `NgayKeDon` và SL bán ≤ `SoLuongKe`.
  - `BR07`: Nếu `KhachHang.TienSuDiUng` trùng `Thuoc.HoatChat` → ném `AllergyConflictException`.
  - `BR08`: Bất biến tài chính (`TamTinh = Σ SL * DonGiaBanLichSu`, `0 ≤ TienGiamGia ≤ TamTinh`, `TongThanhToan = TamTinh - TienGiamGia`) + lưu snapshot giá bán & giá vốn.
  - `BR09` *(Liên PH)*: State Guard hủy `HoaDon` (cấm hủy đơn đã `Cancelled`, chỉ `Admin` hủy đơn `Completed` trong vòng 24h) + hoàn tồn kho lô TV1 & trừ điểm KH nguyên tử trong 1 ACID Transaction.
  - `BR10`: Tích 1 điểm / 10.000đ thanh toán, tự thăng hạng (`Standard < 100 ≤ Silver < 500 ≤ Gold < 1000 ≤ VIP`); trừ điểm & tính lại hạng khi hủy đơn (không âm).
- [ ] **[4.1]** Viết DDL 6 bảng TV2 (với **3 FK nối sang TV1**) trong `01_CreateSchema_3NF.sql` + cập nhật nhánh TV2 vào **01 UML Class Diagram tổng** (khớp 100% code, 0 Drift).
- [ ] **[4.2]** Vẽ 3 sơ đồ hành vi (`Seq_BanThuoc_XuyenPH`, `Seq_HuyHoaDon_Rollback`, `State_HoaDon`); cài State Guard ném `InvalidStateTransitionException`; luyện đặt Breakpoint đọc Call Stack xuyên TV2→TV1.
- [ ] **[4.3]** Kiểm toán `.csproj` & khối `using` trong `Pharmacy.Sales`: **0 `SqlClient`**, **0 `WinForms`**, **0 ref `Pharmacy.Inventory`**, **0 Circular Dependency**.
- [ ] **[4.4]** Xây dựng `PersonBase` (cây kế thừa LSP #2 cho `KhachHang`, `NhaCungCap`, `NguoiDung`); đảm bảo `HoaDon` & `DonThuoc` đóng gói bất biến (`private set`, `IReadOnlyList<T>`) và tuân thủ chặt hợp đồng `BaseDocument` của TV1.
- [ ] **[4.5]** Tiêm `IInventoryService`/`IInventoryQueryService` qua Constructor + lắp ráp toàn bộ DI tại `CompositionRoot.cs`.
- [ ] **[4.6]** Cài đặt **Strategy** (`IDiscountStrategy` + 3 lớp Concrete), **Facade** (`PharmacyCheckoutFacade`), và **Observer** (`IPharmacyEventBus` + `DashboardMetricsObserver`, nhớ `Unsubscribe` khi `FormClosing`).

### Nhóm 5 — Trục II: Kiểm thử Tự động & Diễn tập Vấn đáp (`5.1`–`5.3`)
- [ ] **[5.1]** Lập Ma trận ca test phần TV2 (`TC-ID` phủ EP/BVA/State/Exception) & viết **10 Unit Tests AAA** trong `tests/Pharmacy.UnitTests/Sales/` (chạy PASS 100% khi tắt SQL Server):
  - `UT11–UT12`: `HoaDon` (tính `TongThanhToan`, snapshot giá lịch sử; chặn giảm giá vượt tổng đơn / số tiền âm).
  - `UT13–UT14`: `HoaDon.Cancel` (State Guard cấm hủy đơn đã `Cancelled`; cấm hủy quá hạn 24h).
  - `UT15–UT16`: `DonThuoc` (chặn đơn Rx quá hạn 5 ngày; chặn bán thuốc Rx khi thiếu `DonThuoc` hoặc vượt SL kê).
  - `UT17`: `KhachHang` (biên tích điểm thăng hạng `99 → 100` lên `Silver`; phát hiện xung đột dị ứng hoạt chất `BR07`).
  - `UT18`: `IDiscountStrategy` (`MemberTierDiscountStrategy` & `BulkOrderDiscountStrategy` kiểm chính xác kiểu `decimal`).
  - `UT19` **[Mock chéo TV1 #1]**: `PharmacyCheckoutFacade.CompleteSale` với **Mock `IInventoryService`** trả về 2 lô FEFO khác giá vốn → Assert hóa đơn lưu đúng 2 dòng `ChiTietHoaDon` & tính đúng lợi nhuận gộp mà không cần DB/code thật TV1!
  - `UT20` **[Mock chéo TV1 #2]**: `PharmacyCheckoutFacade.CompleteSale` khi **Mock `IInventoryService`** ném `InsufficientStockException` → Verify `IHoaDonRepo.Save` **KHÔNG BAO GIỜ được gọi** & `uow.Rollback()` được gọi!
- [ ] **[5.2]** Viết **5 Integration Tests** trên Seed DB thật trong `tests/Pharmacy.IntegrationTests/Sales/`:
  - `IT02`: Hủy hóa đơn `Completed` → kiểm DB `HoaDon.TrangThai = Cancelled`, tồn kho từng `LoThuoc` bên TV1 hoàn đủ, điểm `KhachHang` giảm tương ứng.
  - `IT04` *(ACID Rollback xuyên PH #1)*: Tiêm lỗi DB ở bước lưu `ChiTietHoaDon`/cộng điểm KH sau khi TV1 đã trừ `LoThuoc` → Assert Rollback sạch 100%: `LoThuoc.SoLuongTon` bên TV1 giữ nguyên như cũ, không có `HoaDon` mồ côi!
  - `IT06` *(ACID Rollback xuyên PH #2)*: Tiêm lỗi DB ở bước trừ điểm KH khi hủy hóa đơn sau khi TV1 đã hoàn tồn kho → Assert Rollback sạch 100%: hóa đơn vẫn `Completed`, tồn kho TV1 không bị cộng đúp!
  - `IT07` *(Báo cáo tổng hợp)*: Chạy `BC05` trên Seed DB → Assert Doanh thu thực, Giá vốn COGS, Thiệt hại xuất hủy & Lợi nhuận gộp khớp 100% bảng tính tay (xác nhận 2 đơn `Cancelled` không bị cộng).
  - `IT10` *(RBAC)*: Gọi thẳng `SalesService.CancelInvoice` bằng `Pharmacist` & `PharmacyCheckoutFacade.CompleteSale` bằng `WarehouseManager` (vượt UI) → Assert ném `UnauthorizedAccessDomainException`; gọi bằng `Admin` → PASS!
- [ ] **[5.3]** Chạy Mutation Check trên code TV2 (tắt `uow.Rollback()`, bỏ `RoleGuard` hủy đơn, đổi điều kiện hạn đơn Rx `> 5` thành `>= 5` → xác nhận test FAIL đỏ ngay) và diễn tập hỏi chéo với TV1.

---

## 4. LỘ TRÌNH 4 TUẦN & NHÁNH GIT CỦA TV2

| Tuần | Nhánh Git của TV2 | Commits mục tiêu | Đầu việc chính & Pull Request |
| :---: | :--- | :---: | :--- |
| **Tuần 1** | `feat/tv2-schema-domain` | 4–5 commits | Cùng TV1 chốt `Pharmacy.Shared`; viết DDL 6 bảng TV2 (3 FK nối TV1); cài 6 Rich Domain Entities TV2 + `PersonBase` + `Pbkdf2PasswordHasher` + `AppConfigLoader` + `frm000_Login` → **Mở PR #2** (TV1 review) & **Review PR #1 của TV1**. |
| **Tuần 2** | `feat/tv2-sales-services` | 5–6 commits | Cài 5 SQL Repos, `PrescriptionService`, `CustomerService`, `SalesService`, `AuthUserService`, `IDiscountStrategy` (3 lớp), `PharmacyCheckoutFacade`, `IPharmacyEventBus`, `DashboardMetricsObserver`, `CompositionRoot.cs` → **Mở PR #4** & **Review PR #3 của TV1**. |
| **Tuần 3** | `feat/tv2-winforms-reports` | 4–5 commits | Hoàn thiện 5 Form TV2 (gồm 2 Master-Detail), `BC03`/`BC04`/`BC05`, Seed Data TV2 (~75 dòng) + gộp chung 1 script + bảng tính tay → **Mở PR #6** & **Review PR #5 của TV1**; chốt UML Tổng khớp 100% code. |
| **Tuần 4** | `feat/tv2-tests-docs` | 3–4 commits | Viết 10 Unit Tests + 5 Integration Tests; vẽ 3 sơ đồ Seq/State; viết Báo cáo + Slide phần TV2 + `README.md` + đóng gói Clean-Room; diễn tập Live OCP & Vấn đáp chéo. |

---

## 5. ÔN TẬP VẤN ĐÁP CÁ NHÂN CHO TV2 (ĐẢM BẢO HỆ SỐ 1.00)

1. **Bài tập Live OCP (Tắt AI — bấm giờ ≤ 3 phút)**:
   - *Đề mẫu*: Thêm chính sách giảm giá **15% Ngày lễ** cho đơn ≥ 500.000đ (tối đa 300.000đ) không sửa code cũ.
   - *Thao tác*: Tạo `HolidayDiscountStrategy : IDiscountStrategy` (`Code => "HOLIDAY15"`, cài `CalculateDiscount`) → đăng ký thêm **1 dòng** tại `CompositionRoot.cs` → Build & mở `frm_nv_BanThuocHoaDon` chọn ngay chiến lược mới tính tiền!
2. **Câu hỏi Nhiễu loạn (Δ) & Đánh đổi (W) TV2 phải nắm chắc**:
   - *Phân tích Δ*: Tại sao lưu `DonGiaBanLichSu` & `DonGiaVonLichSu` trong `ChiTietHoaDon` thay vì lấy từ `Thuoc.GiaBanNiemYet`? Nếu đổi 1 hóa đơn trả nhiều phương thức thanh toán (`1–n → n–n`) thì sửa những lớp/bảng nào?
   - *SOLID/DIP Δ*: Đổi SQL Server → SQLite chỉ sửa đúng `CompositionRoot.cs` (0 dòng sửa `Pharmacy.Sales`).
   - *Đánh đổi W*: Nhược điểm của `Strategy` (tăng số lượng class nhỏ, over-engineering nếu chỉ có 1–2 nhánh cố định) & `Facade` (dễ phình thành God Class nếu nhồi logic nghiệp vụ thay vì chỉ điều phối).
3. **Kiến thức phần TV1 mà TV2 BẮT BUỘC phải hiểu để qua Vấn đáp chéo**:
   - Thuật toán `FefoAllocator` chọn lô theo `HanSuDung` tăng dần, bỏ qua lô hết hạn/hủy, và hành vi `LoThuoc.DeductStock` / `RestoreStock`.
   - Cách `DocumentAuditEngine` của TV1 duyệt đa hình `BaseDocument` (chứa cả `PhieuNhap` của TV1 lẫn `HoaDon` của TV2) mà không dùng `is`/`as`/cast.
   - Vai trò GoF của `ReportExporterFactory` (Factory Method) & `LowStockAlertObserver` (Observer) phía TV1 và cách đọc bộ Unit Test Mock/Stub của TV1 (`Pharmacy.UnitTests/Inventory/`).
