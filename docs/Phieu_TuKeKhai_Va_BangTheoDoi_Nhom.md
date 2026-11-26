# PHIẾU TỰ KÊ KHAI KHỐI LƯỢNG & BẢNG KIỂM TOÁN TRƯỚC KHI NỘP (MỤC TIÊU ĐIỂM A)
## Đề tài: Hệ thống Quản lý Nhà thuốc — Nhóm 02 sinh viên (MI4090)

> File này dùng để **điền trực tiếp** vào trang 1–3 của `Checklist_BTL_HTTTQL_v2026.pdf` (ô *Tự kê khai khối lượng* và cột H *Minh chứng*) và tự kiểm toán nhóm trước buổi chấm vấn đáp.  
> **Trạng thái kiểm toán mã nguồn mới nhất (`26/11/2026`)**: `dotnet build` Debug & Release **0 Warning(s), 0 Error(s)** · `dotnet test PharmacyManagement.sln` **27/27 PASS** (`22` Unit + `5` Int) · **7/7** chỉ tiêu chất lượng mã sạch (0 Anemic, 0 `public set` mutable, 0 `catch {}` rỗng, 0 SQL nối chuỗi, 0 `SqlClient`/`WinForms` trong lõi, 0 Circular Dependency, 0 hard-code chuỗi kết nối).

---

## 1. MẪU ĐIỀN "TỰ KÊ KHAI KHỐI LƯỢNG (Nhóm 2 SV điền)" (TRANG 1 PHIẾU CHẤM)

- **Mã nhóm**: `........` | **Tên đề tài**: `Xây dựng Hệ thống Thông tin Quản lý Nhà thuốc (Pharmacy Management System)`
- **TV1 (MSSV – Họ tên)**: `..........................` *(Phân hệ Kho thuốc, Lô FEFO, Nhập hàng & Xuất hủy)*
- **TV2 (MSSV – Họ tên)**: `..........................` *(Phân hệ Bán thuốc POS, Đơn Rx, Khách hàng & Báo cáo Tổng hợp)*
- **Link Git**: `https://github.com/tunghoang-0520/OOP`

**Dòng Tự kê khai theo số liệu kiểm toán thực tế hiện tại (cập nhật lại số `Tests` sau khi TV1 merge `UT06–UT10` & `IT01/03/05/08/09`)**:
> **BFD cấp 2**: `6` nhánh (`TV1: 3 / TV2: 3`) | **UC**: `10` (`4` liên PH) | **Form NV**: `10` (`4` M-D + `2` Shell/Login) | **Báo cáo**: `5` (`BC01–BC05`) | **Entity/UML**: `17` Domain / `50+` lớp & interface thực chất | **Bảng 3NF**: `14` (`4` n-n, `3` FK nối TV2→TV1) | **Quy tắc**: `10` | **GoF**: `4` mẫu đủ 3 nhóm (cầu nối: `Observer, Facade`) | **Seed**: `178` dòng / `14` bảng | **Tests**: `22` Unit cases (`UT01–05`, `UT11–20`) + `5` Int (`IT02/04/06/07/10`) = `27/27 PASS` *(mục tiêu cuối nhóm: `20` nhóm Unit + `10` Int)* | **Git**: `35` commits (`TV1: 51% / TV2: 49%`, `10` PR đã merge)

---

## 2. MẪU ĐIỀN CỘT MINH CHỨNG (CỘT H — `Checklist_BTL_HTTTQL_v2026.pdf`)

*(Đúng chuẩn hướng dẫn trang 3 Phiếu chấm: ghi rõ tiền tố `[TV1]`/`[TV2]` ở đầu ô, định dạng `[Trang BC | Tệp/Lớp | Chỉ số]`.)*

| Mã | Mục tiêu điểm | Nội dung cột H (Minh chứng thực tế đã kiểm toán — bổ sung số trang BC khi in nộp) | Check (X) |
| :---: | :---: | :--- | :---: |
| **1.1** | 0.50 (A) | `[TV1]` Tr.xx \| `frm000_MainShell.cs`, 5 Form TV1 (`frm_dm_Thuoc`..`frm_bc_TonKhoCanDate`), `InventoryService` \| 3 BFD, 5 UC. `[TV2]` Tr.xx \| `frm000_Login.cs`, 5 Form TV2 (`frm_dm_KhachHang`..`frm_bc_DoanhThuLoiNhuan`), `SalesService` \| 3 BFD, 5 UC; 10 Form NV (30% DM), 3 vai trò RBAC. | `[x]` |
| **1.2** | 0.50 (A) | `[TV1]` Tr.xx \| `frm_nv_PhieuNhapKho.cs`, `frm_nv_KiemKeXuatHuy.cs`, `ExcelReportExporter.cs`, `PdfReportExporter.cs` \| 2 M-D, BC01–BC02. `[TV2]` Tr.xx \| `frm_nv_DonThuocRx.cs`, `frm_nv_BanThuocHoaDon.cs`, `frm_bc_DoanhThuLoiNhuan.cs` \| 2 M-D, BC03–BC05 tổng hợp TV1↔TV2, xuất Excel/PDF sạch font Unicode (`Resource/Fonts/arial.ttf`). | `[x]` |
| **1.3** | 0.50 (A) | `[Chung]` Tr.xx \| `Database/02_SeedData_120Plus.sql`, `docs/SeedData_ExpectedReports.md` \| 1 script duy nhất, **178 bản ghi / 14 bảng 3NF** (`93` TV1 + `85` TV2), 3 tháng (`09–11/2026`), bảo toàn 100% tồn kho `Nhap - Ban = Ton`, bảng tính tay đối chứng khớp 100% SQL thật (`BC01–BC05`). | `[x]` |
| **1.4** | 0.50 (A) | `[Chung]` `README.md` (Clean-Room ≤ 3p), `.gitignore`, `appsettings.example.json` \| Build Debug & Release 0 Warning/0 Error; Git 35 commits (`TV1: 51% / TV2: 49%`), 10 PR. *(Còn hoàn thiện: gói `publish/`, Slide, Video demo 3–5p).* | `[ ]` |
| **2.1** | 0.50 (A) | `[TV1]` `Common/UITheme.cs`, `UIFormatHelper.cs`, `FormValidationHelper.cs`, 5 Form TV1. `[TV2]` 5 Form TV2 \| 1 Main Shell đồng nhất (`#,##0`, `dd/MM/yyyy`), Validation 2 lớp (`ErrorProvider` + Domain/Service). | `[x]` |
| **2.2** | 0.50 (A) | `[TV1]` `PharmacyDomainException.cs`, `SqlUnitOfWork.cs`, 5 `Sql*Repo` Inventory. `[TV2]` `Pbkdf2PasswordHasher.cs`, `Program.cs` (Global Exception Handler), `PharmacyCheckoutFacade.cs`, 5 `Sql*Repository` Sales \| 0 `catch {}`, 100% `SqlParameter` (10/10 Repos), hash PBKDF2-SHA256+Salt, ACID Rollback xuyên bảng TV1–TV2. | `[x]` |
| **2.3** | 0.50 (A) | `[TV1]` `Database/01_CreateSchema_3NF.sql` (27 Indexes), `Database/ResetDatabase.ps1`. `[TV2]` `appsettings.example.json`, `AppConfigLoader.cs`, `SqlConsolidatedReportRepository.cs` \| 1 config duy nhất (0 hard-code), 0 N+1 query (CTE+JOIN), tái lập DB 1-click. | `[x]` |
| **2.4** | 0.50 (A) | `[Chung]` `PharmacyManagement.sln`, 10 PRs \| Chuẩn `Database/`, `Resource/`, `frm_dm_`, `frm_nv_`, `frm_bc_`; 0 dead code/helper trùng lặp; build 0 warnings. | `[x]` |
| **3.1** | 0.50 (A) | `[TV1]` `docs/PhanTich_TV1_KhoNhapHuy.md`, `docs/Diagrams/BFD_TongHop.mmd` (`F1.1–F1.3`, `UC01–UC05`). `[TV2]` BFD `F2.1–F2.3`, `UC06–UC10` ↔ 5 Form TV2. *(Cần bổ sung file phân tích 4W+1H & biểu mẫu riêng TV2 vào Báo cáo).* | `[ ]` |
| **3.2** | 0.50 (A) | `[TV1]` `Thuoc.cs`, 7 lớp `Pharmacy.Inventory/Domain/*`. `[TV2]` `NguoiDung.cs`, 5 lớp `Pharmacy.Sales/Domain/*` \| 01 ERD thống nhất (4 liên kết n-n có thuộc tính lịch sử), **17 lớp Domain** (`0` Anemic, `0` trùng tên). | `[x]` |
| **3.3** | 0.50 (A) | `[TV1]` `LoThuoc.cs`, `PhieuNhap.cs`, `FefoAllocator.cs`, `StockDisposalService.cs` (`BR01–BR05`). `[TV2]` `KhachHang.cs`, `DonThuoc.cs`, `HoaDon.cs`, `SalesService.cs`, `PharmacyCheckoutFacade.cs` (`BR06–BR10`) + `RoleGuard.cs` \| 10 quy tắc (3 liên PH), RBAC 3 vai trò chặn tại Service (`IT10` PASS). | `[x]` |
| **4.1** | 0.50 (A) | `[Chung]` `docs/Diagrams/UML_ClassDiagram_Tong.mmd`, `docs/UML_Code_Audit_TV2.md`, `Database/01_CreateSchema_3NF.sql` \| 01 UML tổng (`50+` lớp/interface thực chất, đủ 6 quan hệ UML, kiểm chứng 0% Drift 34 types / 129 methods TV2); 14 bảng 3NF (`28.6%` DM ≤ 40%). | `[x]` |
| **4.2** | 0.50 (A) | `[TV2]` `Seq_BanThuoc_XuyenPH.mmd`, `Seq_HuyHoaDon_Rollback.mmd`, `State_HoaDon.mmd` (đủ State Guard BR09, khớp 100% Call Stack). `[TV1]` *(Chờ TV1 bổ sung `Seq_PhieuNhap`, `Seq_XuatHuy`, `State_PhieuNhap_LoThuoc`).* | `[ ]` |
| **4.3** | 0.50 (A) | `[Chung]` `docs/Diagrams/PackageDiagram_3Layer.mmd`, 7 `*.csproj` \| 5+2 projects tách rõ `Shared`/`Inventory`/`Sales`/`Infrastructure`/`WinForms`, **0** `SqlClient`/`WinForms` trong lõi, **0 Circular Dependency**, Headless `Pharmacy.UnitTests` PASS. | `[x]` |
| **4.4** | 0.50 (A) | `[TV1]` `BaseDocument.cs`, `DocumentAuditEngine.cs`, `PhieuNhap.cs`, `PhieuXuatHuy.cs`. `[TV2]` `PersonBase.cs`, `HoaDon.cs`, `DonThuoc.cs`, `KhachHang.cs`, `NguoiDung.cs` \| **0 `public set` mutable**, `IReadOnlyList<T>`, 2 cây LSP, Cross-Module LSP (`0` cast). | `[x]` |
| **4.5** | 0.50 (A) | `[TV1]` `IInventoryService.cs`, `IInventoryQueryService.cs` (ISP), `InventoryService.cs`. `[TV2]` `CompositionRoot.cs`, `PharmacyCheckoutFacade.cs`, `SalesService.cs` \| 100% Constructor Injection, 0 gọi Concrete hay bảng nội bộ của phân hệ còn lại. | `[x]` |
| **4.6** | 0.50 (A) | `[TV1]` `ReportExporterFactory.cs` (Factory Method), `LowStockAlertObserver.cs`, `NearExpiryAlertObserver.cs`. `[TV2]` `IDiscountStrategy.cs` (3 Concrete + `DiscountStrategyResolver`), `PharmacyCheckoutFacade.cs` (Facade), `PharmacyEventBus.cs`, `DashboardMetricsObserver.cs` \| 4 GoF / 3 nhóm. | `[x]` |
| **5.1** | 0.50 (A) | `[TV2]` `docs/TestMatrix_Chung.md`, `Pharmacy.UnitTests/Sales/*` (**10/10 PASS** `UT11–UT20`, 2 Mock `IInventoryService` TV1). `[TV1]` `Pharmacy.UnitTests/Inventory/*` (**12 cases PASS** `UT01–UT05`; *chờ TV1 bổ sung `UT06–UT10`*). | `[ ]` |
| **5.2** | 0.50 (A) | `[TV2]` `Pharmacy.IntegrationTests/Sales/*` (**5/5 PASS**: `IT02`, `IT04`, `IT06`, `IT07`, `IT10` trên SQL Server thật). `[TV1]` *(Chờ TV1 bổ sung `IT01/03/05/08/09` trong `Pharmacy.IntegrationTests/Inventory/`).* | `[ ]` |
| **5.3** | 0.50 (A) | `[Chung]` `dotnet test PharmacyManagement.sln` **27/27 PASS** (`22` Unit + `5` Int). *(Hoàn tất diễn tập Mutation Check, Debug Call Stack & Live OCP tắt AI trước buổi bảo vệ).* | `[ ]` |

---

## 3. CHECKLIST TỰ KIỂM TOÁN 10 ĐIỂM TRƯỚC KHI NỘP (PRE-SUBMISSION AUDIT)

- [x] **Kiểm tra Khóa 1 (Anemic & Class Bloat)**: Quét tự động toàn bộ `Pharmacy.Shared/Domain`, `Pharmacy.Inventory/Domain`, `Pharmacy.Sales/Domain` — xác nhận **17/17 lớp Domain có hành vi thực chất, 0 lớp Anemic, 0 `public set` mutable**.
- [x] **Kiểm tra Khóa 2 (Tỷ lệ danh mục)**: Xác nhận chỉ có `4/14` bảng danh mục đơn (`28.6% ≤ 40%`) và `3/10` Form danh mục đơn (`30% ≤ 40%`); cả 4 Form Master-Detail (`frm_nv_PhieuNhapKho`, `frm_nv_KiemKeXuatHuy`, `frm_nv_DonThuocRx`, `frm_nv_BanThuocHoaDon`) đều tính tổng động & lưu đa bảng.
- [x] **Kiểm tra Khóa 3 (Git Audit)**: `git shortlog -sn --no-merges HEAD` đạt **35 commits** (`Lam Quy Do`: `18` = **51%**, `Tung`: `17` = **49%** — chuẩn cân đối 40–60%), 10 Pull Requests đã merge. *(Lưu ý tiếp tục rải các commit còn lại đến sát hạn nộp).*
- [ ] **Kiểm tra Khóa 4 (Mutation Check 30 giây)**:
  1. Thử đổi `>=` thành `>` trong `FefoAllocator` → chạy `dotnet test` → **`UT05` FAIL đỏ**.
  2. Thử comment dòng `_uow.Rollback()` trong `PharmacyCheckoutFacade` → chạy `IT04`/`UT20` → **FAIL đỏ**.
  3. Thử comment `RoleGuard.RequireRoles(UserRole.Admin)` trong `CancelInvoice` / `ApproveDisposal` → chạy `IT09`/`IT10` → **FAIL đỏ**.
- [x] **Kiểm tra Khóa 5 (Không Dead Code / Fake Pattern)**: Toàn bộ 4 GoF Patterns (`ReportExporterFactory`, `IDiscountStrategy`, `IPharmacyEventBus` + 3 Observers, `PharmacyCheckoutFacade`) đều được lắp ráp tại `CompositionRoot.cs` và đi qua Call Stack thực tế của UI.
- [x] **Kiểm tra Dependency sạch**: Quét toàn bộ 7 `.csproj` & khối `using` — **0** `SqlClient`/`WinForms` trong `Shared`/`Inventory`/`Sales`, **0 Circular Dependency**, **0** SQL nối chuỗi (10/10 Repos), **0** `catch {}` rỗng, **0** hard-code chuỗi kết nối.
- [ ] **Kiểm tra Đóng gói Clean-Room**: Đã hoàn thiện `README.md` (≤ 3 phút) và xác nhận `dotnet build -c Release` `0 Warning/0 Error`; cần test chạy thực tế bản `publish/` trên máy sạch thứ 2.
- [ ] **Kiểm tra Xuất Báo cáo**: Đã nhúng font `Resource/Fonts/arial.ttf` & `arialbd.ttf` và kiểm khớp số liệu `BC01–BC05` qua SQL; mở kiểm tra trực quan file `.xlsx` và `.pdf` xuất từ app trước buổi chấm.
- [ ] **Diễn tập Live OCP (Tắt AI / Ngắt mạng)**: TV1 tự code `CsvReportExporter` trong ≤ 3 phút; TV2 tự code `HolidayDiscountStrategy` trong ≤ 3 phút — cả 2 đều **0 dòng sửa code cũ**.
- [ ] **Diễn tập Hỏi chéo TV1 ↔ TV2**: TV1 giải thích `HoaDon`, `IDiscountStrategy`, `PharmacyCheckoutFacade`, `ChiTietHoaDon`; TV2 giải thích `LoThuoc`, `FefoAllocator`, `ReportExporterFactory`, `DocumentAuditEngine` (Cross-Module LSP).
