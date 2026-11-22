# BẢNG PHÂN CÔNG NHIỆM VỤ CHI TIẾT — THÀNH VIÊN 1 (TV1)
## Phân hệ: Quản lý Kho thuốc, Lô – Hạn sử dụng (FEFO), Nhập hàng & Xuất hủy (`Pharmacy.Inventory`)

> **Đề tài**: Xây dựng Hệ thống Thông tin Quản lý Nhà thuốc (MI4090 — Nhóm 02 sinh viên)
> **Mục tiêu cá nhân**: Đạt **Mức A (0.50/0.50)** trên toàn bộ tiêu chí phụ trách & **Hệ số cá nhân 1.00** (đóng góp mã logic **45%–55%**, rải đều 4 tuần, tự vượt qua Live OCP, Live Fault-Injection, Debug Call Stack & Vấn đáp chéo).
> **Tài liệu gốc liên kết**: [PhanTich_Va_PhanCong_QuanLyNhaThuoc_DiemA.md](PhanTich_Va_PhanCong_QuanLyNhaThuoc_DiemA.md) | [Checklist_PhanCong_TV1_TV2.csv](Checklist_PhanCong_TV1_TV2.csv)

---

## 1. TỔNG QUAN PHẠM VI SỞ HỮU DỌC CỦA TV1

| Hạng mục | Chỉ tiêu bắt buộc của TV1 | Chi tiết sản phẩm TV1 sở hữu |
| :--- | :--- | :--- |
| **Project / Namespace** | 1 module lõi độc lập | `Pharmacy.Inventory` *(chỉ ref `Pharmacy.Shared`, **0 ref** `Pharmacy.Sales`, `SqlClient`, `WinForms`)* + phần DAL `Repositories/Inventory/*` + phần UI `WinForms/Inventory/*` |
| **Nhánh BFD cấp 2** | ≥ 3 nhánh (đạt **3**) | `F1.1` DM Thuốc & NCC · `F1.2` Nhập kho & Lô HSD · `F1.3` Kiểm kê, Xuất hủy & BC Kho |
| **Use Cases cốt lõi** | ≥ 4 UC (đạt **5**) | `UC01` DM Thuốc & NCC · `UC02` Lập & Duyệt Phiếu nhập *(phức hợp)* · `UC03` Kiểm kê & Xuất hủy *(phức hợp)* · `UC04` Phân bổ/Hoàn kho FEFO *(liên PH)* · `UC05` Cảnh báo & BC Kho |
| **Form WinForms** | ≥ 4 Form NV (đạt **5 NV + 1 Shell**) | 1. `frm000_MainShell` *(Shell chung)*<br>2. `frm_dm_Thuoc` *(lọc đa tiêu chí)*<br>3. `frm_dm_NhaCungCap`<br>4. `frm_nv_PhieuNhapKho` **[Master-Detail #1]**<br>5. `frm_nv_KiemKeXuatHuy` **[Master-Detail #2]**<br>6. `frm_bc_TonKhoCanDate` |
| **Báo cáo thống kê** | ≥ 2 BC (đạt **2**) + Bộ xuất | `BC01` Tồn kho theo Lô & Cảnh báo Cận date (30/60/90 ngày) · `BC02` Nhập hàng & Công nợ NCC · Cài đặt `ExcelReportExporter` & `PdfReportExporter` sạch font Unicode |
| **CSDL 3NF** | 8 bảng (2 bảng n-n) | `NhomThuoc`, `NhaCungCap`, `Thuoc`, `PhieuNhap`, `ChiTietPhieuNhap` *(n-n)*, `LoThuoc`, `PhieuXuatHuy`, `ChiTietXuatHuy` *(n-n)* + Indexes + `ResetDatabase.ps1` |
| **Lớp Rich Domain** | 8 lớp Entity + 1 Base | `BaseDocument` *(Shared)*, `Thuoc` *(Shared)*, `NhomThuoc`, `NhaCungCap`, `LoThuoc`, `PhieuNhap`, `ChiTietPhieuNhap`, `PhieuXuatHuy`, `ChiTietXuatHuy` *(0 Anemic, `private set`, `IReadOnlyList<T>`)* |
| **Quy tắc nghiệp vụ** | ≥ 4 quy tắc (đạt **5**) | `BR01` HSD/NSX nhập kho · `BR02` State Guard Phiếu nhập & Công nợ NCC · `BR03` FEFO & Chặn hết hạn *(liên PH)* · `BR04` Duyệt xuất hủy (`Admin` RBAC tại Service) · `BR05` Chặn hoàn kho vượt SL ban đầu *(liên PH)* |
| **Sơ đồ hành vi** | ≥ 2 sơ đồ (đạt **3**) | 1. Sequence: Lập & Duyệt Phiếu nhập · 2. Sequence: Duyệt Xuất hủy lô hết hạn · 3. State Machine: `PhieuNhap` & `LoThuoc` |
| **Cross-Module LSP** | Chủ khung cha | `BaseDocument` + `DocumentAuditEngine.GenerateAuditSummary(IEnumerable<BaseDocument>)` xử lý đa hình cả `PhieuNhap` (TV1) và `HoaDon` (TV2) — **0 `is`/`as`/cast** |
| **Design Pattern GoF** | ≥ 1 sở hữu + cầu nối | • **Factory Method**: `ReportExporterFactory` (`IReportExporter`: Excel, PDF)<br>• **Observer (phía TV1)**: `LowStockAlertObserver`, `NearExpiryAlertObserver` |
| **Live OCP cá nhân** | Tắt AI, 2–3p, 0 sửa cũ | Tự thêm **`CsvReportExporter`** (hoặc `HtmlReportExporter`) implement `IReportExporter` + đăng ký 1 dòng tại Factory/CompositionRoot |
| **Kiểm thử tự động** | ≥ 9 Unit + ≥ 4 Int (đạt **15**) | **10 Unit Tests AAA** *(gồm 2 ca Mock `IPharmacyEventBus` & Stub `BaseDocument` TV2)* + **5 Integration Tests** (`IT01`, `IT03`, `IT05`, `IT08`, `IT09`) |
| **Git cá nhân** | 40%–60% mã logic | **16–20 commits thực chất** rải đều **4 tuần**, tạo **≥ 3 Pull Requests** & review chéo **≥ 3 PR** của TV2 |

---

## 2. HỢP ĐỒNG GIAO TIẾP VỚI TV2 (CHỐNG COUPLING & CHỜ CODE)

### 2.1. Hợp đồng TV1 cung cấp cho TV2 (đặt trong `Pharmacy.Shared/Contracts`)
TV1 thiết kế và cài đặt để TV2 gọi qua Interface (Constructor Injection):
1. **`IInventoryService`** *(ghi/thay đổi kho — tuân thủ ISP)*:
   - `IReadOnlyList<BatchAllocationResult> AllocateAndDeductFefo(int thuocId, int quantity, DateTime saleDate, IUnitOfWork uow)` — chọn lô `Active`, `HanSuDung > saleDate`, ưu tiên HSD gần nhất, trừ `SoLuongTon` trong **cùng `uow` Transaction** với TV2, trả về danh sách lô kèm `GiaNhapLichSu` để TV2 lưu vào `ChiTietHoaDon`.
   - `void RestoreBatchStock(IReadOnlyList<BatchRestoreRequest> items, IUnitOfWork uow)` — hoàn tồn kho từng lô khi TV2 hủy hóa đơn (kiểm `BR05` không vượt `SoLuongNhapBanDau`).
2. **`IInventoryQueryService`** *(chỉ đọc — tuân thủ ISP)*:
   - `ThuocSummaryDto? GetDrugInfo(int thuocId)` — cung cấp `GiaBanNiemYet`, `HoatChat`, `IsPrescriptionOnly`, `TongTonKhaDung`.
   - `IReadOnlyList<ThuocSummaryDto> SearchAvailableDrugs(string? keyword, int? nhomThuocId)`.
3. **`SqlUnitOfWork`** (`IUnitOfWork`): Quản lý chung 1 `SqlConnection` + `SqlTransaction` xuyên cả TV1 và TV2.
4. **Hạ tầng UI & Exception chung**: `PharmacyDomainException` (cây ngoại lệ thống nhất), `UITheme`, `UIFormatHelper` (`#,##0`, `dd/MM/yyyy`), `FormValidationHelper` (`ErrorProvider`), `frm000_MainShell`.

### 2.2. Những điểm TV1 tương tác với phần TV2 (KHÔNG gọi trực tiếp lớp của TV2)
- Phát/nhận sự kiện qua **`IPharmacyEventBus`** (`StockChangedEvent`, `InvoiceCompletedEvent`, `InvoiceCancelledEvent`) để `LowStockAlertObserver` & `NearExpiryAlertObserver` tự cập nhật cảnh báo khi TV2 bán thuốc.
- Lớp `DocumentAuditEngine` của TV1 chỉ nhận **`IEnumerable<BaseDocument>`** (từ `Pharmacy.Shared`) — hoàn toàn không cần `using Pharmacy.Sales`.
- **Cấm tuyệt đối**: Không viết SQL đọc/ghi trực tiếp vào bảng `HoaDon`, `DonThuoc`, `KhachHang` của TV2 (ngoại trừ phối hợp kiểm tra `BC05` ở phần chung); không `new` Concrete class của TV2.

---

## 3. CHECKLIST CÔNG VIỆC CHI TIẾT CỦA TV1 THEO 20 TIÊU CHÍ

### Nhóm 1 & 2 — Trục I: Hoàn thiện Sản phẩm & Chất lượng (`1.1`–`2.4`)
- [ ] **[1.1]** Hoàn thiện `frm000_MainShell.cs` (Menu RBAC ẩn/hiện hợp lý theo 3 vai trò, thanh trạng thái hiển thị user/role) và 5 Form phân hệ Kho: `frm_dm_Thuoc`, `frm_dm_NhaCungCap`, `frm_nv_PhieuNhapKho`, `frm_nv_KiemKeXuatHuy`, `frm_bc_TonKhoCanDate`.
- [ ] **[1.2]** Cài đặt 2 Form **Master-Detail** nạp chi tiết & tính tổng động:
  - `frm_nv_PhieuNhapKho`: Header Phiếu nhập + Grid chi tiết thuốc/số lô/NSX/HSD/SL/đơn giá nhập → tự tính thành tiền & tổng phiếu nhập; nút Duyệt nhập / Hủy phiếu.
  - `frm_nv_KiemKeXuatHuy`: Header Phiếu xuất hủy + Grid chọn lô hết hạn/hỏng → tự tính tổng giá trị thiệt hại theo `GiaNhapLichSu`; nút Duyệt hủy (`Admin`).
- [ ] **[1.2]** Hoàn thiện lọc đa tiêu chí Thuốc/Lô + 2 Báo cáo Kho (`BC01` Tồn kho & Cận date, `BC02` Nhập hàng & Công nợ NCC) + cài `ExcelReportExporter` (ClosedXML) & `PdfReportExporter` (QuestPDF/iTextSharp nhúng font Unicode trong `Resource/Fonts/`).
- [ ] **[1.3]** Viết phần Seed Data TV1 (~90 bản ghi phủ 8 bảng, trải 3 tháng, có đủ lô `Active`, 3 lô cận date < 30 ngày, 2 lô `Expired`, 1 lô `Disposed`, 2 thuốc tồn dưới định mức, NCC còn công nợ) → gửi TV2 gộp vào **1 file duy nhất** `Database/02_SeedData_120Plus.sql` + lập bảng tính tay đáp án `BC01`, `BC02`.
- [ ] **[1.4]** Viết Báo cáo & Slide cho phần TV1; quay phần thuyết minh Kho/Nhập/Hủy (2 phút) ghép video nhóm; kiểm tra chạy Clean-Room ≤ 3 phút.
- [ ] **[2.1]** Xây dựng `UITheme.cs`, `UIFormatHelper.cs`, `FormValidationHelper.cs` và áp dụng Validation 2 lớp (`ErrorProvider` tại Form + `ValidationDomainException` tại Domain/Service) trên cả 5 Form TV1.
- [ ] **[2.2]** Xây dựng cây `PharmacyDomainException` (0 `catch {}` rỗng), `SqlUnitOfWork`, 5 Repository SQL Parameterized (`SqlThuocRepo`, `SqlLoThuocRepo`, `SqlPhieuNhapRepo`, `SqlPhieuXuatHuyRepo`, `SqlNhaCungCapRepo`) bảo đảm ACID Rollback khi lỗi nhập/hủy kho.
- [ ] **[2.3]** Viết script tạo Index cho các cột FK/`HanSuDung`/`NgayNhap` trong `01_CreateSchema_3NF.sql` + viết script 1-click `Database/ResetDatabase.ps1` + tối ưu JOIN báo cáo kho (0 N+1 query).
- [ ] **[2.4]** Tuân thủ tuyệt đối chuẩn đặt tên `HuongdanXDHTTTQL` (`Database/`, `Resource/`, `frm_dm_`, `frm_nv_`, `frm_bc_`) và review chéo mọi PR của TV2 (để lại comment kỹ thuật thật trên GitHub).

### Nhóm 3 & 4 — Trục II: Phân tích, Thiết kế UML, OOP/SOLID & GoF (`3.1`–`4.6`)
- [ ] **[3.1]** Khảo sát 4W+1H nghiệp vụ kho nhà thuốc GPP; thu thập/mô phỏng 2 biểu mẫu gốc (*Phiếu nhập kho thuốc*, *Biên bản xuất hủy thuốc quá hạn*); vẽ nhánh BFD `F1.1–F1.3` & đặc tả `UC01–UC05` (nắm chắc cả luồng `UC07`/`UC08` liên PH).
- [ ] **[3.2]** Cùng TV2 chốt 01 ERD hợp nhất; cài đặt 8 lớp Rich Domain Entity (`Thuoc`, `NhomThuoc`, `NhaCungCap`, `LoThuoc`, `PhieuNhap`, `ChiTietPhieuNhap`, `PhieuXuatHuy`, `ChiTietXuatHuy`) không trùng tên, không Anemic.
- [ ] **[3.3]** Cài đặt đủ **5 quy tắc nghiệp vụ** trong Domain/Service + `RoleGuard.cs` chặn RBAC ở tầng Service:
  - `BR01`: `HanSuDung > NgaySanXuat` và `HanSuDung > NgayNhap + 30 ngày`, `SL > 0`, `DonGiaNhap > 0`.
  - `BR02`: State Guard `PhieuNhap` (`Draft → Completed`; cấm duyệt 2 lần; chỉ `Cancel` khi lô chưa bị xuất bán) + cập nhật `NhaCungCap.CongNoHienTai`.
  - `BR03` *(Liên PH)*: Thuật toán `FefoAllocator` chỉ chọn lô `Active`, chưa hết hạn, ưu tiên HSD sớm nhất; thiếu tồn ném `InsufficientStockException`.
  - `BR04`: Duyệt `PhieuXuatHuy` chỉ cho phép `Admin` (`RoleGuard`), trừ tồn lô, đánh dấu `Disposed` nếu tồn về 0.
  - `BR05` *(Liên PH)*: Hoàn kho theo lô không được vượt `SoLuongNhapBanDau` và lô chưa `Disposed`.
- [ ] **[4.1]** Viết DDL 8 bảng TV1 trong `01_CreateSchema_3NF.sql` + cập nhật nhánh TV1 vào **01 UML Class Diagram tổng** (đảm bảo 100% khớp tên, visibility, chữ ký hàm, đủ 6 quan hệ UML, 0 Diagram–Code Drift).
- [ ] **[4.2]** Vẽ 3 sơ đồ hành vi (`Seq_PhieuNhap`, `Seq_XuatHuy`, `State_PhieuNhap_LoThuoc`); cài State Guard ném `InvalidStateTransitionException`; luyện đặt Breakpoint đọc Call Stack xuyên phân hệ (`frm_nv_BanThuocHoaDon → PharmacyCheckoutFacade → InventoryService → SqlLoThuocRepo`).
- [ ] **[4.3]** Kiểm toán `.csproj` & khối `using` trong `Pharmacy.Shared` và `Pharmacy.Inventory`: **0 `SqlClient`**, **0 `WinForms`**, **0 Circular Dependency**.
- [ ] **[4.4]** Xây dựng `BaseDocument` + `DocumentAuditEngine` chứng minh **Cross-Module LSP** (nhận `PhieuNhap` TV1 & `HoaDon` TV2 cùng chạy đa hình, 0 `is`/`as`/cast); bảo toàn bất biến (`private set`, `IReadOnlyList<T>`).
- [ ] **[4.5]** Tách sạch `IInventoryService` & `IInventoryQueryService` (ISP), cài 100% Constructor Injection (DIP/DI).
- [ ] **[4.6]** Cài đặt **Factory Method** (`ReportExporterFactory` + `IReportExporter`) và **Observer** (`LowStockAlertObserver`, `NearExpiryAlertObserver`, nhớ `Unsubscribe` khi `FormClosing` chống memory leak!).

### Nhóm 5 — Trục II: Kiểm thử Tự động & Diễn tập Vấn đáp (`5.1`–`5.3`)
- [ ] **[5.1]** Lập Ma trận ca test phần TV1 (`TC-ID` phủ EP/BVA/State/Exception) & viết **10 Unit Tests AAA** trong `tests/Pharmacy.UnitTests/Inventory/` (chạy PASS 100% khi tắt SQL Server):
  - `UT01–UT02`: `LoThuoc` (trừ tồn biên `SL == Ton`, vượt tồn `SL == Ton + 1` → diệt đột biến `>=` thành `>`; chặn trừ lô hết hạn).
  - `UT03`: `LoThuoc.RestoreStock` chặn hoàn vượt `SoLuongNhapBanDau`.
  - `UT04–UT05`: `FefoAllocator` (xuất 1 lô; tách xuất qua 2 lô đúng thứ tự HSD gần nhất trước).
  - `UT06–UT07`: `PhieuNhap` (chặn HSD ≤ NSX; State Guard cấm duyệt 2 lần).
  - `UT08`: `ReportExporterFactory` (trả đúng Exporter theo mã định dạng, ném ngoại lệ khi mã không hỗ trợ).
  - `UT09` **[Mock chéo TV2 #1]**: `InventoryService.AllocateAndDeductFefo` với **Mock `IPharmacyEventBus`** xác minh phát sự kiện `StockChangedEvent` / cảnh báo dưới định mức mà không cần code TV2.
  - `UT10` **[Stub chéo TV2 #2]**: `DocumentAuditEngine.GenerateAuditSummary` với **Stub `BaseDocument`** mô phỏng `HoaDon` của TV2 chứng minh Cross-Module LSP độc lập.
- [ ] **[5.2]** Viết **5 Integration Tests** trên Seed DB thật trong `tests/Pharmacy.IntegrationTests/Inventory/`:
  - `IT01` *(phối hợp TV2)*: TV1 duyệt phiếu nhập sinh lô mới → TV2 bán đúng lô theo FEFO → kiểm DB khớp.
  - `IT03`: TV1 duyệt phiếu xuất hủy lô hết hạn → lô chuyển `Disposed` & TV2 gọi mua bị từ chối.
  - `IT05` *(ACID Rollback)*: Tiêm lỗi ở bước cập nhật công nợ `NhaCungCap` sau khi đã insert `LoThuoc` → Assert Rollback sạch 100% (`PhieuNhap` giữ nguyên `Draft`, không có `LoThuoc` rác).
  - `IT08` *(Báo cáo)*: Chạy `BC01` & `BC02` trên Seed DB → Assert số lô cận date, tổng giá trị tồn & công nợ NCC khớp 100% bảng tính tay.
  - `IT09` *(RBAC)*: Gọi thẳng `StockDisposalService.Approve` và `ProcurementService.Approve` bằng vai trò `Pharmacist` (vượt UI) → Assert ném `UnauthorizedAccessDomainException` & DB không đổi.
- [ ] **[5.3]** Chạy Mutation Check trên code TV1 (sửa `>=` thành `>` ở `FefoAllocator`, tắt `Rollback` nhập kho, bỏ `RoleGuard` hủy lô → xác nhận test FAIL đỏ ngay) và diễn tập hỏi chéo với TV2.

---

## 4. LỘ TRÌNH 4 TUẦN & NHÁNH GIT CỦA TV1

| Tuần | Nhánh Git của TV1 | Commits mục tiêu | Đầu việc chính & Pull Request |
| :---: | :--- | :---: | :--- |
| **Tuần 1** | `feat/tv1-schema-domain` | 4–5 commits | Cùng TV2 chốt `Pharmacy.Shared`; viết DDL 8 bảng + Indexes + `ResetDatabase.ps1`; cài 8 Rich Domain Entities TV1 + `BaseDocument` + `UITheme` + khung `frm000_MainShell` → **Mở PR #1** (TV2 review) & **Review PR #2 của TV2**. |
| **Tuần 2** | `feat/tv1-inventory-services` | 5–6 commits | Cài `SqlUnitOfWork`, 5 SQL Repos, `FefoAllocator`, `InventoryService`, `ProcurementService`, `StockDisposalService`, `DocumentAuditEngine`, `ReportExporterFactory`, `Excel/PdfExporter`, `LowStock/NearExpiryObserver` → **Mở PR #3** & **Review PR #4 của TV2**. |
| **Tuần 3** | `feat/tv1-winforms-reports` | 4–5 commits | Hoàn thiện 5 Form TV1 (gồm 2 Master-Detail), `BC01`/`BC02`, Seed Data phần TV1 (~90 dòng) + bảng tính tay → **Mở PR #5** & **Review PR #6 của TV2**; chốt UML Tổng khớp 100% code. |
| **Tuần 4** | `feat/tv1-tests-docs` | 3–4 commits | Viết 10 Unit Tests + 5 Integration Tests; vẽ 3 sơ đồ Seq/State; viết Báo cáo + Slide phần TV1; quay video + diễn tập Live OCP & Vấn đáp chéo. |

---

## 5. ÔN TẬP VẤN ĐÁP CÁ NHÂN CHO TV1 (ĐẢM BẢO HỆ SỐ 1.00)

1. **Bài tập Live OCP (Tắt AI — bấm giờ ≤ 3 phút)**:
   - *Đề mẫu*: Thêm định dạng xuất báo cáo **`CSV`** (hoặc **`HTML`**) không sửa code cũ.
   - *Thao tác*: Tạo `CsvReportExporter : IReportExporter` (`FormatCode => "CSV"`, xuất UTF-8 BOM bằng `StringBuilder`) → đăng ký thêm **1 dòng** tại `CompositionRoot.cs` / `ReportExporterFactory` → Build & chạy xuất thử từ `frm_bc_TonKhoCanDate`.
2. **Câu hỏi Đánh đổi (W) TV1 phải nắm chắc**:
   - Vì sao dùng `Factory Method` cho Exporter? Khi nào là over-engineering (nếu app chỉ xuất cố định 1 định dạng Excel duy nhất)?
   - Nhược điểm của `Observer` (`LowStockAlertObserver`): khó trace tĩnh + **memory leak** nếu `frm000_MainShell` / Form con quên gọi `Unsubscribe` khi `FormClosing`.
   - Vì sao tách `IInventoryService` (ghi) và `IInventoryQueryService` (đọc)? → Tuân thủ **ISP**, các dịch vụ chỉ tra cứu không bị phụ thuộc vào hàm trừ/hoàn kho.
3. **Kiến thức phần TV2 mà TV1 BẮT BUỘC phải hiểu để qua Vấn đáp chéo**:
   - 3 khóa ngoại nối TV2→TV1: `ChiTietDonThuoc.ThuocId → Thuoc`, `ChiTietHoaDon.ThuocId → Thuoc`, `ChiTietHoaDon.LoThuocId → LoThuoc`.
   - Tại sao `ChiTietHoaDon` của TV2 phải lưu cả `DonGiaBanLichSu` và `DonGiaVonLichSu` (snapshot từ `LoThuoc.GiaNhapLichSu`).
   - Cách `PharmacyCheckoutFacade` (Facade) và `IDiscountStrategy` (Strategy) của TV2 hoạt động, cách TV2 gọi `IInventoryService` của TV1 trong cùng `SqlUnitOfWork` và cách Rollback khi TV2 gặp lỗi.
   - Cách đọc bộ Unit Test Mock `IInventoryService` của TV2 (`Pharmacy.UnitTests/Sales/`).
