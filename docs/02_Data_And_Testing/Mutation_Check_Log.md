# BIÊN BẢN DIỄN TẬP MUTATION CHECK — PHÂN HỆ KHO (TV1) & BÁN THUỐC (TV2)

> **Cập nhật gần nhất**: `30/11/2026` · **Nhánh kiểm thử**: `main`  
> **Tiêu chí đáp ứng**: Tiêu chí `5.3` & **Khóa 4 (`Grading_Guide.pdf`)** — Diệt `7/7` đột biến thật (`3/3` TV1 + `4/4` TV2) bằng chính bộ kiểm thử tự động, không bỏ qua/lỏng assertion; sau khi hoàn nguyên mã nguồn C# sạch, chạy lại toàn bộ Solution đạt **73 / 73 PASS (`100%`)**.

---

## 1. KẾT QUẢ TIÊM & DIỆT 3 ĐỘT BIẾN THẬT TRÊN CODE TV1 (`26/11/2026`)

| STT | Đột biến tiêm thử (Mutant) | Tệp nguồn | Ca kiểm thử bắt FAIL đỏ | Thông báo lỗi thực tế quan sát được | Trạng thái hoàn nguyên |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TV1-#1** | Đổi `totalAvailable >= requestedQuantity` thành `totalAvailable > requestedQuantity` (sai biên bằng) | [FefoAllocator.cs](../../src/Pharmacy.Inventory/Services/FefoAllocator.cs#L38) | `UT05_Allocate_WhenSplittingAcrossTwoBatchesAtExactTotalBoundary_ShouldFollowFefoAndDepleteBoth` | `InsufficientStockException : Thuốc mã #4 không đủ tồn kho khả dụng (yêu cầu: 40, khả dụng: 40).` *(Exit code: `1`)* | Đã hoàn nguyên sạch |
| **TV1-#2** | Tạm comment dòng `_uow.Rollback();` trong `ApproveImport` khi lỗi cập nhật công nợ NCC | [ProcurementService.cs](../../src/Pharmacy.Inventory/Services/ProcurementService.cs#L149) | `IT05_ApproveImportWithFaultInSupplierDebtUpdate_ShouldRollbackTransactionCleanly` | `Assert.False() Failure — Expected: False, Actual: True` tại `Assert.False(uow.HasActiveTransaction)` *(giao dịch bị treo không rollback)* *(Exit code: `1`)* | Đã hoàn nguyên sạch |
| **TV1-#3** | Tạm comment dòng `RoleGuard.RequireRoles(_userContext, UserRole.Admin);` trong `ApproveDisposal` (`BR04`) | [StockDisposalService.cs](../../src/Pharmacy.Inventory/Services/StockDisposalService.cs#L106) | `IT09_DirectServiceCallsWithoutRequiredRole_ShouldThrowUnauthorizedAndLeaveDbUnchanged` | `Assert.Throws() Failure: No exception was thrown (Expected: UnauthorizedAccessDomainException)` *(Exit code: `1`)* | Đã hoàn nguyên sạch |

---

## 2. KẾT QUẢ TIÊM & DIỆT 4 ĐỘT BIẾN THẬT TRÊN CODE TV2 (`30/11/2026`)

| STT | Đột biến tiêm thử (Mutant) | Tệp nguồn | Ca kiểm thử bắt FAIL đỏ | Thông báo lỗi thực tế quan sát được | Trạng thái hoàn nguyên |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TV2-#1** | Đổi `elapsedDays > DefaultValidityDays` (`> 5`) thành `elapsedDays >= DefaultValidityDays` (`>= 5`) trong `IsExpired` (gọi bởi `IsValidForDispensing`, `BR06`) | [Prescription.cs](../../src/Pharmacy.Sales/Domain/Prescription.cs#L176) | `UT15_DonThuoc_IsValidForDispensing_Enforces5DayBoundary` | `Assert.False() Failure — Expected: False, Actual: True` tại `PrescriptionTests.cs:46` *(ngày thứ 5 hợp lệ bị tính sai là quá hạn)* *(Exit code: `1`)* | Đã hoàn nguyên sạch |
| **TV2-#2** | Tạm comment dòng `_uow.Rollback();` trong `CompleteSale` khi phát sinh lỗi giao dịch | [PharmacyCheckoutFacade.cs](../../src/Pharmacy.Sales/Patterns/PharmacyCheckoutFacade.cs#L302) | `UT20_CompleteSale_WhenMockedInventoryThrowsInsufficientStock_NeverSavesInvoiceAndRollsBack` & `IT04_CompleteSale_WhenFaultInjectedAtLoyaltyStep_RollsBackTv1StockAndLeavesZeroOrphanRecords` | **UT20**: `Moq.MockException : Expected invocation on the mock once, but was 0 times: u => u.Rollback()` (`PharmacyCheckoutFacadeTests.cs:202`); **IT04**: `Assert.False() Failure — Expected: False, Actual: True` (`SalesAcidRollbackIntegrationTests.cs:156`, giao dịch SQL bị treo chưa rollback) *(Exit code: `1`)* | Đã hoàn nguyên sạch |
| **TV2-#3** | Tạm tắt lớp chặn quyền Admin khi hủy hóa đơn `CancelInvoice` (`BR09`)* | [SalesService.cs](../../src/Pharmacy.Sales/Services/SalesService.cs#L145) *(+ chuỗi phòng vệ sâu [PharmacyCheckoutFacade.cs](../../src/Pharmacy.Sales/Patterns/PharmacyCheckoutFacade.cs#L351), [Invoice.cs](../../src/Pharmacy.Sales/Domain/Invoice.cs#L302))* | `IT10_RbacAtServiceLayer_EnforcesAdminPharmacistAndWarehouseManagerPermissionsDirectly` | `Assert.Throws() Failure: No exception was thrown — Expected: typeof(Pharmacy.Shared.Exceptions.UnauthorizedAccessDomainException)` tại `ConsolidatedReportAndRbacIntegrationTests.cs:98` *(Exit code: `1`)* | Đã hoàn nguyên sạch cả 3 tệp |
| **TV2-#4** | Tạm comment dòng `_inventoryService.DeductSpecificBatchStock(...)` trong `CancelReturn` (`BR15`) | [ReturnExchangeService.cs](../../src/Pharmacy.Sales/Services/ReturnExchangeService.cs#L351) | `UT33_ReturnExchangeService_CancelReturn_ReversesRestockedStockRollsBackOnFaultAndGuardsBatchBounds` & `IT13_ReturnExchange_EndToEndRestoreTv1StockFaultRollbackAndRbacEnforcedOnRealDb` | **UT33**: `Assert.NotNull() Failure: Value is null` (`ReturnExchangeTests.cs:314`, không phát lệnh trừ ngược lô TV1); **IT13**: `Assert.Equal() Failure — Expected: 65, Actual: 67` (`SalesReturnAndPromotionIntegrationTests.cs:188`, tồn kho Lô `#1` bị dư 2 đơn vị do không hoàn ngược kho) *(Exit code: `1`)* | Đã hoàn nguyên sạch |

> \* **Ghi nhận phòng vệ nhiều lớp (Defense-in-Depth) ở TV2-#3**: Khi chỉ comment riêng `RoleGuard.RequireRoles(_userContext, UserRole.Admin);` tại `SalesService.cs:145`, `IT10` vẫn được 2 lớp phía dưới (`PharmacyCheckoutFacade.cs:351` và `Invoice.Cancel` tại `Invoice.cs:302`) chặn an toàn. Khi tạm tắt toàn bộ chuỗi chặn quyền Admin trên luồng `CancelInvoice`, `IT10` lập tức bắt FAIL đỏ tại dòng 98 (`Expected: UnauthorizedAccessDomainException`).

---

## 3. XÁC NHẬN SAU HOÀN NGUYÊN TOÀN SOLUTION

- Mã nguồn C# bị tiêm đột biến (`src/Pharmacy.Sales/`, `src/Pharmacy.Inventory/`, `src/Pharmacy.Shared/`, `src/Pharmacy.Infrastructure/`, `src/Pharmacy.WebApi/`): **hoàn nguyên sạch (`git diff` rỗng `0` dòng)**.
- Kết quả chạy lại toàn bộ Solution (`dotnet build PharmacyManagement.sln -c Release` & `dotnet test PharmacyManagement.sln -c Release -m:1`):
  - **Build**: `0 Warning(s)`, `0 Error(s)`.
  - **`Pharmacy.UnitTests`**: **49 / 49 PASS** (`UT01–UT36`, Headless không cần SQL Server).
  - **`Pharmacy.IntegrationTests`**: **15 / 15 PASS** (`IT01–IT15`, SQL Server thật `.\SQLEXPRESS`).
  - **`Pharmacy.WebApi.Tests`**: **9 / 9 PASS** (`5` test lõi + `4` test E2E Sales TV2 trong `SalesWebApiEndpointsTests.cs`).
  - **Tổng hợp toàn Solution**: **73 / 73 PASS (`100%`)**, diệt **7 / 7** đột biến thật (**3/3 TV1 + 4/4 TV2**).
