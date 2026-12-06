# Kế hoạch Deep Refactor — PharmacyManagement

## Mục tiêu & Ngưỡng kích thước
Đưa các file đang quá dài về mức dễ đọc, mỗi file một trách nhiệm rõ ràng:
- **Ngưỡng mục tiêu**: **<= 300–400 dòng/file** cho cả **Backend C#** (6 file > 500 dòng) và **Frontend TSX** (12 file > 600 dòng).
- **Giữ nguyên 100% hành vi, route API, JSON contract và chữ ký public/DI** để bảo toàn toàn bộ 166 unit tests hiện có.

---

## Quy tắc Chú thích (Phong cách sinh viên — Ngắn gọn, Đúng trọng tâm)
1. **Xóa chú thích thừa**: loại bỏ các comment giải thích điều hiển nhiên (`// khởi tạo biến`, `// trả về kết quả`) và các block XML `<summary>` quá dài lặp lại tên hàm/tham số.
2. **Chỉ chú thích ngắn (1 dòng `// ...`) tại chỗ quan trọng**:
   - Ranh giới ACID transaction (`// Mở transaction để trừ kho + lưu hóa đơn cùng lúc`).
   - Điểm áp dụng Design Pattern (`// Strategy: tính giảm giá theo hạng thẻ/CTKM`, `// Observer: phát sự kiện sau khi commit`).
   - Quy tắc nghiệp vụ dễ quên (`// FEFO: ưu tiên lô hết hạn sớm nhất`, `// BR09: chỉ Admin được hủy trong thời hạn cho phép`).

---

## Lộ trình Tổng quan

```mermaid
flowchart LR
    D0["Đợt 0: Dọn docs/ thừa"] --> D1["Đợt 1: 6 file C# > 500 dòng"]
    D1 --> D2["Đợt 2: 4 trang TSX > 1.000 dòng"]
    D2 --> D3["Đợt 3: 8 trang TSX 600–1.000 dòng"]
```

---

## Đợt 0 — Dọn dẹp tài liệu không dùng tới trong `docs/`
- **Xóa file rác build LaTeX trong `docs/slide/`**: `main.aux`, `main.fdb_latexmk`, `main.fls`, `main.log`, `main.nav`, `main.out`, `main.snm`, `main.toc`, `main.vrb`, `references.bib` (0 byte). *Giữ lại*: `main.pdf`, `main.tex`, `preamble.sty`, `chapters/`, `figures/`.
- **Xóa `docs/ui/stitch_pharmacy_management_system_ui.zip`**: gói mockup UI cũ không còn dùng.
- **Xóa `docs/baocao/`**: đang chứa báo cáo LaTeX + ảnh sóng cache (`kb1_cold_miss_wave.png`...) của môn khác cùng các file rác build LaTeX, không thuộc dự án PharmacyManagement *(xác nhận lại trước khi xóa nếu cần giữ)*.
- **Giữ nguyên**: `docs/Diagrams/`, `docs/require/`, `docs/anh_test/`, `docs/OOP_STUDY_GUIDE.md`, `docs/REFACTOR_PLAN.md`, và nguồn slide + `docs/slide/main.pdf`.

---

## Đợt 1 — 6 file Backend C# > 500 dòng
**Kỹ thuật áp dụng**: Kết hợp — tách logic độc lập thành helper/collaborator class (đúng **SRP**, không làm vỡ constructor DI), và tách riêng các bảng khai báo/DTO/metadata dài sang file riêng.

| File hiện tại | Số dòng | Các file sau khi tách (mục tiêu <= 350 dòng/file) |
| :--- | :---: | :--- |
| [SystemSettingService.cs](../src/Pharmacy.Infrastructure/Config/SystemSettingService.cs) | 1.365 | `SystemSettingKeys.cs` (~120) • `SystemSettingValidator.cs` (~260) • `SystemSettingSnapshotBuilder.cs` (~380) • `SystemSettingService.cs` (~160) |
| [BackupRestoreService.cs](../src/Pharmacy.Infrastructure/Config/BackupRestoreService.cs) | 1.106 | `BackupRestoreDtos.cs` (~65) • `BackupEncryptionHelper.cs` (~160, giữ wrapper static nếu test gọi) • `BackupSqlExecutor.cs` (~250) • `BackupRetentionPolicyHelper.cs` (~130) • `BackupRestoreService.cs` (~300) |
| [PharmacyCheckoutFacade.cs](../src/Pharmacy.Sales/Patterns/PharmacyCheckoutFacade.cs) | 826 | `CheckoutModels.cs` (~45) • `CheckoutValidationHelper.cs` (~140) • `CheckoutDiscountApplier.cs` (~150) • `PharmacyCheckoutFacade.cs` (~280) |
| [AuthUserService.cs](../src/Pharmacy.Sales/Services/AuthUserService.cs) | 662 | `AuthSecurityModels.cs` (~25) • `AuthUserService.PasswordAndOtp.cs` (~180) • `AuthUserService.UserManagement.cs` (~220) • `AuthUserService.cs` (~200) |
| [ReturnExchangeService.cs](../src/Pharmacy.Sales/Services/ReturnExchangeService.cs) | 515 | `ReturnExchangeModels.cs` (~40) • tách helper tính toán/validate trong `ReturnExchangeService.cs` (~320) |
| [StockDisposalService.cs](../src/Pharmacy.Inventory/Services/StockDisposalService.cs) | 509 | `StockDisposalModels.cs` (~55) • `StockCountEvaluator.cs` (~150) • `StockDisposalService.cs` (~260) |

---

## Đợt 2 — 4 trang Frontend > 1.000 dòng
**Kỹ thuật áp dụng**: Tách theo thư mục con `features/<domain>/<feature>/` gồm `types.ts` + custom hook quản lý state/API + 2–4 sub-component UI (Form, Table, Modal, Panel), giữ file Page chính **<= 300 dòng** và giữ nguyên import trong `App.tsx`.

| File hiện tại | Số dòng | Thư mục con & các file tách mới |
| :--- | :---: | :--- |
| [PosCheckoutPage.tsx](../src/pharmacy-web/src/features/sales/PosCheckoutPage.tsx) | 1.659 | `features/sales/pos/`: `usePosCheckout.ts`, `PosDrugSearchPanel.tsx`, `PosCartPanel.tsx`, `PosCustomerPromoPanel.tsx`, `PosPaymentPanel.tsx`, `PosHistoryTab.tsx` (cùng `posTypes.ts`, `PosReceiptModal.tsx` đã có) |
| [StockDisposalPage.tsx](../src/pharmacy-web/src/features/inventory/StockDisposalPage.tsx) | 1.382 | `features/inventory/disposal/`: `disposalTypes.ts`, `useStockDisposal.ts`, `DisposalDraftForm.tsx`, `StockCountPanel.tsx`, `DisposalHistoryTable.tsx` |
| [ImportReceiptPage.tsx](../src/pharmacy-web/src/features/inventory/ImportReceiptPage.tsx) | 1.147 | `features/inventory/imports/`: `importTypes.ts`, `useImportReceipt.ts`, `ImportLineEditor.tsx`, `ImportReceiptHistoryTable.tsx`, `ImportDetailModal.tsx` |
| [DrugCatalogPage.tsx](../src/pharmacy-web/src/features/inventory/DrugCatalogPage.tsx) | 1.138 | `features/inventory/catalog/`: `catalogTypes.ts`, `useDrugCatalog.ts`, `DrugFormPanel.tsx`, `NationalDrugRefModal.tsx` (cùng `CategoryManagerModal.tsx`, `UnitConversionModal.tsx` đã tách) |

---

## Đợt 3 — 8 trang Frontend 600–1.000 dòng
Áp dụng cùng khuôn mẫu `types.ts` + custom hook + 2–3 sub-component UI để đưa mỗi file về **<= 300–350 dòng**:
- [PurchaseOrderPage.tsx](../src/pharmacy-web/src/features/inventory/PurchaseOrderPage.tsx) (1.025 dòng) → `features/inventory/purchase/`
- [PromotionCatalogPage.tsx](../src/pharmacy-web/src/features/sales/PromotionCatalogPage.tsx) (985 dòng) → `features/sales/promotions/`
- [PrescriptionScannerModal.tsx](../src/pharmacy-web/src/features/sales/PrescriptionScannerModal.tsx) (970 dòng) → `features/sales/scanner/`
- [SupplierReturnPage.tsx](../src/pharmacy-web/src/features/inventory/SupplierReturnPage.tsx) (905 dòng) → `features/inventory/supplier-returns/`
- [SystemSettingsPage.tsx](../src/pharmacy-web/src/features/system/SystemSettingsPage.tsx) (804 dòng) → `features/system/settings/`
- [SupplierCatalogPage.tsx](../src/pharmacy-web/src/features/inventory/SupplierCatalogPage.tsx) (759 dòng) → `features/inventory/suppliers/`
- [UserManagementPage.tsx](../src/pharmacy-web/src/features/sales/UserManagementPage.tsx) (690 dòng) → `features/sales/users/`
- [InvoiceManagementPage.tsx](../src/pharmacy-web/src/features/sales/InvoiceManagementPage.tsx) (632 dòng) → `features/sales/invoices/`

---

## Kế hoạch Kiểm chứng (sau mỗi Đợt)
```powershell
dotnet build PharmacyManagement.sln --no-restore --verbosity minimal
dotnet test tests\Pharmacy.UnitTests\Pharmacy.UnitTests.csproj --no-build --verbosity minimal
Push-Location src\pharmacy-web; npx tsc --noEmit; npm run build; Pop-Location
```
- **Yêu cầu đạt**: `dotnet build` 0 lỗi/0 cảnh báo, `Pharmacy.UnitTests` **166/166 passed**, Frontend `tsc --noEmit` & `vite build` thành công.

---

## Trạng thái Hoàn thành (Đợt 0 → Đợt 3)
- **Đợt 0 (Dọn `docs/`)**: Đã xóa file build rác LaTeX trong `docs/slide/`, xóa `docs/ui/stitch_pharmacy_management_system_ui.zip` và `docs/baocao/`.
- **Đợt 1 (Backend C# — 6 file)**:
  - `SystemSettingService.cs`: 1.365 → **150 dòng** (`SystemSettingDtos.cs`, `SystemSettingKeys.cs`, `SystemSettingValidator.cs`, `SystemSettingWriteMapper.cs`, `SystemSettingSnapshotBuilder.cs`)
  - `BackupRestoreService.cs`: 1.106 → **410 dòng** (`BackupRestoreDtos.cs`, `BackupEncryptionHelper.cs`, `BackupRetentionPolicyHelper.cs`, `BackupSqlExecutor.cs`)
  - `PharmacyCheckoutFacade.cs`: 826 → **323 dòng** (`CheckoutModels.cs`, `CheckoutValidationHelper.cs`, `CheckoutDiscountApplier.cs`)
  - `AuthUserService.cs`: 662 → **153 dòng** (`AuthSecurityModels.cs`, `AuthUserService.PasswordAndOtp.cs`, `AuthUserService.UserManagement.cs`)
  - `ReturnExchangeService.cs`: 515 → **382 dòng** (`ReturnExchangeModels.cs`)
  - `StockDisposalService.cs`: 509 → **189 dòng** (`StockDisposalModels.cs`, `StockDisposalService.StockCount.cs`)
- **Đợt 2 (Frontend TSX > 1.000 dòng — 4 file)**:
  - `DrugCatalogPage.tsx`: 1.138 → **254 dòng** (`features/inventory/catalog/`)
  - `PosCheckoutPage.tsx`: 1.659 → **165 dòng** (`features/sales/pos/`)
  - `StockDisposalPage.tsx`: 1.382 → **115 dòng** (`features/inventory/disposal/`)
  - `ImportReceiptPage.tsx`: 1.147 → **101 dòng** (`features/inventory/imports/`)
- **Đợt 3 (Frontend TSX 600–1.025 dòng — 8 file)**:
  - `PurchaseOrderPage.tsx`: 1.025 → **233 dòng** (`features/inventory/purchase/`)
  - `PromotionCatalogPage.tsx`: 985 → **182 dòng** (`features/sales/promotions/`)
  - `PrescriptionScannerModal.tsx`: 970 → **67 dòng** (`features/sales/scanner/`)
  - `SupplierReturnPage.tsx`: 905 → **201 dòng** (`features/inventory/supplier-returns/`)
  - `SystemSettingsPage.tsx`: 804 → **294 dòng** (`features/system/settings/`)
  - `SupplierCatalogPage.tsx`: 759 → **238 dòng** (`features/inventory/suppliers/`)
  - `UserManagementPage.tsx`: 690 → **252 dòng** (`features/sales/users/`)
  - `InvoiceManagementPage.tsx`: 632 → **264 dòng** (`features/sales/invoices/`)
