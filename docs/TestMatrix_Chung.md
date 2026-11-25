# MA TRẬN CA KIỂM THỬ CHUNG (TEST MATRIX — TIÊU CHÍ 5.1, 5.2, 5.3)

> **Chuẩn áp dụng**: AAA (`Arrange – Act – Assert`), F.I.R.S.T., EP (Phân hoạch tương đương), BVA (Phân tích giá trị biên), State Transition Guard, Exception Mapping, Mock/Stub tách DB.  
> **Mục tiêu nhóm**: **20 Unit Tests** (`UT01–UT10` TV1, `UT11–UT20` TV2 — PASS khi tắt SQL Server) + **10 Integration Tests** (`IT01/03/05/08/09` TV1, `IT02/04/06/07/10` TV2).

---

## 1. BẢNG TRUY VẾT YÊU CẦU / BR ↔ CA KIỂM THỬ (`[TV1]`)

| TC ID | Yêu cầu / BR | Lớp & Phương thức kiểm thử | Kỹ thuật / Miền dữ liệu | Kỳ vọng Assert | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **`UT01`** | `BR03` (Biên tồn lô) | `LoThuoc.DeductStock(qty, saleDate)` | **BVA**: `qty == SoLuongTon` và `qty == SoLuongTon + 1` | Bằng tồn → `SoLuongTon = 0`, `TrangThai = Depleted`; vượt 1 → `InsufficientStockException` & tồn giữ nguyên | **DONE (PASS)** |
| **`UT02`** | `BR03` (Chặn hết hạn / hủy) | `LoThuoc.DeductStock(qty, saleDate)` | **BVA / State**: `HanSuDung == saleDate`, `HanSuDung < saleDate`, `BatchStatus.Disposed` | `HanSuDung <= saleDate` → `BusinessRuleException` + chuyển `Expired`; lô `Disposed` → `InvalidStateTransitionException` | **DONE (PASS)** |
| **`UT03`** | `BR05` (Hoàn kho đúng lô) | `LoThuoc.RestoreStock(qty)` | **BVA / State**: hoàn lô `Depleted`, `Ton + qty == BanDau + 1`, lô `Disposed` | Hợp lệ → `Active` và tăng tồn; vượt ban đầu → `BusinessRuleException`; lô `Disposed` → `InvalidStateTransitionException` | **DONE (PASS)** |
| **`UT04`** | `BR03` (Ưu tiên FEFO 1 lô) | `FefoAllocator.Allocate(...)` | **EP**: 3 lô (1 hết hạn, 2 Active khác HSD) | Bỏ qua lô hết hạn, chỉ trừ lô `Active` có `HanSuDung` sớm nhất & trả đúng `GiaNhapLichSu` | **DONE (PASS)** |
| **`UT05`** | `BR03` (Tách nhiều lô & biên tổng) | `FefoAllocator.Allocate(...)` | **BVA / Mutation Guard**: `requested == totalAvailable` (tách 2 lô) và `requested == totalAvailable + 1` | Bằng tổng → xuất cạn lô 1 trước, phần dư trừ lô 2 (diệt đột biến `>=` → `>`); thiếu 1 → `InsufficientStockException` và **0 lô bị trừ tồn** | **DONE (PASS)** |
| **`UT06`** | `BR01` (Hạn nhập > NSX & > +30n) | `PhieuNhap.AddLineItem(...)` | **BVA**: `HSD == NSX`, `HSD == NgayNhap + 30`, `HSD == NgayNhap + 31` | Chặn `ValidationDomainException` / `BusinessRuleException` ở `<= +30` ngày | *Planned (`W3-D2.1`)* |
| **`UT07`** | `BR02` (State Guard nhập kho) | `PhieuNhap.Approve()` / `Cancel(...)` | **State Transition**: duyệt 2 lần, hủy phiếu đã xuất | Duyệt lần 2 → `InvalidStateTransitionException`; hủy khi đã xuất → `BusinessRuleException` | *Planned (`W3-D2.1`)* |
| **`UT08`** | `4.6` GoF Factory Method | `ReportExporterFactory.Create(code)` | **EP / Exception**: mã `"EXCEL"`, `"PDF"`, `"UNKNOWN"` | Trả đúng instance tương ứng; mã không hỗ trợ → `BusinessRuleException` | *Planned (`W3-D2.1`)* |
| **`UT09`** | `4.6` Observer + **Mock chéo #1** | `InventoryService.AllocateAndDeductFefo(...)` | **Moq** `IThuocRepo`, `ILoThuocRepo`, `IUnitOfWork`, `IPharmacyEventBus` | Trừ kho qua Mock Repo và verify `IPharmacyEventBus.Publish<StockChangedEvent>` đúng 1 lần | *Planned (`W3-D2.1`)* |
| **`UT10`** | `4.4` Cross-Module LSP + **Stub #2** | `DocumentAuditEngine.GenerateAuditSummary(...)` | **Stub** `BaseDocument` mô phỏng `HoaDon` TV2 + `PhieuNhap` TV1 | Đa hình không cast, tổng hợp đúng số lượng & tổng tiền theo `DocumentTypeCode` | *Planned (`W3-D2.1`)* |
| **`IT01`** | Liên phân hệ Nhập → FEFO | `ProcurementService` + `InventoryService` | SQL thật + `SqlUnitOfWork` | Duyệt PN tạo lô mới → TV2/InventoryService trừ đúng lô đó theo FEFO | *Planned (`W3-D3.1`)* |
| **`IT03`** | Liên PH Xuất hủy → Chặn bán | `StockDisposalService` + `InventoryService` | SQL thật | Admin duyệt xuất hủy → lô thành `Disposed`, gọi trừ FEFO bị từ chối | *Planned (`W3-D3.1`)* |
| **`IT05`** | ACID Rollback đa bảng | `ProcurementService.ApproveImport(...)` | Tiêm lỗi sau khi insert `LoThuoc` | Rollback 100%: `PhieuNhap` giữ `Draft`, 0 lô rác, công nợ NCC không đổi | *Planned (`W3-D3.1`)* |
| **`IT08`** | Báo cáo kho khớp tính tay | `InventoryReportService` (`BC01`, `BC02`) | Seed DB `02_SeedData_120Plus.sql` | Khớp 100% số liệu trong `SeedData_ExpectedReports.md` | *Planned (`W3-D3.1`)* |
| **`IT09`** | RBAC tại Service (vượt UI) | `StockDisposalService.ApproveDisposal` / `ProcurementService` | `Pharmacist` & `WarehouseManager` gọi thẳng | Ném `UnauthorizedAccessDomainException`, DB không thay đổi | *Planned (`W3-D3.1`)* |

---

## 2. KHUNG DÀNH CHO THÀNH VIÊN 2 (`[TV2] — UT11–UT20 & IT02/04/06/07/10`)

| TC ID | Yêu cầu / BR | Lớp & Phương thức kiểm thử | Kỹ thuật / Miền dữ liệu | Kỳ vọng Assert | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **`UT11–UT18`** | `BR06–BR10`, `IDiscountStrategy` | `DonThuoc`, `HoaDon`, `KhachHang`, `DiscountStrategyResolver` | EP / BVA / State Guard | *(TV2 điền chi tiết trong Tuần 3)* | *Pending TV2* |
| **`UT19–UT20`** | Mock `IInventoryService` & Facade | `PharmacyCheckoutFacade` / Sales Service | **Moq** `IInventoryService` & `IInventoryQueryService` | *(TV2 điền chi tiết trong Tuần 3)* | *Pending TV2* |
| **`IT02/04/06/07/10`** | Liên PH Rx/POS, Rollback, `BC03–BC05`, RBAC | Sales Services + `SqlUnitOfWork` | Seed DB `02_SeedData_120Plus.sql` | *(TV2 điền chi tiết trong Tuần 3)* | *Pending TV2* |
