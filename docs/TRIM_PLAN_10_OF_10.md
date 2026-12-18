# Kế hoạch Rút gọn Dự án PharmCare Pro — Chuẩn 10/10 (MI4090)

> **Nhánh thực hiện:** `main` (commit đã push `43bed55` + bản tách 5 trang báo cáo `BC01–BC05` đang ở local)  
> **Nguyên tắc:** **Xóa vật lý (không ẩn)** từng mục sau khi bạn duyệt, đồng bộ sạch cả 5 tầng (`Database` $\to$ `Backend` $\to$ `Frontend` $\to$ `Tests` $\to$ `Docs/Report`), luôn bảo toàn mức **A (10/10 — Nhóm 2 SV — N2)** theo [Checklist_BTL_HTTTQL_v2026.pdf](file:///b:/OOP/docs/require/Checklist_BTL_HTTTQL_v2026.pdf) và [huongdanchamdiem.pdf](file:///b:/OOP/docs/require/huongdanchamdiem.pdf).  
> **Tiến độ thực tế:**
> **Đã hoàn tất xóa:** Mục 7 (`BackupRestore` + Google Drive), phần **AI OCR / QR** của Mục 3, phần **Dự báo & Xả kho** của Mục 6, và **Mục 9** (Cấu hình động DB `SystemSetting`, `AuditLog` & `OTP quên mật khẩu`).
> - **Đã hoàn tất chuẩn hóa:** Nhánh `Quản trị Hệ thống (F1.1)` gồm: Đăng nhập/Đăng xuất PBKDF2-SHA256, Hồ sơ & Đổi mật khẩu, Quản lý Tài khoản, Ma trận Phân quyền động (`RbacMatrix` — `/permissions`), và cấu hình ngoài `appsettings.json`; tách 5 trang báo cáo độc lập `BC01–BC05`, giữ `ExcelReportTemplate` (`/reports/excel-template`) & `VietQrSettings` (`/vietqr-settings`).
> - **Còn lại có thể xóa tiếp:** **105 tệp / 18.418 dòng mã** (10 mục còn lại, ứng với **8 Controllers** không lõi).

---

## 1. Bảng đối chiếu khối lượng (Hiện tại vs. Sau rút gọn hết vs. Định mức 10/10 N2)

| Tiêu chí Rubric (Mức A — 10đ) | Định mức tối thiểu | Hiện tại (sau đợt 1) | Sau rút gọn hết (12 mục) | Trạng thái |
| :--- | :---: | :---: | :---: | :---: |
| Nhánh BFD cấp 2 ($\ge 3$/TV) | $\ge 6$ | 18+ | **8–10 nhánh lõi** | Đạt mức A |
| Use Cases ($\ge 4$/TV, $\ge 2$ liên PH) | $\ge 8$ | 14 | **10 UC lõi** | Đạt mức A |
| Form / Trang UI ($\ge 4$/TV, $\ge 4$ M-D, $\le 40\%$ danh mục) | $\ge 9$ ($\ge 4$ M-D) | 24 trang / 21 Controllers | **16–17 trang lõi (5 M-D, 5 BC, $\le 40\%$ danh mục) / 13 Controllers** | Đạt mức A |
| Báo cáo thống kê ($\ge 2$/TV + $\ge 1$ tổng hợp, Excel/PDF) | $\ge 5$ | 5 trang BC độc lập `BC01–BC05` | **Đúng 5 trang báo cáo `BC01–BC05`** | Đạt mức A |
| Bảng CSDL 3NF ($\ge 3$ $n\text{--}n$, $\ge 2$ FK nối TV1–TV2) | $\ge 11$ | 33 bảng (14 file SQL) | **17 bảng (4 $n\text{--}n$, 6 FK nối, 2 file SQL)** | Đạt mức A |
| Entity / UML tổng ($\ge 13$ Entity, $\ge 20$ lớp thực chất) | $\ge 13$ / $\ge 20$ | 31+ lớp Domain | **20 lớp Domain (0 Anemic), 40+ lớp UML lõi** | Đạt mức A |
| Quy tắc nghiệp vụ ($\ge 4$/TV, $\ge 2$ liên PH) & RBAC | $\ge 8$ BR, $\ge 3$ vai trò | 15 BR, 3 vai trò | **10 BR lõi + `RoleGuard` 3 vai trò tại BLL** | Đạt mức A |
| Mẫu GoF ($\ge 2$ nhóm, cầu nối TV1–TV2, 2 Live OCP) | $\ge 3$ mẫu | 5 mẫu | **4 mẫu đủ 3 nhóm** (`Factory Method`, `Facade`, `Strategy`, `Observer`) | Đạt mức A |
| Kiểm thử tự động ($\ge 18$ Unit Mock + $\ge 8$ Integration) | $\ge 26$ tests | **171 tests PASS** (`139` Unit + `15` Int + `17` WebApi) | **~110–130 tests lõi PASS 100%** (đủ 3 đột biến) | Đạt mức A |

---

## 2. Phần XƯƠNG SỐNG BẮT BUỘC GIỮ (Không được xóa)

- **17 bảng CSDL 3NF lõi**:
  - Chung (1): `dbo.[User]`
  - TV1 Kho & Nhập (10): `dbo.DrugCategory`, `dbo.Drug`, `dbo.DrugUnitConversion`, `dbo.Supplier`, `dbo.DrugBatch`, `dbo.ImportReceipt`, `dbo.ImportReceiptItem` ($n\text{--}n$), `dbo.DisposalReceipt`, `dbo.DisposalReceiptItem` ($n\text{--}n$), `dbo.SupplierDebtPayment`
  - TV2 Bán hàng & Lâm sàng (6): `dbo.Customer`, `dbo.Promotion`, `dbo.Invoice`, `dbo.InvoiceItem` ($n\text{--}n$), `dbo.ReturnReceipt`, `dbo.ReturnReceiptItem` ($n\text{--}n$)
- **20 lớp Domain lõi** (`BaseEntity`, `BaseDocument`, `PersonBase`, `User`, `Drug`, `DrugUnitConversion`, `DrugCategory`, `Supplier`, `DrugBatch`, `ImportReceipt`, `ImportReceiptItem`, `DisposalReceipt`, `DisposalReceiptItem`, `SupplierDebtPayment`, `Customer`, `Promotion`, `Invoice`, `InvoiceItem`, `ReturnReceipt`, `ReturnReceiptItem`) + `RoleGuard` (3 vai trò: `Admin`, `WarehouseManager`, `Pharmacist`).
- **13 Controllers & 13 ADO.NET Repositories lõi**: `Auth`, `Dashboard`, `Users`, `Reports`, `Catalog`, `Batches`, `Imports`, `Disposals`, `DebtPayments`, `Customers`, `Promotions`, `Sales`, `Returns`.
- **Trang React lõi** trên 1 `MainShellLayout`:
  - Chung & Quản trị: `LoginPage`, `DashboardPage`, `UserManagementPage`
  - TV1 Kho & Nhập: `DrugCatalogPage`, `SupplierCatalogPage`, `ImportReceiptPage`, `DrugBatchManagementPage`, `StockDisposalPage`, `SupplierDebtPaymentPage`
  - TV2 Bán hàng: `CustomerCatalogPage`, `PromotionCatalogPage`, `PosCheckoutPage`, `InvoiceManagementPage`, `ReturnExchangePage`
  - **5 trang báo cáo độc lập (`BC01–BC05`):**
    1. `StockExpiryReportPage` (BC01, TV1)
    2. `ProcurementDebtReportPage` (BC02, TV1)
    3. `RevenueReportPage` (BC03, TV2)
    4. `CustomerReportPage` (BC04, TV2)
    5. `ProfitSummaryReportPage` (BC05, tổng hợp liên phân hệ TV1 $\leftrightarrow$ TV2, kèm `DocumentAuditEngine` kiểm toán LSP)
- **4 mẫu GoF đủ 3 nhóm + 2 điểm Live OCP**:
  1. `Factory Method`: `ReportExporterFactory`, `IReportExporter` (**Live OCP #1** — thêm `CsvReportExporter` trong `PharmacyComposition.cs`).
  2. `Facade`: `PharmacyCheckoutFacade` (cầu nối ACID TV2 $\to$ TV1 qua `IInventoryService` & `SqlUnitOfWork`).
  3. `Strategy`: `IDiscountStrategy`, `DiscountStrategyResolver` (**Live OCP #2** — thêm `HolidayDiscountStrategy` trong `PharmacyComposition.cs`).
  4. `Observer`: `IPharmacyEventBus`, `PharmacyEventBus`, `LowStockAlertObserver`, `NearExpiryAlertObserver`, `DashboardMetricsObserver` (phát sau `Commit()`).
- **3 đột biến Mutation Check** (`FefoAllocator`, `ProcurementService`, `StockDisposalService`) + **Call Stack 5 bước** (`SalesController` $\to$ `PharmacyCheckoutFacade` $\to$ `InventoryService` $\to$ `FefoAllocator` $\to$ `SqlUnitOfWork`).

---

## 3. Tóm tắt nhanh những gì CÒN CÓ THỂ XÓA (Xếp theo độ ưu tiên học thi)

| Nhóm ưu tiên | Mục | Nội dung có thể xóa tiếp | Số tệp | Số dòng | Bảng / Controller bỏ được |
| :--- | :---: | :--- | :---: | :---: | :--- |
| **Ưu tiên cao** | **Mục 5** | Trả hàng NCC & Kiểm kê điều chỉnh tồn | 21 | 4.123 | 4 bảng kiểm kê & trả NCC / `SupplierReturnsController` |
| **Ưu tiên cao** | **Mục 1** | Ca làm việc & Thu chi ca (`WorkShift`) | 16 | 2.710 | `WorkShift`, `WorkShiftCashFlow` / `ShiftsController` |
| **Ưu tiên cao** | **Mục 3** *(còn lại)* | Đơn mẫu bác sĩ & Quét/In Barcode | 10 | 2.059 | `PrescriptionTemplate*` / `PrescriptionTemplatesController` + npm barcode/camera |
| **Ưu tiên cao** | **Mục 8** | Ma trận phân quyền động trên UI (`RbacMatrix`) | 14 | 1.790 | `RbacMatrix` / `RbacMatrixController` *(đã chọn GIỮ)* |
| **Ưu tiên TB** | **Mục 10** | SSE Realtime & Import Excel danh mục | 8 | 2.123 | `EventsController` + `FileServices` import |
| **Ưu tiên TB** | **Mục 2** | Thanh toán VietQR & Mẫu Builder | 10 | 1.249 | `VietQrSetting` / `VietQrController` |
| **Ưu tiên TB** | **Mục 4** | Bảng giá động (`PriceBook`) | 6 | 1.036 | `PriceBook`, `PriceBookItem` / `PriceBooksController` |
| **Ưu tiên TB** | **Mục 6** *(còn lại)* | Tra cứu thuốc quốc gia, GPP Auto-Enrichment & Nhóm phụ | 6 | 862 | `SupplierGroup`, `CustomerGroup`, `CustomerDebtPayment`, `PurchaseOrder*` |
| **Ưu tiên TB** | **Mục 12** *(mới)* | Cảnh báo tương tác lâm sàng & Chiến lược xả cận hạn | 3 | 526 | `ClinicalSafetyAdvisor`, `NearExpiryClearanceStrategy` |
| **Cân nhắc riêng** | **Mục 11** | Khung mẫu Excel tùy biến (`ExcelReportTemplate`) | 11 | 1.940 | `ExcelReportTemplateController` *(tùy chọn giữ làm điểm cộng DIP)* |
| **Tổng cộng** | **10 mục còn lại** | *(Đã xóa xong Mục 7, 9; đã giữ Mục 8)* | **105** | **18.418** | **8 Controllers không lõi** |

---

## 4. Chi tiết từng Mục Rút gọn (Duyệt từng mục một)

> Cách dùng: Đánh dấu `[x] XÓA` hoặc `[x] GIỮ` ở từng mục, sau đó ra lệnh xóa theo từng mục hoặc từng nhóm.

### Mục 1 / 12 — Ca làm việc & Thu chi ca (`WorkShift`)
- **Quyết định:** `[ ] XÓA` | `[ ] GIỮ`
- **Khối lượng:** **16 tệp / 2.710 dòng** + 2 bảng (`WorkShift`, `WorkShiftCashFlow`), enum `WorkShiftStatus`.
- **Danh sách tệp xóa:**
  - `Database/10_AddWorkShiftManagement.sql`, `Database/13_UpgradeWorkShiftCashFlow.sql`
  - `src/Pharmacy.Sales/Domain/WorkShift.cs`, `WorkShiftCashFlow.cs`
  - `src/Pharmacy.Sales/Repositories/IWorkShiftRepository.cs`
  - `src/Pharmacy.Sales/Services/WorkShiftService.cs`
  - `src/Pharmacy.Infrastructure/Repositories/Sales/SqlWorkShiftRepository.cs`
  - `src/Pharmacy.WebApi/Controllers/Sales/ShiftsController.cs`
  - `src/pharmacy-web/src/features/sales/ShiftManagementPage.tsx`, `OpenShiftModal.tsx`, `features/sales/shifts/*` (5 tệp)
  - `tests/Pharmacy.UnitTests/Sales/WorkShiftTests.cs`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `Enums.cs` (xóa `WorkShiftStatus`), `PharmacyCheckoutFacade.cs`, `ReturnExchangeService.cs`, `Invoice.cs`, `ReturnReceipt.cs`, `SqlInvoiceRepository.cs`, `SqlReturnReceiptRepository.cs`, `PharmacyComposition.cs`, `PosCheckoutPage.tsx`, `App.tsx`, `MainShellLayout.tsx`.
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng.** Giúp hàm tạo `PharmacyCheckoutFacade` gọn hẳn và demo POS không bị kẹt bước bắt buộc "Mở ca trước khi bán".

---

### Mục 2 / 12 — Thanh toán VietQR & Mẫu Builder (`VietQr`)
- **Quyết định:** `[ ] XÓA` | `[ ] GIỮ`
- **Khối lượng:** **10 tệp / 1.249 dòng** + 1 bảng (`VietQrSetting`).
- **Danh sách tệp xóa:**
  - `Database/03_AddVietQrSetting.sql`
  - `src/Pharmacy.Sales/Domain/VietQrSetting.cs`, `Patterns/VietQrPayloadBuilder.cs`, `Repositories/IVietQrSettingRepository.cs`, `Services/VietQrService.cs`
  - `src/Pharmacy.Infrastructure/Repositories/Sales/SqlVietQrSettingRepository.cs`
  - `src/Pharmacy.WebApi/Controllers/Sales/VietQrController.cs`
  - `src/pharmacy-web/src/features/sales/VietQrPaymentModal.tsx`, `VietQrSettingsPanel.tsx`
  - `tests/Pharmacy.UnitTests/Sales/VietQrTests.cs`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `PharmacyComposition.cs`, `PosCheckoutPage.tsx`, `PosPaymentPanel.tsx`, `SystemSettingsPage.tsx`.
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng.** Bỏ `Builder` vẫn còn **4 mẫu GoF đủ cả 3 nhóm** (`Factory Method`, `Facade`, `Strategy`, `Observer`), vượt chuẩn $\ge 3$ mẫu.

---

### Mục 3 / 12 — Đơn mẫu bác sĩ & Quét/In Barcode
- **Quyết định:** `[~] ĐÃ XÓA PHẦN AI OCR / QR` | `[ ] XÓA PHẦN CÒN LẠI` | `[ ] GIỮ`
- **Đã xóa xong:** `GeminiPrescriptionOcrProvider.cs`, `PrescriptionScanService.cs`, `PrescriptionScanModels.cs`, `PrescriptionDrugMatcher.cs`, `IPrescriptionOcrProvider.cs`, `PrescriptionQrParserStrategies.cs`, `PrescriptionScannerModal.tsx`, `features/sales/scanner/*`, `PrescriptionScanTests.cs` và cấu hình `GeminiAi`.
- **Phần còn lại có thể xóa:** **10 tệp / 2.059 dòng** + 2 bảng (`PrescriptionTemplate`, `PrescriptionTemplateItem`) + gỡ các gói npm barcode/camera nếu không dùng.
- **Danh sách tệp xóa tiếp:**
  - `src/Pharmacy.Sales/Domain/PrescriptionTemplate.cs`, `PrescriptionTemplateItem.cs`
  - `src/Pharmacy.Sales/Repositories/IPrescriptionTemplateRepository.cs`
  - `src/Pharmacy.Sales/Services/PrescriptionTemplateService.cs`
  - `src/Pharmacy.Infrastructure/Repositories/Sales/SqlPrescriptionTemplateRepository.cs`
  - `src/Pharmacy.WebApi/Controllers/Sales/PrescriptionTemplatesController.cs`
  - `src/pharmacy-web/src/features/sales/BarcodeScannerPanel.tsx`, `features/inventory/BarcodeLabelModal.tsx`, `lib/cameraUtils.ts`
  - `tests/Pharmacy.UnitTests/Sales/DoctorAndPrescriptionTemplateTests.cs`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `SalesController.cs`, `PharmacyComposition.cs`, `PosCheckoutPage.tsx`, `DrugCatalogPage.tsx`, `package.json` (gỡ `@zxing/browser`, `@zxing/library`, `jsqr`, `qrcode.react` nếu còn).
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng.** Thông tin đơn kê `Rx` vẫn lưu và kiểm tra hợp lệ trực tiếp trên `Invoice` (`BR07`).

---

### Mục 4 / 12 — Bảng giá động (`PriceBook`)
- **Quyết định:** `[ ] XÓA` | `[ ] GIỮ`
- **Khối lượng:** **6 tệp / 1.036 dòng** + 2 bảng (`PriceBook`, `PriceBookItem`).
- **Danh sách tệp xóa:**
  - `src/Pharmacy.Sales/Domain/PriceBook.cs`, `PriceBookItem.cs`, `Repositories/IPriceBookRepository.cs`, `Services/PriceBookService.cs`
  - `src/Pharmacy.Infrastructure/Repositories/Sales/SqlPriceBookRepository.cs`
  - `src/Pharmacy.WebApi/Controllers/Sales/PriceBooksController.cs`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `PharmacyComposition.cs`, `01_CreateSchema_3NF.sql`, `tests/Pharmacy.UnitTests/Sales/CommercialGapsTests.cs` *(giữ phần kiểm tra `Invoice`, bỏ phần `PriceBook`)*.
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng.** Giá bán & khuyến mãi đã có `Drug.SalePrice` + `Promotion` + `IDiscountStrategy`.

---

### Mục 5 / 12 — Trả hàng NCC & Kiểm kê điều chỉnh tồn (`SupplierReturn` & `StockAdjustment`)
- **Quyết định:** `[ ] XÓA` | `[ ] GIỮ`
- **Khối lượng:** **21 tệp / 4.123 dòng** + 4 bảng (`SupplierReturnReceipt`, `SupplierReturnReceiptItem`, `StockAdjustmentReceipt`, `StockAdjustmentItem`).
- **Danh sách tệp xóa:**
  - `Database/16_UpgradeBranch3Inventory.sql`
  - `src/Pharmacy.Inventory/Domain/SupplierReturnReceipt.cs`, `SupplierReturnReceiptItem.cs`, `StockAdjustmentReceipt.cs`, `StockAdjustmentItem.cs`
  - `src/Pharmacy.Inventory/Repositories/ISupplierReturnRepository.cs`, `IStockAdjustmentRepository.cs`
  - `src/Pharmacy.Inventory/Services/SupplierReturnService.cs`, `StockDisposalService.StockCount.cs`
  - `src/Pharmacy.Infrastructure/Repositories/Inventory/SqlSupplierReturnRepository.cs`, `SqlStockAdjustmentRepository.cs`
  - `src/Pharmacy.WebApi/Controllers/Inventory/SupplierReturnsController.cs`
  - `src/pharmacy-web/src/features/inventory/supplier-returns/*` (2 tệp), `features/inventory/disposal/StockAdjustmentModal.tsx`, `StockCountPanel.tsx`
  - `tests/Pharmacy.UnitTests/Inventory/SupplierReturnTests.cs`, `Branch3InventoryUpgradesTests.cs`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `StockDisposalService.cs`, `StockDisposalModels.cs`, `DisposalsController.cs`, `ImportReceiptPage.tsx` (bỏ tab Trả hàng NCC), `StockDisposalPage.tsx` (bỏ tab Kiểm kê), `PharmacyComposition.cs`.
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng.** TV1 đã đủ 2 luồng Master-Detail cốt lõi là `ImportReceipt` và `DisposalReceipt`; TV2 đã có `ReturnReceipt` (Đổi trả khách hàng).

---

### Mục 6 / 12 — Tra cứu thuốc quốc gia, GPP Auto-Enrichment & Nhóm phụ
- **Quyết định:** `[~] ĐÃ XÓA PHẦN DỰ BÁO & XẢ KHO` | `[ ] XÓA PHẦN CÒN LẠI` | `[ ] GIỮ`
- **Đã xóa xong:** `SmartReorderForecastService.cs`, `ForecastAndClearancePage.tsx`, endpoint dự báo/xả kho trong `ReportsController.cs` và test dự báo trong `ClinicalSafetyAndForecastTests.cs`.
- **Phần còn lại có thể xóa:** **6 tệp / 862 dòng** + các bảng nhóm/dự phòng (`SupplierGroup`, `CustomerGroup`, `CustomerDebtPayment`, `PurchaseOrder`, `PurchaseOrderItem`).
- **Danh sách tệp xóa tiếp:**
  - `src/Pharmacy.Infrastructure/FileServices/NationalDrugReferenceProvider.cs`
  - `src/Pharmacy.WebApi/BackgroundServices/GppAutoEnrichmentHostedService.cs`
  - `src/Pharmacy.Inventory/Domain/SupplierGroup.cs`, `src/Pharmacy.Sales/Domain/CustomerGroup.cs`
  - `src/pharmacy-web/src/features/inventory/catalog/NationalDrugRefModal.tsx`, `features/inventory/suppliers/SupplierGroupModal.tsx`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `CatalogService.cs`, `CatalogController.cs`, `Supplier.cs`, `ISupplierRepository.cs`, `SqlSupplierRepository.cs`, `Customer.cs`, `CustomerService.cs`, `ICustomerRepository.cs`, `SqlCustomerRepository.cs`, `PharmacyComposition.cs`, `DrugCatalogPage.tsx`, `SupplierCatalogPage.tsx`.
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng** — thậm chí giúp giảm tỷ lệ bảng danh mục đơn xuống sâu dưới ngưỡng $\le 40\%$ (Khóa chặn 2).

---

### Mục 7 / 12 — Sao lưu / Phục hồi & Google Drive (`BackupRestore`)
- **Quyết định:** `[x] ĐÃ XÓA HOÀN TẤT` *(commit `43bed55`)*
- **Đã xóa:** Toàn bộ `BackupEncryptionHelper.cs`, `BackupRestoreDtos.cs`, `BackupRestoreService.cs`, `BackupRetentionPolicyHelper.cs`, `BackupSqlExecutor.cs`, `GoogleDriveBackupStorage.cs`, `Database/10_AddGoogleDriveBackupSettings.sql`, `BackupRestorePage.tsx`, `BackupRestorePanel.tsx`, `features/system/backup/*` và các cấu hình/endpoint liên quan.

---

### Mục 8 / 12 — Ma trận phân quyền động trên UI (`RbacMatrix`)
- **Quyết định:** `[ ] XÓA` | `[x] GIỮ` *(Đã khôi phục đầy đủ `/permissions` theo yêu cầu nhánh `F1.1`)*
- **Khối lượng:** **14 tệp / 1.790 dòng** + bảng `dbo.RbacPermissionMatrix`.
- **Thành phần:** `IRbacMatrixRepository.cs`, `RbacMatrixProvider.cs`, `RbacMatrixService.cs`, `SqlRbacMatrixRepository.cs`, `RbacMatrixController.cs`, `RbacMatrixActionFilter.cs`, `PermissionManagementPage.tsx`, `useRbacMatrix.ts`, `features/system/permissions/*`, `RbacMatrixServiceTests.cs`.

---

### Mục 9 / 12 — Cấu hình động DB, AuditLog DB & OTP quên mật khẩu
- **Quyết định:** `[x] ĐÃ XÓA HOÀN TẤT`
- **Đã xóa:** 5 file SQL (`05`, `06`, `08_Print`, `08_Sales`, `09`) + `MERGE dbo.SystemSetting` trong `07`, toàn bộ `SystemSettingService*`, `AuditLogService*`, `AuthSecurityTracker*`, `AuthUserService.PasswordAndOtp.cs`, `SmtpAndDemoOtpSender.cs`, `SystemSettingsController.cs`, `SystemSettingsPage.tsx`, `AuditLogPanel.tsx`, `ForgotPasswordModal.tsx`, `SystemSettingServiceTests.cs`, `SecurityAuditBackupTests.cs` và test `UT37`. Cấu hình đọc duy nhất từ `appsettings.json` qua `SystemConfigProvider`.

---

### Mục 10 / 12 — SSE Realtime & Import Excel danh mục
- **Quyết định:** `[ ] XÓA` | `[ ] GIỮ`
- **Khối lượng:** **8 tệp / 2.123 dòng**.
- **Danh sách tệp xóa:**
  - `src/Pharmacy.WebApi/Controllers/System/EventsController.cs`, `Services/RealtimeEventBroadcaster.cs`, `Services/CatalogImportCoordinator.cs`
  - `src/Pharmacy.Infrastructure/FileServices/{CustomerCatalogFileService,DrugCatalogFileService,ImportReceiptFileService,SupplierCatalogFileService}.cs`
  - `src/pharmacy-web/src/context/AlertStreamContext.tsx`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `Program.cs`, `PharmacyComposition.cs`, `CatalogController.cs`, `CustomersController.cs`, `ImportsController.cs`, `App.tsx`, `DrugCatalogPage.tsx`, `SupplierCatalogPage.tsx`, `CustomerCatalogPage.tsx`, `ImportReceiptPage.tsx`.
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng.** Mẫu `Observer` vẫn hoạt động đầy đủ qua `IPharmacyEventBus` + 3 Observer nội bộ (`LowStockAlertObserver`, `NearExpiryAlertObserver`, `DashboardMetricsObserver`).

---

### Mục 11 / 12 — Khung mẫu Excel tùy biến (`ExcelReportTemplate`)
- **Quyết định:** `[ ] XÓA` | `[ ] GIỮ` *(Điểm cần cân nhắc riêng)*
- **Khối lượng:** **11 tệp / 1.940 dòng**.
- **Danh sách tệp xóa (nếu chọn XÓA):**
  - `src/Pharmacy.Shared/Contracts/IExcelReportTemplateProvider.cs`, `Contracts/Dtos/ExcelReportTemplateDtos.cs`
  - `src/Pharmacy.Infrastructure/Exporters/DefaultExcelTemplateBuilder.cs`, `FileSystemExcelReportTemplateProvider.cs`
  - `src/Pharmacy.WebApi/Controllers/System/ExcelReportTemplateController.cs`
  - `src/pharmacy-web/src/features/system/settings/ExcelReportTemplatePanel.tsx`, `features/system/settings/excelTemplate/*` (2 tệp)
  - `tests/Pharmacy.UnitTests/ExcelReportTemplateTests.cs`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `ExcelReportExporter.cs` (rút gọn thành xuất thẳng `.xlsx` bằng `ClosedXML`), `PharmacyComposition.cs`, `WebApiEndpointsIntegrationTests.cs`, `SystemSettingsPage.tsx` / `settingsMetadata.tsx` (bỏ tab `Mẫu báo cáo Excel`).
- **Lưu ý quyết định:**
  - Nếu **XÓA**: code xuất Excel cực ngắn gọn, không phụ thuộc `SystemSettingsPage`.
  - Nếu **GIỮ**: giữ làm điểm cộng DIP (`IExcelReportTemplateProvider`) cho 5 trang `BC01–BC05`.

---

### Mục 12 / 12 — Cảnh báo tương tác lâm sàng & Chiến lược xả cận hạn *(Mục mới rà soát thêm)*
- **Quyết định:** `[ ] XÓA` | `[ ] GIỮ`
- **Khối lượng:** **3 tệp / 526 dòng**.
- **Danh sách tệp xóa:**
  - `src/Pharmacy.Sales/Services/ClinicalSafetyAdvisor.cs`
  - `src/Pharmacy.Sales/Patterns/NearExpiryClearanceStrategy.cs`
  - `tests/Pharmacy.UnitTests/Sales/ClinicalSafetyAndForecastTests.cs` *(đã bỏ phần Forecast trước đó, phần còn lại chỉ test `ClinicalSafetyAdvisor`)*
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `SalesController.cs` (bỏ field `_clinicalSafetyAdvisor` và endpoint `evaluate-cart`), `PharmacyComposition.cs` (bỏ `AddScoped<ClinicalSafetyAdvisor>()` và `new NearExpiryClearanceStrategy()`), `PosCheckoutPage.tsx` / `PosCartPanel.tsx` (nếu có gọi `evaluate-cart`).
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng.** Mẫu `Strategy` vẫn còn 3 chiến lược chuẩn (`NoDiscountStrategy`, `MemberTierDiscountStrategy`, `MemberTierAndPromotionDiscountStrategy`) + điểm mở rộng **Live OCP #2**; quy tắc kê đơn `BR07` vẫn chạy trực tiếp trong `Invoice` & `PharmacyCheckoutFacade`.

---

## 5. Thứ tự Thực thi Khuyến nghị & Lệnh Kiểm chứng

Khi bạn đã chốt danh sách các mục cần xóa, quá trình thực thi nên chia làm **4 pha tuần tự**:

1. **Pha 1 — Xóa các module ít phụ thuộc trước:** Mục 12 (`ClinicalSafety` / `NearExpiryClearance`) $\to$ Mục 4 (`PriceBook`) $\to$ Mục 2 (`VietQr`) $\to$ Mục 3 phần còn lại (`PrescriptionTemplate` / Barcode) $\to$ Mục 6 phần còn lại (`NationalDrug` / Groups).
2. **Pha 2 — Xóa các module có gắn vào luồng lõi:** Mục 1 (`WorkShift`) $\to$ Mục 5 (`SupplierReturn` / `StockAdjustment`) $\to$ Mục 8 (`RbacMatrix`) $\to$ Mục 9 (`SystemSettings` / `AuditLog` / `OTP`) $\to$ Mục 10 (`SSE` / `FileServices`) $\to$ Mục 11 (`ExcelReportTemplate` nếu chọn xóa).
3. **Pha 3 — Hợp nhất Database & Chạy kiểm chứng toàn hệ thống:**
   - Gộp [01_CreateSchema_3NF.sql](file:///b:/OOP/Database/01_CreateSchema_3NF.sql), [02_SeedData_120Plus.sql](file:///b:/OOP/Database/02_SeedData_120Plus.sql), [ResetDatabase.ps1](file:///b:/OOP/Database/ResetDatabase.ps1), xóa các file `.sql` lẻ.
   - Chạy kiểm chứng:
     ```powershell
     .\Database\ResetDatabase.ps1
     dotnet build PharmacyManagement.sln -m:1
     dotnet test PharmacyManagement.sln -m:1
     Push-Location src\pharmacy-web; npm install; npm run build; Pop-Location
     ```
4. **Pha 4 — Đồng bộ Tài liệu & Báo cáo (bắt buộc để đạt 0 lệch Code–Báo cáo):**
   - Cập nhật [README.md](file:///b:/OOP/README.md), [DEFENSE_CHECKLIST_10_OF_10.md](file:///b:/OOP/docs/DEFENSE_CHECKLIST_10_OF_10.md), [Class_Diagrams.md](file:///b:/OOP/docs/Diagrams/Class_Diagrams.md), [ERD_Diagrams.md](file:///b:/OOP/docs/Diagrams/ERD_Diagrams.md), các chương `docs/baocao/chapter/*.tex` và `docs/slide/chapters/*.tex`.
   - Biên dịch lại [main.pdf](file:///b:/OOP/docs/baocao/main.pdf) (`pdflatex` $\to$ `biber` $\to$ `pdflatex` $\to$ `pdflatex`) xác nhận 0 lỗi, 0 tràn lề $\ge 8\,\text{pt}$.
