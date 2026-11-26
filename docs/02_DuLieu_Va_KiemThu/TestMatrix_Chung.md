# MA TRẬN CA KIỂM THỬ CHUNG (TEST MATRIX — TIÊU CHÍ 5.1, 5.2, 5.3)

> **Chuẩn áp dụng**: AAA (`Arrange – Act – Assert`), F.I.R.S.T., EP (Phân hoạch tương đương), BVA (Phân tích giá trị biên), State Transition Guard, Exception Mapping, Mock/Stub tách DB.  
> **Trạng thái hiện tại (trên nhánh `main`)**: **45/45 tests PASS** (**35** Unit Tests phủ trọn `UT01–UT24` khi tắt SQL Server + **10** Integration Tests `IT01–IT10` trên SQL Server thực).  
> **Tài liệu liên quan**: [SeedData_ExpectedReports.md](SeedData_ExpectedReports.md) · [MutationCheck_Log.md](MutationCheck_Log.md).

---

## 1. BẢNG TRUY VẾT YÊU CẦU / BR ↔ CA KIỂM THỬ (`[TV1]`)

| TC ID | Yêu cầu / BR | Lớp & Phương thức kiểm thử | Kỹ thuật / Miền dữ liệu | Kỳ vọng Assert | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **`UT01`** | `BR03` (Biên tồn lô) | `LoThuoc.DeductStock(qty, saleDate)` | **BVA**: `qty == SoLuongTon` và `qty == SoLuongTon + 1` | Bằng tồn → `SoLuongTon = 0`, `TrangThai = Depleted`; vượt 1 → `InsufficientStockException` & tồn giữ nguyên | **DONE (PASS)** |
| **`UT02`** | `BR03` (Chặn hết hạn / hủy) | `LoThuoc.DeductStock(qty, saleDate)` | **BVA / State**: `HanSuDung == saleDate`, `HanSuDung < saleDate`, `BatchStatus.Disposed` | `HanSuDung <= saleDate` → `BusinessRuleException` + chuyển `Expired`; lô `Disposed` → `InvalidStateTransitionException` | **DONE (PASS)** |
| **`UT03`** | `BR05` (Hoàn kho đúng lô) | `LoThuoc.RestoreStock(qty)` | **BVA / State**: hoàn lô `Depleted`, `Ton + qty == BanDau + 1`, lô `Disposed` | Hợp lệ → `Active` và tăng tồn; vượt ban đầu → `BusinessRuleException`; lô `Disposed` → `InvalidStateTransitionException` | **DONE (PASS)** |
| **`UT04`** | `BR03` (Ưu tiên FEFO 1 lô) | `FefoAllocator.Allocate(...)` | **EP**: 3 lô (1 hết hạn, 2 Active khác HSD) | Bỏ qua lô hết hạn, chỉ trừ lô `Active` có `HanSuDung` sớm nhất & trả đúng `GiaNhapLichSu` | **DONE (PASS)** |
| **`UT05`** | `BR03` (Tách nhiều lô & biên tổng) | `FefoAllocator.Allocate(...)` | **BVA / Mutation Guard**: `requested == totalAvailable` (tách 2 lô) và `requested == totalAvailable + 1` | Bằng tổng → xuất cạn lô 1 trước, phần dư trừ lô 2 (diệt đột biến `>=` → `>`); thiếu 1 → `InsufficientStockException` và **0 lô bị trừ tồn** | **DONE (PASS)** |
| **`UT06`** | `BR01` (Hạn nhập > NSX & > +30n) | `PhieuNhap.AddLineItem(...)` | **BVA**: `HSD == NSX`, `HSD == NgayNhap + 30`, `HSD == NgayNhap + 31` | Chặn `ValidationDomainException` / `BusinessRuleException` ở `<= +30` ngày | **DONE (PASS)** |
| **`UT07`** | `BR02` (State Guard nhập kho) | `PhieuNhap.Approve()` / `Cancel(...)` | **State Transition**: duyệt 2 lần, hủy phiếu đã xuất | Duyệt lần 2 → `InvalidStateTransitionException`; hủy khi đã xuất → `BusinessRuleException` | **DONE (PASS)** |
| **`UT08`** | `4.6` GoF Factory Method | `ReportExporterFactory.Create(code)` | **EP / Exception**: mã `"EXCEL"`, `"PDF"`, `"CSV"`, `"XML"` | Trả đúng instance tương ứng & hỗ trợ `Register` OCP; mã không hỗ trợ → `BusinessRuleException` | **DONE (PASS)** |
| **`UT09`** | `4.6` Observer + **Mock chéo #1** | `InventoryService.AllocateAndDeductFefo(...)` | **Moq** `IThuocRepo`, `ILoThuocRepo`, `IUnitOfWork`, `IPharmacyEventBus` | Trừ kho qua Mock Repo và verify `IPharmacyEventBus.Publish<StockChangedEvent>` đúng 1 lần | **DONE (PASS)** |
| **`UT10`** | `4.4` Cross-Module LSP + **Stub #2** | `DocumentAuditEngine.GenerateAuditSummary(...)` | **Stub** `BaseDocument` + `HoaDon` TV2 + `PhieuNhap` TV1 | Đa hình không cast, tổng hợp đúng số lượng & tổng tiền theo `DocumentTypeCode` | **DONE (PASS)** |
| **`IT01`** | Liên phân hệ Nhập → FEFO | `ProcurementService` + `InventoryService` | SQL thật + `SqlUnitOfWork` | Duyệt PN tạo lô mới → `InventoryService` trừ đúng lô đó theo FEFO & tăng công nợ | **DONE (PASS)** |
| **`IT03`** | Liên PH Xuất hủy → Chặn bán | `StockDisposalService` + `InventoryService` | SQL thật | Admin duyệt xuất hủy → lô thành `Disposed`, gọi trừ FEFO bị chặn | **DONE (PASS)** |
| **`IT05`** | ACID Rollback đa bảng | `ProcurementService.ApproveImport(...)` | Tiêm lỗi `FaultInjectingNhaCungCapRepo` sau insert `LoThuoc` | Rollback 100%: `HasActiveTransaction = false`, `PhieuNhap` giữ `Draft`, 0 lô rác, công nợ giữ nguyên | **DONE (PASS)** |
| **`IT08`** | Báo cáo kho khớp tính tay | `InventoryReportService` (`BC01`, `BC02`) + Exporters | Seed DB `02_SeedData_120Plus.sql` | Khớp 100% số liệu `SeedData_ExpectedReports.md` & xuất `.xlsx`/`.pdf` sạch font | **DONE (PASS)** |
| **`IT09`** | RBAC tại Service (vượt UI) | `StockDisposalService.ApproveDisposal` / `ProcurementService` | `Pharmacist` & `WarehouseManager` gọi thẳng | Ném `UnauthorizedAccessDomainException`, DB không thay đổi | **DONE (PASS)** |

---

## 2. BẢNG TRUY VẾT YÊU CẦU / BR ↔ CA KIỂM THỬ (`[TV2]` — `UT11–UT24` & `IT02/04/06/07/10`)

| TC ID | Yêu cầu / BR | Lớp & Phương thức kiểm thử | Kỹ thuật / Miền dữ liệu | Kỳ vọng Assert (Hằng số tính tay) | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **`UT11`** | `BR08` (Bất biến tài chính & Snapshot giá) + `4.4` LSP | `HoaDon.AddLineItem`, `ApplyDiscountAmount`, `Complete`, `CalculateGrossProfit` | **EP + LSP**: 2 dòng (3×240k vốn 170k; 5×25k vốn 15k), giảm `45_000m` | `TamTinh == 845_000m`, `TongThanhToan == 800_000m`, `COGS == 585_000m`, `GrossProfit == 215_000m`, `BaseDocument.CalculateTotalAmount() == 800_000m` | **DONE (PASS)** |
| **`UT12`** | `BR08` (Chặn giảm giá âm / vượt tạm tính) | `HoaDon.ApplyDiscountAmount(discount)` | **BVA**: `-1m`, `0m`, `200_000m` (`== TamTinh`), `200_001m` (`TamTinh + 1`) | `-1m` → `ValidationDomainException`; `200_001m` → `BusinessRuleException`; biên `0m` & `200_000m` hợp lệ | **DONE (PASS)** |
| **`UT13`** | `BR09` (State Guard cấm hủy 2 lần) | `HoaDon.Cancel(...)` | **State Transition**: `Completed → Cancelled → Cancelled` | Lần 1 thành công (`Cancelled`); lần 2 ném `InvalidStateTransitionException` | **DONE (PASS)** |
| **`UT14`** | `BR09` (Biên 24h & RBAC Admin hủy HĐ) | `HoaDon.Cancel(role, userId, cancelTime, reason)` | **BVA + RBAC**: `Pharmacist` ở `+1h`; `Admin` ở `+24h01m` vs `+24h00m` & `+23h59m` | `Pharmacist` → `UnauthorizedAccessDomainException`; `+24h01m` → `BusinessRuleException`; biên `<= 24h` thành công | **DONE (PASS)** |
| **`UT15`** | `BR06` (Biên hạn 5 ngày đơn Rx) | `DonThuoc.IsValidForDispensing` & `EnsureValidForDispensing` | **BVA / Mutation Guard**: ngày `-1`, `0`, **ngày thứ 5**, **ngày thứ 6** (`> 5` vs `>= 5`) | Ngày thứ 5 (`2026-11-06`) hợp lệ (`true`); ngày thứ 6 (`2026-11-07`) hết hạn (`false`) & ném `BusinessRuleException` | **DONE (PASS)** |
| **`UT16`** | `BR06` (Thiếu đơn Rx / Vượt `SoLuongKe`) | `DonThuoc.ValidateMatchesSaleItems` & `PharmacyCheckoutFacade.CompleteSale` | **EP + BVA + State**: thiếu `DonThuocId` cho thuốc Rx; mua `== SoLuongKe` vs `SoLuongKe + 1`; thuốc không có trên đơn; cấp phát lại đơn `Fulfilled` | Thiếu đơn / sai thuốc / vượt `SoLuongKe` → `BusinessRuleException`; đơn đã `Fulfilled` → `InvalidStateTransitionException` | **DONE (PASS)** |
| **`UT17`** | `BR10` (Biên điểm `99→100`) & `BR07` (Dị ứng hoạt chất) | `KhachHang.EarnPoints`, `DeductPoints`, `HasAllergyConflict`, `EnsureNoAllergyConflict` | **BVA + EP**: `99`đ + `9_999m` (`0`đ) → `99`; + `10_000m` (`1`đ) → `100` (`Silver`); mốc `500` (`Gold`), `1000` (`VIP`); trừ về sàn `0`; dị ứng `"Penicillin, Aspirin"` không phân biệt hoa thường | Thăng/hạ hạng chính xác mọi mốc, không âm điểm; `PENICILLIN`/`aspirin` ném `AllergyConflictException`; `Paracetamol` an toàn | **DONE (PASS)** |
| **`UT18`** | `4.6` GoF Strategy (`decimal` + BVA + OCP) | `MemberTierDiscountStrategy`, `BulkOrderDiscountStrategy`, `NoDiscountStrategy`, `DiscountStrategyResolver` | **BVA + Precision**: Silver 3% trên `333_350m` (`10_000.5` → `10_001m` AwayFromZero); Bulk biên `999_999m` (`0m`), `1_000_000m` (`50_000m`), `5_000_000m` (trần `200_000m`) | Chính xác kiểu `decimal` đến từng đồng; `Resolver` tra cứu động không cần `switch` | **DONE (PASS)** |
| **`UT19`** | `UC07` + `4.5` DIP + **Mock chéo TV1 #1** | `PharmacyCheckoutFacade.CompleteSale(...)` | **Moq** `IInventoryService` trả về 2 lô FEFO khác giá vốn (`15_000m` & `16_500m`) + `MemberTier` Silver 3% | Lưu đúng 2 dòng `ChiTietHoaDon`, `TongThanhToan == 485_000m`, `GrossProfit == 170_000m`, `Commit` 1 lần, `Publish<InvoiceCompletedEvent>` 1 lần, `Rollback` 0 lần | **DONE (PASS)** |
| **`UT20`** | `UC07` + ACID + **Mock chéo TV1 #2** | `PharmacyCheckoutFacade.CompleteSale(...)` | **Moq** `IInventoryService.AllocateAndDeductFefo` ném `InsufficientStockException` | Ném `InsufficientStockException`; verify `IHoaDonRepository.Insert` **NEVER**, `UpdateLoyalty` **NEVER**, `Commit` **NEVER**, `Publish` **NEVER**, `uow.Rollback()` **1 lần** | **DONE (PASS)** |
| **`UT21`** | `BR07+` (Dị ứng chéo nhóm dược lý) | `KhachHang.HasAllergyConflict` & `EnsureNoAllergyConflict` | **EP**: KH dị ứng `"Penicillin"` kiểm tra `Amoxicillin`, `Augmentin` (Beta-lactam) & KH dị ứng `"Aspirin"` kiểm tra `Ibuprofen` (NSAID) vs `Paracetamol` | Tự động chặn `Amoxicillin`/`Augmentin` & `Ibuprofen` bằng `AllergyConflictException`; `Paracetamol` trả `false` (an toàn) | **DONE (PASS)** |
| **`UT22`** | `BR11` (Trợ lý An toàn Lâm sàng) | `ClinicalSafetyAdvisor.EvaluateDrugs` & `EvaluateCart` | **EP + Moq**: Giỏ gồm `TH001` (`Paracetamol, Caffeine`) + `TH002` (`Paracetamol`) + `TH004` (`Amoxicillin`) + `TH010` (`Diosmectite`) cho `KH003` (`Penicillin`) | Phát hiện đủ 3 nhóm cảnh báo sắp giảm dần theo Severity: `Critical` dị ứng chéo `BR07+`, `Critical` trùng `Paracetamol`, `Warning` tương tác `Diosmectite ↔ Amoxicillin` | **DONE (PASS)** |
| **`UT23`** | `BR12` GoF Strategy #4 (`NearExpiryClearanceStrategy`) | `NearExpiryClearanceStrategy.CalculateDiscount` & `DiscountStrategyResolver` | **BVA + Precision + OCP**: `99_999m`, `100_000m`, `1_500_000m`, `2_000_000m` (trần `150_000m`), `123_455m` (`12_345.5` → `12_346m` AwayFromZero) + Resolver 4 chiến lược | `0m`, `10_000m`, `150_000m`, `150_000m`, `12_346m`; Resolver nạp động 4 strategies (`NEAR_EXPIRY_10`) không sửa code cũ | **DONE (PASS)** |
| **`UT24`** | `F2.4.2` Dự báo Nhập hàng (`DaysOfSupply`) & RBAC | `SmartReorderForecastService.CalculateForecast` & `GenerateReorderForecast` | **BVA + Precision + Moq + RBAC**: 3 thuốc (1 `Urgent` dưới MinStock, 1 `ReorderSoon` `DaysOfSupply = 20.0`, 1 `Stable` `DaysOfSupply = 50.0`) + `Pharmacist` gọi thẳng Service | `AvgDailySales`, `DaysOfSupply`, `SuggestedReorderQty` khớp tuyệt đối tính tay; `Pharmacist` bị chặn bằng `UnauthorizedAccessDomainException` | **DONE (PASS)** |
| **`IT02`** | `UC08` (Hủy HĐ `Completed` hoàn kho TV1 + trừ điểm) | `PharmacyCheckoutFacade.CancelInvoice` trên Seed DB thật | Seed DB `02_SeedData_120Plus.sql` (`HD-202611-007`) | DB `HoaDon.TrangThai = 3`, tồn từng `LoThuoc` TV1 tăng hoàn đủ, `KhachHang.DiemTichLuy` giảm tương ứng | **DONE (PASS)** |
| **`IT04`** | ACID Rollback xuyên PH #1 (Lỗi lúc bán) | `PharmacyCheckoutFacade.CompleteSale` + Fault-Injection Repo | Tiêm `DataAccessException` khi cập nhật điểm KH sau khi TV1 đã trừ `LoThuoc` | Rollback 100%: `LoThuoc.SoLuongTon` TV1 giữ nguyên, 0 `HoaDon` mồ côi | **DONE (PASS)** |
| **`IT06`** | ACID Rollback xuyên PH #2 (Lỗi lúc hủy) | `PharmacyCheckoutFacade.CancelInvoice` + Fault-Injection Repo | Tiêm lỗi khi trừ điểm KH sau khi TV1 đã hoàn tồn `LoThuoc` | Rollback 100%: `HoaDon` giữ `Completed`, tồn kho TV1 không bị cộng đúp | **DONE (PASS)** |
| **`IT07`** | `BC05` Tổng hợp liên PH khớp tính tay | `ConsolidatedReportService.GetGrossProfitReport` | Seed DB `02_SeedData_120Plus.sql` (`01/09–01/12/2026`) | Khớp 100% `SeedData_ExpectedReports.md`: `DoanhThuThuc = 20_049_720m`, `COGS = 14_477_000m`, `ThietHai = 1_380_000m`, `LoiNhuanGop = 4_192_720m` | **DONE (PASS)** |
| **`IT10`** | `3.3` RBAC 3 vai trò tầng Service (vượt UI) | `SalesService.CancelInvoice` & `PharmacyCheckoutFacade.CompleteSale` | `Pharmacist` gọi hủy HĐ; `WarehouseManager` gọi bán hàng; `Admin` gọi hợp lệ | `Pharmacist` & `WarehouseManager` bị chặn bằng `UnauthorizedAccessDomainException`; `Admin` PASS | **DONE (PASS)** |

---

## 3. LỘ TRÌNH CA KIỂM THỬ MỞ RỘNG THEO `BFD.pdf` (`UT25–UT32` & `IT11–IT14` — `PLANNED`)

*(Chi tiết phân công triển khai xem tại [`PhanTich_BFD_Va_PhanCong_TV1_TV2.md`](../01_PhanTich_Va_PhanCong/PhanTich_BFD_Va_PhanCong_TV1_TV2.md).)*

| TC ID | Phụ trách | Yêu cầu / BR | Đối tượng kiểm thử | Kỳ vọng kiểm chứng chính | Trạng thái |
| :---: | :---: | :--- | :--- | :--- | :---: |
| **`UT25`** | `[TV1]` | `BR13` (Biên số tiền trả nợ) | `PhieuThanhToanCongNo` & `SupplierDebtPaymentService` | Chặn trả `<= 0` hoặc `> CongNoHienTai`; trả hợp lệ giảm đúng công nợ NCC | **PLANNED** |
| **`UT26`** | `[TV1]` | `BR13` (Hủy phiếu trả nợ ≤ 24h) | `SupplierDebtPaymentService.CancelPayment` | Chỉ `Admin` hủy trong 24h & cộng hoàn lại công nợ; hủy lần 2 ném `InvalidStateTransitionException` | **PLANNED** |
| **`UT27`** | `[TV1]` | `3.2` Quét lô hết hạn | `InventoryBatchService.MarkExpiredBatches` | Chuyển đúng lô `Active` có `HanSuDung <= referenceDate` sang `Expired` | **PLANNED** |
| **`UT28`** | `[TV1]` | `4.4` Cross-Module LSP | `DocumentAuditEngine.GenerateAuditSummary` | Nhận thêm `PhieuThanhToanCongNo` (TV1) & `PhieuDoiTra` (TV2) không `cast` | **PLANNED** |
| **`UT29`** | `[TV2]` | `BR14` (Biên ngày & trần KM) | `KhuyenMai.CalculateDiscount` | Ngoài khoảng `[NgayBatDau, NgayKetThuc]` hoặc dưới `DonToiThieu` trả `0m`; không vượt `GiamToiDa` | **PLANNED** |
| **`UT30`** | `[TV2]` | `2.4` Cầu nối KM vào Strategy | `CatalogPromotionDiscountStrategy` | Tương thích `DiscountStrategyResolver` và tính chính xác bằng `decimal` | **PLANNED** |
| **`UT31`** | `[TV2]` | `BR15` (Hạn 7 ngày & SL trả) | `PhieuDoiTra` | HĐ chưa `Completed`, quá 7 ngày, hoặc `SLTra > SLMua - SLDaTra` đều bị chặn | **PLANNED** |
| **`UT32`** | `[TV2]` | `4.3` + **Mock TV1** Đổi trả | `ReturnExchangeService` (Mock `IInventoryService`) | `CoHoanKho = true` gọi `RestoreBatchStock` 1 lần; `CoHoanKho = false` không hoàn kho; lỗi thì `Rollback` | **PLANNED** |
| **`IT11`** | `[TV1]` | `3.4` ACID Thanh toán công nợ | `SupplierDebtPaymentService` trên SQL Server | Thanh toán thành công giảm `NhaCungCap.CongNoHienTai`; tiêm lỗi Rollback sạch 100% | **PLANNED** |
| **`IT12`** | `[TV1]` | `5.3` Báo cáo `BC02` mới | `InventoryReportService.GetProcurementAndDebtReport` | Cột `TongDaThanhToanTrongKy` khớp tổng phiếu chi công nợ hoàn tất | **PLANNED** |
| **`IT13`** | `[TV2]` | `4.3` ACID Đổi trả liên PH | `ReturnExchangeService` trên SQL Server | Hoàn tồn đúng `LoThuoc` TV1 + trừ điểm KH; tiêm lỗi Rollback sạch 100% | **PLANNED** |
| **`IT14`** | `[TV2]` | `5.1` Đối chiếu `BC05` sau đổi trả | `ConsolidatedReportService.GetGrossProfitReport` | Doanh thu thuần & lợi nhuận gộp `BC05` trừ chính xác khoản hoàn đổi trả | **PLANNED** |
