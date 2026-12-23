# Tài liệu Ôn luyện Vấn đáp & Giải trình Lịch sử Git (Khóa 3 + Live Probes)

> [!IMPORTANT]
> **TÀI LIỆU NỘI BỘ — KHÔNG `git add` / KHÔNG ĐẨY LÊN GITHUB.**  
> Tệp này chỉ dùng cho TV1 (`Lam Quy Do` / `lamquydo` — `202418868`) và TV2 (`Tung` / `tunghoang-0520` — `202419012`) chuẩn bị vòng vấn đáp **10–15 phút** theo [huongdanchamdiem.md](huongdanchamdiem.md).

---

## PHẦN 1 — BẰNG CHỨNG GIẢI TRÌNH KHÓA 3 (TỶ LỆ COMMIT CÂN ĐỐI `48.7% / 51.3%`)

### 1.1. Thống kê Commit thực chất & Phân bố 6 tuần (`2026-11-21` → `2026-12-23`)

Kết quả từ `git shortlog -sn --no-merges HEAD`:
- **Tổng số commit:** **140** (`115` non-merge + `25` merge/PR).
- **Lam Quy Do (TV1 — Kho thuốc `Pharmacy.Inventory`):** **56 commits (`48.7%`)**
- **Tung (TV2 — Bán hàng `Pharmacy.Sales`):** **59 commits (`51.3%`)**

| Tuần | `Lam Quy Do` (TV1) | `Tung` (TV2) | Tổng tuần |
| :---: | :---: | :---: | :---: |
| `2026-W47` | 6 | 4 | 10 |
| `2026-W48` | 20 | 26 | 46 |
| `2026-W49` | 14 | 12 | 26 |
| `2026-W50` | 5 | 15 | 20 |
| `2026-W51` | 6 | 2 | 8 |
| `2026-W52` | 5 | 0 | 5 |
| **Tổng (non-merge)** | **56 (`48.7%`)** | **59 (`51.3%`)** | **115** |

### 1.2. Lịch sử Pull Request / Merge chéo (25 merge commits)

Cả `lamquydo` (TV1) và `tunghoang-0520` (TV2) đều tách nhánh dọc theo tính năng và review/merge chéo cho nhau:
- **Nhánh dọc TV1 (Kho):** PR `#3` (`feat/tv1-winforms`), `#6` (`feat/tv1-seed-uml`), `#7` (`feat/tv1-tests`), `#12` (`feat/tv1-tests`), `#13` (`feat/tv1-bfd-complete`), `#23` (`feat/inventory-ux-and-supplier-return-fixes`).
- **Nhánh dọc TV2 (Bán hàng):** PR `#1`, `#2` (`feat/tv2-schema-domain`), `#4` (`feat/tv2-sales-services`), `#5` (`feat/tv2-winforms-reports`), `#8`, `#9`, `#10` (`feat/tv2-tests-docs`), `#14` (`feat/tv2-bfd-complete`), `#18` (`fix/tv2-sales-ui-tests-docs`).
- **Đồng bộ & tích hợp chung:** PR `#11` (`develop`), `#15` (`feat/ui-stitch-clinical-clarity`), `#19` (`chore/sync-project-docs-tests`), `#21` (`feat/full-system-sync`), `#22` (`feat/catalog-ui-promotion-crud`).

### 1.3. Nguyên nhân kỹ thuật khiến `git blame` tại `HEAD` bị lệch

Cuối đợt (`20–21/12/2026`), TV1 (`Lam Quy Do`) thực hiện chuỗi commit hợp nhất/dọn dẹp/revert quy mô lớn để đưa repo về bản ổn định trước khi nộp:

| Commit | Ngày | Tác giả | Tác động (`--shortstat`) | Ảnh hưởng tới `git blame` |
| :---: | :---: | :--- | :--- | :--- |
| `4858948` | `2026-12-20` | Lam Quy Do | 191 files (`+2,874 / -12,016`) | Refactor cấu trúc DB/module hàng loạt |
| `5de1725` | `2026-12-21` | Lam Quy Do | **89 files (`+8,268 / -345`)** | **`git revert` tái tạo code gốc → Git ghi đè blame của hàng nghìn dòng TV2 sang TV1** |
| `bab083d` | `2026-12-21` | Lam Quy Do | 94 files (`+118 / -4,196`) | Xóa catalog chết, đánh số lại script DB `01`–`05` |
| `824f70d` | `2026-12-21` | Lam Quy Do | 69 files (`+768 / -5,555`) | Tinh gọn VietQR/WorkShift, tách nhóm báo cáo |

### 1.4. Số liệu đóng góp thực chất qua `git log --no-merges --numstat`

| Phạm vi mã nguồn | `Lam Quy Do` (TV1) | `Tung` (TV2) | Nhận xét |
| :--- | :---: | :---: | :--- |
| **Toàn bộ logic (`src/ + tests/ + Database/`)** | `+97,289` (`61.7%`) | `+60,360` (**`38.3%`**) | Trong khung hợp lý; TV1 thực hiện chuỗi refactor/revert & Frontend React ngày 20–21/12 |
| **`src/Pharmacy.Inventory/` (lõi TV1)** | `+4,594` (`53.9%`) | `+3,925` (`46.1%`) | Đóng góp cân đối, hỗ trợ chéo nhau |
| **`tests/` (Unit + Integration Tests)** | `+6,873` (`49.3%`) | **`+7,071` (`50.7%`)** | **Cân đối gần 50/50 giữa 2 thành viên** |
| **`Database/` (SQL Schema + Seed + Reset)** | `+2,811` (`48.1%`) | **`+3,039` (`51.9%`)** | **Cân đối gần 50/50 giữa 2 thành viên** |

**Bộ lệnh chạy trực tiếp trước giảng viên trong 15 giây:**
```powershell
git shortlog -sn --no-merges HEAD
git log --merges --oneline
git show --stat 5de1725
git log --author="Lam Quy Do" --no-merges --stat -- src/Pharmacy.Inventory tests/ Database/
git log --author="Tung" --no-merges --stat -- src/Pharmacy.Sales tests/ Database/
```

---

## PHẦN 2 — KỊCH BẢN THỰC HÀNH LIVE PROBES 1–1 (TV1 & TV2)

### 2.1. Live OCP tắt AI (2–3 phút, **0 dòng sửa lớp cũ**)

#### TV1 — Thêm `CsvReportExporter` (GoF Factory Method)
1. **Tạo tệp mới** `src/Pharmacy.Infrastructure/Exporters/CsvReportExporter.cs`:
   ```csharp
   using System.Text;
   using Pharmacy.Shared.Contracts;
   using Pharmacy.Shared.Contracts.Dtos;

   namespace Pharmacy.Infrastructure.Exporters;

   /// <summary>
   /// CSV report exporter with UTF-8 BOM for clean Vietnamese rendering in Excel.
   /// </summary>
   public sealed class CsvReportExporter : IReportExporter
   {
       public string FormatCode => "CSV";
       public string DisplayName => "CSV (.csv)";
       public string FileExtension => ".csv";

       public void Export(ReportExportRequest request, string outputFilePath)
       {
           ArgumentNullException.ThrowIfNull(request);

           var sb = new StringBuilder();
           sb.AppendLine(string.Join(",", request.Headers.Select(Escape)));
           foreach (IReadOnlyList<string> row in request.Rows)
           {
               sb.AppendLine(string.Join(",", row.Select(Escape)));
           }

           File.WriteAllText(outputFilePath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
       }

       private static string Escape(string? value)
       {
           string text = value ?? string.Empty;
           return text.Contains(',') || text.Contains('"') || text.Contains('\n')
               ? $"\"{text.Replace("\"", "\"\"")}\""
               : text;
       }
   }
   ```
2. **Đăng ký đúng 1 dòng** tại [`PharmacyComposition.cs`](../src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs) (trong mảng `new ReportExporterFactory([...])`, dòng 53–57):
   ```csharp
   new CsvReportExporter()
   ```
3. **Chứng minh OCP:** `0` dòng sửa trong `ReportExporterFactory.cs`, `InventoryReportService.cs`, `ConsolidatedReportService.cs`, `ReportsController.cs`.
4. **Kiểm chứng nhanh:** chạy `dotnet build` → gọi `factory.Create("CSV").Export(request, "demo.csv")`.

#### TV2 — Thêm `HolidayDiscountStrategy` (GoF Strategy — giảm 15% ngày lễ)
1. **Tạo tệp mới** `src/Pharmacy.Sales/Patterns/HolidayDiscountStrategy.cs`:
   ```csharp
   using Pharmacy.Sales.Domain;

   namespace Pharmacy.Sales.Patterns;

   /// <summary>
   /// Flat 15% holiday discount strategy using exact decimal rounding.
   /// </summary>
   public sealed class HolidayDiscountStrategy : IDiscountStrategy
   {
       public const string StrategyCode = "HOLIDAY_15";
       public const decimal DiscountRate = 0.15m;

       public string Code => StrategyCode;
       public string DisplayName => "Giảm giá ngày lễ (15%)";

       public decimal CalculateDiscount(Invoice invoice, Customer? customer)
       {
           ArgumentNullException.ThrowIfNull(invoice);
           if (invoice.Subtotal <= 0m)
           {
               return 0m;
           }

           decimal discount = Math.Round(invoice.Subtotal * DiscountRate, 0, MidpointRounding.AwayFromZero);
           return Math.Min(discount, invoice.Subtotal);
       }
   }
   ```
2. **Đăng ký đúng 1 dòng** tại [`PharmacyComposition.cs`](../src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs) (trong mảng `new DiscountStrategyResolver([...])`, dòng 94–99):
   ```csharp
   new HolidayDiscountStrategy()
   ```
3. **Chứng minh OCP:** `0` dòng sửa trong `DiscountStrategyResolver.cs`, `PharmacyCheckoutFacade.cs`, `Invoice.cs`.
4. **Kiểm chứng nhanh:** chạy `dotnet build` → gọi `resolver.Resolve("HOLIDAY_15")` và `invoice.ApplyDiscount(strategy, customer)`.

---

### 2.2. Debug Call Stack xuyên phân hệ (`SEQ-01` & `SEQ-02`)

#### `SEQ-01` — Bán thuốc POS & Trừ kho FEFO (`TV2 → TV1`)
Đặt Breakpoint theo đúng thứ tự Lifelines:

| # | Tệp & Số dòng | Hàm / Lệnh thực thi | Ý nghĩa kiểm chứng |
| :-: | :--- | :--- | :--- |
| 1 | `src/Pharmacy.WebApi/Controllers/Sales/SalesController.cs:156` | `_checkoutFacade.CompleteSale(request)` | Điểm vào API từ React POS |
| 2 | `src/Pharmacy.Sales/Patterns/PharmacyCheckoutFacade.cs:66` | `CheckoutDiscountApplier.ResolveAndValidatePromotion(...)` | Chọn GoF Strategy & kiểm tra hiệu lực CTKM |
| 3 | `src/Pharmacy.Sales/Patterns/PharmacyCheckoutFacade.cs:69` & `:120` | `ExecuteSaleTransaction(...)` → `_uow.BeginTransaction()` | Mở **1 ACID Transaction** duy nhất |
| 4 | `src/Pharmacy.Sales/Patterns/PharmacyCheckoutFacade.cs:227` | `_inventoryService.AllocateAndDeductFefo(...)` | **Biên TV2 → TV1 qua Interface DIP** |
| 5 | `src/Pharmacy.Inventory/Services/InventoryService.cs:91` | `_fefoAllocator.Allocate(...)` | Thuật toán phân bổ lô FEFO/FIFO |
| 6 | `src/Pharmacy.Inventory/Services/FefoAllocator.cs:79` | `batch.DeductStock(take, saleDate, effectiveNow)` | Trừ tồn trực tiếp trên Rich Entity `DrugBatch` |
| 7 | `src/Pharmacy.Inventory/Domain/DrugBatch.cs:148` | `if (QuantityOnHand < quantity)` | **Đặt Breakpoint sâu nhất để mở Call Stack** |
| 8 | `src/Pharmacy.Sales/Patterns/PharmacyCheckoutFacade.cs:136,141,144,157,75` | `ApplyInvoiceDiscount` → `EarnPoints` → `Complete` → `Commit` → `Publish` | Xác nhận Observer **chỉ phát sau `Commit()`** |

#### `SEQ-02` — Đổi / Trả hàng & Hoàn kho (`TV2 → TV1`)

| # | Tệp & Số dòng | Hàm / Lệnh thực thi | Ý nghĩa kiểm chứng |
| :-: | :--- | :--- | :--- |
| 1 | `src/Pharmacy.WebApi/Controllers/Sales/ReturnsController.cs:94` | `_returnService.CreateAndCompleteReturn(request)` | Điểm vào API đổi/trả |
| 2 | `src/Pharmacy.Sales/Services/ReturnExchangeService.cs:133` | `returnDoc.EnsureWithinReturnWindow(...)` | Guard biên 7 ngày (BR15) |
| 3 | `src/Pharmacy.Sales/Services/ReturnExchangeService.cs:303` | `returnDoc.AddLineItem(...)` | Gắn dòng chi tiết giá hoàn lịch sử |
| 4 | `src/Pharmacy.Sales/Services/ReturnExchangeService.cs:319` | `_uow.BeginTransaction()` | Mở giao dịch ACID |
| 5 | `src/Pharmacy.Sales/Services/ReturnExchangeService.cs:325` / `:328` | `RestoreBatchStock(...)` *(nguyên vẹn)* / `RecordDefectiveReturnForDisposal(...)` *(lỗi)* | **Biên TV2 → TV1** |
| 6 | `src/Pharmacy.Sales/Services/ReturnExchangeService.cs:345` & `:140` | `_uow.Commit()` → `_eventBus.Publish(ReturnExchangeCompletedEvent)` | Commit trước, phát sự kiện sau |

---

### 2.3. Live Fault-Injection (3 lỗi tiêm mẫu + Test bắt lỗi ngay)

| Lỗi tiêm | Tệp & Dòng sửa | Thay đổi đột biến | Tên các Test lập tức **FAIL đỏ** |
| :--- | :--- | :--- | :--- |
| **#1A — Sai biên tồn kho** | `DrugBatch.cs:148` hoặc `FefoAllocator.cs:56` | `<` → `<=` | `UT01_DeductStock_WhenQuantityEqualsStock_ShouldDepleteBatchToZero`; `UT05_Allocate_WhenSplittingAcrossTwoBatchesAtExactTotalBoundary_ShouldFollowFefoAndDepleteBoth` |
| **#1B — Sai biên hạn dùng** | `DrugBatch.cs:88` | `ExpiryDate.Date <= referenceDate.Date` → `<` | `UT02_DeductStock_WhenBatchExpiredOnOrBeforeSaleDate_ShouldThrowBusinessRuleExceptionAndMarkExpired("2026-12-01")` |
| **#2A — Tắt Rollback (Unit)** | `PharmacyCheckoutFacade.cs:162` | Comment `_uow.Rollback();` | `UT20_CompleteSale_WhenMockedInventoryThrowsInsufficientStock_NeverSavesInvoiceAndRollsBack` |
| **#2B — Tắt Rollback (SQL)** | `SqlUnitOfWork.cs:162` | Comment `_transaction.Rollback();` | `IT04_CompleteSale_WhenFaultInjectedAtLoyaltyStep_RollsBackTv1StockAndLeavesZeroOrphanRecords`; `IT05_ApproveImportWithFaultInSupplierDebtUpdate_ShouldRollbackTransactionCleanly`; `IT06_CancelInvoice_WhenFaultInjectedAtLoyaltyStep_RollsBackInvoiceStatusAndTv1RestoredStock`; `IT11`; `IT13`; `IT15` |
| **#3A — Bỏ RBAC 1 Service** | `ProcurementService.cs:150` | Comment `RoleGuard.RequireRoles(...)` | `IT09_DirectServiceCallsWithoutRequiredRole_ShouldThrowUnauthorizedAndLeaveDbUnchanged` |
| **#3B — Vô hiệu `RoleGuard`** | `RoleGuard.cs:61` | Comment `throw new UnauthorizedAccessDomainException(...)` | `IT09`, `IT10`, `IT11`, `IT13`, `UT26`, `UT27`, `UT30`, `UT32`, `UT36`, `UserManagement_ByNonAdmin_ThrowsUnauthorizedForAllAdminOperations`, `GetPrescriptionSalesReport_WarehouseManager_ThrowsUnauthorizedAccessDomainException`, `RoleGuard_DynamicFeatureScope_NeverEscalatesAdminOnlyGuard` |

> **Khôi phục sau demo lỗi:** `git checkout -- <đường-dẫn-tệp>` → chạy lại `dotnet test PharmacyManagement.sln --no-restore` xác nhận **215/215 PASS** xanh trở lại.

---

### 2.4. Ngân hàng câu hỏi Vấn đáp Chéo `TV1 ↔ TV2` & Phản biện Đánh đổi (`W`)

#### Hỏi chéo bắt buộc (`TV1` ↔ `TV2`)
- **Hỏi `TV1` về phần `TV2`:**
  1. `PharmacyCheckoutFacade` gọi những phương thức nào của `IInventoryService` và `IInventoryQueryService`? Vì sao không gọi thẳng `InventoryService`?
     - *Trả lời:* Gọi `AllocateAndDeductFefo`, `RestoreBatchStock` (và `GetDrugInfo`, `GetDrugUnitConversions` qua `IInventoryQueryService`). Tách Interface trong `Pharmacy.Shared` để `Pharmacy.Sales` có **0 ProjectReference** sang `Pharmacy.Inventory` (0 Circular Dependency, Unit Test mock chéo được).
  2. Kể đủ **5 cross-FK `TV2 → TV1`** và vì sao không dùng `ON DELETE CASCADE`?
     - *Trả lời:* `Promotion.TargetDrugId → Drug`, `InvoiceItem.DrugId → Drug`, `InvoiceItem.DrugBatchId → DrugBatch`, `ReturnReceiptItem.DrugId → Drug`, `ReturnReceiptItem.DrugBatchId → DrugBatch`. Dùng `ON DELETE NO ACTION` để bảo toàn lịch sử hóa đơn/giá vốn kiểm toán.
  3. Vì sao `InvoiceItem` lưu cả `HistoricalUnitPrice` và `HistoricalCostPrice` thay vì JOIN lấy `Drug.ListPrice`?
     - *Trả lời:* Chống sai lệch doanh thu, giá vốn COGS (BC05) và hoàn tiền đổi trả (BR15) khi giá niêm yết thay đổi sau ngày bán.
- **Hỏi `TV2` về phần `TV1`:**
  1. `FefoAllocator` chọn lô theo thứ tự nào? Lô cận hạn bị khóa xử lý ra sao?
     - *Trả lời:* Lọc lô `IsSellableAt(saleDate)`, loại lô vi phạm `nearExpiryLockDays` (nếu có), sắp xếp `ExpiryDate ASC, Id ASC` (hoặc `CreatedAt` nếu cấu hình `FIFO`), và chỉ `DeductStock` khi tổng tồn đủ (đảm bảo nguyên tử, thiếu 1 ĐVT không mutate lô nào).
  2. Vì sao `DocumentAuditEngine` (của TV1) tổng hợp được `Invoice` và `ReturnReceipt` (của TV2) mà không dùng `is`/`as`/cast?
     - *Trả lời:* Nhờ **Cross-Module LSP** qua lớp cha `BaseDocument` trong `Pharmacy.Shared`: cả 5 loại chứng từ override `ValidateBusinessInvariants()`, `GetLedgerSummary()`, `CalculateTotalAmount()`.
  3. Cơ chế hoãn phát sự kiện sau Commit ở `InventoryService` hoạt động ra sao?
     - *Trả lời:* Kiểm tra `uow is IPostCommitHookRegistrar` để đăng ký callback; nếu `Rollback()` thì danh sách callback bị hủy, tránh Observer hiển thị tồn kho giả.

#### Phản biện Đánh đổi (`W — Why not Y?`)
1. **Vì sao tách 3-Layer + DTO thay vì viết SQL thẳng trong Controller/Form?**
   - *Bằng chứng trên code:* `Pharmacy.UnitTests.csproj` có **0** tham chiếu SQL, chạy 198 Unit Tests trong **`~100 ms`**. Đổi từ SQL Server sang DB khác chỉ thay cài đặt trong `Pharmacy.Infrastructure` và đăng ký tại `PharmacyComposition.cs` (`0` dòng sửa Domain/Service).
2. **Nhược điểm thực tế & khi nào KHÔNG nên dùng 4 mẫu GoF trong repo này:**
   - **Strategy (`IDiscountStrategy`):** Tăng số lớp nhỏ + cần `DiscountStrategyResolver`; không nên dùng khi chỉ có 1–2 nhánh giảm giá cố định không đổi.
   - **Observer (`IPharmacyEventBus` + 3 Observer):** Tạo độ gián tiếp (*indirection*) làm khó lần call stack tĩnh; **dễ rò rỉ bộ nhớ** nếu quên `Detach()`/`Unsubscribe()` (vì vậy cả 3 Observer đều cài `IDisposable`); lỗi 1 subscriber có thể chặn các subscriber sau nếu không cô lập (đã xử lý và kiểm thử trong `PharmacyEventBus_WhenOneSubscriberThrows`).
   - **Facade (`PharmacyCheckoutFacade`):** Dễ phình thành *God Class* (nhóm đã chủ động tách `CheckoutValidationHelper` và `CheckoutDiscountApplier` để giữ SRP).
   - **Factory Method (`ReportExporterFactory`):** Thêm lớp trừu tượng + registry; dư thừa nếu hệ thống chỉ xuất duy nhất 1 định dạng báo cáo.
3. **Thử nghiệm nhiễu loạn (`Δ`):**
   - *Nếu đổi `1 hóa đơn – 1 phương thức thanh toán` sang `n–n` (nhiều phương thức thanh toán):* Bỏ cột đơn `PaymentMethod` trên `Invoice`, thêm bảng trung gian `InvoicePayment(InvoiceId, PaymentMethod, Amount, ReferenceCode)` + kiểm bất biến `SUM(Amount) == TotalAmount`.
   - *Nếu đổi `_items` trong `Invoice` thành `public List<InvoiceItem>`:* Code ngoài chỉ cần gọi `invoice.Items.Clear()` hoặc `invoice.Items.Add(...)` là phá vỡ ngay bất biến `Subtotal - DiscountAmount == TotalAmount` và bỏ qua State Guard `EnsureStatus(Draft)`.
