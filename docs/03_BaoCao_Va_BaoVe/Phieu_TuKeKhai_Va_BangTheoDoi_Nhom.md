# PHIẾU TỰ KÊ KHAI KHỐI LƯỢNG & BẢNG KIỂM TOÁN TRƯỚC KHI NỘP (MỤC TIÊU ĐIỂM A)
## Đề tài: Hệ thống Quản lý Nhà thuốc GPP — Nhóm 02 sinh viên (MI4090)

> File này dùng để **điền trực tiếp** vào trang 1–3 của `Checklist_BTL_HTTTQL_v2026.pdf` (ô *Tự kê khai khối lượng* và cột H *Minh chứng*) và tự kiểm toán nhóm trước buổi chấm vấn đáp.  
> **Trạng thái kiểm toán mã nguồn mới nhất (sau khi gộp PR #12 trên nhánh `main`)**: `dotnet build PharmacyManagement.sln --configuration Release` **0 Warning(s), 0 Error(s)** · `dotnet test PharmacyManagement.sln --configuration Release` **41/41 PASS** (**31** Unit + **10** Integration) · **7/7** chỉ tiêu chất lượng mã sạch (0 Anemic, 0 `public set` mutable, 0 `catch {}` rỗng, 0 SQL nối chuỗi, 0 `SqlClient`/`WinForms` trong lõi, 0 Circular Dependency, 0 hard-code chuỗi kết nối).

---

## 1. MẪU ĐIỀN "TỰ KÊ KHAI KHỐI LƯỢNG (Nhóm 2 SV điền)" (TRANG 1 PHIẾU CHẤM)

- **Mã nhóm**: `........` | **Tên đề tài**: `Xây dựng Hệ thống Thông tin Quản lý Nhà thuốc (Pharmacy Management System)`
- **TV1 (MSSV – Họ tên)**: `..........................` *(Phân hệ Kho thuốc, Lô FEFO, Nhập hàng & Xuất hủy)*
- **TV2 (MSSV – Họ tên)**: `..........................` *(Phân hệ Bán thuốc POS, Đơn Rx, Khách hàng & Báo cáo Tổng hợp)*
- **Link Git**: `https://github.com/tunghoang-0520/OOP`

**Dòng Tự kê khai theo số liệu kiểm toán thực tế trên nhánh `main`**:
> **BFD cấp 2**: `6` nhánh (`TV1: 3 / TV2: 3`) | **UC**: `10` (`4` liên PH) | **Form NV**: `10` (`4` M-D + `2` Shell/Login) | **Báo cáo**: `5` (`BC01–BC05`) | **Entity/UML**: `17` Domain / `50+` lớp & interface thực chất | **Bảng 3NF**: `14` (`4` n-n, `3` FK nối TV2→TV1) | **Quy tắc**: `10` | **GoF**: `4` mẫu đủ 3 nhóm (cầu nối: `Observer, Facade`) | **Seed**: `178` dòng / `14` bảng | **Tests**: **41/41 PASS** (**31** Unit phủ `UT01–UT20` + **10** Int `IT01–IT10`) | **Git**: `37` non-merge commits (`TV1: 20 [54.1%] / TV2: 17 [45.9%]`, `12` PR đã merge)

---

## 2. MẪU ĐIỀN CỘT MINH CHỨNG (CỘT H — `Checklist_BTL_HTTTQL_v2026.pdf`)

*(Đúng chuẩn hướng dẫn trang 3 Phiếu chấm: ghi rõ tiền tố `[TV1]`/`[TV2]` ở đầu ô, định dạng `[Trang BC | Tệp/Lớp | Chỉ số]`.)*

| Mã | Mục tiêu điểm | Nội dung cột H (Minh chứng thực tế đã kiểm toán — bổ sung số trang BC khi in nộp) | Check (X) |
| :---: | :---: | :--- | :---: |
| **1.1** | 0.50 (A) | `[TV1]` Tr.xx \| `frm000_MainShell.cs`, 5 Form TV1 (`frm_dm_Thuoc`..`frm_bc_TonKhoCanDate`), `InventoryService` \| 3 BFD, 5 UC. `[TV2]` Tr.xx \| `frm000_Login.cs`, 5 Form TV2 (`frm_dm_KhachHang`..`frm_bc_DoanhThuLoiNhuan`), `SalesService` \| 3 BFD, 5 UC; 10 Form NV (30% DM), 3 vai trò RBAC. | `[x]` |
| **1.2** | 0.50 (A) | `[TV1]` Tr.xx \| `frm_nv_PhieuNhapKho.cs`, `frm_nv_KiemKeXuatHuy.cs`, `ExcelReportExporter.cs`, `PdfReportExporter.cs` \| 2 M-D, BC01–BC02. `[TV2]` Tr.xx \| `frm_nv_DonThuocRx.cs`, `frm_nv_BanThuocHoaDon.cs`, `frm_bc_DoanhThuLoiNhuan.cs` \| 2 M-D, BC03–BC05 tổng hợp TV1↔TV2, xuất Excel/PDF sạch font Unicode (`Resource/Fonts/arial.ttf`). | `[x]` |
| **1.3** | 0.50 (A) | `[Chung]` Tr.xx \| [`02_SeedData_120Plus.sql`](../../Database/02_SeedData_120Plus.sql), [`SeedData_ExpectedReports.md`](../02_DuLieu_Va_KiemThu/SeedData_ExpectedReports.md) \| 1 script duy nhất, **178 bản ghi / 14 bảng 3NF** (`93` TV1 + `85` TV2), 3 tháng (`09–11/2026`), bảo toàn 100% tồn kho `Nhap - Ban = Ton`, bảng tính tay đối chứng khớp 100% SQL thật (`BC01–BC05`). | `[x]` |
| **1.4** | 0.50 (A) | `[Chung]` [`README.md`](../../README.md) (Clean-Room ≤ 3p), `.gitignore`, [`appsettings.example.json`](../../src/Pharmacy.WinForms/appsettings.example.json) \| Build Release `0 Warning / 0 Error`; Git `37` non-merge commits (`TV1: 54.1% / TV2: 45.9%`), `12` PRs đã merge. *(Còn hoàn thiện trước khi nộp: đóng gói `publish/` kiểm thử máy sạch thứ 2, Slide PDF & Video demo 4 phút).* | `[ ]` |
| **2.1** | 0.50 (A) | `[TV1]` `Common/UITheme.cs`, `UIFormatHelper.cs`, `FormValidationHelper.cs`, 5 Form TV1. `[TV2]` 5 Form TV2 \| 1 Main Shell đồng nhất (`#,##0`, `dd/MM/yyyy`), Validation 2 lớp (`ErrorProvider` + Domain/Service). | `[x]` |
| **2.2** | 0.50 (A) | `[TV1]` `PharmacyDomainException.cs`, `SqlUnitOfWork.cs`, 5 `Sql*Repo` Inventory. `[TV2]` `Pbkdf2PasswordHasher.cs`, `Program.cs` (Global Exception Handler), `PharmacyCheckoutFacade.cs`, 5 `Sql*Repository` Sales \| 0 `catch {}`, 100% `SqlParameter` (10/10 Repos), hash PBKDF2-SHA256+Salt, ACID Rollback xuyên bảng TV1–TV2. | `[x]` |
| **2.3** | 0.50 (A) | `[TV1]` [`01_CreateSchema_3NF.sql`](../../Database/01_CreateSchema_3NF.sql), [`ResetDatabase.ps1`](../../Database/ResetDatabase.ps1). `[TV2]` `appsettings.example.json`, `AppConfigLoader.cs`, `SqlConsolidatedReportRepository.cs` \| 1 config duy nhất (0 hard-code), 0 N+1 query (CTE+JOIN), tái lập DB 1-click. | `[x]` |
| **2.4** | 0.50 (A) | `[Chung]` `PharmacyManagement.sln`, 12 PRs \| Chuẩn `Database/`, `Resource/`, `docs/`, `frm_dm_`, `frm_nv_`, `frm_bc_`; 0 dead code/helper trùng lặp; build 0 warnings. | `[x]` |
| **3.1** | 0.50 (A) | `[TV1]` [`PhanTich_TV1_KhoNhapHuy.md`](../01_PhanTich_Va_PhanCong/PhanTich_TV1_KhoNhapHuy.md), [`BFD_TongHop.mmd`](../Diagrams/BFD_TongHop.mmd) (`F1.1–F1.3`, `UC01–UC05`). `[TV2]` BFD `F2.1–F2.3`, `UC06–UC10` ↔ 5 Form TV2. *(Cần bổ sung mục phân tích 4W+1H & biểu mẫu riêng TV2 vào Báo cáo Word/PDF chung).* | `[ ]` |
| **3.2** | 0.50 (A) | `[TV1]` `Thuoc.cs`, 7 lớp `Pharmacy.Inventory/Domain/*`. `[TV2]` `NguoiDung.cs`, 5 lớp `Pharmacy.Sales/Domain/*` \| 01 ERD thống nhất (4 liên kết n-n có thuộc tính lịch sử), **17 lớp Domain** (`0` Anemic, `0` trùng tên). | `[x]` |
| **3.3** | 0.50 (A) | `[TV1]` `LoThuoc.cs`, `PhieuNhap.cs`, `FefoAllocator.cs`, `StockDisposalService.cs` (`BR02–BR04`). `[TV2]` `KhachHang.cs`, `DonThuoc.cs`, `HoaDon.cs`, `SalesService.cs`, `PharmacyCheckoutFacade.cs` (`BR01`, `BR05–BR06`) + `RoleGuard.cs` \| RBAC 3 vai trò chặn tại Service (`IT09`, `IT10` PASS). | `[x]` |
| **4.1** | 0.50 (A) | `[Chung]` [`UML_ClassDiagram_Tong.mmd`](../Diagrams/UML_ClassDiagram_Tong.mmd), [`UML_Code_Audit_TV2.md`](../02_DuLieu_Va_KiemThu/UML_Code_Audit_TV2.md), [`01_CreateSchema_3NF.sql`](../../Database/01_CreateSchema_3NF.sql) \| 01 UML tổng (`50+` lớp/interface thực chất, đủ 6 quan hệ UML, kiểm chứng 0% Drift); 14 bảng 3NF (`28.6%` DM ≤ 40%). | `[x]` |
| **4.2** | 0.50 (A) | `[TV1]` [`Seq_PhieuNhap.mmd`](../Diagrams/Seq_PhieuNhap.mmd), [`Seq_XuatHuy.mmd`](../Diagrams/Seq_XuatHuy.mmd), [`State_PhieuNhap_LoThuoc.mmd`](../Diagrams/State_PhieuNhap_LoThuoc.mmd). `[TV2]` [`Seq_BanThuoc_XuyenPH.mmd`](../Diagrams/Seq_BanThuoc_XuyenPH.mmd), [`Seq_HuyHoaDon_Rollback.mmd`](../Diagrams/Seq_HuyHoaDon_Rollback.mmd), [`State_HoaDon.mmd`](../Diagrams/State_HoaDon.mmd) \| Đủ **6/6 sơ đồ hành vi**, State Guard & Call Stack khớp 100% mã nguồn. | `[x]` |
| **4.3** | 0.50 (A) | `[Chung]` [`PackageDiagram_3Layer.mmd`](../Diagrams/PackageDiagram_3Layer.mmd), 7 `*.csproj` \| 5+2 projects tách rõ `Shared`/`Inventory`/`Sales`/`Infrastructure`/`WinForms`, **0** `SqlClient`/`WinForms` trong lõi, **0 Circular Dependency**, Headless `Pharmacy.UnitTests` PASS. | `[x]` |
| **4.4** | 0.50 (A) | `[TV1]` `BaseDocument.cs`, `DocumentAuditEngine.cs`, `PhieuNhap.cs`, `PhieuXuatHuy.cs`. `[TV2]` `PersonBase.cs`, `HoaDon.cs`, `DonThuoc.cs`, `KhachHang.cs`, `NguoiDung.cs` \| **0 `public set` mutable**, `IReadOnlyList<T>`, 2 cây LSP, Cross-Module LSP (`0` cast). | `[x]` |
| **4.5** | 0.50 (A) | `[TV1]` `IInventoryService.cs`, `IInventoryQueryService.cs` (ISP), `InventoryService.cs`. `[TV2]` [`CompositionRoot.cs`](../../src/Pharmacy.WinForms/CompositionRoot.cs), `PharmacyCheckoutFacade.cs`, `SalesService.cs` \| 100% Constructor Injection, 0 gọi Concrete hay bảng nội bộ của phân hệ còn lại. | `[x]` |
| **4.6** | 0.50 (A) | `[TV1]` `ReportExporterFactory.cs` (Factory Method), `LowStockAlertObserver.cs`, `NearExpiryAlertObserver.cs`. `[TV2]` `IDiscountStrategy.cs` (3 Concrete + `DiscountStrategyResolver`), `PharmacyCheckoutFacade.cs` (Facade), `PharmacyEventBus.cs`, `DashboardMetricsObserver.cs` \| 4 GoF / 3 nhóm. | `[x]` |
| **5.1** | 0.50 (A) | `[Chung]` [`TestMatrix_Chung.md`](../02_DuLieu_Va_KiemThu/TestMatrix_Chung.md) \| `Pharmacy.UnitTests`: **31/31 PASS Headless** (`UT01–UT10` Inventory + `UT11–UT20` Sales, dùng Mock `IPharmacyEventBus`, `IInventoryService` & Stub `BaseDocument`). | `[x]` |
| **5.2** | 0.50 (A) | `[Chung]` `Pharmacy.IntegrationTests`: **10/10 PASS** trên SQL Server thực (`IT01/03/05/08/09` TV1 + `IT02/04/06/07/10` TV2), gồm Fault-Injection ACID Rollback, RBAC Gate & đối chiếu `BC01–BC05`. | `[x]` |
| **5.3** | 0.50 (A) | `[Chung]` `dotnet test PharmacyManagement.sln --configuration Release` **41/41 PASS** (`31` Unit + `10` Int) + Biên bản diệt `3/3` đột biến [`MutationCheck_Log.md`](../02_DuLieu_Va_KiemThu/MutationCheck_Log.md). *(Tiếp tục diễn tập Debug Call Stack & Live OCP tắt AI trước buổi bảo vệ).* | `[x]` |

---

## 3. CHECKLIST TỰ KIỂM TOÁN 10 ĐIỂM TRƯỚC KHI NỘP (PRE-SUBMISSION AUDIT)

- [x] **Kiểm tra Khóa 1 (Anemic & Class Bloat)**: Quét toàn bộ `Pharmacy.Shared/Domain`, `Pharmacy.Inventory/Domain`, `Pharmacy.Sales/Domain` — **17/17 lớp Domain có hành vi thực chất, 0 lớp Anemic, 0 `public set` mutable**.
- [x] **Kiểm tra Khóa 2 (Tỷ lệ danh mục)**: Chỉ có `4/14` bảng danh mục đơn (`28.6% ≤ 40%`) và `3/10` Form danh mục đơn (`30% ≤ 40%`); cả 4 Form Master-Detail (`frm_nv_PhieuNhapKho`, `frm_nv_KiemKeXuatHuy`, `frm_nv_DonThuocRx`, `frm_nv_BanThuocHoaDon`) đều tính tổng động & lưu đa bảng.
- [x] **Kiểm tra Khóa 3 (Git Audit)**: `git shortlog -sn --no-merges HEAD` đạt **37 non-merge commits** (`Lam Quy Do`: `20` = **54.1%**, `Tung`: `17` = **45.9%** — cân đối 40%–60%), **12 Pull Requests** đã merge vào `main`.
- [x] **Kiểm tra Khóa 4 (Mutation Check 30 giây)**: Đã thực nghiệm tiêm & diệt `3/3` đột biến tại [`MutationCheck_Log.md`](../02_DuLieu_Va_KiemThu/MutationCheck_Log.md) (`FefoAllocator.cs#L38` → `UT05` FAIL; `ProcurementService.cs#L149` → `IT05` FAIL; `StockDisposalService.cs#L106` → `IT09` FAIL) và hoàn nguyên về **41/41 PASS**.
- [x] **Kiểm tra Khóa 5 (Không Dead Code / Fake Pattern)**: Toàn bộ 4 GoF Patterns (`ReportExporterFactory`, `IDiscountStrategy`, `IPharmacyEventBus` + 3 Observers, `PharmacyCheckoutFacade`) đều được lắp ráp tại [`CompositionRoot.cs`](../../src/Pharmacy.WinForms/CompositionRoot.cs) và đi qua Call Stack thực tế của UI.
- [x] **Kiểm tra Dependency sạch**: Toàn bộ 7 `.csproj` — **0** `SqlClient`/`WinForms` trong `Shared`/`Inventory`/`Sales`, **0 Circular Dependency**, **0** SQL nối chuỗi (10/10 Repos), **0** `catch {}` rỗng, **0** hard-code chuỗi kết nối.
- [ ] **Kiểm tra Đóng gói Clean-Room & Hồ sơ nộp**: Đã hoàn thiện [`README.md`](../../README.md) (≤ 3 phút) và xác nhận `dotnet build -c Release` `0 Warning / 0 Error`; cần test chạy thực tế bản `publish/` trên máy sạch thứ 2, xuất bản Slide PDF & quay Video demo 4 phút.
- [ ] **Kiểm tra Xuất Báo cáo trực quan**: Đã nhúng font `Resource/Fonts/arial.ttf` & `arialbd.ttf` và kiểm khớp số liệu `BC01–BC05` qua SQL; mở kiểm tra trực quan file `.xlsx` và `.pdf` xuất từ app trước buổi chấm.
- [ ] **Diễn tập Live OCP (Tắt AI / Ngắt mạng)**: TV1 tự code `CsvReportExporter` trong ≤ 3 phút (`CompositionRoot.cs#L86-90`); TV2 tự code `HolidayDiscountStrategy` trong ≤ 3 phút (`CompositionRoot.cs#L93-98`) — cả 2 đều **0 dòng sửa code cũ**.
- [ ] **Diễn tập Hỏi chéo TV1 ↔ TV2**: TV1 giải thích `HoaDon`, `IDiscountStrategy`, `PharmacyCheckoutFacade`, `ChiTietHoaDon`; TV2 giải thích `LoThuoc`, `FefoAllocator`, `ReportExporterFactory`, `DocumentAuditEngine` (Cross-Module LSP).
