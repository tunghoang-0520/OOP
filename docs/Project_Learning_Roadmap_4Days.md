# Lộ trình 4 ngày hiểu toàn bộ `PharmacyManagement`

> [!NOTE]
> Mỗi ngày khoảng **6 giờ**, chia 3 buổi (Sáng / Chiều / Tối). Cuối mỗi ngày bạn sẽ có một **sản phẩm đầu ra** để tự kiểm tra. Nếu trả lời được hết câu hỏi tự kiểm tra thì có thể chuyển sang ngày tiếp theo.

```mermaid
flowchart LR
    D1["Ngày 1 - Nền tảng: chạy app, nghiệp vụ, CSDL, Shared, Infrastructure"] --> D2["Ngày 2 - Phân hệ Kho TV1"]
    D2 --> D3["Ngày 3 - Phân hệ Bán hàng TV2"]
    D3 --> D4["Ngày 4 - Xuyên phân hệ, Test, OCP, Bảo vệ"]
```

---

## 📅 Ngày 1 — Nền tảng: hệ thống làm gì và được xây trên gì

### Sáng (2 giờ) — Chạy app & nắm nghiệp vụ
- [ ] Chạy [ResetDatabase.ps1](../Database/ResetDatabase.ps1), kiểm tra [appsettings.json](../src/Pharmacy.WinForms/appsettings.json), sau đó `dotnet build` và `dotnet run`.
- [ ] Đăng nhập lần lượt `admin` / `kho01` / `banhang01` / `nv_nghi`, ghi lại mỗi vai trò thấy những menu nào.
- [ ] Tự bấm thử: bán 1 hóa đơn, nhập 1 phiếu kho, lập 1 phiếu xuất hủy (dùng `kho01` lập, `admin` duyệt).
- [ ] Đọc [BFD.pdf](Diagrams/BFD.pdf) và [BFD_Analysis_And_Task_Allocation.md](01_Analysis_And_Allocation/BFD_Analysis_And_Task_Allocation.md).

### Chiều (2 giờ) — Use case & Cơ sở dữ liệu
- [ ] [Business_Analysis_And_Forms.md](01_Analysis_And_Allocation/Business_Analysis_And_Forms.md): `UC01–UC15`, 4 biểu mẫu `BM01–BM04`.
- [ ] [Database_UI_Design_And_Conventions.md](01_Analysis_And_Allocation/Database_UI_Design_And_Conventions.md): 18 bảng, quy ước đặt tên (`frm_dm_` = danh mục, `frm_nv_` = nghiệp vụ, `frm_bc_` = báo cáo).
- [ ] Lướt [01_CreateSchema_3NF.sql](../Database/01_CreateSchema_3NF.sql): tìm 5 bảng quan hệ n-n và 5 khóa ngoại từ TV2 sang TV1.

### Tối (2 giờ) — `Pharmacy.Shared` + `Pharmacy.Infrastructure` (phần lõi)
- [ ] Domain gốc: [BaseEntity.cs](../src/Pharmacy.Shared/Domain/BaseEntity.cs) → [BaseDocument.cs](../src/Pharmacy.Shared/Domain/BaseDocument.cs) → [PersonBase.cs](../src/Pharmacy.Shared/Domain/PersonBase.cs) → [Drug.cs](../src/Pharmacy.Shared/Domain/Drug.cs), [User.cs](../src/Pharmacy.Shared/Domain/User.cs), [Enums.cs](../src/Pharmacy.Shared/Domain/Enums.cs).
- [ ] Contracts: [IInventoryService.cs](../src/Pharmacy.Shared/Contracts/IInventoryService.cs), [IInventoryQueryService.cs](../src/Pharmacy.Shared/Contracts/IInventoryQueryService.cs), [IUnitOfWork.cs](../src/Pharmacy.Shared/Contracts/IUnitOfWork.cs), [IPharmacyEventBus.cs](../src/Pharmacy.Shared/Contracts/IPharmacyEventBus.cs), thư mục `Events/`.
- [ ] Bảo mật & lỗi: [RoleGuard.cs](../src/Pharmacy.Shared/Security/RoleGuard.cs), [CurrentUserContext.cs](../src/Pharmacy.Shared/Security/CurrentUserContext.cs), [DomainExceptions.cs](../src/Pharmacy.Shared/Exceptions/DomainExceptions.cs).
- [ ] Hạ tầng: [SqlConnectionFactory.cs](../src/Pharmacy.Infrastructure/Data/SqlConnectionFactory.cs), [SqlUnitOfWork.cs](../src/Pharmacy.Infrastructure/Data/SqlUnitOfWork.cs), [SqlRepositoryHelper.cs](../src/Pharmacy.Infrastructure/Data/SqlRepositoryHelper.cs), [Pbkdf2PasswordHasher.cs](../src/Pharmacy.Infrastructure/Security/Pbkdf2PasswordHasher.cs), [AppConfigLoader.cs](../src/Pharmacy.Infrastructure/Config/AppConfigLoader.cs).
- [ ] Điểm khởi động ứng dụng: [Program.cs](../src/Pharmacy.WinForms/Program.cs) → [CompositionRoot.cs](../src/Pharmacy.WinForms/CompositionRoot.cs). Chỉ cần đọc lướt để biết có những đối tượng nào và chúng được nối với nhau ra sao.

**🎯 Sản phẩm Ngày 1:** Bảng `BR01–BR15` tự viết (mỗi quy tắc 1 dòng) + ERD vẽ tay khoảng 8 bảng chính + sơ đồ phụ thuộc giữa 5 project.

**❓ Tự kiểm tra:**
1. Vì sao `Pharmacy.Sales` không tham chiếu trực tiếp `Pharmacy.Inventory`?
2. `IInventoryService` và `IInventoryQueryService` khác nhau thế nào? Việc tách đôi như vậy thể hiện nguyên tắc SOLID nào?
3. `SqlUnitOfWork` giữ connection/transaction như thế nào để nhiều repository dùng chung một giao dịch?
4. Mật khẩu được lưu ra sao? Vì sao dùng PBKDF2 với 100.000 vòng lặp?

---

## 📅 Ngày 2 — Phân hệ Kho (TV1 · `Pharmacy.Inventory`)

> Cách đọc mỗi chức năng: **Form (chỉ xem các handler `btn_Click`) → Service → Domain → Repository SQL**.

### Sáng (2 giờ) — Domain & thuật toán FEFO
- [ ] Domain: [DrugBatch.cs](../src/Pharmacy.Inventory/Domain/DrugBatch.cs) ⭐, [ImportReceipt.cs](../src/Pharmacy.Inventory/Domain/ImportReceipt.cs), [ImportReceiptItem.cs](../src/Pharmacy.Inventory/Domain/ImportReceiptItem.cs), [DisposalReceipt.cs](../src/Pharmacy.Inventory/Domain/DisposalReceipt.cs), [DisposalReceiptItem.cs](../src/Pharmacy.Inventory/Domain/DisposalReceiptItem.cs), [SupplierDebtPayment.cs](../src/Pharmacy.Inventory/Domain/SupplierDebtPayment.cs), [Supplier.cs](../src/Pharmacy.Inventory/Domain/Supplier.cs), [DrugCategory.cs](../src/Pharmacy.Inventory/Domain/DrugCategory.cs).
- [ ] [FefoAllocator.cs](../src/Pharmacy.Inventory/Services/FefoAllocator.cs) (`BR03`) + [InventoryService.cs](../src/Pharmacy.Inventory/Services/InventoryService.cs) (lớp hiện thực 2 interface của Shared).
- [ ] Đọc kèm test: [FefoAllocatorTests.cs](../tests/Pharmacy.UnitTests/Inventory/FefoAllocatorTests.cs), [DrugBatchTests.cs](../tests/Pharmacy.UnitTests/Inventory/DrugBatchTests.cs).

### Chiều (2,5 giờ) — Các service nghiệp vụ & SQL
| Chức năng | Form | Service | Repository |
| :--- | :--- | :--- | :--- |
| Danh mục thuốc, NCC | [DrugCatalogForm](../src/Pharmacy.WinForms/Inventory/DrugCatalogForm.cs), [SupplierCatalogForm](../src/Pharmacy.WinForms/Inventory/SupplierCatalogForm.cs) | [CatalogService](../src/Pharmacy.Inventory/Services/CatalogService.cs) | [SqlDrugRepository](../src/Pharmacy.Infrastructure/Repositories/Inventory/SqlDrugRepository.cs), [SqlSupplierRepository](../src/Pharmacy.Infrastructure/Repositories/Inventory/SqlSupplierRepository.cs) |
| Nhập kho, sinh lô (`BR01–02`) | [ImportReceiptForm](../src/Pharmacy.WinForms/Inventory/ImportReceiptForm.cs) | [ProcurementService](../src/Pharmacy.Inventory/Services/ProcurementService.cs) | [SqlImportReceiptRepository](../src/Pharmacy.Infrastructure/Repositories/Inventory/SqlImportReceiptRepository.cs), [SqlDrugBatchRepository](../src/Pharmacy.Infrastructure/Repositories/Inventory/SqlDrugBatchRepository.cs) |
| Quản lý lô, đánh dấu hết hạn | [DrugBatchManagementForm](../src/Pharmacy.WinForms/Inventory/DrugBatchManagementForm.cs) | [InventoryBatchService](../src/Pharmacy.Inventory/Services/InventoryBatchService.cs) | `SqlDrugBatchRepository` |
| Kiểm kê, xuất hủy có duyệt (`BR04`) | [StockDisposalForm](../src/Pharmacy.WinForms/Inventory/StockDisposalForm.cs) | [StockDisposalService](../src/Pharmacy.Inventory/Services/StockDisposalService.cs) | [SqlDisposalReceiptRepository](../src/Pharmacy.Infrastructure/Repositories/Inventory/SqlDisposalReceiptRepository.cs) |
| Trả nợ NCC (`BR13`) | [SupplierDebtPaymentForm](../src/Pharmacy.WinForms/Inventory/SupplierDebtPaymentForm.cs) | [SupplierDebtPaymentService](../src/Pharmacy.Inventory/Services/SupplierDebtPaymentService.cs) | [SqlSupplierDebtPaymentRepository](../src/Pharmacy.Infrastructure/Repositories/Inventory/SqlSupplierDebtPaymentRepository.cs) |

- [ ] Với mỗi dòng trong bảng, xác định: chỗ gọi `RoleGuard`, chỗ mở và commit `UnitOfWork`, và sự kiện nào được publish.

### Tối (1,5 giờ) — Báo cáo kho & 2 mẫu GoF của TV1
- [ ] Báo cáo `BC01–BC02`: [InventoryExpiryReportForm](../src/Pharmacy.WinForms/Inventory/InventoryExpiryReportForm.cs) → [InventoryReportService](../src/Pharmacy.Inventory/Services/InventoryReportService.cs).
- [ ] **Factory Method:** [ReportExporterFactory.cs](../src/Pharmacy.Inventory/Patterns/ReportExporterFactory.cs) → [ExcelReportExporter](../src/Pharmacy.Infrastructure/Exporters/ExcelReportExporter.cs), [PdfReportExporter](../src/Pharmacy.Infrastructure/Exporters/PdfReportExporter.cs).
- [ ] **Observer:** [LowStockAlertObserver](../src/Pharmacy.Inventory/Patterns/LowStockAlertObserver.cs), [NearExpiryAlertObserver](../src/Pharmacy.Inventory/Patterns/NearExpiryAlertObserver.cs).
- [ ] **LSP:** [DocumentAuditEngine.cs](../src/Pharmacy.Inventory/Services/DocumentAuditEngine.cs).
- [ ] Test: [ImportReceiptAndPatternsTests.cs](../tests/Pharmacy.UnitTests/Inventory/ImportReceiptAndPatternsTests.cs), [DebtPaymentAndBatchServiceTests.cs](../tests/Pharmacy.UnitTests/Inventory/DebtPaymentAndBatchServiceTests.cs).

**🎯 Sản phẩm Ngày 2:** Sơ đồ trạng thái của `DrugBatch` và `DisposalReceipt` (Nháp → Duyệt → …) + ví dụ FEFO giải tay: 3 lô có HSD khác nhau, bán 25 hộp thì trừ lô nào, mỗi lô bao nhiêu.

**❓ Tự kiểm tra:**
1. Nếu thủ kho tự duyệt phiếu xuất hủy của chính mình thì bị chặn ở dòng code nào?
2. Lô đã hết hạn có được FEFO chọn để bán không? Điều kiện lọc nằm ở đâu?
3. Khi nhập kho thì công nợ NCC tăng ở đâu, và khi trả nợ thì giảm ở đâu?
4. Muốn thêm `CsvReportExporter` thì phải sửa những file nào?

---

## 📅 Ngày 3 — Phân hệ Bán hàng (TV2 · `Pharmacy.Sales`)

### Sáng (2 giờ) — Domain, đăng nhập, khách hàng, khuyến mãi
- [ ] Domain: [Invoice.cs](../src/Pharmacy.Sales/Domain/Invoice.cs) ⭐, [InvoiceItem.cs](../src/Pharmacy.Sales/Domain/InvoiceItem.cs), [Prescription.cs](../src/Pharmacy.Sales/Domain/Prescription.cs), [Customer.cs](../src/Pharmacy.Sales/Domain/Customer.cs) (`BR07`, `BR10`), [Promotion.cs](../src/Pharmacy.Sales/Domain/Promotion.cs), [ReturnReceipt.cs](../src/Pharmacy.Sales/Domain/ReturnReceipt.cs).
- [ ] Đăng nhập & phân quyền: [LoginForm](../src/Pharmacy.WinForms/Shell/LoginForm.cs) → [AuthUserService](../src/Pharmacy.Sales/Services/AuthUserService.cs); [MainShellForm](../src/Pharmacy.WinForms/Shell/MainShellForm.cs) (ẩn/hiện menu theo vai trò); [UserManagementForm](../src/Pharmacy.WinForms/Sales/UserManagementForm.cs).
- [ ] [CustomerService](../src/Pharmacy.Sales/Services/CustomerService.cs), [PromotionService](../src/Pharmacy.Sales/Services/PromotionService.cs) (`BR14`).

### Chiều (2,5 giờ) — Đơn Rx, Strategy, bán hàng
- [ ] Đơn thuốc Rx (`BR06`): [PrescriptionForm](../src/Pharmacy.WinForms/Sales/PrescriptionForm.cs) → [PrescriptionService](../src/Pharmacy.Sales/Services/PrescriptionService.cs).
- [ ] **Strategy:** [IDiscountStrategy](../src/Pharmacy.Sales/Patterns/IDiscountStrategy.cs) → [NoDiscount](../src/Pharmacy.Sales/Patterns/NoDiscountStrategy.cs), [MemberTier](../src/Pharmacy.Sales/Patterns/MemberTierDiscountStrategy.cs), [BulkOrder](../src/Pharmacy.Sales/Patterns/BulkOrderDiscountStrategy.cs), [NearExpiryClearance](../src/Pharmacy.Sales/Patterns/NearExpiryClearanceStrategy.cs), [CatalogPromotion](../src/Pharmacy.Sales/Patterns/CatalogPromotionDiscountStrategy.cs) → [DiscountStrategyResolver](../src/Pharmacy.Sales/Patterns/DiscountStrategyResolver.cs).
- [ ] Bán hàng: [PosCheckoutForm](../src/Pharmacy.WinForms/Sales/PosCheckoutForm.cs) → [SalesService](../src/Pharmacy.Sales/Services/SalesService.cs) → [PharmacyCheckoutFacade](../src/Pharmacy.Sales/Patterns/PharmacyCheckoutFacade.cs). Hôm nay chỉ đọc phần **kiểm tra trước khi mở transaction** (RBAC, `BR07`, `BR06`, `BR14`). Phần transaction để sang Ngày 4.
- [ ] Repository: [SqlInvoiceRepository](../src/Pharmacy.Infrastructure/Repositories/Sales/SqlInvoiceRepository.cs), [SqlPrescriptionRepository](../src/Pharmacy.Infrastructure/Repositories/Sales/SqlPrescriptionRepository.cs), [SqlCustomerRepository](../src/Pharmacy.Infrastructure/Repositories/Sales/SqlCustomerRepository.cs), [SqlPromotionRepository](../src/Pharmacy.Infrastructure/Repositories/Sales/SqlPromotionRepository.cs).

### Tối (1,5 giờ) — Tính năng mở rộng & báo cáo tổng hợp
- [ ] Trợ lý lâm sàng & dự báo (`BR07+`, `BR11`, `BR12`): [ClinicalAdvisorAndForecastForm](../src/Pharmacy.WinForms/Sales/ClinicalAdvisorAndForecastForm.cs) → [ClinicalSafetyAdvisor](../src/Pharmacy.Sales/Services/ClinicalSafetyAdvisor.cs), [SmartReorderForecastService](../src/Pharmacy.Sales/Services/SmartReorderForecastService.cs) (công thức `DaysOfSupply`).
- [ ] Báo cáo `BC03–BC05`: [RevenueProfitReportForm](../src/Pharmacy.WinForms/Sales/RevenueProfitReportForm.cs) → [ConsolidatedReportService](../src/Pharmacy.Sales/Services/ConsolidatedReportService.cs) → [SqlConsolidatedReportRepository](../src/Pharmacy.Infrastructure/Repositories/Sales/SqlConsolidatedReportRepository.cs); [DashboardMetricsObserver](../src/Pharmacy.Sales/Patterns/DashboardMetricsObserver.cs).
- [ ] Test: [InvoiceTests](../tests/Pharmacy.UnitTests/Sales/InvoiceTests.cs), [PrescriptionTests](../tests/Pharmacy.UnitTests/Sales/PrescriptionTests.cs), [CustomerAndDiscountStrategyTests](../tests/Pharmacy.UnitTests/Sales/CustomerAndDiscountStrategyTests.cs), [ClinicalSafetyAndForecastTests](../tests/Pharmacy.UnitTests/Sales/ClinicalSafetyAndForecastTests.cs), [PromotionServiceTests](../tests/Pharmacy.UnitTests/Sales/PromotionServiceTests.cs).

**🎯 Sản phẩm Ngày 3:** Bảng 4 hạng thành viên kèm ngưỡng điểm + bảng so sánh 5 strategy (điều kiện áp dụng · cách tính) + một hóa đơn ví dụ tính tay: tạm tính → chiết khấu → thành tiền → điểm tích lũy.

**❓ Tự kiểm tra:**
1. Khách dị ứng một hoạt chất mua thuốc cùng nhóm dược lý thì bị chặn ở đâu? `BR07` khác `BR07+` thế nào?
2. Đơn Rx đã quá 5 ngày thì bị chặn ở Form, Service hay Domain?
3. `DiscountStrategyResolver` chọn giữa strategy viết sẵn trong code và CTKM lấy từ bảng `dbo.KhuyenMai` như thế nào?
4. Báo cáo doanh thu trừ phần đổi trả ở câu SQL nào?

---

## 📅 Ngày 4 — Xuyên phân hệ, kiểm thử, thực hành, bảo vệ

### Sáng (2 giờ) — Luồng xuyên phân hệ có giao dịch ACID ⭐ quan trọng nhất
- [ ] Đọc trọn [PharmacyCheckoutFacade.cs](../src/Pharmacy.Sales/Patterns/PharmacyCheckoutFacade.cs): `CompleteSale` (UC07) và hàm hủy hóa đơn (UC08, `BR09`).
- [ ] [ReturnExchangeService.cs](../src/Pharmacy.Sales/Services/ReturnExchangeService.cs) + [ReturnExchangeForm](../src/Pharmacy.WinForms/Sales/ReturnExchangeForm.cs) + [SqlReturnReceiptRepository](../src/Pharmacy.Infrastructure/Repositories/Sales/SqlReturnReceiptRepository.cs) (`BR15`, hoàn kho về đúng lô qua `RestoreBatchStock`).
- [ ] Theo dõi sự kiện: [PharmacyEventBus](../src/Pharmacy.Sales/Patterns/PharmacyEventBus.cs) → [SalesEvents.cs](../src/Pharmacy.Shared/Events/SalesEvents.cs), [StockChangedEvent.cs](../src/Pharmacy.Shared/Events/StockChangedEvent.cs) → observer nào nhận sự kiện nào?
- [ ] Đọc lại [CompositionRoot.cs](../src/Pharmacy.WinForms/CompositionRoot.cs) **thật kỹ** từng dòng. Đến lúc này bạn đã hiểu mọi đối tượng được khởi tạo ở đó.

### Chiều (2 giờ) — Kiểm thử & thực hành OCP
- [ ] `dotnet test PharmacyManagement.sln --configuration Release` → đối chiếu kết quả với [Test_Matrix.md](02_Data_And_Testing/Test_Matrix.md).
- [ ] Unit test có mock: [PharmacyCheckoutFacadeTests](../tests/Pharmacy.UnitTests/Sales/PharmacyCheckoutFacadeTests.cs), [ReturnExchangeTests](../tests/Pharmacy.UnitTests/Sales/ReturnExchangeTests.cs).
- [ ] Integration test: [SalesAcidRollbackIntegrationTests](../tests/Pharmacy.IntegrationTests/Sales/SalesAcidRollbackIntegrationTests.cs) + [FaultInjectingCustomerRepository](../tests/Pharmacy.IntegrationTests/Sales/FaultInjectingCustomerRepository.cs) (cố tình gây lỗi giữa giao dịch), [InventoryIntegrationTests](../tests/Pharmacy.IntegrationTests/Inventory/InventoryIntegrationTests.cs), [ConsolidatedReportAndRbacIntegrationTests](../tests/Pharmacy.IntegrationTests/Sales/ConsolidatedReportAndRbacIntegrationTests.cs).
- [ ] [Mutation_Check_Log.md](02_Data_And_Testing/Mutation_Check_Log.md): **tự làm lại 1 ca**, ví dụ đảo thứ tự sắp xếp trong FEFO → chạy test → xác nhận test báo đỏ → hoàn tác.
- [ ] 🛠 **Thực hành OCP (tự code, giới hạn 3 phút mỗi bài):** viết `CsvReportExporter` và `HolidayDiscountStrategy`, đăng ký mỗi lớp bằng 1 dòng trong `CompositionRoot`, chạy app kiểm tra, rồi `git checkout .` để hoàn tác.

### Tối (2 giờ) — Ôn tập & chuẩn bị bảo vệ
- [ ] [Demo_And_Defense_Guide.md](03_Reports_And_Defense/Demo_And_Defense_Guide.md): tập demo 4 phút và trả lời 6 câu hỏi kiểm tra trực tiếp (Live Probes).
- [ ] [System_Survey_And_Extensions.md](01_Analysis_And_Allocation/System_Survey_And_Extensions.md): các tính năng nổi bật của đồ án.
- [ ] Đối chiếu rubric: [Grading_Guide.pdf](Grading_Guide.pdf), [Evaluation_Form.pdf](Evaluation_Form.pdf), [Self_Declaration_And_Tracking.md](03_Reports_And_Defense/Self_Declaration_And_Tracking.md).
- [ ] **Bài kiểm tra cuối:** không nhìn code, tự vẽ lại sequence diagram của `CompleteSale` và giải thích bằng lời 4 mẫu GoF cùng 5 nguyên tắc SOLID, mỗi mục chỉ ra được 1 file minh họa.

**🎯 Sản phẩm Ngày 4:** Sequence diagram UC07/UC08 vẽ tay + 2 lớp OCP tự viết chạy được + bảng “SOLID ↔ file minh họa”.

**❓ Tự kiểm tra:**
1. Lỗi xảy ra sau khi đã trừ kho FEFO nhưng trước khi lưu hóa đơn → điều gì đảm bảo tồn kho được khôi phục?
2. Vì sao event được publish **sau** khi commit chứ không phải trước?
3. Đổi trả hoàn về **đúng lô** bằng cách nào? Dữ liệu lô được lấy từ đâu?
4. `PharmacyCheckoutFacadeTests` chạy được mà không cần SQL Server là nhờ đâu?

---

## 📌 Bảng tổng hợp bao phủ

| Thành phần | Ngày |
| :--- | :---: |
| Docs nghiệp vụ, BFD, CSDL, Seed | 1 |
| `Pharmacy.Shared` (toàn bộ), `Infrastructure/Data, Security, Config` | 1 |
| `Pharmacy.Inventory` + 6 repo SQL TV1 + Exporters + 7 Form TV1 | 2 |
| `Pharmacy.Sales` + 7 repo SQL TV2 + 8 Form TV2 + Shell/Login | 3 |
| Facade, Đổi trả, EventBus, CompositionRoot, 59 test, OCP, bảo vệ | 4 |

> [!TIP]
> Có 2 cách để đọc nhanh các Form WinForms rất dài (40–56 KB): (1) tìm `_Click` hoặc `Service.` để thấy Form gọi service nào; (2) bỏ qua các hàm dựng layout kiểu `BuildLayout` / `InitializeComponent`.
