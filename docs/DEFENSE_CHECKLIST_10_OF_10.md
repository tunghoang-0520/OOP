# DEFENSE CHEAT-SHEET 10/10 — PharmCare Pro (MI4090)

> **Tài liệu đối chiếu trực tiếp khi bảo vệ:** Mọi số trang (`Tr.xx`) dưới đây được trích xuất trực tiếp từ `docs/baocao/main.aux` (khớp 100% với `docs/baocao/main.pdf`).  
> **Trạng thái kiểm thử mới nhất (Verified 100% PASS):** `Pharmacy.UnitTests` **135/135 PASS** (Headless, 0 DB) + `Pharmacy.IntegrationTests` **15/15 PASS** (SQL Server thật) + `Pharmacy.WebApi.Tests` **17/17 PASS** (`WebApplicationFactory<Program>`) = **167/167 PASS (0 failed, 0 skipped)**.

---

## 1. Tự kê khai khối lượng (Copy–Paste vào Trang 1 `Checklist_BTL_HTTTQL_v2026.pdf`)

```text
PharmCare Pro (Nhà thuốc GPP) | 5 nhánh BFD cấp 1 (≥18 nhánh cấp 2, 3 cấp), 14 UC (UC01–UC14), 15 BR (BR01–BR15) | 35 bảng DDL (31 hoạt động, 63 FKs [59 trong 01_CreateSchema_3NF.sql], 96 CHECK, 55 chỉ mục, 7 bảng n-n) | 31 lớp Domain (0 Anemic), 5 GoF + 2 Live OCP, 21 Controllers (gồm ExcelReportTemplateController), 20 SQL Repos, IExcelReportTemplateProvider, 23 trang React (≥5 Master-Detail), 5 báo cáo BC01–BC05 (.xlsx theo khung mẫu Admin tùy biến / .pdf) | Seed đa kỳ: 102 thuốc, 104 lô, 8 hóa đơn, 2 đổi trả, 2 xuất hủy, 3 TT công nợ NCC | 167/167 xUnit PASS (135 Unit + 15 Integration + 17 WebApi, 0 failed/skipped) | 86 non-merge commits (44 TV1 / 42 TV2 — 51,2% / 48,8%) | Clean-Room ≤ 3 phút (ResetDatabase.ps1 UTF-8 BOM + appsettings.example.json).
```

---

## 2. Bảng Cột H — 20 Tiêu chí Checklist (`1.1`–`5.3`) — Copy–Paste vào Excel

> Quy ước định dạng từng ô Cột H: `[TV1]/[TV2] Tr.xx | Tệp/Lớp | Chỉ số`

| Mã | Tiêu chí | Nội dung Cột H (Ready-to-paste vào Excel) |
| :--- | :--- | :--- |
| **1.1** | Quy mô BFD, UC, Form & RBAC | `[TV1+TV2] Tr.9-11 | BFD, UC01-UC14, MainShellLayout.tsx, RoleGuard.cs | 5 nhánh BFD cấp 1 (≥18 nhánh cấp 2), 14 UC, 23 trang React (10/35 ≈ 28,6% ≤ 40% danh mục), 3 vai trò RBAC` |
| **1.2** | Master-Detail, Lọc & ≥ 5 Báo cáo | `[TV1+TV2] Tr.37, 65-66 | Import/Disposal/POS/Return/Drug, ExcelReportTemplateController, IExcelReportTemplateProvider, BC01-BC05 | ≥5 màn Master-Detail, 5 báo cáo .xlsx (ClosedXML theo khung mẫu) & .pdf (QuestPDF arial.ttf)` |
| **1.3** | Seed Data ≥ 120 bản ghi liên thông | `[TV1+TV2] Tr.54-55 | 02_SeedData_120Plus.sql, 14_SeedBoundaryTestData.sql | 102 thuốc, 104 lô, 8 hóa đơn, 2 đổi trả, 2 xuất hủy, 3 TT công nợ NCC (3 kỳ)` |
| **1.4** | Đóng gói Clean-Room & Git nhóm | `[TV1+TV2] Tr.iv, 54-55 | README.md, ResetDatabase.ps1 (UTF-8 BOM), appsettings.example.json | Cài ≤3 phút, 86 non-merge commits (44 TV1 / 42 TV2 — 51,2% / 48,8%)` |
| **2.1** | UI/UX 1 Shell & Validation 2 lớp | `[TV1+TV2] Tr.37-38 | MainShellLayout.tsx, DomainExceptionMiddleware.cs | 1 Shell đồng nhất 23 trang (#,##0; dd/MM/yyyy), Validation Form + Server` |
| **2.2** | Ổn định, Bảo mật & ACID xuyên PH | `[TV1+TV2] Tr.44-45 | PharmacyDomainException, Pbkdf2PasswordHasher, SqlUnitOfWork | 0 catch {}, PBKDF2-SHA256, 100% SqlParameter, Rollback ACID thật` |
| **2.3** | Hiệu năng JOIN & Config thống nhất | `[TV1+TV2] Tr.36, 44-45 | AppConfigLoader.cs, appsettings.json, ResetDatabase.ps1 | 55 chỉ mục tối ưu JOIN không N+1, 1 file cấu hình, 1-click reset DB` |
| **2.4** | Clean Code & Đồng nhất 2 thành viên | `[TV1+TV2] Tr.41-43 | PharmacyManagement.sln (8 .csproj) | Naming Convention thống nhất, 0 dead code, PR review chéo TV1↔TV2` |
| **3.1** | Khảo sát 4W1H, Biểu mẫu, BFD & UC | `[TV1+TV2] Tr.3-9 | BM01-BM04, BFD, UC01-UC14 | 4W+1H, 4 biểu mẫu gốc, ≥6 nhánh BFD cấp 2 & 14 UC ánh xạ 100% Form/Service` |
| **3.2** | ERD thống nhất (≥ 3 n–n) & Domain chung | `[TV1+TV2] Tr.17-19 | erd_3nf.png, Pharmacy.Shared, Domain | 7 bảng liên kết n–n lưu giá lịch sử, 31 lớp Domain dùng chung không trùng lặp` |
| **3.3** | Quy tắc nghiệp vụ (≥ 8) & RBAC (≥ 3) | `[TV1+TV2] Tr.20-21 | BR01-BR15, RoleGuard.cs | 15 quy tắc nghiệp vụ trong Domain/Service + RoleGuard chặn 3 vai trò tại BLL` |
| **4.1** | UML Tổng (≥ 20), 6 Quan hệ & CSDL 3NF | `[TV1+TV2] Tr.26-28, 36-37 | Domain_Core.pdf, Domain_Sale.pdf, 01_CreateSchema_3NF.sql | 31 lớp Domain, đủ 6 quan hệ UML, 35 bảng DDL (31 hoạt động, 63 FKs [59 trong 01_CreateSchema_3NF.sql], 96 CHECK, 55 chỉ mục)` |
| **4.2** | Sơ đồ hành vi động & Debug xuyên PH | `[TV1+TV2] Tr.29-31 | 4 sơ đồ (sequence_pos_acid.png + 3 State trong state_diagrams.png) | Call Stack TV2→TV1 (SalesController→CheckoutFacade→InventoryService→FefoAllocator→SqlUnitOfWork)` |
| **4.3** | Kiến trúc 3 tầng, Chia module & Đánh đổi | `[TV1+TV2] Tr.22-25 | Infrastructure.pdf, tab:dependency_audit | 3-Layer Modular Monolith, 0 Circular Dependency, 0 SQL/UI trong lõi, phản biện Why not Y` |
| **4.4** | Bất biến Domain chung & Cross-Module LSP | `[TV1+TV2] Tr.31-32, 47-48 | DrugBatch.cs, BaseDocument.cs, DocumentAuditEngine.cs | private set, IReadOnlyList, DocumentAuditEngine đa hình 6 chứng từ TV1/TV2 (0 cast)` |
| **4.5** | SOLID cấu trúc & Hợp đồng TV1↔TV2 | `[TV1+TV2] Tr.31-33 | IInventoryService, IInventoryQueryService, PharmacyComposition.cs | Tách ISP đọc/ghi liên phân hệ, DI Composition Root duy nhất` |
| **4.6** | ≥ 3 Mẫu GoF (cầu nối) & Live OCP | `[TV1+TV2] Tr.33-35, 49-53 | Facade, Strategy, Observer, Factory, Builder, PharmacyComposition.cs | 5 GoF vận hành thực + 2 điểm Live OCP 1 dòng (0 sửa code cũ) + Trade-offs` |
| **5.1** | Ma trận Test & ≥ 18 Unit Tests (Mock chéo) | `[TV1+TV2] Tr.57-62 | Pharmacy.UnitTests (Moq) | 135/135 UnitTests PASS (Headless 0 DB, Mock cô lập TV1↔TV2)` |
| **5.2** | Integration Test (≥ 8), Rollback & RBAC | `[TV1+TV2] Tr.60-62 | Pharmacy.IntegrationTests, Pharmacy.WebApi.Tests | 15/15 Integration + 17/17 WebApi PASS (SQL thật, ACID Rollback, RBAC 403, BC01-05)` |
| **5.3** | Live Fault-Injection, Debug & Hỏi chéo | `[TV1+TV2] Tr.63-64 | FefoAllocator.cs, ProcurementService.cs, StockDisposalService.cs | Tiêm & tiêu diệt 3/3 đột biến + Debug Call Stack trực tiếp` |

---

## 3. Diễn tập Live OCP 2 phút (AI OFF — 0 dòng sửa lớp cũ)

Mục tiêu: Chứng minh **Open/Closed Principle (OCP)** thật sự sống khi giảng viên yêu cầu thêm định dạng xuất mới hoặc chính sách giảm giá mới **không chạm vào bất kỳ lớp nghiệp vụ/controller nào đã có**.

### Kịch bản A — TV1: Thêm định dạng xuất `CSV` (`CsvReportExporter`)
1. **Tạo lớp mới** (ví dụ `src/Pharmacy.Infrastructure/Exporters/CsvReportExporter.cs`) cài đặt `IReportExporter` (`Pharmacy.Shared.Contracts`):
   ```csharp
   using Pharmacy.Shared.Contracts;
   using Pharmacy.Shared.Contracts.Dtos;

   namespace Pharmacy.Infrastructure.Exporters;

   public sealed class CsvReportExporter : IReportExporter
   {
       public string FormatCode => "csv";
       public string DisplayName => "CSV (UTF-8)";
       public string FileExtension => ".csv";

       public void Export(ReportExportRequest request, string outputFilePath)
       {
           // Ghi header + rows UTF-8 BOM ra outputFilePath
           File.WriteAllLines(outputFilePath, ["ReportCode,Title", $"{request.ReportCode},{request.Title}"], System.Text.Encoding.UTF8);
       }
   }
   ```
2. **Đăng ký đúng 1 dòng** trong `src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs` (dòng ~62–66):
   ```csharp
   services.AddSingleton(_ => new ReportExporterFactory(
   [
       new ExcelReportExporter(),
       new PdfReportExporter(),
       new CsvReportExporter() // <-- THÊM ĐÚNG 1 DÒNG NÀY
   ]));
   ```
3. **Kiểm chứng tức thì:** Gọi `GET /api/reports/export-formats` → tự động trả thêm `"csv"` mà `ReportController` và `ReportExporterFactory` **0 dòng sửa**.

### Kịch bản B — TV2: Thêm chiến lược giảm giá ngày lễ (`HolidayDiscountStrategy`)
1. **Tạo lớp mới** (ví dụ `src/Pharmacy.Sales/Patterns/HolidayDiscountStrategy.cs`) cài đặt `IDiscountStrategy`:
   ```csharp
   using Pharmacy.Sales.Domain;

   namespace Pharmacy.Sales.Patterns;

   public sealed class HolidayDiscountStrategy : IDiscountStrategy
   {
       public string Code => "HOLIDAY_10";
       public string DisplayName => "Ưu đãi Ngày lễ (10%)";

       public decimal CalculateDiscount(Invoice invoice, Customer? customer)
           => Math.Round(invoice.SubTotal * 0.10m, 0, MidpointRounding.AwayFromZero);
   }
   ```
2. **Đăng ký đúng 1 dòng** trong `src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs` (dòng ~108–114):
   ```csharp
   services.AddScoped(sp => new DiscountStrategyResolver(
   [
       new NoDiscountStrategy(),
       new MemberTierDiscountStrategy(),
       new BulkOrderDiscountStrategy(sp.GetRequiredService<ISystemConfigProvider>()),
       new NearExpiryClearanceStrategy(),
       new HolidayDiscountStrategy() // <-- THÊM ĐÚNG 1 DÒNG NÀY
   ], sp.GetRequiredService<IPromotionRepository>()));
   ```
3. **Kiểm chứng tức thì:** Gọi `GET /api/sales/discount-strategies` → tự động xuất hiện `"HOLIDAY_10"` trên API & POS mà `SalesController`, `PharmacyCheckoutFacade`, `DiscountStrategyResolver` **0 dòng sửa**.

---

## 4. Hướng dẫn Live Fault-Injection (30 giây) & Debugger Call Stack

### A. 3 Đột biến (Mutants) — Tiêm nhanh & chạy `dotnet test`
1. **M1 — `src/Pharmacy.Inventory/Services/FefoAllocator.cs` (dòng 56 / biên tồn kho):**
   - Đổi điều kiện `if (totalAvailable < requestedQuantity)` thành `if (totalAvailable <= requestedQuantity)` (hoặc đổi `>=` thành `>` tại điều kiện khóa cận hạn dòng 58).
   - Chạy `dotnet test tests/Pharmacy.UnitTests` → `FefoAllocatorTests` **FAIL ngay lập tức** (ca lấy vừa khít toàn bộ tồn của 1 lô bị từ chối). Hoàn tác ngay sau khi demo.
2. **M2 — `src/Pharmacy.Inventory/Services/ProcurementService.cs` (dòng 166 / 230):**
   - Comment dòng `_uow.Rollback();` trong khối `catch`.
   - Chạy `dotnet test tests/Pharmacy.IntegrationTests` → ca kiểm thử ACID Rollback **FAIL** (dữ liệu ghi dở dang không được khôi phục). Hoàn tác ngay.
3. **M3 — `src/Pharmacy.Inventory/Services/StockDisposalService.cs` (dòng 49 / 61 / 122):**
   - Comment dòng `RoleGuard.RequireRoles(_userContext, ...);` trong `ApproveDisposal` (dòng 122) hoặc `CreateDraft` (dòng 61).
   - Chạy `dotnet test tests/Pharmacy.IntegrationTests` (hoặc `Pharmacy.WebApi.Tests`) → ca kiểm thử RBAC / HTTP `403` **FAIL** (tài khoản không đủ quyền không bị chặn). Hoàn tác ngay.

### B. Đặt Breakpoint & Đọc Call Stack liên tầng (`TV2 -> TV1 -> Infrastructure`)
Đặt Breakpoint tại 5 điểm sau, thực hiện thao tác **Thanh toán POS (`POST /api/sales/invoices`)** và mở cửa sổ **Call Stack**:
1. `SalesController.CompleteSale` (`src/Pharmacy.WebApi/Controllers/Sales/SalesController.cs:338`) — Web API nhận `CompleteSaleRequest`, ủy quyền sang Facade.
2. `PharmacyCheckoutFacade.CompleteSale` (`src/Pharmacy.Sales/Patterns/PharmacyCheckoutFacade.cs:65`) — Mở giao dịch qua `IUnitOfWork.BeginTransaction()`, kiểm tra Rx, tính chiết khấu `IDiscountStrategy`.
3. `InventoryService.AllocateAndDeductFefo` (`src/Pharmacy.Inventory/Services/InventoryService.cs:51`) — Ranh giới giao tiếp `TV2 -> TV1` qua interface `IInventoryService` (ISP).
4. `FefoAllocator.Allocate` (`src/Pharmacy.Inventory/Services/FefoAllocator.cs:13`) — Sắp xếp lô theo `ExpiryDate`, gọi `DrugBatch.DeductStock(...)` bảo vệ bất biến Domain.
5. `SqlUnitOfWork.Commit` (`src/Pharmacy.Infrastructure/Data/SqlUnitOfWork.cs:89`) — Xác nhận toàn bộ `SqlTransaction` xuống SQL Server (hoặc `Rollback()` ở dòng 113 nếu bất kỳ bước nào ném ngoại lệ).

---

## 5. Cheat-sheet Hỏi đáp Phản biện ($\Delta$ & $W$) — Hỏi chéo TV1 ↔ TV2

| Chủ đề / Câu hỏi của Giảng viên | Hướng trả lời ngắn gọn, trúng trọng tâm (kèm bằng chứng) |
| :--- | :--- |
| **1. Nhiễu loạn $\Delta_1$ (Luồng TV1 ↔ TV2):** Nếu đổi quy tắc xuất kho từ **FEFO** sang **FIFO** (hoặc thêm khóa cận hạn $N$ ngày), phân hệ Bán hàng (TV2) có phải sửa code không? | **Không.** `PharmacyCheckoutFacade` (TV2) chỉ gọi qua hợp đồng `IInventoryService.AllocateAndDeductFefo(...)` (ISP). Toàn bộ thuật toán nằm trong `FefoAllocator.Allocate` (TV1, `stockOutStrategy: "FEFO"` / `"FIFO"`, `nearExpiryLockDays`), cấu hình động qua `ISystemConfigProvider`. TV2 hoàn toàn bất biến (`0` dòng sửa). |
| **2. Nhiễu loạn $\Delta_2$ (ERD $1\text{--}n \to n\text{--}n$):** Tại sao không nối thẳng `Invoice` với `Drug` ($1\text{--}n$)? Nếu 1 dòng thuốc trên hóa đơn lấy từ 2 lô khác nhau thì lưu thế nào? | Dùng bảng liên kết $n\text{--}n$ `InvoiceDetails` gắn với **`DrugBatchId`** (không chỉ `DrugId`) và **lưu giá lịch sử** (`UnitPrice`, `CostPrice`) tại thời điểm bán. Nếu 1 thuốc xuất từ 2 lô do FEFO tách lô, `FefoAllocator` trả về 2 `BatchAllocationResult` → lưu thành 2 dòng chi tiết gắn đúng 2 lô, đảm bảo báo cáo `BC05` (Xuất–Nhập–Tồn) và hoàn trả đúng lô khi đổi trả (`UC11`). |
| **3. Câu hỏi $W$ (Why not Y — Kiến trúc):** Tại sao chọn **Modular Monolith 3 tầng + ADO.NET thuần** thay vì Microservices hoặc Entity Framework Core? | **(1) Modular Monolith vs Microservices:** Giao dịch bán hàng POS cần **ACID tức thời** trên cùng `SqlTransaction` xuyên TV1–TV2; tách Microservices sẽ phải dùng Saga/2PC phức tạp không cần thiết ở quy mô nhà thuốc GPP. **(2) ADO.NET vs EF Core:** Kiểm soát 100% SQL tham số hóa (`SqlParameter`), tránh N+1 query trên các báo cáo tổng hợp `BC01--BC05`, minh bạch `SqlUnitOfWork` khi debug Rollback. |
| **4. Hỏi chéo TV1 ↔ TV2 (LSP & ISP):** TV2 làm sao kiểm toán chứng từ của TV1 (`ImportReceipt`, `DisposalReceipt`) mà không dùng `if/is/switch` ép kiểu? | Nhờ **`DocumentAuditEngine`** (`Tr.32, 48`): cả 6 loại chứng từ của TV1 và TV2 đều kế thừa `BaseDocument`. `DocumentAuditEngine` chỉ nhận `IEnumerable<BaseDocument>` và gọi đa hình phương thức ảo/trừu tượng (`ValidateForAudit()`, tổng hợp trạng thái) — **0 lần ép kiểu (`cast`/`is`)**, chứng minh **LSP** xuyên phân hệ. |
| **5. Hỏi chéo TV1 ↔ TV2 (Unit Test cô lập):** Làm sao TV2 chạy Unit Test `PharmacyCheckoutFacade` khi TV1 chưa xong hoặc không có SQL Server? | `Pharmacy.UnitTests` dùng **Moq** giả lập `IInventoryService`, `IUnitOfWork`, `IInvoiceRepository` (`Tr.57, 60`). Kết quả `135/135 PASS` chạy hoàn toàn **Headless (0 DB)**, chứng minh **DIP** (phụ thuộc vào abstraction, không phụ thuộc cài đặt cụ thể). |
| **6. Hỏi về Domain Anemic & State Guard:** Nếu ai đó cố tình set `QuantityOnHand = -5` hoặc duyệt lại phiếu đã hủy từ bên ngoài thì sao? | Không thể: các thuộc tính Domain dùng **`private set`** và trả về **`IReadOnlyList`**. Mọi thay đổi phải qua hành vi như `DrugBatch.DeductStock(...)` (`Tr.47`) hoặc State Guard trên `BaseDocument` (`Tr.31`), vi phạm sẽ ném `ValidationDomainException` / `BusinessRuleException` và được `DomainExceptionMiddleware` chuyển thành HTTP 4xx sạch sẽ. |
