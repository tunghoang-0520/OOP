# Ma trận Ca kiểm thử Chung & Đối chứng Số liệu Báo cáo (Test Matrix — 215/215 PASS)

> Đáp ứng trọn vẹn tiêu chí **`5.1`**, **`5.2`**, **`1.3`** của [Checklist_BTL_HTTTQL_v2026.md](Checklist_BTL_HTTTQL_v2026.md) và **5/5 Test Quality Gates** trong [huongdanchamdiem.md](huongdanchamdiem.md).  
> Toàn bộ đường dẫn trong tệp sử dụng đường dẫn tương đối trong kho mã nguồn.

---

## 1. Tổng quan & Kiểm định 5/5 Test Quality Gates

| Hạng mục | Định mức N2 (Nhóm 02 SV) | Thực tế dự án | Phân bổ theo phân hệ | Trạng thái |
| :--- | :---: | :---: | :--- | :---: |
| **Unit Tests Headless** (`tests/Pharmacy.UnitTests/`) | ≥ 18 ca (≥ 9/TV) | **198 ca** | `[TV1]`: **165** · `[TV2]`: **30** · `[Shared]`: **3** | Đạt vượt mức |
| **Integration Tests SQL thật** (`tests/Pharmacy.IntegrationTests/`) | ≥ 8 ca | **17 ca** | `[TV1]`: **7** · `[TV2↔TV1]`: **8** · `[Shared]`: **2** | Đạt vượt mức |
| **Tổng số ca kiểm thử** | ≥ 26 ca | **215 ca** | **0 Failed · 0 Skipped · 0 Warning** | **215/215 PASS** |

### Kiểm định 5/5 Test Quality Gates (`huongdanchamdiem.md`)

| Gate | Nội dung kiểm định | Bằng chứng thực tế trong mã kiểm thử | Kết quả |
| :---: | :--- | :--- | :---: |
| **G1** | Truy vết 2 chiều `A ↔ TC ↔ B` | Toàn bộ 215 ca (68 ca lõi + 130 ca TV1 mở rộng + 17 ca tích hợp) ánh xạ đầy đủ Yêu cầu/BR ↔ TC-ID ↔ Lớp/Hàm tại Mục 2 | **PASS** |
| **G2** | Chuẩn `AAA` & `F.I.R.S.T.` | `Pharmacy.UnitTests` dùng mốc thời gian cố định (`FixedDate`), 0 phụ thuộc SQL/mạng, chạy xong trong **111 ms** | **PASS** |
| **G3** | Assertion thực chất | `0` `[Ignore]`/`Skip`, `0` `catch {}` nuốt lỗi, tiền tệ kiểm tra chính xác bằng kiểu `decimal` | **PASS** |
| **G4** | Cô lập 100% qua Fake/Stub/Mock | `Pharmacy.UnitTests.csproj` không tham chiếu `Pharmacy.Infrastructure`; cả TV1 & TV2 đều mock/stub chéo Interface của nhau (Mục 3) | **PASS** |
| **G5** | Diệt đột biến (*Mutation Check*) | Sửa `>=`→`>` tại biên hạn dùng/tồn kho/công nợ, tắt `Rollback()`, bỏ `RoleGuard`, hoặc bỏ lọc `Status = 2` ở BC01–BC05 đều làm test chuyển FAIL đỏ ngay | **PASS** |

---

## 2. Ma trận truy vết 2 chiều `A ↔ TC ↔ B` (215 test case)

### 2.1. Unit Tests Headless — 198 ca (`tests/Pharmacy.UnitTests/`)

| TC-ID | Phân hệ | Yêu cầu / Quy tắc nghiệp vụ (A) | Lớp / Hàm kiểm thử (B) | Kỹ thuật kiểm thử | Tệp & tên hàm test |
| :---: | :---: | :--- | :--- | :--- | :--- |
| **UT-01** | `[TV1]` | BR03: Trừ đúng bằng tồn chuyển lô sang `Depleted` (`Qty = 0`) | `DrugBatch.DeductStock` | BVA / State | `Inventory/DrugBatchTests.cs` — `UT01_DeductStock_WhenQuantityEqualsStock_ShouldDepleteBatchToZero` |
| **UT-02** | `[TV1]` | BR03: Trừ vượt tồn +1 phải ném `InsufficientStockException` | `DrugBatch.DeductStock` | BVA / Exception | `Inventory/DrugBatchTests.cs` — `UT01_DeductStock_WhenQuantityExceedsStockByOne_ShouldThrowInsufficientStockException` |
| **UT-03** | `[TV1]` | BR03: HSD == ngày bán (`2026-12-01`) tự chuyển `Expired` & chặn bán | `DrugBatch.DeductStock` | BVA / State | `Inventory/DrugBatchTests.cs` — `UT02_DeductStock_WhenBatchExpiredOnOrBeforeSaleDate_ShouldThrowBusinessRuleExceptionAndMarkExpired("2026-12-01")` |
| **UT-04** | `[TV1]` | BR03: HSD < ngày bán (`2026-11-30`) tự chuyển `Expired` & chặn bán | `DrugBatch.DeductStock` | EP / State | `Inventory/DrugBatchTests.cs` — `UT02_DeductStock_WhenBatchExpiredOnOrBeforeSaleDate_ShouldThrowBusinessRuleExceptionAndMarkExpired("2026-11-30")` |
| **UT-05** | `[TV1]` | State Guard: cấm trừ kho lô `Expired` | `DrugBatch.DeductStock` | State Guard / Exception | `Inventory/DrugBatchTests.cs` — `UT02_DeductStock_WhenBatchIsDisposedOrExpired_ShouldThrowInvalidStateTransitionException(Expired, 10)` |
| **UT-06** | `[TV1]` | State Guard: cấm trừ kho lô `Disposed` | `DrugBatch.DeductStock` | State Guard / Exception | `Inventory/DrugBatchTests.cs` — `UT02_DeductStock_WhenBatchIsDisposedOrExpired_ShouldThrowInvalidStateTransitionException(Disposed, 0)` |
| **UT-07** | `[TV1]` | Hoàn tồn lô `Depleted` phục hồi trạng thái `Active` | `DrugBatch.RestoreStock` | State | `Inventory/DrugBatchTests.cs` — `UT03_RestoreStock_WhenValidOnDepletedBatch_ShouldRestoreAndReactivate` |
| **UT-08** | `[TV1]` | Cấm hoàn tồn vượt quá `InitialQuantity` | `DrugBatch.RestoreStock` | BVA / Exception | `Inventory/DrugBatchTests.cs` — `UT03_RestoreStock_WhenExceedingInitialQuantity_ShouldThrowBusinessRuleException` |
| **UT-09** | `[TV1]` | State Guard: cấm hoàn tồn lô `Disposed` | `DrugBatch.RestoreStock` | State Guard / Exception | `Inventory/DrugBatchTests.cs` — `UT03_RestoreStock_WhenBatchIsDisposed_ShouldThrowInvalidStateTransitionException` |
| **UT-10** | `[TV1]` | BR15: Trừ ngược hoàn kho chặn lô `Disposed`, thiếu tồn & xử lý biên `Depleted` | `DrugBatch.ReverseRestoredStock` | BVA / State Guard | `Inventory/DrugBatchTests.cs` — `ReverseRestoredStock_GuardsDisposedInsufficientStockAndDepletedBoundary` |
| **UT-11** | `[TV1]` | BR03: Phân bổ FEFO bỏ qua lô hết hạn, ưu tiên lô sớm nhất | `FefoAllocator.Allocate` | EP / FEFO | `Inventory/FefoAllocatorTests.cs` — `UT04_Allocate_WhenSingleEarliestSellableBatchSuffices_ShouldSkipExpiredAndDeductEarliest` |
| **UT-12** | `[TV1]` | BR03: Phân bổ FEFO tách đúng 2 lô tại biên bằng tổng tồn khả dụng | `FefoAllocator.Allocate` | BVA / FEFO | `Inventory/FefoAllocatorTests.cs` — `UT05_Allocate_WhenSplittingAcrossTwoBatchesAtExactTotalBoundary_ShouldFollowFefoAndDepleteBoth` |
| **UT-13** | `[TV1]` | BR03: Thiếu 1 ĐVT phải ném ngoại lệ, không mutate bất kỳ lô nào | `FefoAllocator.Allocate` | BVA / Exception / Atomicity | `Inventory/FefoAllocatorTests.cs` — `UT05_Allocate_WhenTotalAvailableIsShortByOne_ShouldThrowInsufficientStockWithoutMutatingAnyBatch` |
| **UT-14** | `[TV1]` | BR01: HSD == NSX (`2026-06-01`) không hợp lệ | `ImportReceipt.AddLineItem` | BVA / Exception | `Inventory/ImportReceiptAndPatternsTests.cs` — `UT06_AddLineItem_WhenExpiryOnOrBeforeMfgDate_ShouldThrowValidationDomainException("2026-06-01", "2026-06-01")` |
| **UT-15** | `[TV1]` | BR01: HSD < NSX (`2026-05-30` < `2026-06-01`) không hợp lệ | `ImportReceipt.AddLineItem` | EP / Exception | `Inventory/ImportReceiptAndPatternsTests.cs` — `UT06_AddLineItem_WhenExpiryOnOrBeforeMfgDate_ShouldThrowValidationDomainException("2026-06-01", "2026-05-30")` |
| **UT-16** | `[TV1]` | BR01: Hạn dùng còn ≤ 30 ngày bị chặn; +31 ngày hợp lệ | `ImportReceipt.AddLineItem` | BVA | `Inventory/ImportReceiptAndPatternsTests.cs` — `UT06_AddLineItem_WhenShelfLifeAtOrBelow30Days_ShouldThrowBusinessRuleException` |
| **UT-17** | `[TV1]` | State Guard: cấm duyệt phiếu nhập 2 lần liên tiếp | `ImportReceipt.Approve` | State Guard / Exception | `Inventory/ImportReceiptAndPatternsTests.cs` — `UT07_Approve_WhenCalledTwice_ShouldThrowInvalidStateTransitionException` |
| **UT-18** | `[TV1]` | BR02: Cấm hủy phiếu nhập đã duyệt khi lô đã xuất dùng | `ImportReceipt.Cancel` | State Guard / Exception | `Inventory/ImportReceiptAndPatternsTests.cs` — `UT07_Cancel_WhenCompletedAndHasUsedBatches_ShouldThrowBusinessRuleException` |
| **UT-19** | `[TV1]` | GoF Factory Method & OCP: đăng ký động `IReportExporter` mới không sửa Factory | `ReportExporterFactory.Register/Create` | GoF / OCP / Stub | `Inventory/ImportReceiptAndPatternsTests.cs` — `UT08_Create_WhenRegisteredAndExtendedDynamically_ShouldReturnMatchingExporter` |
| **UT-20** | `[TV1]` | Báo lỗi khi yêu cầu định dạng xuất báo cáo chưa đăng ký | `ReportExporterFactory.Create` | EP / Exception | `Inventory/ImportReceiptAndPatternsTests.cs` — `UT08_Create_WhenFormatUnsupported_ShouldThrowBusinessRuleException` |
| **UT-21** | `[TV1]` | Trừ kho FEFO phát `StockChangedEvent` qua `IPharmacyEventBus` | `InventoryService.AllocateAndDeductFefo` | Mock chéo (`IPharmacyEventBus`) | `Inventory/ImportReceiptAndPatternsTests.cs` — `UT09_AllocateAndDeductFefo_WithMockedReposAndEventBus_ShouldDeductAndPublishStockChangedEvent` |
| **UT-22** | `[TV1]` | Cross-Module LSP: tổng hợp `ImportReceipt` (TV1) & `StubSalesInvoiceDocument` (TV2) | `DocumentAuditEngine.GenerateAuditSummary` | LSP / Stub chéo | `Inventory/ImportReceiptAndPatternsTests.cs` — `UT10_GenerateAuditSummary_WithInventoryImportAndStubSalesInvoice_ShouldAggregatePolymorphically` |
| **UT-23** | `[TV1]` | Cross-Module LSP: tổng hợp `ImportReceipt` (TV1) & `StubReturnDocument` (TV2) | `DocumentAuditEngine.GenerateAuditSummary` | LSP / Stub chéo | `Inventory/ImportReceiptAndPatternsTests.cs` — `DocumentAuditEngine_WithImportReceiptAndStubReturnDocument_AggregatesPolymorphically` |
| **UT-24** | `[TV1]` | Hoãn phát sự kiện sau Commit và hủy phát khi Rollback | `InventoryService.AllocateAndDeductFefo` | Fake UoW / Mock chéo | `Inventory/ImportReceiptAndPatternsTests.cs` — `AllocateAndDeductFefo_WithPostCommitRegistrar_DefersEventUntilCommitAndDropsOnRollback` |
| **UT-25** | `[TV1]` | BR13: Số tiền trả nợ NCC = `0` bị từ chối | `SupplierDebtPaymentService.PaySupplierDebt` | BVA / Exception | `Inventory/DebtPaymentAndBatchServiceTests.cs` — `UT25_PaySupplierDebt_WhenAmountNonPositive_ShouldThrowValidationDomainException(0)` |
| **UT-26** | `[TV1]` | BR13: Số tiền trả nợ NCC âm (`-50,000`) bị từ chối | `SupplierDebtPaymentService.PaySupplierDebt` | EP / Exception | `Inventory/DebtPaymentAndBatchServiceTests.cs` — `UT25_PaySupplierDebt_WhenAmountNonPositive_ShouldThrowValidationDomainException(-50000)` |
| **UT-27** | `[TV1]` | BR13: Trả đúng bằng dư nợ hợp lệ; vượt nợ +1 bị chặn | `SupplierDebtPaymentService.PaySupplierDebt` | BVA / Mock Repo & UoW | `Inventory/DebtPaymentAndBatchServiceTests.cs` — `UT25_PaySupplierDebt_BoundaryAtExactDebtAndExceedingDebt_ShouldEnforceBr13` |
| **UT-28** | `[TV1]` | BR13: Hủy phiếu chi bắt buộc Admin, hạn ≤ 24h & hoàn công nợ NCC | `SupplierDebtPaymentService.CancelPayment` | RBAC / BVA / State / Mock | `Inventory/DebtPaymentAndBatchServiceTests.cs` — `UT26_CancelPayment_ShouldEnforceAdminRbac24HourWindowAndRestoreDebt` |
| **UT-29** | `[TV1]` | Quét chuyển lô quá hạn → `Expired`, phát event & chặn quyền Dược sĩ | `InventoryBatchService.MarkExpiredBatches` | RBAC / State / Mock chéo | `Inventory/DebtPaymentAndBatchServiceTests.cs` — `UT27_MarkExpiredBatches_ShouldTransitionOverdueActiveBatchesPublishEventAndEnforceRbac` |
| **UT-30** | `[TV1]` | Cross-Module LSP: kiểm toán đồng thời PCN + PN (TV1) & Stub HD (TV2) | `DocumentAuditEngine.GenerateAuditSummary` | LSP / Stub chéo | `Inventory/DebtPaymentAndBatchServiceTests.cs` — `UT28_DocumentAuditEngine_WithDebtPaymentImportAndSalesInvoice_ShouldSupportCrossModuleLsp` |
| **UT-31** | `[TV1]` | Kiểm kê chênh lệch tồn kho & ràng buộc RBAC | `StockDisposalService.EvaluateStockCount` | EP / RBAC / Mock chéo | `Inventory/DebtPaymentAndBatchServiceTests.cs` — `UT36_StockDisposalService_EvaluateStockCount_AndCatalogGroupLifecycle_EnforcesVarianceAndRbac` |
| **UT-32** | `[TV1]` | BR04: Chống tự lập tự duyệt phiếu xuất hủy | `DisposalReceipt.Approve` | Exception / BR04 | `Inventory/DebtPaymentAndBatchServiceTests.cs` — `DisposalReceipt_Approve_ShouldBlockSelfApprovalByCreator` |
| **UT-33** | `[TV1]` | Duyệt phiếu hủy từ hàng lỗi đổi trả không trừ tồn lô lần 2 | `StockDisposalService.ApproveDisposal` | EP / Mock chéo | `Inventory/DebtPaymentAndBatchServiceTests.cs` — `ApproveDisposal_FromDefectiveReturn_ShouldApproveWithoutDeductingBatchStock` |
| **UT-34** | `[TV1]` | Tự tính lại VAT & chiết khấu khi sửa dòng phiếu nhập | `ImportReceipt.TotalImportAmount` | EP / BVA | `Inventory/DebtPaymentAndBatchServiceTests.cs` — `ImportReceipt_TotalImportAmount_ShouldRecalculateVatAndReflectDiscountOnLineEdits` |
| **UT-35** | `[TV1]` | BC02 cộng cả số tiền thanh toán trước trên phiếu nhập | `InventoryReportService.GetProcurementAndDebtReport` | Report / Mock Repo | `Inventory/DebtPaymentAndBatchServiceTests.cs` — `GetProcurementAndDebtReport_ShouldIncludeUpfrontImportPaidAmount` |
| **UT-36** | `[TV2]` | BR08: Tính tổng tiền & lãi gộp theo snapshot giá lịch sử | `Invoice.CalculateTotalAmount / CalculateGrossProfit` | EP / BR08 | `Sales/InvoiceTests.cs` — `UT11_HoaDon_CalculateTotalsAndGrossProfit_MatchesHandCalculatedSnapshots` |
| **UT-37** | `[TV2]` | BR08: Chặn giảm giá âm & giảm giá vượt `Subtotal` | `Invoice.ApplyDiscountAmount` | BVA / Exception | `Sales/InvoiceTests.cs` — `UT12_HoaDon_ApplyDiscountAmount_RejectsNegativeAndExceedingSubtotalBoundaries` |
| **UT-38** | `[TV2]` | BR09: State Guard cấm hủy hóa đơn đã ở trạng thái `Cancelled` | `Invoice.Cancel` | State Guard / Exception | `Sales/InvoiceTests.cs` — `UT13_HoaDon_Cancel_WhenAlreadyCancelled_ThrowsInvalidStateTransitionException` |
| **UT-39** | `[TV2]` | BR09: Biên hủy ≤ 24h & bắt buộc quyền `Admin` | `Invoice.Cancel` | BVA / RBAC | `Sales/InvoiceTests.cs` — `UT14_HoaDon_Cancel_Enforces24HourWindowBoundaryAndAdminRole` |
| **UT-40** | `[TV2]` | BR10: Biên điểm thăng hạng (99/100 Silver, 499/500 Gold, 999/1000 VIP) | `Customer.EarnPoints / CalculateTier` | BVA | `Sales/CustomerAndDiscountStrategyTests.cs` — `UT17_KhachHang_PointsAndTierBoundaries_EnforcesBR10` |
| **UT-41** | `[TV2]` | GoF Strategy: `NoDiscount`, `MemberTier` (3/5/8%), `BulkOrder` (≥ 1tr trần 200k) | `IDiscountStrategy.CalculateDiscount` | GoF / BVA | `Sales/CustomerAndDiscountStrategyTests.cs` — `UT18_DiscountStrategies_CalculateExactDecimalAmountsAndBoundaries` |
| **UT-42** | `[TV2]` | Tra cứu / tạo nhanh khách hàng & chặn trùng SĐT | `CustomerService.GetByPhone / QuickCreate` | EP / Exception / Mock | `Sales/CustomerAndDiscountStrategyTests.cs` — `CustomerService_GetByPhoneAndQuickCreate_WorksAndBlocksDuplicatePhone` |
| **UT-43** | `[TV2]` | Cập nhật hồ sơ KH giữ nguyên trường không truyền & cập nhật/xóa dị ứng | `CustomerService.UpdateCustomer` | EP / Mock Repo | `Sales/CustomerAndDiscountStrategyTests.cs` — `CustomerService_UpdateCustomer_PreservesUnspecifiedFieldsAndUpdatesOrClearsAllergyNotes` |
| **UT-44** | `[TV2]` | GoF Observer: cập nhật đúng KPI đổi trả, hủy `Draft` vs `Completed` | `DashboardMetricsObserver.Handle` | GoF Observer / State | `Sales/DashboardMetricsAndEventBusTests.cs` — `DashboardMetricsObserver_TracksCompletedReturnExchangeAndDraftVsCompletedCancellations` |
| **UT-45** | `[TV2]` | GoF Observer: 1 subscriber ném lỗi không chặn các subscriber còn lại | `PharmacyEventBus.Publish` | Exception Isolation | `Sales/DashboardMetricsAndEventBusTests.cs` — `PharmacyEventBus_WhenOneSubscriberThrows_IsolatesErrorAndContinuesNotifyingOthers` |
| **UT-46** | `[TV2]` | GoF Facade: bán tách 2 lô FEFO, tính lãi gộp & phát event sau Commit | `PharmacyCheckoutFacade.CompleteSale` | GoF Facade / Mock chéo TV1 | `Sales/PharmacyCheckoutFacadeTests.cs` — `UT19_CompleteSale_WithMockedTwoFefoBatches_SavesTwoLinesComputesExactGrossProfitAndPublishesEvent` |
| **UT-47** | `[TV2]` | ACID: khi `IInventoryService` báo thiếu tồn → Rollback & 0 lưu hóa đơn | `PharmacyCheckoutFacade.CompleteSale` | ACID Rollback / Mock chéo TV1 | `Sales/PharmacyCheckoutFacadeTests.cs` — `UT20_CompleteSale_WhenMockedInventoryThrowsInsufficientStock_NeverSavesInvoiceAndRollsBack` |
| **UT-48** | `[TV2]` | Quy đổi điểm thưởng khi thanh toán trừ điểm & áp giảm giá đúng | `PharmacyCheckoutFacade.CompleteSale` | EP / Mock chéo TV1 | `Sales/PharmacyCheckoutFacadeTests.cs` — `CompleteSale_WithRedeemedPoints_DeductsPointsAndAppliesDiscount` |
| **UT-49** | `[TV2]` | Chặn kết hợp đồng thời nhiều chế độ giảm giá | `PharmacyCheckoutFacade.CompleteSale` | Exception / Mock chéo TV1 | `Sales/PharmacyCheckoutFacadeTests.cs` — `CompleteSale_WithMultipleDiscountModes_ThrowsBusinessRuleException` |
| **UT-50** | `[TV2]` | RBAC: chặn Dược sĩ áp giảm giá tay khi cấu hình không cho phép | `PharmacyCheckoutFacade.CompleteSale` | RBAC / Mock chéo TV1 | `Sales/PharmacyCheckoutFacadeTests.cs` — `CompleteSale_WithManualDiscountAsPharmacist_WhenDisallowed_ThrowsUnauthorized` |
| **UT-51** | `[TV2]` | Hủy HĐ ≤ 24h có đổi điểm: hoàn điểm đã dùng, trừ điểm đã cộng & gọi hoàn tồn TV1 | `PharmacyCheckoutFacade.CancelInvoice` | State / ACID / Mock chéo TV1 | `Sales/PharmacyCheckoutFacadeTests.cs` — `CancelInvoice_Within24hAfterRedeemedPointsSale_RestoresRedeemedPointsAndDeductsEarnedPointsInTransaction` |
| **UT-52** | `[TV2]` | BC04: từ chối khoảng ngày ngược (`fromDate > toDate`) | `ConsolidatedReportService.GetPrescriptionSalesReport` | BVA / Exception | `Sales/PrescriptionReportServiceTests.cs` — `GetPrescriptionSalesReport_InvalidDateRange_ThrowsValidationDomainException` |
| **UT-53** | `[TV2]` | BC04: từ chối giá trị bộ lọc Rx/OTC không hợp lệ | `ConsolidatedReportService.GetPrescriptionSalesReport` | EP / Exception | `Sales/PrescriptionReportServiceTests.cs` — `GetPrescriptionSalesReport_InvalidRxFilter_ThrowsValidationDomainException` |
| **UT-54** | `[TV2]` | BC04: chuẩn hóa bộ lọc & cho phép `Admin`, `Pharmacist` | `ConsolidatedReportService.GetPrescriptionSalesReport` | EP / RBAC / Mock | `Sales/PrescriptionReportServiceTests.cs` — `GetPrescriptionSalesReport_NormalizesFilterAndAllowsAdminAndPharmacist` |
| **UT-55** | `[TV2]` | BC04: chặn `WarehouseManager` truy cập báo cáo đơn thuốc | `ConsolidatedReportService.GetPrescriptionSalesReport` | RBAC / Exception | `Sales/PrescriptionReportServiceTests.cs` — `GetPrescriptionSalesReport_WarehouseManager_ThrowsUnauthorizedAccessDomainException` |
| **UT-56** | `[TV2]` | BC04: xây dựng `ReportExportRequest` đúng tiêu đề, cột & tổng | `ConsolidatedReportService.BuildBc04ExportRequest` | Report Export | `Sales/PrescriptionReportServiceTests.cs` — `BuildBc04ExportRequest_ReturnsExpectedTitleHeadersRowsAndTotals` |
| **UT-57** | `[TV2]` | BR14: biên ngày hiệu lực, trần giảm giá %, đơn tối thiểu & `CatalogPromotionDiscountStrategy` | `Promotion` / `CatalogPromotionDiscountStrategy` | BVA / GoF Strategy | `Sales/PromotionServiceTests.cs` — `UT29_KhuyenMai_EnforcesBR14BoundariesDatesPercentCapAndCatalogStrategy` |
| **UT-58** | `[TV2]` | BR14: RBAC quản trị CTKM & chặn CTKM hết hạn/hết lượt lúc checkout | `PromotionService` / `PharmacyCheckoutFacade` | RBAC / Mock chéo TV1 | `Sales/PromotionServiceTests.cs` — `UT30_PromotionService_AndCheckoutFacade_EnforceRbacAndBR14Validity` |
| **UT-59** | `[TV2]` | BR15: biên hạn đổi trả 7 ngày, SL cộng dồn & Cross-Module LSP | `ReturnReceipt` / `ReturnExchangeService` | BVA / LSP / Mock chéo TV1 | `Sales/ReturnExchangeTests.cs` — `UT31_ReturnExchange_EnforcesBR15Window7DaysCumulativeQtyAndCrossModuleLsp` |
| **UT-60** | `[TV2]` | BR15: hoàn lô FEFO, Rollback khi lỗi & chặn RBAC Thủ kho | `ReturnExchangeService.CreateAndCompleteReturn` | ACID Rollback / RBAC / Mock chéo TV1 | `Sales/ReturnExchangeTests.cs` — `UT32_ReturnExchangeService_RestoresFefoBatchRollsBackOnFaultAndEnforcesRbac` |
| **UT-61** | `[TV2]` | BR15: hủy phiếu trả trừ ngược tồn, Rollback & chặn vượt biên lô | `ReturnExchangeService.CancelReturn` | BVA / ACID Rollback / Mock chéo TV1 | `Sales/ReturnExchangeTests.cs` — `UT33_ReturnExchangeService_CancelReturn_ReversesRestockedStockRollsBackOnFaultAndGuardsBatchBounds` |
| **UT-62** | `[TV2]` | BR15: chặn đổi trả thuốc bảo quản lạnh (`IsReturnable = false`) | `ReturnExchangeService.CreateAndCompleteReturn` | Exception / Mock chéo TV1 | `Sales/ReturnExchangeTests.cs` — `CreateAndCompleteReturn_NonReturnableColdChainDrug_ThrowsBusinessRuleException` |
| **UT-63** | `[TV2]` | Xác thực mật khẩu cũ khi tự đổi mật khẩu & xóa phiên khi đăng xuất | `AuthUserService.ChangeOwnPassword / Logout` | Security / State / Mock | `Sales/AuthUserServiceTests.cs` — `UT35_AuthUserService_ChangeOwnPasswordAndLogout_ValidatesCredentialsAndClearsSession` |
| **UT-64** | `[TV2]` | RBAC: `Pharmacist` bị chặn mọi thao tác quản trị tài khoản | `AuthUserService` | RBAC / Exception | `Sales/AuthUserServiceTests.cs` — `UserManagement_ByNonAdmin_ThrowsUnauthorizedForAllAdminOperations(Pharmacist)` |
| **UT-65** | `[TV2]` | RBAC: `WarehouseManager` bị chặn mọi thao tác quản trị tài khoản | `AuthUserService` | RBAC / Exception | `Sales/AuthUserServiceTests.cs` — `UserManagement_ByNonAdmin_ThrowsUnauthorizedForAllAdminOperations(WarehouseManager)` |
| **UT-66** | `[Shared]` | Phạm vi quyền động tạm ghi đè và tự khôi phục khi `Dispose()` | `RoleGuard.EnterFeatureScope` | RBAC / State Scope | `System/RoleGuardTests.cs` — `RoleGuard_DynamicFeatureScope_OverridesAndRestoresOnDispose` |
| **UT-67** | `[Shared]` | Không bao giờ leo thang quyền `Admin`-only cho `WarehouseManager` | `RoleGuard` | Security / RBAC Lock | `System/RoleGuardTests.cs` — `RoleGuard_DynamicFeatureScope_NeverEscalatesAdminOnlyGuard(WarehouseManager)` |
| **UT-68** | `[Shared]` | Không bao giờ leo thang quyền `Admin`-only cho `Pharmacist` | `RoleGuard` | Security / RBAC Lock | `System/RoleGuardTests.cs` — `RoleGuard_DynamicFeatureScope_NeverEscalatesAdminOnlyGuard(Pharmacist)` |

#### 2.1.1. Các bộ Unit Test TV1 mở rộng (8 tệp mới — +130 ca thực thi, tổng 198 ca Unit)

| Nhóm TC | Phân hệ | Yêu cầu / Quy tắc nghiệp vụ (A) | Lớp / Hàm kiểm thử (B) | Kỹ thuật kiểm thử | Tệp kiểm thử (`tests/Pharmacy.UnitTests/Inventory/`) |
| :---: | :---: | :--- | :--- | :--- | :--- |
| **UT-EXT-01** | `[TV1]` | BR02/BR03: tách 3 lô FEFO, biên HSD cùng ngày, tie-break `BatchId`, FIFO, khóa bán cận hạn, `Dispose`/`MarkExpired`/`AdjustStockQuantity`, biên công nợ `Supplier` | `FefoAllocator`, `DrugBatch`, `Supplier` | BVA / EP / State / Mutation | `InventoryBoundaryAndMutationTests.cs` (15 hàm test) |
| **UT-EXT-02** | `[TV1]` | Kiểm tra transaction active, thuốc ngừng KD, hoàn tồn tái kích hoạt lô `Depleted`, vòng đời `LowStockAlertObserver` & `NearExpiryAlertObserver` (+ `InvoiceCompletedEvent` chéo), OCP `ReportExporterFactory` | `InventoryService`, `LowStockAlertObserver`, `NearExpiryAlertObserver`, `ReportExporterFactory` | Mock chéo / GoF Observer / OCP | `InventoryServiceAndObserverUnitTests.cs` (9 hàm test) |
| **UT-EXT-03** | `[TV1]` | BR04: kiểm kê chênh lệch tồn (`EvaluateStockCount`), phân tách lập/duyệt xuất hủy, Admin duyệt phát sự kiện, Cross-Module LSP `DocumentAuditEngine`, báo cáo BC01/BC02 | `StockDisposalService`, `DocumentAuditEngine`, `InventoryReportService` | EP / RBAC / LSP / Mock chéo | `DisposalAndStockCountUnitTests.cs` (6 hàm test) |
| **UT-EXT-04** | `[TV1]` | Bất biến `Drug` & `DrugUnitConversion` (giá, tồn Min–Max, barcode > 50 ký tự, hệ số quy đổi); `CatalogService` trùng mã/barcode, Transaction commit/rollback quy đổi ĐVT, RBAC `Pharmacist` bị chặn | `Drug`, `DrugUnitConversion`, `CatalogService` | BVA / EP / RBAC / ACID Mock | `CatalogAndUnitConversionUnitTests.cs` (20 hàm test) |
| **UT-EXT-05** | `[TV1]` | BR01/BR02: điều khoản tài chính/VAT/chiết khấu, biên HSD ≤ 30 ngày, tạo/sửa/duyệt/hủy phiếu nhập; `ProcurementService` chặn trùng mã/NCC ngừng HT, skip update nợ khi trả đủ, Rollback 0 phát event | `ImportReceipt`, `ImportReceiptItem`, `ProcurementService` | BVA / State / RBAC / ACID Mock | `ImportReceiptDomainAndServiceTests.cs` (17 hàm test) |
| **UT-EXT-06** | `[TV1]` | BR13: biên trả nợ đúng dư nợ/vượt nợ, Admin hủy ≤ 24h (và custom window), `GetLedgerSummary` (`PCN`); `SupplierDebtPaymentService` chặn `WarehouseManager` hủy, hoàn nợ nguyên tử & Rollback | `SupplierDebtPayment`, `SupplierDebtPaymentService` | BVA / RBAC / State / ACID Mock | `SupplierDebtPaymentDomainAndServiceTests.cs` (13 hàm test) |
| **UT-EXT-07** | `[TV1]` | Tra cứu/lọc lô FEFO (`IsExpired`, `IsNearExpiry`, `IsLockedForSale`), quét chuyển lô quá hạn phát event theo thuốc duy nhất & Rollback; BC01/BC02 loại `Draft`/`Cancelled`/`Disposed`, cộng trả trước | `InventoryBatchService`, `InventoryReportService` | BVA / Report / RBAC / ACID Mock | `InventoryBatchAndReportServiceTests.cs` (11 hàm test) |
| **UT-EXT-08** | `[TV1]` | BR04: lý do/loại xuất hủy, prefix `PXH-RT-`, trùng lô, cập nhật/xóa dòng ở `Draft`, chặn tự duyệt (`approvedByUserId == CreatedByUserId`), khóa sửa sau `Completed`, `GetLedgerSummary` (`PXH`) | `DisposalReceipt`, `DisposalReceiptItem` | State / BR04 / Exception | `DisposalReceiptDomainTests.cs` (12 hàm test) |

### 2.2. Integration Tests trên SQL Server thật — 17 ca (`tests/Pharmacy.IntegrationTests/`)

Phủ đủ **4 nhóm bắt buộc** của Tiêu chí `5.2`: **(a) Luồng TV1↔TV2** (`IT01`, `IT02`, `IT03`, `IT13`, `IT14`, `IT15`), **(b) Rollback tiêm lỗi xuyên phân hệ** (`IT04`, `IT05`, `IT06`, `IT11`, `IT13`, `IT15`), **(c) Báo cáo khớp tính tay** (`IT07`, `IT08`, `IT12`, `IT14`), **(d) RBAC 3 vai trò ở tầng Service** (`IT09`, `IT10`, `IT11`, `IT13`, `IT16`, `IT17`).

| TC-ID | Phân hệ | Yêu cầu / Quy tắc nghiệp vụ (A) | Lớp / Hàm kiểm thử (B) | Kỹ thuật kiểm thử | Tệp & tên hàm test |
| :---: | :---: | :--- | :--- | :--- | :--- |
| **IT01** | `[TV1]` | Duyệt phiếu nhập sinh lô SQL + tăng nợ NCC → trừ kho FEFO chính xác lô mới | `ProcurementService.ApproveImport`, `InventoryService.AllocateAndDeductFefo` | Luồng SQL TV1→FEFO | `Inventory/InventoryIntegrationTests.cs` — `IT01_ApproveImportThenFefoAllocate_ShouldCreateBatchAndDeductExactBatchInSql` |
| **IT02** | `[TV2↔TV1]` | BR09: Hủy HĐ `Completed` #8 ≤ 24h hoàn tồn lô #62 (45→50) & trừ điểm KH #2 (240→218); chặn hủy lần 2 | `SalesService.CancelInvoice` | Luồng TV2↔TV1 / State Guard | `Sales/SalesAcidRollbackIntegrationTests.cs` — `IT02_CancelCompletedInvoice_RestoresTv1BatchStockAndDeductsCustomerPointsInRealDb` |
| **IT03** | `[TV1]` | Duyệt phiếu xuất hủy #2 lô hết hạn #103 → `Disposed` & chặn bán FEFO vượt 57 | `StockDisposalService.ApproveDisposal`, `InventoryService.AllocateAndDeductFefo` | Luồng SQL / Exception | `Inventory/InventoryIntegrationTests.cs` — `IT03_ApproveDisposalExpiredBatch_ShouldMarkDisposedAndBlockFefoAllocation` |
| **IT04** | `[TV2↔TV1]` | Tiêm lỗi `FaultInjectingCustomerRepository` bước cập nhật điểm → Rollback tồn lô #7/#8 & 0 HĐ mồ côi | `PharmacyCheckoutFacade.CompleteSale` | ACID Rollback (tiêm lỗi xuyên PH) | `Sales/SalesAcidRollbackIntegrationTests.cs` — `IT04_CompleteSale_WhenFaultInjectedAtLoyaltyStep_RollsBackTv1StockAndLeavesZeroOrphanRecords` |
| **IT05** | `[TV1]` | Tiêm lỗi `FaultInjectingSupplierRepo` bước tăng công nợ → Rollback PN #5, 0 lô mồ côi, giữ nguyên nợ | `ProcurementService.ApproveImport` | ACID Rollback (tiêm lỗi) | `Inventory/InventoryIntegrationTests.cs` — `IT05_ApproveImportWithFaultInSupplierDebtUpdate_ShouldRollbackTransactionCleanly` |
| **IT06** | `[TV2↔TV1]` | Tiêm lỗi bước trừ điểm khi hủy HĐ #8 → Rollback trạng thái `Completed` & không cộng đúp lô #62 | `SalesService.CancelInvoice` | ACID Rollback (tiêm lỗi xuyên PH) | `Sales/SalesAcidRollbackIntegrationTests.cs` — `IT06_CancelInvoice_WhenFaultInjectedAtLoyaltyStep_RollsBackInvoiceStatusAndTv1RestoredStock` |
| **IT07** | `[TV2↔TV1]` | Đối chứng số liệu tính tay BC05, BC03, BC04 & loại trừ HĐ `Cancelled` | `ConsolidatedReportService` | Report liên phân hệ | `Sales/ConsolidatedReportAndRbacIntegrationTests.cs` — `IT07_ConsolidatedReport_BC05_MatchesHandCalculatedSeedNumbersAndExcludesCancelledInvoices` |
| **IT08** | `[TV1]` | Đối chứng số liệu tính tay BC01, BC02 & xuất Excel/PDF sạch Unicode | `InventoryReportService`, `ExcelReportExporter`, `PdfReportExporter` | Report / Export Unicode | `Inventory/InventoryIntegrationTests.cs` — `IT08_InventoryReportsBc01AndBc02_ShouldMatchHandCalculatedSeedExpectationsAndExportUnicode` |
| **IT09** | `[TV1]` | RBAC tầng Service TV1: chặn Dược sĩ duyệt nhập/hủy & chặn Thủ kho duyệt xuất hủy (BR04) | `ProcurementService`, `StockDisposalService` | RBAC 3 vai trò (vượt UI) | `Inventory/InventoryIntegrationTests.cs` — `IT09_DirectServiceCallsWithoutRequiredRole_ShouldThrowUnauthorizedAndLeaveDbUnchanged` |
| **IT10** | `[TV2↔TV1]` | RBAC tầng Service TV2 (vượt UI): chặn Thủ kho bán/hủy/xem BC04, chặn Dược sĩ hủy/xem BC05; Admin chạy đủ chu trình | `PharmacyCheckoutFacade`, `SalesService`, `ConsolidatedReportService` | RBAC 3 vai trò / Luồng TV2↔TV1 | `Sales/ConsolidatedReportAndRbacIntegrationTests.cs` — `IT10_RbacAtServiceLayer_EnforcesAdminPharmacistAndWarehouseManagerPermissionsDirectly` |
| **IT11** | `[TV1]` | BR13: RBAC + trả nợ NCC + Admin hủy ≤ 24h hoàn nợ + Rollback khi tiêm lỗi | `SupplierDebtPaymentService` | RBAC / ACID Rollback | `Inventory/InventoryIntegrationTests.cs` — `IT11_SupplierDebtPayment_AcidCommitCancelAndFaultRollback_ShouldPreserveSupplierDebtIntegrity` |
| **IT12** | `[TV1]` | BC02 từng NCC (loại `PCNCC-202611-002` `Cancelled`) & quét đánh dấu lô #103 `Expired` | `InventoryReportService`, `InventoryBatchService` | Report / State | `Inventory/InventoryIntegrationTests.cs` — `IT12_Bc02WithDebtPaymentsAndMarkExpiredBatches_ShouldMatchExpectedSeedAndPersistExpiredStatus` |
| **IT13** | `[TV2↔TV1]` | BR15: Đổi trả liên PH (RBAC + Rollback tiêm lỗi + hoàn tồn #62 45→47 + hủy trừ ngược 47→45) | `ReturnExchangeService` | Luồng TV2↔TV1 / Rollback / RBAC | `Sales/SalesReturnAndPromotionIntegrationTests.cs` — `IT13_ReturnExchange_EndToEndRestoreTv1StockFaultRollbackAndRbacEnforcedOnRealDb` |
| **IT14** | `[TV2↔TV1]` | BR14: CRUD CTKM + áp `CatalogPromotionDiscountStrategy` + đổi trả hoàn kho + đối chứng BC03/BC05 + xuất Excel/PDF | `PromotionService`, `PharmacyCheckoutFacade`, `ReturnExchangeService`, `ConsolidatedReportService` | Luồng TV2↔TV1 / Report / Export | `Sales/SalesReturnAndPromotionIntegrationTests.cs` — `IT14_PromotionCrudCheckout_Bc03Bc05AfterReturnAndForecastClearanceExports_PassEndToEnd` |
| **IT15** | `[TV2↔TV1]` | Rollback hủy đổi trả + chặn hủy thiếu tồn + đổi mật khẩu thật + `DocumentAuditEngine` LSP trên 5 loại chứng từ thật | `ReturnExchangeService`, `AuthUserService`, `DocumentAuditEngine` | Rollback / Security / Cross-Module LSP | `Sales/SalesReturnAndPromotionIntegrationTests.cs` — `IT15_CancelReturnRollbackAndStockGuard_ChangeOwnPassword_UpdatePrescription_AndCrossModuleAudit_PassOnRealDb` |
| **IT16** | `[Shared]` | Ma trận RBAC mặc định tách 2 nhóm `"Báo cáo Kho"` & `"Báo cáo Doanh Thu"` giữ nguyên route | `RbacMatrixService.DefaultEntries` | RBAC Config | `System/RbacMatrixReportSplitTests.cs` — `IT16_DefaultEntries_SplitsReportsIntoInventoryAndRevenueGroups_WithoutChangingNamesOrRoutes` |
| **IT17** | `[Shared]` | Tự động chuyển đổi cấu hình RBAC nhóm cũ sang 2 nhóm mới bảo toàn quyền | `RbacMatrixProvider.BuildInitialEntries` | Migration / RBAC | `System/RbacMatrixReportSplitTests.cs` — `IT17_BuildInitialEntries_LegacySavedReportGroup_MigratesToNewSplitGroupsWhilePreservingPermissions` |

---

## 3. Chứng minh Mock / Stub chéo 2 chiều TV1 ↔ TV2 (Headless Unit Test)

Tệp [`Pharmacy.UnitTests.csproj`](../tests/Pharmacy.UnitTests/Pharmacy.UnitTests.csproj) **chỉ tham chiếu** `Pharmacy.Shared`, `Pharmacy.Inventory`, `Pharmacy.Sales` (**0** tham chiếu `Pharmacy.Infrastructure`, không cần SQL Server).

| Hướng cô lập | Thành phần thật của bạn bị thay thế | Mock / Stub / Fake được dùng trong Unit Test | Các ca test áp dụng |
| :--- | :--- | :--- | :--- |
| **TV1 cô lập khỏi TV2 & DB** | `PharmacyEventBus` (TV2) | `Mock<IPharmacyEventBus>` | `UT-21`, `UT-24`, `UT-29`, `UT-31`, `UT-33` |
| **TV1 cô lập khỏi TV2** | `Invoice`, `ReturnReceipt` (TV2) | `StubSalesInvoiceDocument : BaseDocument`, `StubReturnDocument : BaseDocument` | `UT-22`, `UT-23`, `UT-30` |
| **TV1 cô lập khỏi Infrastructure** | `ExcelReportExporter`, `PdfReportExporter`, `SqlUnitOfWork` | `StubReportExporter : IReportExporter`, `PostCommitFakeUnitOfWork`, `Mock<IUnitOfWork>` | `UT-19`, `UT-21`, `UT-24`, `UT-27`–`UT-29`, `UT-31`, `UT-33`, `UT-35` |
| **TV2 cô lập khỏi TV1 & DB** | `InventoryService` (TV1) | `Mock<IInventoryService>` | `UT-46`–`UT-51`, `UT-58`–`UT-61` |
| **TV2 cô lập khỏi TV1** | `InventoryService` (tra cứu thuốc, TV1) | `Mock<IInventoryQueryService>` | `UT-46`–`UT-51`, `UT-58`, `UT-62` |

---

## 4. Dữ liệu mẫu (Seed Data) & Bảng đối chứng số liệu tính tay BC01–BC05

### 4.1. Phạm vi dữ liệu mẫu (`Database/`)
- **[`02_SeedData_120Plus.sql`](../Database/02_SeedData_120Plus.sql):** nạp tự động **15 bảng 3NF** (371+ bản ghi tổng thể gồm 5 tài khoản đủ 3 vai trò `admin`/`kho01`/`banhang01`/`banhang02` + `nv_nghi` bị khóa `IsActive = 0`, 5 NCC gồm `NCC05` ngừng hợp tác, 102 thuốc, 104 lô, 6 phiếu nhập, 2 phiếu xuất hủy, 3 phiếu chi nợ NCC, 12 khách hàng, 4 CTKM, 8 hóa đơn, 2 phiếu đổi trả), trải đều kỳ **`01/09/2026 – 01/12/2026`**, đủ trạng thái `Draft` (`Status = 1`), `Completed` (`Status = 2`), `Cancelled` (`Status = 3`), `Expired`.
- **[`04_SeedBoundaryTestData.sql`](../Database/04_SeedBoundaryTestData.sql):** bổ sung dữ liệu biên (idempotent): 2 thuốc đơn vị cơ bản `Viên` (`BOUND-PARA-500`, `BOUND-AMOX-500`) kèm 6 quy đổi ĐVT (`Viên → Vỉ → Hộp`), 6 lô biên (`-1d`, `30d`, `31d`, tồn `0`, tồn `5` dưới min, vượt max), 2 KH biên (dị ứng/nợ cao), 2 NCC biên (nợ 0/ngừng hợp tác), 2 KM biên (hết hạn hôm nay/hôm qua).

### 4.2. Bảng đối chứng số liệu tính tay BC01–BC05 (Kỳ `01/09/2026 – 01/12/2026`, mốc `01/12/2026`)

> **Quy tắc loại trừ bất biến (khớp SQL `WHERE Status = 2`):** Toàn bộ báo cáo BC02–BC05 **CHỈ cộng chứng từ `Completed (Status = 2)`**, **LOẠI TRỪ** hoàn toàn `Draft (Status = 1)` và `Cancelled (Status = 3)`.

#### BC01 — Tồn kho & Cận hạn (`IT08`)
| Chỉ số | Giá trị tính tay & Assert | Ghi chú nguồn Seed |
| :--- | ---: | :--- |
| Tổng số lô | **104 lô** | 102 thuốc trong `02_SeedData_120Plus.sql` |
| Số lô cận hạn (30 / 60 / 90 ngày) | **0 / 0 / 0** | Tại mốc `01/12/2026` |
| Số lô quá hạn | **1 lô** | Lô `#103` (`LC26-EXP-01`, HSD `15/11/2026`) |
| Tổng số lượng tồn | **5,591 ĐVT** | `SUM(QuantityOnHand)` |
| Tổng giá trị vốn tồn kho | **392,805,375 VNĐ** | `SUM(QuantityOnHand * HistoricalCostPrice)` |

#### BC02 — Nhập hàng & Công nợ NCC (`IT08`, `IT12`)
| NCC | Phiếu nhập `Completed` (VNĐ) | Phiếu chi `Completed` (VNĐ) | Công nợ còn lại (VNĐ) | Chứng từ bị loại trừ |
| :--- | ---: | ---: | ---: | :--- |
| **NCC01** (DHG) | 97,375,500 | 20,000,000 | **77,375,500** | `PN-202612-005` (`Draft`, 300,000); `PCNCC-202611-002` (`Cancelled`, 5,000,000) |
| **NCC02** (Traphaco) | 80,680,125 | 15,000,000 | **65,680,125** | — |
| **NCC03** (Zuellig) | 109,291,500 | 0 | **109,291,500** | — |
| **NCC04** (Imexpharm) | 106,926,000 | 0 | **106,926,000** | — |
| **NCC05** (Ngừng HT) | 0 | 0 | **0** | — |
| **Tổng cộng (5 PN)** | **394,273,125** | **35,000,000** | **359,273,125** | Loại `Draft` & `Cancelled` |

#### BC03 — Doanh thu theo Nhân viên (`IT07`)
| Chỉ số | Công thức tính tay | Giá trị (VNĐ) | Ghi chú |
| :--- | :--- | ---: | :--- |
| Số HĐ `Completed` | HD #1, #2, #3, #4, #6, #7, #8 | **7 HĐ** | Loại HD #5 `HD-202611-001` (`Cancelled`, 150,000) |
| Tạm tính (`TotalSubtotal`) | 100k+135k+195k+240k+300k+200k+250k | **1,420,000** | |
| Chiết khấu (`TotalDiscount`) | HD #6 (30k) + HD #8 (25k) | **55,000** | |
| Hoàn đổi trả (`TotalReturnRefund`) | `TH-202611-001` (`Completed`, `Restock = 1`) | **60,000** | Loại `TH-202611-002` (`Cancelled`, 40,000) |
| **Doanh thu thuần (`NetRevenue`)** | `1,420,000 - 55,000 - 60,000` | **1,305,000** | NV `#1`: **200,000** · NV `#3`: **670,000** · NV `#5`: **435,000** |
| **Giá vốn thuần (`TotalCogs`)** | `1,062,750 - 45,000` (hoàn COGS `TH-202611-001`) | **1,017,750** | |
| **Lợi nhuận gộp BC03** | `1,305,000 - 1,017,750` | **287,250** | Chưa trừ xuất hủy kho TV1 |

#### BC04 — Đơn thuốc Rx / OTC (`IT07`)
| Nhóm | Số HĐ | Số ĐVT | Doanh thu (VNĐ) | Tỷ trọng | Ghi chú |
| :--- | :---: | :---: | ---: | :---: | :--- |
| **Thuốc kê đơn (Rx)** | 1 | 3 | **195,000** | **13.73%** | `HD-202610-001` — `TH101` |
| **Thuốc không kê đơn (OTC)** | 6 | — | **1,225,000** | 86.27% | Loại HD #5 `Cancelled` |
| **Tổng cộng** | **7** | — | **1,420,000** | 100.00% | Tính trước chiết khấu/đổi trả hóa đơn |

#### BC05 — Tổng hợp Lợi nhuận gộp liên phân hệ `TV1 ↔ TV2` (`IT07` & `IT14`)
| Chỉ số | Kịch bản Seed gốc (`IT07`) | Kịch bản sau KM `-20%` trần 50k + Đổi trả 2 hộp (`IT14`) |
| :--- | ---: | ---: |
| Số HĐ `Completed` / `Cancelled` | **7 / 1** | **8 / 1** |
| Tạm tính / Chiết khấu / Hoàn trả | `1,420,000` / `55,000` / `60,000` | `1,820,000` / `105,000` / `95,000` |
| **Doanh thu thuần (`NetRevenue`)** | **1,305,000 VNĐ** | **1,620,000 VNĐ** |
| **Giá vốn thuần (`TotalCogs`)** | **1,017,750 VNĐ** | **1,287,750 VNĐ** |
| Tổn thất xuất hủy kho TV1 (`XH-202610-001`) | **450,000 VNĐ** *(loại `XH-202612-001` `Draft` 480k)* | **450,000 VNĐ** |
| Giá trị nhập hàng TV1 (5 PN `Completed`) | **394,273,125 VNĐ** | **394,273,125 VNĐ** |
| **Lợi nhuận gộp (`GrossProfit`)** | **-162,750 VNĐ** | **-117,750 VNĐ** |
| **Biên lợi nhuận gộp (`Margin %`)** | **-12.47%** | **-7.27%** |

---

## 5. Kết quả thực thi thực tế

Lệnh kiểm chứng chạy trực tiếp trên nhánh `main` sau khi tái lập CSDL sạch (`.\Database\ResetDatabase.ps1` — 17 bảng):

```powershell
dotnet test PharmacyManagement.sln --no-restore
```

| Project kiểm thử | Tổng số | Passed | Failed | Skipped | Thời gian chạy |
| :--- | :---: | :---: | :---: | :---: | :---: |
| `Pharmacy.UnitTests` | **198** | **198** | 0 | 0 | `111 ms` |
| `Pharmacy.IntegrationTests` | **17** | **17** | 0 | 0 | `37 s` |
| **Toàn Solution (`PharmacyManagement.sln`)** | **215** | **215** | **0** | **0** | **0 Failed · 0 Skipped** |
