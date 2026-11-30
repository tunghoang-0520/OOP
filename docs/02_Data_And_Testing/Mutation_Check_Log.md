# BIÊN BẢN DIỄN TẬP MUTATION CHECK — PHÂN HỆ KHO THUỐC (TV1)

> **Ngày kiểm định**: `26/11/2026` · **Nhánh kiểm thử**: `feat/tv1-tests`  
> **Tiêu chí đáp ứng**: Tiêu chí `5.3` & **Khóa 4 (`Grading_Guide.pdf`)** — Diệt `3/3` đột biến thật bằng chính bộ kiểm thử tự động, không bỏ qua/lỏng assertion, sau khi hoàn nguyên chạy lại đạt **100% PASS**.

---

## 1. KẾT QUẢ TIÊM & DIỆT 3 ĐỘT BIẾN THẬT TRÊN CODE TV1

| STT | Đột biến tiêm thử (Mutant) | Tệp nguồn | Ca kiểm thử bắt FAIL đỏ | Thông báo lỗi thực tế quan sát được | Trạng thái hoàn nguyên |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **#1** | Đổi `totalAvailable >= requestedQuantity` thành `totalAvailable > requestedQuantity` (sai biên bằng) | [FefoAllocator.cs](../../src/Pharmacy.Inventory/Services/FefoAllocator.cs#L38) | `UT05_Allocate_WhenSplittingAcrossTwoBatchesAtExactTotalBoundary_ShouldFollowFefoAndDepleteBoth` | `InsufficientStockException : Thuốc mã #4 không đủ tồn kho khả dụng (yêu cầu: 40, khả dụng: 40).` *(Exit code: `1`)* | Đã hoàn nguyên `git checkout -- src/` |
| **#2** | Tạm comment dòng `_uow.Rollback();` trong `ApproveImport` khi lỗi cập nhật công nợ NCC | [ProcurementService.cs](../../src/Pharmacy.Inventory/Services/ProcurementService.cs#L149) | `IT05_ApproveImportWithFaultInSupplierDebtUpdate_ShouldRollbackTransactionCleanly` | `Assert.False() Failure — Expected: False, Actual: True` tại `Assert.False(uow.HasActiveTransaction)` *(giao dịch bị treo không rollback)* *(Exit code: `1`)* | Đã hoàn nguyên `git checkout -- src/` |
| **#3** | Tạm comment dòng `RoleGuard.RequireRoles(_userContext, UserRole.Admin);` trong `ApproveDisposal` (`BR04`) | [StockDisposalService.cs](../../src/Pharmacy.Inventory/Services/StockDisposalService.cs#L106) | `IT09_DirectServiceCallsWithoutRequiredRole_ShouldThrowUnauthorizedAndLeaveDbUnchanged` | `Assert.Throws() Failure: No exception was thrown (Expected: UnauthorizedAccessDomainException)` *(Exit code: `1`)* | Đã hoàn nguyên `git checkout -- src/` |

---

## 2. XÁC NHẬN SAU HOÀN NGUYÊN

- `git diff -- src/`: **rỗng (`0` ký tự thay đổi trong mã nguồn sản phẩm)**.
- Kết quả tại thời điểm lập biên bản trên nhánh `feat/tv1-tests` (phần TV1):
  - `Pharmacy.UnitTests` (phần TV1): **21 / 21 PASS** (`0` Failed, `0` Skipped) — `491 ms` (Headless, không cần SQL Server).
  - `Pharmacy.IntegrationTests` (phần TV1): **5 / 5 PASS** (`0` Failed, `0` Skipped) — `26 s` (chạy trên `.\SQLEXPRESS` với `ResetDatabase.ps1`).
  - **Tổng TV1 tự động**: **26 / 26 PASS (`100%`)** covering đủ `UT01–UT10` và `IT01/03/05/08/09`.
- Trạng thái tổng hợp toàn Solution trên nhánh `main` hiện tại: **69 / 69 PASS (`100%`)** gồm **49** Unit Tests (`UT01–UT36`) + **15** Integration Tests (`IT01–IT15`) + **5** WebApi Integration Tests (`WT01–WT05`).
