# PHÂN TÍCH ĐỐI CHIẾU `BFD.pdf` & KẾ HOẠCH PHÂN CÔNG NHIỆM VỤ 50/50 (TV1 – TV2)
## Đề tài: Hệ thống Quản lý Nhà thuốc GPP (`PharmacyManagement` — MI4090)

> **Căn cứ đối chiếu**:
> - Sơ đồ phân cấp chức năng chuẩn: [`BFD.pdf`](../Diagrams/BFD.pdf) · Nguồn sơ đồ: [`diagram.drawio`](../Diagrams/diagram.drawio)
> - Bộ tiêu chí chấm điểm & Rubric mức A: [`Grading_Guide.pdf`](../Grading_Guide.pdf) · [`Evaluation_Form.pdf`](../Evaluation_Form.pdf)
> - **Hiện trạng mã nguồn**: **`18`** bảng 3NF ([`01_CreateSchema_3NF.sql`](../../Database/01_CreateSchema_3NF.sql)), **`190`** dòng dữ liệu mẫu ([`02_SeedData_120Plus.sql`](../../Database/02_SeedData_120Plus.sql)), **`17`** màn hình React 19 Clinical Clarity (`src/pharmacy-web`: `2` Login/Shell + `15` màn hình NV gồm `5` Master-Detail, kèm `DashboardPage` & `ChangePasswordModal`) + **`15`** WebApi Controllers (`src/Pharmacy.WebApi`) — **đã hoàn thành 100% cả TV1 và TV2: 18/18 chức năng `BFD.pdf`**, **73/73 tests PASS** (`49` Unit `UT01–UT36` + `15` Integration `IT01–IT15` + `9` WebApi E2E Tests `WT01–WT09`), **7/7** đột biến Mutation Check bị diệt ([`Mutation_Check_Log.md`](../02_Data_And_Testing/Mutation_Check_Log.md)).

---

## 1. ĐỐI CHIẾU 18 CHỨC NĂNG TRONG `BFD.pdf` VS HỆ THỐNG HIỆN TẠI

[`BFD.pdf`](../Diagrams/BFD.pdf) có **5 nhánh cấp 1** và **18 chức năng lá cấp 2**. Sau khi hoàn thành toàn bộ gói công việc **TV1 (`1.3`, `3.2`, `3.4`, `5.3`)** và **TV2 (`2.4`, `4.2`, `4.3`, `5.1`, `5.4`)**:
- **✅ 18/18 chức năng (100% DONE)** đã hoàn thiện đầy đủ đầu–cuối từ CSDL 3NF → Domain → Service (RBAC/ACID) → ADO.NET Repository → ASP.NET Core Web API (`15` Controllers) & React 19 Clinical Clarity (`17` màn hình) → Unit, Integration & WebApi E2E Tests.

| STT | Nhánh BFD (Cấp 1) | Chức năng lá (`BFD.pdf` — Cấp 2) | Trạng thái | Thành phần hiện có trong hệ thống | Khoảng trống (Gap) cần xử lý | Phụ trách |
| :-: | :--- | :--- | :---: | :--- | :--- | :---: |
| 1 | **1. Quản trị hệ thống** | **1.1 Quản lý tài khoản** | ✅ DONE | `User`, `AuthUserService`, `SqlUserRepository`, `UsersController`, `UserManagementPage` (CRUD, PBKDF2, khóa/mở, reset MK) + `ChangePasswordModal` (`ChangeOwnPassword`) trên `MainShellLayout` cho mọi vai trò (`UT35`, `IT15`) | Đã hoàn thành | **TV2** |
| 2 | | **1.2 Phân quyền** | ✅ DONE | `UserRole` (`Admin`, `WarehouseManager`, `Pharmacist`), `RoleGuard` tại mọi Service + `HttpCurrentUserMiddleware` (`IT09–IT14`, `WT02`, `WT08`), RBAC menu & `RoleRouteGuard` tại `MainShellLayout` | Đã hoàn thành | **TV2 + TV1** |
| 3 | | **1.3 Đăng nhập / Đăng xuất** | ✅ DONE | `LoginPage`, `AuthController` (Cookie Auth PBKDF2, chặn tài khoản khóa `422`), `AuthUserService.Login`/`Logout`, nút **Đăng xuất** trên `MainShellLayout` kèm dọn `AuthContext` & `AlertStreamContext` (`WT01`) | Đã hoàn thành | **TV1 + TV2** |
| 4 | **2. Quản lý thông tin danh mục** | **2.1 Quản lý danh mục thuốc** | ✅ DONE | `DrugCategory`, `Drug`, `CatalogService`, `SqlDrugRepository`, `CatalogController`, `DrugCatalogPage` (lọc đa tiêu chí, khóa mềm thuốc + quản lý thêm/sửa/khóa mở nhóm thuốc `UT36`) | Đã hoàn thành | **TV1** |
| 5 | | **2.2 Quản lý danh mục nhà cung cấp** | ✅ DONE | `Supplier`, `CatalogService`, `SqlSupplierRepository`, `CatalogController`, `SupplierCatalogPage` | Đã hoàn thành | **TV1** |
| 6 | | **2.3 Quản lý danh mục khách hàng** | ✅ DONE | `Customer`, `CustomerService`, `SqlCustomerRepository`, `CustomersController`, `CustomerCatalogPage` (dị ứng `BR07+`, 4 hạng `BR10`) | Đã hoàn thành | **TV2** |
| 7 | | **2.4 Quản lý danh mục khuyến mãi** | ✅ DONE | `dbo.Promotion`, `Promotion : BaseEntity` (`BR14`), `PromotionService`, `SqlPromotionRepository`, `PromotionsController`, `CatalogPromotionDiscountStrategy`, `PromotionCatalogPage` (`UT29–UT30`, `IT14`, `WT08`) | Đã hoàn thành | **TV2** |
| 8 | **3. Quản lý kho thuốc** | **3.1 Quản lý nhập kho** | ✅ DONE | `ImportReceipt`, `ImportReceiptItem`, `ProcurementService`, `SqlImportReceiptRepository`, `ImportsController`, `ImportReceiptPage` (M-D #1, `BR01`/`BR02`) | Đã hoàn thành | **TV1** |
| 9 | | **3.2 Quản lý lô thuốc** | ✅ DONE | `DrugBatch`, `SqlDrugBatchRepository`, `InventoryBatchService` (`SearchBatches`, `MarkExpiredBatches`), `BatchesController`, `DrugBatchManagementPage` (`UT27`, `IT12`) | Đã hoàn thành | **TV1** |
| 10 | | **3.3 Kiểm kê và xuất hủy thuốc** | ✅ DONE | `DisposalReceipt`, `DisposalReceiptItem`, `StockDisposalService` (`EvaluateStockCount` + `ApproveDisposal`), `SqlDisposalReceiptRepository`, `DisposalsController`, `StockDisposalPage` (2 Tab: **Kiểm kê tồn kho theo lô** tính chênh lệch & chuyển 1 nút sang **Biên bản Xuất hủy** M-D #2 trình Admin duyệt `BR04`, `UT36`) | Đã hoàn thành | **TV1** |
| 11 | | **3.4 Thanh toán công nợ** | ✅ DONE | `dbo.SupplierDebtPayment`, `SupplierDebtPayment : BaseDocument` (`BR13`), `SqlSupplierDebtPaymentRepository`, `SupplierDebtPaymentService` (ACID + RBAC), `DebtPaymentsController`, `SupplierDebtPaymentPage` (`UT25–UT26`, `UT28`, `IT11`) | Đã hoàn thành | **TV1** |
| 12 | **4. Quản lý bán thuốc** | **4.1 Quản lý đơn thuốc** | ✅ DONE | `Prescription`, `PrescriptionItem`, `PrescriptionService` (`CreatePrescription` + `UpdatePrescription` cho đơn `Pending` giữ chặt `BR06`/`BR07+`), `SqlPrescriptionRepository`, `PrescriptionsController`, `PrescriptionPage` (M-D #3, `UT34`, `IT15`) | Đã hoàn thành | **TV2** |
| 13 | | **4.2 Lập hóa đơn và thanh toán** | ✅ DONE | `Invoice`, `InvoiceItem`, `PharmacyCheckoutFacade`, `SalesService`, `ClinicalSafetyAdvisor` (`BR07+`/`BR11` cảnh báo trực tiếp tại POS), `SalesController`, tích hợp chọn CTKM từ `dbo.Promotion` song song 4 Strategy OCP trên `PosCheckoutPage` (M-D #4, `WT06–WT08`) | Đã hoàn thành | **TV2** |
| 14 | | **4.3 Quản lý đổi trả** | ✅ DONE | `dbo.ReturnReceipt`, `dbo.ReturnReceiptItem` (`n-n` #5, FK #4–#5 TV2→TV1), `ReturnReceipt : BaseDocument` (`BR15`), `ReturnExchangeService` (ACID gọi `IInventoryService.RestoreBatchStock` khi hoàn kho & `DeductSpecificBatchStock` trừ ngược lô khi hủy phiếu + cộng/trừ điểm KH), `ReturnsController`, `ReturnExchangePage` (M-D #5 + xem trước chênh lệch & chuyển nhanh `PosCheckoutPage` cho loại `Exchange`, `UT31–UT33`, `IT13`, `IT15`, `WT08`) | Đã hoàn thành | **TV2** |
| 15 | **5. Báo cáo thống kê** | **5.1 Báo cáo doanh thu và lợi nhuận** | ✅ DONE | `ConsolidatedReportService` (`BC03`, `BC04` phụ trợ `5.1`, `BC05` đồng bộ trừ hoàn đổi trả & giá vốn hoàn kho `RestockToInventory = 1`), `ReportsController`, `RevenueProfitReportPage` tích hợp nút **Đối soát Sổ chứng từ (LSP)** (`DocumentAuditEngine`, chỉ `Admin`), xuất Excel/PDF (`IT07`, `IT14`, `IT15`, `WT04`, `WT05`, `WT09`) | Đã hoàn thành | **TV2** |
| 16 | | **5.2 Báo cáo tồn kho và cận date** | ✅ DONE | `InventoryReportService` (`BC01`), `ReportsController`, Tab 1 `InventoryReportsPage`, xuất Excel/PDF (`WT05`) | Đã hoàn thành | **TV1** |
| 17 | | **5.3 Báo cáo nhập hàng và công nợ** | ✅ DONE | `InventoryReportService` (`BC02` + `TotalPaidInPeriod`), `ReportsController`, `InventoryReportsPage` (Tab 2 + xuất Excel/PDF cột Đã thanh toán kỳ), `IT08`, `IT12` | Đã hoàn thành | **TV1** |
| 18 | | **5.4 Dự báo nhập hàng, xả kho** | ✅ DONE | `SmartReorderForecastService`, `NearExpiryClearanceStrategy` (`BR12`), `ReportsController`, `ForecastAndClearancePage` (Sidebar **"Dự báo nhập hàng, xả kho"** phân quyền `Admin` & `WarehouseManager`, gồm 2 tab Dự báo `DaysOfSupply` & Xả kho cận date xuất Excel/PDF qua `ReportExporterFactory`, `IT14`, `WT08`, `WT09`) | Đã hoàn thành | **TV2** |

---

## 2. THIẾT KẾ MỞ RỘNG KIẾN TRÚC & HỢP ĐỒNG TV1 ↔ TV2

### 2.1. Tổng quan CSDL 3NF & Giao diện sau khi hoàn thiện đủ `BFD.pdf`
| Chỉ số kiến trúc | Mốc nền ban đầu | Hiện trạng `main` (18/18 CN `BFD.pdf` + Web API/React) | Ngưỡng chuẩn Rubric mức A |
| :--- | :---: | :---: | :--- |
| **Bảng CSDL 3NF** | `14` (`1` Shared + `8` TV1 + `5` TV2) | **`18`** (`1` Shared + `9` TV1 + `8` TV2) | ≥ 11 bảng |
| **Bảng `n-n` & FK nối TV2→TV1** | `4` `n-n`, `3` FK nối PH | **`5`** `n-n`, **`5`** FK nối PH | ≥ 3 `n-n`, ≥ 2 FK nối |
| **Tỷ lệ bảng danh mục đơn** | `4 / 14 = 28.6%` | **`5 / 18 = 27.8%`** | ≤ 40% (Khóa 2) |
| **Màn hình giao diện (React Web)** | `13` (`2` Shell/Login + `11` NV) | **`17`** (`2` Login/Shell + `15` NV, kèm `15` WebApi Controllers) | ≥ 9 màn hình NV (≥ 4 M-D) |
| **Màn hình Master-Detail** | `4` (`2` TV1 + `2` TV2) | **`5`** (`2` TV1 + `3` TV2) | ≥ 4 màn hình M-D |
| **Tỷ lệ màn hình danh mục đơn** | `3 / 11 = 27.3%` | **`4 / 15 = 26.7%`** | ≤ 40% (Khóa 2) |
| **Lớp Domain / GoF / LSP** | `17` Domain, `4` GoF, `2` cây LSP | **`21`** Domain, `4` GoF, `2` cây LSP | ≥ 13 Entity, ≥ 3 GoF, 0 Anemic |
| **Kiểm thử tự động** | `45` (`35` Unit + `10` Int) | **`73`** (`49` Unit + `15` Int + `9` WebApi E2E — **100% PASS**) | ≥ 26 (`≥ 18` Unit + `≥ 8` Int) |

### 2.2. Thiết kế 4 Bảng CSDL 3NF & 3 Quy tắc Nghiệp vụ Mới (`BR13–BR15`)

1. **`dbo.SupplierDebtPayment` (TV1 — Mục `3.4`, `BR13`)**:
   - Cột chính: `SupplierDebtPaymentId PK`, `PaymentCode UQ`, `SupplierId FK → dbo.Supplier`, `CreatedByUserId FK → dbo.[User]`, `PaymentDate`, `PaymentAmount DECIMAL(18,2) CHECK (> 0)`, `PaymentMethod TINYINT (1..3)`, `ReferenceNumber`, `Status TINYINT (1=Draft, 2=Completed, 3=Cancelled)`, `Notes`.
   - Quy tắc **`BR13`**: Số tiền thanh toán phải `> 0` và `<= Supplier.CurrentDebt`; khi hoàn tất trong `IUnitOfWork` gọi `Supplier.DecreaseDebt(amount)`; chỉ `Admin` được hủy phiếu thanh toán công nợ trong 24h để cộng hoàn công nợ lại (`IncreaseDebt`).
   - Entity `SupplierDebtPayment : BaseDocument` → chạy đa hình qua `DocumentAuditEngine` (Cross-Module LSP).

2. **`dbo.Promotion` (TV2 — Mục `2.4`, `BR14`)**:
   - Cột chính: `PromotionId PK`, `PromotionCode UQ`, `ProgramName`, `DiscountType TINYINT (1=Percentage, 2=FixedAmount)`, `DiscountValue DECIMAL(18,2) CHECK (> 0)`, `MaxDiscountAmount DECIMAL(18,2) NULL`, `MinOrderAmount DECIMAL(18,2) DEFAULT 0`, `StartDate DATE`, `EndDate DATE`, `IsActive BIT`, `Description`.
   - Quy tắc **`BR14`**: `EndDate >= StartDate`; nếu `DiscountType == Percentage` thì `0 < DiscountValue <= 100`; chỉ áp dụng khi `IsActive == true`, `StartDate <= saleDate.Date <= EndDate` và `Subtotal >= MinOrderAmount`; tính giảm theo `decimal` (`MidpointRounding.AwayFromZero`), chặn trần `MaxDiscountAmount` và không vượt `Subtotal`.
   - Tích hợp qua `CatalogPromotionDiscountStrategy : IDiscountStrategy` trong `Pharmacy.Sales` (giữ nguyên 4 Strategy OCP hiện tại và điểm Live OCP `HolidayDiscountStrategy`).

3. **`dbo.ReturnReceipt` & `dbo.ReturnReceiptItem` (TV2 — Mục `4.3`, `BR15`, Bảng `n-n` #5)**:
   - `dbo.ReturnReceipt`: `ReturnReceiptId PK`, `ReturnDocumentCode UQ`, `OriginalInvoiceId FK → dbo.Invoice`, `CustomerId FK → dbo.Customer NULL`, `CreatedByUserId FK → dbo.[User]`, `DocumentDate`, `TransactionType TINYINT (1=Return, 2=Exchange)`, `Reason`, `TotalRefundAmount DECIMAL(18,2) CHECK (>= 0)`, `Status TINYINT (1=Draft, 2=Completed, 3=Cancelled)`.
   - `dbo.ReturnReceiptItem`: `ReturnReceiptItemId PK`, `ReturnReceiptId FK → dbo.ReturnReceipt`, `DrugId FK → dbo.Drug` (**FK nối #4 TV2→TV1**), `DrugBatchId FK → dbo.DrugBatch` (**FK nối #5 TV2→TV1**), `ReturnedQuantity INT CHECK (> 0)`, `HistoricalRefundUnitPrice DECIMAL(18,2)`, `RestockToInventory BIT`.
   - Quy tắc **`BR15`**: Chỉ lập đổi trả cho hóa đơn gốc đang `Completed` trong vòng **≤ 7 ngày** kể từ `Invoice.DocumentDate`; tổng `ReturnedQuantity` trên các phiếu đổi trả hoàn tất của từng dòng `(DrugId, DrugBatchId)` không được vượt `InvoiceItem.Quantity`; nếu `RestockToInventory == true` thì `ReturnExchangeService` gọi **`IInventoryService.RestoreBatchStock`** trong cùng `IUnitOfWork` (0 phụ thuộc trực tiếp `Pharmacy.Inventory`) và trừ điểm tích lũy tương ứng trên `Customer`. Khi `Admin` hủy phiếu đổi trả `Completed` trong vòng 24h có `RestockToInventory == true`, hệ thống gọi **`IInventoryService.DeductSpecificBatchStock`** trong cùng `IUnitOfWork` để trừ ngược đúng từng `DrugBatchId` (chặn bằng `InsufficientStockException` / `InvalidStateTransitionException` nếu lô không còn đủ tồn hoặc đã `Disposed`) và cộng hoàn lại điểm khách hàng.
   - Entity `ReturnReceipt : BaseDocument` → chạy đa hình qua `DocumentAuditEngine` (Cross-Module LSP).

### 2.3. Hợp đồng giao tiếp & chống Coupling chéo
- **0 Circular Dependency**: `Pharmacy.Sales` **chỉ** tham chiếu `Pharmacy.Shared`; `ReturnExchangeService` gọi `IInventoryService.RestoreBatchStock` & `IInventoryQueryService` qua Constructor Injection.
- **0 `SqlClient` / `AspNetCore` trong lõi**: Mọi `Sql*Repo` nằm trong `Pharmacy.Infrastructure/Repositories/Inventory/` (TV1) và `.../Sales/` (TV2); toàn bộ HTTP Controller/Middleware/DI nằm gọn trong `Pharmacy.WebApi`.

---

## 3. KẾ HOẠCH PHÂN CÔNG NHIỆM VỤ DỌC 50/50 (TV1 – TV2)

> **Cân bằng phạm vi theo `BFD.pdf`**:
> - **TV1 — Lâm Quý Đô (`202418868`) phụ trách 9/18 chức năng**: `2.1`, `2.2`, `3.1`, `3.2`, `3.3`, `3.4`, `5.2`, `5.3` + `MainShellLayout` / `DashboardPage` & Logout.
> - **TV2 — Hoàng Vũ Tùng (`202419012`) phụ trách 9/18 chức năng**: `1.1`, `1.2`, `1.3`, `2.3`, `2.4`, `4.1`, `4.2`, `4.3`, `5.1`, `5.4`.
> - **Kỷ luật Git (Khóa 3)**: Chia nhánh dọc `feat/tv1-*` và `feat/tv2-*`, đạt **61 non-merge commits** (**TV1: `26` commits = `42.6%`**, **TV2: `35` commits = `57.4%`**, `15+` PRs — nằm gọn trong ngưỡng cân bằng `40%–60%`).

### 3.1. Nhiệm vụ Thành viên 1 (TV1 — Phân hệ Kho, Lô, Công nợ NCC & Báo cáo Kho — **ĐÃ HOÀN THÀNH**)

| Gói việc | Mục BFD | Nhánh Git | Hạng mục triển khai chi tiết | Trạng thái |
| :--- | :---: | :--- | :--- | :---: |
| **TV1-1: Thanh toán công nợ NCC** | `3.4` | `feat/tv1-debt-payment` | `dbo.SupplierDebtPayment` + Seed Data; `SupplierDebtPayment : BaseDocument` (`BR13`), `ISupplierDebtPaymentRepository`, `SqlSupplierDebtPaymentRepository`, `SupplierDebtPaymentService` (ACID + RBAC), `DebtPaymentsController`, `SupplierDebtPaymentPage` | **DONE** |
| **TV1-2: Quản lý lô thuốc chuyên biệt** | `3.2` | `feat/tv1-batch-management` | `BatchManagementRow`, `IDrugBatchRepository`/`SqlDrugBatchRepository` (`GetBatchManagementRows`, `GetActiveExpiredBatches`), `InventoryBatchService` (`SearchBatches`, `MarkExpiredBatches`), `BatchesController`, `DrugBatchManagementPage` | **DONE** |
| **TV1-3: Đồng bộ `BC02` & Web UI/Shell** | `5.3`, `1.3` | `feat/tv1-batch-management`, `feat/ui-stitch-clinical-clarity` | Nâng cấp `BC02` thêm `TotalPaidInPeriod` + Export Excel/PDF; chuyển đổi tầng giao diện sang `Pharmacy.WebApi` (`15` Controllers + SSE) & React 19 Clinical Clarity (`MainShellLayout` + `17` màn hình), giữ nguyên 0 dòng sửa lõi Domain/Service | **DONE** |
| **TV1-4: Kiểm thử & Tài liệu TV1** | `5.1–5.3` | `feat/tv1-tests`, `feat/tv1-bfd-complete` | `UT01–UT10`, `UT25–UT28`, `UT36` (PASS), `IT01/03/05/08/09/11/12` (PASS), `WT01–WT05` (WebApi Tests PASS), Mutation Check TV1 (`3/3` diệt) | **DONE** *(Còn vẽ bổ sung phần Kho trong `diagram.drawio`)* |

### 3.2. Nhiệm vụ Thành viên 2 (TV2 — Quản trị, Khuyến mãi, POS, Đổi trả & Báo cáo/Dự báo — **ĐÃ HOÀN THÀNH**)

| Gói việc | Mục BFD | Nhánh Git | Hạng mục triển khai chi tiết | Trạng thái |
| :--- | :---: | :--- | :--- | :---: |
| **TV2-1: Quản lý danh mục khuyến mãi** | `2.4`, `4.2` | `feat/tv2-promotions`, `feat/tv2-bfd-complete` | `dbo.Promotion` + 4 dòng Seed Data; `Promotion : BaseEntity` (`BR14`), `IPromotionRepository`, `SqlPromotionRepository`, `PromotionService` (`Admin` CRUD, `Pharmacist`/`WarehouseManager` xem), `CatalogPromotionDiscountStrategy`, `PromotionsController`, `PromotionCatalogPage` & tích hợp POS `PosCheckoutPage` (`UT29–UT30`) | **DONE** |
| **TV2-2: Quản lý đổi trả thuốc (Liên PH)** | `4.3` | `feat/tv2-promotions`, `feat/tv2-bfd-complete` | `dbo.ReturnReceipt` & `dbo.ReturnReceiptItem` (`n-n` #5, FK #4–#5 → `Drug`, `DrugBatch`) + Seed Data; `ReturnReceipt : BaseDocument`, `ReturnReceiptItem` (`BR15`), `IReturnReceiptRepository`, `SqlReturnReceiptRepository`, `ReturnExchangeService` (ACID gọi `IInventoryService.RestoreBatchStock` & `DeductSpecificBatchStock` khi hủy + cộng/trừ điểm KH), `ReturnsController`, `ReturnExchangePage` (M-D #5, `UT31–UT33`) | **DONE** |
| **TV2-3: Báo cáo Tổng hợp, Dự báo & Đối soát React DTO** | `1.1–1.3`, `5.1`, `5.4` | `feat/tv2-bfd-complete`, `main` | Đồng bộ `SqlConsolidatedReportRepository`, `ConsolidatedReportService` & `RevenueProfitReportPage` (`BC03`/`BC05`) trừ tiền hoàn đổi trả & giá vốn hoàn kho (`RestockToInventory = 1`); xuất Excel/PDF (`ReportExporterFactory`) trên `ForecastAndClearancePage`; chuẩn hóa 1-1 toàn bộ TypeScript DTO & API contract trên 8 trang Sales React (`PosCheckoutPage`, `ForecastAndClearancePage`, `PrescriptionPage`, `RevenueProfitReportPage`, `ReturnExchangePage`, `AlertStreamContext`) | **DONE** |
| **TV2-4: Kiểm thử, Mutation Check & Đồng bộ 0% Drift** | `5.1–5.3` | `feat/tv2-tests-docs`, `main` | `UT11–UT24`, `UT29–UT35` (PASS), `IT02/04/06/07/10/13/14/15` (PASS), bổ sung `SalesWebApiEndpointsTests.cs` (`WT06–WT09` PASS), thực nghiệm Mutation Check TV2 (`4/4` diệt) tại `Mutation_Check_Log.md`, đồng bộ 0% drift toàn bộ tài liệu về **73/73 PASS** | **DONE** |

---

## 4. KIỂM SOÁT 5 KHÓA CHẶN & LỘ TRÌNH THỰC HIỆN

1. **Khóa 1 (Chống Anemic Model & Class Bloat)**: Mọi lớp Domain (`21/21`, gồm `SupplierDebtPayment`, `Promotion`, `ReturnReceipt`, `ReturnReceiptItem`) dùng `private set`, `IReadOnlyList<T>`, validate ngay tại Constructor/Method và thực thi `BR01–BR15` trong Domain/Service.
2. **Khóa 2 (Chống Copy-paste CRUD đơn)**: Tỷ lệ bảng danh mục đơn đạt **27.8%** (`5/18`) và màn hình danh mục đơn đạt **26.7%** (`4/15`), có đủ **5 màn hình Master-Detail** (`ImportReceiptPage`, `StockDisposalPage`, `PrescriptionPage`, `PosCheckoutPage`, `ReturnExchangePage`) và quy tắc liên phân hệ `BR15`.
3. **Khóa 3 (Chống Gánh team & Rửa commit)**: Hai thành viên tách PR theo bảng trên, đạt tỷ lệ cân bằng **42.6% / 57.4%** (`TV1: 26`, `TV2: 35` / `61` non-merge commits, `15+` PRs theo `git shortlog -sn --no-merges HEAD`).
4. **Khóa 4 (Chống Unit Test hình thức)**: **73/73 PASS** (`49` Unit `UT01–UT36` + `15` Integration `IT01–IT15` + `9` WebApi E2E `WT01–WT09`) theo chuẩn AAA, dùng `decimal` cho tiền tệ, có giá trị đối chứng tính tay, Mock chéo và diệt **7/7** đột biến thật (`3/3` TV1 + `4/4` TV2).
5. **Khóa 5 (Chống Dead Code / Fake Pattern)**: Toàn bộ 4 GoF Patterns và `DocumentAuditEngine` (LSP) đều được lắp ráp tại [`PharmacyComposition.cs`](../../src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs) và đi qua Call Stack thực tế của `Pharmacy.WebApi` + `MainShellLayout`; cả hai thành viên giữ nguyên điểm diễn tập Live OCP tắt AI ≤ 3 phút (`CsvReportExporter` cho TV1, `HolidayDiscountStrategy` cho TV2).
