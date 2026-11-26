# PHIẾU TỰ KÊ KHAI KHỐI LƯỢNG & BẢNG KIỂM TOÁN TRƯỚC KHI NỘP (MỤC TIÊU ĐIỂM A)
## Đề tài: Hệ thống Quản lý Nhà thuốc — Nhóm 02 sinh viên (MI4090)

> File này dùng để **điền trực tiếp** vào trang 1–3 của `Checklist_BTL_HTTTQL_v2026.pdf` (ô *Tự kê khai khối lượng* và cột H *Minh chứng*) và tự kiểm toán nhóm trước buổi chấm vấn đáp.

---

## 1. MẪU ĐIỀN "TỰ KÊ KHAI KHỐI LƯỢNG (Nhóm 2 SV điền)" (TRANG 1 PHIẾU CHẤM)

- **Mã nhóm**: `........` | **Tên đề tài**: `Xây dựng Hệ thống Thông tin Quản lý Nhà thuốc (Pharmacy Management System)`
- **TV1 (MSSV – Họ tên)**: `..........................` *(Phân hệ Kho thuốc, Lô FEFO, Nhập hàng & Xuất hủy)*
- **TV2 (MSSV – Họ tên)**: `..........................` *(Phân hệ Bán thuốc POS, Đơn Rx, Khách hàng & Báo cáo Tổng hợp)*
- **Link Git**: `https://github.com/tunghoang-0520/OOP`

**Dòng Tự kê khai chuẩn mục tiêu điểm A (cập nhật số thực tế sau Tuần 4 trước khi in/nộp)**:
> **BFD cấp 2**: `6` nhánh (`TV1: 3 / TV2: 3`) | **UC**: `10` (`4` liên PH) | **Form NV**: `10` (`4` M-D) | **Báo cáo**: `5` | **Entity/UML**: `16 / 32` lớp | **Bảng 3NF**: `14` (`3` FK nối) | **Quy tắc**: `10` | **GoF**: `4` mẫu (cầu nối: `Observer, Facade`) | **Seed**: `165` dòng | **Tests**: `20` Unit + `10` Int | **Git**: `36` commits (`TV1: 50% / TV2: 50%`)

---

## 2. MẪU ĐIỀN CỘT MINH CHỨNG (CỘT H — `Checklist_BTL_HTTTQL_v2026.pdf`)

*(Đúng chuẩn hướng dẫn trang 3 Phiếu chấm: ghi rõ tiền tố `[TV1]`/`[TV2]` ở đầu ô, định dạng `[Trang BC | Tệp/Lớp | Chỉ số]`.)*

| Mã | Mục tiêu điểm | Mẫu nội dung cột H (Minh chứng) — Nhóm điền số trang BC thực tế sau khi hoàn thiện | Check (X) |
| :---: | :---: | :--- | :---: |
| **1.1** | 0.50 (A) | `[TV1]` Tr.xx \| `frm000_MainShell.cs`, 5 Form TV1 (`frm_dm_Thuoc`..`frm_bc_TonKhoCanDate`), `InventoryService` \| 3 BFD, 5 UC. `[TV2]` Tr.xx \| `frm000_Login.cs`, 5 Form TV2 (`frm_dm_KhachHang`..`frm_bc_DoanhThuLoiNhuan`), `SalesService` \| 3 BFD, 5 UC; 10 Form NV (30% DM), 3 vai trò RBAC. | `[ ]` |
| **1.2** | 0.50 (A) | `[TV1]` Tr.xx \| `frm_nv_PhieuNhapKho.cs`, `frm_nv_KiemKeXuatHuy.cs`, `ExcelReportExporter.cs`, `PdfReportExporter.cs` \| 2 M-D, BC01–BC02. `[TV2]` Tr.xx \| `frm_nv_DonThuocRx.cs`, `frm_nv_BanThuocHoaDon.cs`, `frm_bc_DoanhThuLoiNhuan.cs` \| 2 M-D, BC03–BC05 tổng hợp TV1↔TV2, xuất Excel/PDF sạch font. | `[ ]` |
| **1.3** | 0.50 (A) | `[Chung]` Tr.xx \| `Database/02_SeedData_120Plus.sql`, `docs/SeedData_ExpectedReports.md` \| 1 script duy nhất, ~165 bản ghi / 14 bảng 3NF, 3 tháng, đủ 3 vai trò & đủ trạng thái (Completed/Cancelled/Expired/Cận date/Công nợ) + bảng tính tay đối chứng. | `[ ]` |
| **1.4** | 0.50 (A) | `[Chung]` `README.md`, `.gitignore`, gói Release, Slide, Video 4p \| Build/run máy sạch <3p (0 hard-code); Git 36 commits / 4 tuần (`TV1: ~50% / TV2: ~50%`), ≥6 PR review chéo. | `[ ]` |
| **2.1** | 0.50 (A) | `[TV1]` `Common/UITheme.cs`, `UIFormatHelper.cs`, `FormValidationHelper.cs`, 5 Form TV1. `[TV2]` 5 Form TV2 \| 1 Main Shell đồng nhất (`#,##0`, `dd/MM/yyyy`), Validation 2 lớp (`ErrorProvider` + Domain/Service). | `[ ]` |
| **2.2** | 0.50 (A) | `[TV1]` `PharmacyDomainException.cs`, `SqlUnitOfWork.cs`, `Repositories/Inventory/*`. `[TV2]` `Pbkdf2PasswordHasher.cs`, `PharmacyCheckoutFacade.cs`, `Repositories/Sales/*` \| 0 crash, 0 `catch {}`, 100% `SqlParameter`, hash PBKDF2+Salt, ACID Rollback xuyên bảng TV1–TV2. | `[ ]` |
| **2.3** | 0.50 (A) | `[TV1]` `Database/01_CreateSchema_3NF.sql` (Indexes), `Database/ResetDatabase.ps1`. `[TV2]` `appsettings.json` (+ `.example.json`), `AppConfigLoader.cs`, `SqlConsolidatedReportRepo.cs` \| 1 config duy nhất, 0 N+1 query, tái lập DB 1-click. | `[ ]` |
| **2.4** | 0.50 (A) | `[Chung]` `PharmacyManagement.sln`, lịch sử PR comments \| Chuẩn `Database/`, `Resource/`, `frm_dm_`, `frm_nv_`, `frm_bc_`; 0 dead code/helper trùng lặp; ≥6 PR review chéo. | `[ ]` |
| **3.1** | 0.50 (A) | `[TV1]` Tr.xx \| Khảo sát 4W+1H, 2 biểu mẫu kho, BFD `F1.1–F1.3`, `UC01–UC05` ↔ 5 Form TV1. `[TV2]` Tr.xx \| 2 biểu mẫu Rx/HĐ, BFD `F2.1–F2.3`, `UC06–UC10` ↔ 5 Form TV2 (gồm 4 luồng liên PH). | `[ ]` |
| **3.2** | 0.50 (A) | `[TV1]` Tr.xx \| ERD chung, `Thuoc.cs`, 7 lớp `Pharmacy.Inventory/Domain/*`. `[TV2]` Tr.xx \| `NguoiDung.cs`, 5 lớp `Pharmacy.Sales/Domain/*` \| 01 ERD thống nhất (4 liên kết n-n có thuộc tính lịch sử), 16 lớp Entity/Domain chung (0 trùng tên). | `[ ]` |
| **3.3** | 0.50 (A) | `[TV1]` Tr.xx \| `LoThuoc.cs`, `PhieuNhap.cs`, `FefoAllocator.cs`, `StockDisposalService.cs` (`BR01–BR05`). `[TV2]` Tr.xx \| `KhachHang.cs`, `DonThuoc.cs`, `HoaDon.cs`, `SalesService.cs` (`BR06–BR10`) + `RoleGuard.cs` \| 10 quy tắc (3 liên PH), RBAC 3 vai trò chặn tại Service. | `[ ]` |
| **4.1** | 0.50 (A) | `[Chung]` Tr.xx \| `UML_ClassDiagram_Tong.png`, `Database/01_CreateSchema_3NF.sql` \| 01 UML tổng ~32 lớp thực chất, đủ 6 quan hệ UML; 14 bảng 3NF (4 n-n, 3 FK nối TV2→TV1, 28.6% DM ≤40%), khớp code 100%. | `[ ]` |
| **4.2** | 0.50 (A) | `[TV1]` Tr.xx \| `Seq_PhieuNhap.png`, `Seq_XuatHuy.png`, `State_PhieuNhap_LoThuoc.png` + State Guard. `[TV2]` Tr.xx \| `Seq_BanThuoc_XuyenPH.png`, `Seq_HuyHoaDon_Rollback.png`, `State_HoaDon.png` \| 6 sơ đồ (2 xuyên PH), khớp 100% Breakpoint Call Stack. | `[ ]` |
| **4.3** | 0.50 (A) | `[Chung]` Tr.xx \| `PackageDiagram_3Layer.png`, `*.csproj` \| 5 projects (3 tầng + tách `Shared`/`Inventory`/`Sales`), 0 SQL/UI trong lõi, 0 Circular Dependency, Headless `dotnet test` PASS. | `[ ]` |
| **4.4** | 0.50 (A) | `[TV1]` `BaseDocument.cs`, `DocumentAuditEngine.cs`, `PhieuNhap.cs`, `PhieuXuatHuy.cs`. `[TV2]` `PersonBase.cs`, `HoaDon.cs`, `DonThuoc.cs`, `KhachHang.cs` \| 0 `public set` mutable, `IReadOnlyList<T>`, 2 cây kế thừa LSP, Cross-Module LSP (`HoaDon` chạy trong `DocumentAuditEngine` TV1, 0 `is`/`as`/cast). | `[ ]` |
| **4.5** | 0.50 (A) | `[TV1]` `IInventoryService.cs`, `IInventoryQueryService.cs` (ISP), `InventoryService.cs`. `[TV2]` `CompositionRoot.cs`, `PharmacyCheckoutFacade.cs`, `SalesService.cs` \| 100% giao tiếp qua Interface/Event + Constructor Injection, 0 gọi Concrete hay bảng nội bộ của bạn. | `[ ]` |
| **4.6** | 0.50 (A) | `[TV1]` `ReportExporterFactory.cs` (Factory Method), `LowStockAlertObserver.cs` (Observer) + Live OCP `CsvReportExporter`. `[TV2]` `IDiscountStrategy.cs` (Strategy), `PharmacyCheckoutFacade.cs` (Facade), `DashboardMetricsObserver.cs` + Live OCP `HolidayDiscountStrategy` \| 4 GoF / 3 nhóm. | `[ ]` |
| **5.1** | 0.50 (A) | `[TV1]` `docs/TestMatrix_Chung.md`, `Pharmacy.UnitTests/Inventory/*` (10/10 PASS, 2 Mock/Stub TV2). `[TV2]` `Pharmacy.UnitTests/Sales/*` (10/10 PASS, 2 Mock `IInventoryService`) \| Tổng 20 Unit Tests AAA PASS khi tắt SQL Server, khớp `git blame`. | `[ ]` |
| **5.2** | 0.50 (A) | `[TV1]` `Pharmacy.IntegrationTests/Inventory/*` (5/5 PASS: `IT01/03/05/08/09`). `[TV2]` `Pharmacy.IntegrationTests/Sales/*` (5/5 PASS: `IT02/04/06/07/10`) \| Tổng 10 Integration Tests trên Seed ~165 dòng: 3 luồng TV1↔TV2, 3 Rollback xuyên PH, 2 BC khớp tay, 2 RBAC 3 vai trò. | `[ ]` |
| **5.3** | 0.50 (A) | `[Chung]` `dotnet test` 30/30 PASS; Biên bản diễn tập Mutation Check (3/3 đột biến `>=→>`, tắt Rollback, bỏ RBAC bị test bắt FAIL đỏ ngay) + Diễn tập Debug Call Stack xuyên PH & hỏi chéo TV1↔TV2. | `[ ]` |

---

## 3. CHECKLIST TỰ KIỂM TOÁN 10 ĐIỂM TRƯỚC KHI NỘP (PRE-SUBMISSION AUDIT)

- [ ] **Kiểm tra Khóa 1 (Anemic & Class Bloat)**: Quét toàn bộ lớp trong `Pharmacy.Shared/Domain`, `Pharmacy.Inventory/Domain`, `Pharmacy.Sales/Domain` — xác nhận **0 lớp Entity rỗng** chỉ có `get/set`; không tính `*.Designer.cs` / `Program.cs` / DTO vào chỉ số UML.
- [ ] **Kiểm tra Khóa 2 (Tỷ lệ danh mục)**: Xác nhận chỉ có `4/14` bảng danh mục đơn (`28.6% ≤ 40%`) và `3/10` Form danh mục đơn (`30% ≤ 40%`); cả 4 Form Master-Detail đều tính tổng động & lưu đa bảng thành công.
- [ ] **Kiểm tra Khóa 3 (Git Audit)**: Chạy 2 lệnh sau kiểm tra thực tế trên repo:
  ```powershell
  git shortlog -sn --no-merges
  git log --stat -- "src/" "tests/" "Database/"
  ```
  Xác nhận ≥ 24 commits rải ≥ 3 tuần, tỷ lệ mã logic mỗi TV nằm chắc trong **40%–60%**, không có đợt xả > 60% commit trong 48 giờ cuối.
- [ ] **Kiểm tra Khóa 4 (Mutation Check 30 giây)**:
  1. Thử đổi `>=` thành `>` trong `FefoAllocator` → chạy `dotnet test` → **có ca Unit Test FAIL đỏ**!
  2. Thử comment dòng `uow.Rollback()` trong `PharmacyCheckoutFacade` → chạy Integration Test `IT04` → **FAIL đỏ**!
  3. Thử comment `RoleGuard.RequireRoles(UserRole.Admin)` trong `CancelInvoice` / `ApproveDisposal` → chạy `IT09`/`IT10` → **FAIL đỏ**!
  *(Hoàn nguyên 3 chỗ trên và chạy lại đảm bảo 30/30 PASS xanh!)*
- [ ] **Kiểm tra Khóa 5 (Không Dead Code / Fake Pattern)**: Đặt Breakpoint vào `ReportExporterFactory`, `IDiscountStrategy`, `IPharmacyEventBus.Publish`, `PharmacyCheckoutFacade` rồi thao tác trên UI chạy thật — xác nhận **100% đi qua Breakpoint**.
- [ ] **Kiểm tra Dependency sạch**: Mở `.csproj` của `Pharmacy.Shared`, `Pharmacy.Inventory`, `Pharmacy.Sales` — xác nhận **0 tham chiếu** tới `System.Data.SqlClient` / `Microsoft.Data.SqlClient` / `System.Windows.Forms` và **0 Circular Dependency** giữa `Inventory` ↔ `Sales`.
- [ ] **Kiểm tra Đóng gói Clean-Room**: Copy gói bàn giao sang máy khác (hoặc thư mục hoàn toàn mới), làm theo đúng `README.md`: chạy `ResetDatabase.ps1` → sửa duy nhất `appsettings.json` → chạy app → đo thời gian **≤ 3 phút**!
- [ ] **Kiểm tra Xuất Báo cáo**: Mở file `.xlsx` và `.pdf` vừa xuất từ app — xác nhận **0 lỗi font tiếng Việt**, số liệu khớp 100% bảng tính tay `SeedData_ExpectedReports.md`.
- [ ] **Diễn tập Live OCP (Tắt AI / Ngắt mạng)**: TV1 tự code `CsvReportExporter` trong ≤ 3 phút; TV2 tự code `HolidayDiscountStrategy` trong ≤ 3 phút — cả 2 đều **0 dòng sửa code cũ**.
- [ ] **Diễn tập Hỏi chéo TV1 ↔ TV2**: TV1 giải thích rành mạch `HoaDon`, `IDiscountStrategy`, `PharmacyCheckoutFacade`, `ChiTietHoaDon` (FK nối `LoThuocId`); TV2 giải thích rành mạch `LoThuoc`, `FefoAllocator`, `ReportExporterFactory`, `DocumentAuditEngine` (Cross-Module LSP).
