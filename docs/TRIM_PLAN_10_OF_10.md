# Kế hoạch Rút gọn Dự án PharmCare Pro — Chuẩn 10/10 (MI4090)

> **Nhánh thực hiện:** `main` (đã đồng bộ mới nhất với `origin/main` tại commit `eec8809`)  
> **Nguyên tắc:** **Xóa vật lý (không ẩn)** từng mục sau khi bạn duyệt, đồng bộ sạch cả 5 tầng (`Database` $\to$ `Backend` $\to$ `Frontend` $\to$ `Tests` $\to$ `Docs/Report`), luôn bảo toàn mức **A (10/10 — Nhóm 2 SV — N2)** theo [Checklist_BTL_HTTTQL_v2026.pdf](file:///b:/OOP/docs/require/Checklist_BTL_HTTTQL_v2026.pdf) và [huongdanchamdiem.pdf](file:///b:/OOP/docs/require/huongdanchamdiem.pdf).  
> **Tổng khối lượng có thể cắt gọn (cả 11 mục):** **163 tệp / 29.089 dòng mã**.  
> **Khuyến nghị an toàn trước khi bắt đầu xóa trên `main`:** chạy `git tag backup-full-before-trim eec8809` để có điểm khôi phục cục bộ nếu cần đối chiếu lại bản đầy đủ.

---

## 1. Bảng đối chiếu khối lượng Sau rút gọn vs. Định mức 10/10 (Nhóm 2 SV — N2)

| Tiêu chí Rubric (Mức A — 10đ) | Định mức tối thiểu | Trước rút gọn | Sau rút gọn (11 mục) | Trạng thái |
| :--- | :---: | :---: | :---: | :---: |
| Nhánh BFD cấp 2 ($\ge 3$/TV) | $\ge 6$ | 18+ | **8–10 nhánh lõi** | Đạt mức A |
| Use Cases ($\ge 4$/TV, $\ge 2$ liên PH) | $\ge 8$ | 14 | **10 UC lõi** | Đạt mức A |
| Form / Trang UI ($\ge 4$/TV, $\ge 4$ M-D, $\le 40\%$ danh mục) | $\ge 9$ ($\ge 4$ M-D) | 21–23 trang / 22 Controllers | **13–14 trang (5 M-D, ~30% danh mục) / 13 Controllers** | Đạt mức A |
| Báo cáo thống kê ($\ge 2$/TV + $\ge 1$ tổng hợp, Excel/PDF) | $\ge 5$ | 5 BC + Dự báo + Xả kho | **Đúng 5 báo cáo `BC01–BC05`** | Đạt mức A |
| Bảng CSDL 3NF ($\ge 3$ $n\text{--}n$, $\ge 2$ FK nối TV1–TV2) | $\ge 11$ | 35 bảng (18 file SQL) | **17 bảng (4 $n\text{--}n$, 6 FK nối, 2 file SQL)** | Đạt mức A |
| Entity / UML tổng ($\ge 13$ Entity, $\ge 20$ lớp thực chất) | $\ge 13$ / $\ge 20$ | 31+ lớp Domain | **20 lớp Domain (0 Anemic), 40+ lớp UML lõi** | Đạt mức A |
| Quy tắc nghiệp vụ ($\ge 4$/TV, $\ge 2$ liên PH) & RBAC | $\ge 8$ BR, $\ge 3$ vai trò | 15 BR, 3 vai trò | **10 BR lõi + `RoleGuard` 3 vai trò tại BLL** | Đạt mức A |
| Mẫu GoF ($\ge 2$ nhóm, cầu nối TV1–TV2, 2 Live OCP) | $\ge 3$ mẫu | 5 mẫu | **4 mẫu đủ 3 nhóm** (`Factory Method`, `Facade`, `Strategy`, `Observer`) | Đạt mức A |
| Kiểm thử tự động ($\ge 18$ Unit Mock + $\ge 8$ Integration) | $\ge 26$ tests | ~207 tests | **~110–130 tests lõi PASS 100%** (đủ 3 đột biến) | Đạt mức A |

---

## 2. Phần XƯƠNG SỐNG BẮT BUỘC GIỮ (Không được xóa)

- **17 bảng CSDL 3NF lõi**:
  - Chung (1): `dbo.[User]`
  - TV1 Kho & Nhập (10): `dbo.DrugCategory`, `dbo.Drug`, `dbo.DrugUnitConversion`, `dbo.Supplier`, `dbo.DrugBatch`, `dbo.ImportReceipt`, `dbo.ImportReceiptItem` ($n\text{--}n$), `dbo.DisposalReceipt`, `dbo.DisposalReceiptItem` ($n\text{--}n$), `dbo.SupplierDebtPayment`
  - TV2 Bán hàng & Lâm sàng (6): `dbo.Customer`, `dbo.Promotion`, `dbo.Invoice`, `dbo.InvoiceItem` ($n\text{--}n$), `dbo.ReturnReceipt`, `dbo.ReturnReceiptItem` ($n\text{--}n$)
- **20 lớp Domain lõi** (`BaseEntity`, `BaseDocument`, `PersonBase`, `User`, `Drug`, `DrugUnitConversion`, `DrugCategory`, `Supplier`, `DrugBatch`, `ImportReceipt`, `ImportReceiptItem`, `DisposalReceipt`, `DisposalReceiptItem`, `SupplierDebtPayment`, `Customer`, `Promotion`, `Invoice`, `InvoiceItem`, `ReturnReceipt`, `ReturnReceiptItem`) + `RoleGuard` (3 vai trò: `Admin`, `WarehouseManager`, `Pharmacist`).
- **13 Controllers & 13 ADO.NET Repositories lõi**: `Auth`, `Dashboard`, `Users`, `Reports`, `Catalog`, `Batches`, `Imports`, `Disposals`, `DebtPayments`, `Customers`, `Promotions`, `Sales`, `Returns`.
- **13–14 trang React lõi** trên 1 `MainShellLayout` (`Login`, `Dashboard`, `DrugCatalog`, `SupplierCatalog`, `ImportReceipt`, `DrugBatchManagement`, `StockDisposal`, `SupplierDebtPayment`, `InventoryReports`, `CustomerCatalog`, `PromotionCatalog`, `PosCheckout`, `InvoiceManagement`, `ReturnExchange`, `RevenueProfitReport`, `UserManagement`).
- **4 mẫu GoF đủ 3 nhóm + 2 điểm Live OCP**:
  1. `Factory Method`: `ReportExporterFactory`, `IReportExporter` (**Live OCP #1** — thêm `CsvReportExporter` trong `PharmacyComposition.cs`).
  2. `Facade`: `PharmacyCheckoutFacade` (cầu nối ACID TV2 $\to$ TV1 qua `IInventoryService` & `SqlUnitOfWork`).
  3. `Strategy`: `IDiscountStrategy`, `DiscountStrategyResolver` (**Live OCP #2** — thêm `HolidayDiscountStrategy` trong `PharmacyComposition.cs`).
  4. `Observer`: `IPharmacyEventBus`, `PharmacyEventBus`, `LowStockAlertObserver`, `NearExpiryAlertObserver`, `DashboardMetricsObserver` (phát sau `Commit()`).
- **5 báo cáo `BC01–BC05`** (`.xlsx` & `.pdf`) + **3 đột biến Mutation Check** (`FefoAllocator`, `ProcurementService`, `StockDisposalService`) + **Call Stack 5 bước** (`SalesController` $\to$ `PharmacyCheckoutFacade` $\to$ `InventoryService` $\to$ `FefoAllocator` $\to$ `SqlUnitOfWork`).

---

## 3. Danh sách 11 Mục Ứng viên Rút gọn (Duyệt từng mục một)

> Cách dùng: Đánh dấu `[x] XÓA` hoặc `[x] GIỮ` ở từng mục, sau đó ra lệnh xóa theo từng mục hoặc từng nhóm.

### Mục 1 / 11 — Ca làm việc & Thu chi ca (`WorkShift`)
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

### Mục 2 / 11 — Thanh toán VietQR & Mẫu Builder (`VietQr`)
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

### Mục 3 / 11 — Đơn mẫu bác sĩ & Quét đơn AI OCR / QR / Barcode
- **Quyết định:** `[~] XÓA 1 PHẦN` *(Đã xóa toàn bộ phần **Quét đơn AI OCR / QR**: `GeminiPrescriptionOcrProvider`, `PrescriptionScanService`, `PrescriptionQrParserStrategies`, `PrescriptionScannerModal`, cấu hình `GeminiAi` & tests; giữ lại `PrescriptionTemplate` và `BarcodeScannerPanel`)* | `[ ] GIỮ phần còn lại`
- **Khối lượng:** **22 tệp / 4.613 dòng** + 2 bảng (`PrescriptionTemplate`, `PrescriptionTemplateItem`) + **5 gói npm nặng**.
- **Danh sách tệp xóa:**
  - `src/Pharmacy.Sales/Domain/PrescriptionTemplate.cs`, `PrescriptionTemplateItem.cs`
  - `src/Pharmacy.Sales/Contracts/IPrescriptionOcrProvider.cs`, `Patterns/PrescriptionQrParserStrategies.cs`
  - `src/Pharmacy.Sales/Repositories/IPrescriptionTemplateRepository.cs`
  - `src/Pharmacy.Sales/Services/PrescriptionTemplateService.cs`, `PrescriptionScanService.cs`, `PrescriptionScanModels.cs`, `PrescriptionDrugMatcher.cs`
  - `src/Pharmacy.Infrastructure/Ai/GeminiPrescriptionOcrProvider.cs`, `Repositories/Sales/SqlPrescriptionTemplateRepository.cs`
  - `src/Pharmacy.WebApi/Controllers/Sales/PrescriptionTemplatesController.cs`
  - `src/pharmacy-web/src/features/sales/PrescriptionScannerModal.tsx`, `BarcodeScannerPanel.tsx`, `features/sales/scanner/*` (4 tệp), `features/inventory/BarcodeLabelModal.tsx`, `lib/cameraUtils.ts`
  - `tests/Pharmacy.UnitTests/Sales/DoctorAndPrescriptionTemplateTests.cs`, `PrescriptionScanTests.cs`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `SalesController.cs`, `PharmacyComposition.cs`, `PosCheckoutPage.tsx`, `DrugCatalogPage.tsx`, `package.json` (gỡ `@zxing/browser`, `@zxing/library`, `jsqr`, `pdfjs-dist`, `qrcode.react`).
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng.** Thông tin đơn kê `Rx` vẫn lưu và kiểm tra hợp lệ trực tiếp trên `Invoice` (`BR07`).

---

### Mục 4 / 11 — Bảng giá động (`PriceBook`)
- **Quyết định:** `[ ] XÓA` | `[ ] GIỮ`
- **Khối lượng:** **7 tệp / 1.447 dòng** + 2 bảng (`PriceBook`, `PriceBookItem`).
- **Danh sách tệp xóa:**
  - `src/Pharmacy.Sales/Domain/PriceBook.cs`, `PriceBookItem.cs`, `Repositories/IPriceBookRepository.cs`, `Services/PriceBookService.cs`
  - `src/Pharmacy.Infrastructure/Repositories/Sales/SqlPriceBookRepository.cs`
  - `src/Pharmacy.WebApi/Controllers/Sales/PriceBooksController.cs`
  - `tests/Pharmacy.UnitTests/Sales/CommercialGapsTests.cs` *(tách giữ lại các ca kiểm tra `Invoice` nếu cần, bỏ phần `PriceBook`)*
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `PharmacyComposition.cs`, `01_CreateSchema_3NF.sql` (gần như độc lập hoàn toàn).
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng.** Giá bán & khuyến mãi đã có `Drug.SalePrice` + `Promotion` + `IDiscountStrategy`.

---

### Mục 5 / 11 — Trả hàng NCC & Kiểm kê điều chỉnh tồn (`SupplierReturn` & `StockAdjustment`)
- **Quyết định:** `[ ] XÓA` | `[ ] GIỮ`
- **Khối lượng:** **21 tệp / 4.123 dòng** + 4 bảng (`SupplierReturnReceipt`, `SupplierReturnReceiptItem`, `StockAdjustmentReceipt`, `StockAdjustmentItem`).
- **Danh sách tệp xóa:**
  - `Database/16_UpgradeBranch3Inventory.sql`
  - `src/Pharmacy.Inventory/Domain/SupplierReturnReceipt.cs`, `SupplierReturnReceiptItem.cs`, `StockAdjustmentReceipt.cs`, `StockAdjustmentItem.cs`
  - `src/Pharmacy.Inventory/Repositories/ISupplierReturnRepository.cs`, `IStockAdjustmentRepository.cs`
  - `src/Pharmacy.Inventory/Services/SupplierReturnService.cs`, `StockDisposalService.StockCount.cs`
  - `src/Pharmacy.Infrastructure/Repositories/Inventory/SqlSupplierReturnRepository.cs`, `SqlStockAdjustmentRepository.cs`
  - `src/Pharmacy.WebApi/Controllers/Inventory/SupplierReturnsController.cs`
  - `src/pharmacy-web/src/features/inventory/supplier-returns/*` (5 tệp), `features/inventory/disposal/StockAdjustmentModal.tsx`, `StockCountPanel.tsx`
  - `tests/Pharmacy.UnitTests/Inventory/SupplierReturnTests.cs`, `Branch3InventoryUpgradesTests.cs`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `StockDisposalService.cs`, `StockDisposalModels.cs`, `DisposalsController.cs`, `ImportReceiptPage.tsx` (bỏ tab Trả hàng NCC), `StockDisposalPage.tsx` (bỏ tab Kiểm kê), `PharmacyComposition.cs`.
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng.** TV1 đã đủ 2 luồng Master-Detail cốt lõi là `ImportReceipt` và `DisposalReceipt`; TV2 đã có `ReturnReceipt` (Đổi trả khách hàng).

---

### Mục 6 / 11 — Dự báo nhu cầu, Tra cứu thuốc quốc gia & Nhóm phụ
- **Quyết định:** `[~] XÓA 1 PHẦN` *(Đã xóa hoàn toàn phần **Dự báo nhu cầu & Xả kho**: `SmartReorderForecastService.cs`, `ForecastAndClearancePage.tsx`, endpoints & tests)* | `[ ] GIỮ phần còn lại`
- **Khối lượng:** **8 tệp / 1.412 dòng** + các bảng nhóm/dự phòng (`SupplierGroup`, `CustomerGroup`, `CustomerDebtPayment`, `PurchaseOrder`, `PurchaseOrderItem`).
- **Danh sách tệp xóa:**
  - `src/Pharmacy.Sales/Services/SmartReorderForecastService.cs`
  - `src/Pharmacy.Infrastructure/FileServices/NationalDrugReferenceProvider.cs`
  - `src/Pharmacy.WebApi/BackgroundServices/GppAutoEnrichmentHostedService.cs`
  - `src/Pharmacy.Inventory/Domain/SupplierGroup.cs`, `src/Pharmacy.Sales/Domain/CustomerGroup.cs`
  - `src/pharmacy-web/src/features/sales/ForecastAndClearancePage.tsx`
  - `src/pharmacy-web/src/features/inventory/catalog/NationalDrugRefModal.tsx`, `features/inventory/suppliers/SupplierGroupModal.tsx`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `CatalogService.cs`, `CatalogController.cs`, `Supplier.cs`, `ISupplierRepository.cs`, `SqlSupplierRepository.cs`, `Customer.cs`, `CustomerService.cs`, `ICustomerRepository.cs`, `SqlCustomerRepository.cs`, `ReportsController.cs`, `PharmacyComposition.cs`, `App.tsx`, `MainShellLayout.tsx`, `ClinicalSafetyAndForecastTests.cs` (giữ phần `ClinicalSafety`, bỏ phần `Forecast`).
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng** — thậm chí giúp giảm tỷ lệ bảng danh mục đơn xuống sâu dưới ngưỡng $\le 40\%$ (Khóa chặn 2).

---

### Mục 7 / 11 — Sao lưu / Phục hồi & Google Drive (`BackupRestore`)
- **Quyết định:** `[x] XÓA (Đã hoàn tất)` | `[ ] GIỮ`
- **Khối lượng:** **16 tệp / 2.704 dòng**.
- **Danh sách tệp xóa:**
  - `Database/09_AddSecurityAuditBackupSettings.sql`, `Database/10_AddGoogleDriveBackupSettings.sql`
  - `src/Pharmacy.Infrastructure/Config/BackupEncryptionHelper.cs`, `BackupRestoreDtos.cs`, `BackupRestoreService.cs`, `BackupRetentionPolicyHelper.cs`, `BackupSqlExecutor.cs`, `GoogleDriveBackupStorage.cs`
  - `src/pharmacy-web/src/features/system/BackupRestorePage.tsx`, `BackupRestorePanel.tsx`, `features/system/backup/*` (5 tệp)
  - `tests/Pharmacy.UnitTests/System/SecurityAuditBackupTests.cs`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `SystemSettingsController.cs` (hoặc xóa cùng Mục 9), `PharmacyComposition.cs`, `App.tsx`, `MainShellLayout.tsx`.
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng.** Rubric chỉ yêu cầu script `ResetDatabase.ps1` tái lập CSDL 1-click và đóng gói Clean-Room $\le 3$ phút.

---

### Mục 8 / 11 — Ma trận phân quyền động trên UI (`RbacMatrix`)
- **Quyết định:** `[ ] XÓA` | `[ ] GIỮ`
- **Khối lượng:** **14 tệp / 1.790 dòng** + bảng `RbacMatrix`.
- **Danh sách tệp xóa:**
  - `src/Pharmacy.Shared/Contracts/IRbacMatrixRepository.cs`
  - `src/Pharmacy.Infrastructure/Config/RbacMatrixProvider.cs`, `RbacMatrixService.cs`, `Repositories/System/SqlRbacMatrixRepository.cs`
  - `src/Pharmacy.WebApi/Controllers/System/RbacMatrixController.cs`, `Middleware/RbacMatrixActionFilter.cs`
  - `src/pharmacy-web/src/features/system/PermissionManagementPage.tsx`, `useRbacMatrix.ts`, `features/system/permissions/*` (5 tệp)
  - `tests/Pharmacy.UnitTests/System/RbacMatrixServiceTests.cs`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `Program.cs` (bỏ `RbacMatrixActionFilter`), `PharmacyComposition.cs`, `RoleRouteGuard.tsx` (chỉ kiểm tra theo `allowedRoles` của 3 vai trò), `App.tsx`, `MainShellLayout.tsx`.
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng** — phân quyền RBAC 3 vai trò (`Admin`, `WarehouseManager`, `Pharmacist`) vẫn được `RoleGuard.RequireRoles(...)` chặn chặt tại tầng BLL/Service và kiểm chứng bằng HTTP `403` trong `WebApi.Tests` (đạt đúng Tiêu chí 3.3 & 5.2).

---

### Mục 9 / 11 — Cấu hình động DB, AuditLog DB & OTP quên mật khẩu
- **Quyết định:** `[ ] XÓA` | `[ ] GIỮ`
- **Khối lượng:** **30 tệp / 4.978 dòng** + 2 bảng (`SystemSetting`, `SystemAuditLog`).
- **Danh sách tệp xóa:**
  - `Database/05_AddSystemSetting.sql`, `06_AddPharmacyProfileSettings.sql`, `08_AddPrintAndPeripheralSettings.sql`, `08_AddSalesPricingTaxSettings.sql`
  - `src/Pharmacy.Shared/Contracts/ISystemSettingRepository.cs`, `IAuditLogService.cs`
  - `src/Pharmacy.Infrastructure/Config/AuditLogService.cs`, `SystemSettingDtos.cs`, `SystemSettingKeys.cs`, `SystemSettingService.cs`, `SystemSettingSnapshotBuilder.cs`, `SystemSettingValidator.cs`, `SystemSettingWriteMapper.cs`, `Repositories/System/SqlSystemSettingRepository.cs`
  - `src/Pharmacy.Sales/Services/AuthSecurityModels.cs`, `AuthSecurityTracker.cs`, `AuthUserService.PasswordAndOtp.cs`, `InMemoryPasswordResetOtpStore.cs`, `PasswordResetOtpContracts.cs`
  - `src/Pharmacy.WebApi/Controllers/System/SystemSettingsController.cs`
  - `src/pharmacy-web/src/features/system/SystemSettingsPage.tsx`, `AuditLogPanel.tsx`, `usePharmacyProfile.ts`, `usePrintSettings.ts`, `features/system/settings/{PrintPeripheralsPreview,SettingFieldRenderer,settingsMetadata,useSystemSettings}.*`, `features/auth/ForgotPasswordModal.tsx`
  - `tests/Pharmacy.UnitTests/System/SystemSettingServiceTests.cs`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `SystemConfigProvider.cs` (rút gọn chỉ đọc từ `PharmacyAppConfig` / `appsettings.json` — chuẩn **1 hệ cấu hình ngoài duy nhất** ở Tiêu chí 2.3), `AuthUserService.cs`, `AuthController.cs`, `PharmacyComposition.cs`, `LoginPage.tsx`, `App.tsx`, `MainShellLayout.tsx`.
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng.** Ngược lại giúp `appsettings.json` là nguồn cấu hình ngoài duy nhất, cực kỳ dễ giải thích khi vấn đáp Tiêu chí 2.3.

---

### Mục 10 / 11 — SSE Realtime & Import Excel danh mục
- **Quyết định:** `[ ] XÓA` | `[ ] GIỮ`
- **Khối lượng:** **8 tệp / 2.123 dòng**.
- **Danh sách tệp xóa:**
  - `src/Pharmacy.WebApi/Controllers/System/EventsController.cs`, `Services/RealtimeEventBroadcaster.cs`, `Services/CatalogImportCoordinator.cs`
  - `src/Pharmacy.Infrastructure/FileServices/{CustomerCatalogFileService,DrugCatalogFileService,ImportReceiptFileService,SupplierCatalogFileService}.cs`
  - `src/pharmacy-web/src/context/AlertStreamContext.tsx`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `Program.cs`, `PharmacyComposition.cs`, `CatalogController.cs`, `CustomersController.cs`, `ImportsController.cs`, `App.tsx`, `DrugCatalogPage.tsx`, `SupplierCatalogPage.tsx`, `CustomerCatalogPage.tsx`, `ImportReceiptPage.tsx`.
- **Ảnh hưởng điểm 10/10:** **Không ảnh hưởng.** Mẫu `Observer` vẫn hoạt động đầy đủ qua `IPharmacyEventBus` + 3 Observer nội bộ (`LowStockAlertObserver`, `NearExpiryAlertObserver`, `DashboardMetricsObserver`).

---

### Mục 11 / 11 — Khung mẫu Excel tùy biến (`ExcelReportTemplate`)
- **Quyết định:** `[ ] XÓA` | `[ ] GIỮ` *(Điểm cần cân nhắc riêng)*
- **Khối lượng:** **11 tệp / 1.940 dòng**.
- **Danh sách tệp xóa (nếu chọn XÓA):**
  - `src/Pharmacy.Shared/Contracts/IExcelReportTemplateProvider.cs`, `Contracts/Dtos/ExcelReportTemplateDtos.cs`
  - `src/Pharmacy.Infrastructure/Exporters/DefaultExcelTemplateBuilder.cs`, `FileSystemExcelReportTemplateProvider.cs`
  - `src/Pharmacy.WebApi/Controllers/System/ExcelReportTemplateController.cs`
  - `src/pharmacy-web/src/features/system/settings/ExcelReportTemplatePanel.tsx`, `features/system/settings/excelTemplate/*` (4 tệp)
  - `tests/Pharmacy.UnitTests/ExcelReportTemplateTests.cs`
- **Điểm dính líu cần gỡ (`[MODIFY]`):** `ExcelReportExporter.cs` (rút gọn thành xuất thẳng `.xlsx` bằng `ClosedXML`), `InventoryReportsPage.tsx` / `RevenueProfitReportPage.tsx` (bỏ nút link tới trang cấu hình mẫu), `PharmacyComposition.cs`, `WebApiEndpointsIntegrationTests.cs`.
- **Lưu ý quyết định:**
  - Nếu **XÓA**: code xuất Excel cực ngắn gọn, không phụ thuộc `SystemSettingsPage`.
  - Nếu **GIỮ**: giữ 1 tab nhỏ hoặc API `ExcelReportTemplateController` làm điểm cộng DIP (`IExcelReportTemplateProvider`) cho `BC01–BC05`.

---

## 4. Thứ tự Thực thi Khuyến nghị & Lệnh Kiểm chứng

Khi bạn đã chốt danh sách các mục cần xóa, quá trình thực thi nên chia làm **4 pha tuần tự**:

1. **Pha 1 — Xóa các module ít phụ thuộc trước:** Mục 4 (`PriceBook`) $\to$ Mục 2 (`VietQr`) $\to$ Mục 3 (`PrescriptionTemplate`/OCR/QR) $\to$ Mục 6 (`Forecast`/`NationalDrug`/Groups) $\to$ Mục 7 (`BackupRestore`).
2. **Pha 2 — Xóa các module có gắn vào luồng lõi:** Mục 1 (`WorkShift`) $\to$ Mục 5 (`SupplierReturn`/`StockAdjustment`) $\to$ Mục 8 (`RbacMatrix`) $\to$ Mục 9 (`SystemSettings`/`AuditLog`/`OTP`) $\to$ Mục 10 (`SSE`/`FileServices`) $\to$ Mục 11 (`ExcelReportTemplate` nếu chọn xóa).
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
