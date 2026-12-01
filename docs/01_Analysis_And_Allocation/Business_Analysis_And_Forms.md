# PHÂN TÍCH NGHIỆP VỤ, 04 BIỂU MẪU GỐC & ĐẶC TẢ USE CASES (`UC01–UC14`)
## Đề tài: Hệ thống Thông tin Quản lý Nhà thuốc GPP (`PharmacyManagement` — MI4090)

> **Tài liệu liên kết**:
> - [`System_Survey_And_Extensions.md`](System_Survey_And_Extensions.md) *(Khảo sát `4W+1H`, 5 hệ thống `P1–P5`, 4 Output, tỷ trọng 60/40 & 3 tính năng đột phá)*
> - [`BFD_Analysis_And_Task_Allocation.md`](BFD_Analysis_And_Task_Allocation.md) *(Đối chiếu 18 chức năng [`BFD.pdf`](../Diagrams/BFD.pdf) & Phân công TV1/TV2)*
> - [`Database_UI_Design_And_Conventions.md`](Database_UI_Design_And_Conventions.md) *(Chuyển đổi ERD → 3NF, 17 màn hình React Clinical Clarity & Quy ước code)*
> - **Mục tiêu kiểm định**: Đáp ứng **Tiêu chí 3.1** (Biểu mẫu gốc, BFD ↔ UC ↔ Code), **3.3** (Quy tắc nghiệp vụ & RBAC) và câu hỏi nhiễu loạn `Δ` trong Rubric MI4090 (`Grading_Guide`).

---

## 1. MÔ PHỎNG & ÁNH XẠ 04 BIỂU MẪU CHỨNG TỪ GỐC GPP (`BM01–BM04`)

*(Theo lộ trình mở rộng `BFD.pdf` mục `3.4` và `4.3`, hệ thống bổ sung thêm `BM05` Phiếu thanh toán công nợ NCC và `BM06` Phiếu đổi trả thuốc tại Mục 1.5.)*

### 1.1. `BM01` — Phiếu Nhập Kho Thuốc (Kiêm Biên bản Kiểm nhập GPP — `[TV1]`)

```text
NHÀ THUỐC THỰC HÀNH TỐT GPP                     Mẫu số: BM01-GPP
                                                 Số phiếu: PN-202611-001
                                                 Ngày nhập: 22/11/2026
                     PHIẾU NHẬP KHO THUỐC

Nhà cung cấp : [NCC01] Công ty CP Dược phẩm TW1    SĐT: 024-3825-xxxx
Người lập    : DS. Kho (kho01)                     Trạng thái: Draft / Completed / Cancelled
Ghi chú      : Nhập bổ sung nhóm kháng sinh & hạ sốt tháng 11/2026

+-----+----------+-------------------+--------------+-----+----------+------------+------------+----------+--------------+---------------+
| STT | Mã thuốc | Tên thuốc         | Hoạt chất    | ĐVT | Số lô    | NSX        | HSD        | SL nhập  | Đơn giá nhập | Thành tiền    |
+-----+----------+-------------------+--------------+-----+----------+------------+------------+----------+--------------+---------------+
|  1  | TH001    | Hapacol 500mg     | Paracetamol  | Hộp | LO2611A  | 15/08/2026 | 15/08/2028 |       50 |       18,000 |       900,000 |
|  2  | TH002    | Augmentin 1g      | Amoxicillin  | Hộp | LO2611B  | 01/09/2026 | 01/09/2028 |       30 |      185,000 |     5,550,000 |
+-----+----------+-------------------+--------------+-----+----------+------------+------------+----------+--------------+---------------+
                                                              TỔNG GIÁ TRỊ PHIẾU NHẬP:     6,450,000 VNĐ
```

| Vùng | Trường trên `BM01` | Kiểu & Định dạng | Bảng / Cột CSDL ánh xạ | Quy tắc kiểm tra |
| :--- | :--- | :--- | :--- | :--- |
| Header | Số phiếu / Ngày nhập | `string` (`PN-YYYYMM-XXX`), `dd/MM/yyyy` | `ImportReceipt.ImportReceiptCode`, `DocumentDate` | Duy nhất (`UQ`), khác rỗng |
| Header | Nhà cung cấp / Trạng thái | `int` / `DocumentStatus` | `ImportReceipt.SupplierId`, `Status` | NCC `IsActive = 1`; State Guard `BR02` |
| Grid | Thuốc / Số lô / NSX / HSD | `int` / `string` / `DATE` | `ImportReceiptItem` → `DrugBatch` | Thuốc `IsActive = 1`; `ExpiryDate > ManufactureDate` & `ExpiryDate > DocumentDate + 30 ngày` (`BR01`) |
| Grid/Footer | SL nhập / Đơn giá nhập / Tổng tiền | `int` / `decimal` (`#,##0`) | `Quantity`, `UnitImportPrice`, `TotalImportAmount` | `Quantity > 0`, `UnitImportPrice > 0`, cộng `CurrentDebt` khi duyệt |

### 1.2. `BM02` — Biên Bản Kiểm Kê & Xuất Hủy Thuốc Quá Hạn / Hỏng (`[TV1]`)

```text
NHÀ THUỐC THỰC HÀNH TỐT GPP                     Mẫu số: BM02-GPP
                                                 Số biên bản: PXH-202611-001
                                                 Ngày lập: 22/11/2026
         BIÊN BẢN KIỂM KÊ & ĐỀ XUẤT XUẤT HỦY THUỐC HẾT HẠN / HỎNG

Người lập đề xuất : DS. Kho (kho01)               Người phê duyệt: Chủ nhà thuốc (Admin)
Lý do xuất hủy    : Thuốc hết hạn sử dụng theo kiểm kê định kỳ tháng 11/2026
Trạng thái        : Draft / Completed / Cancelled

+-----+----------+------------------+----------+------------+-------------+--------+---------+------------------+------------------+
| STT | Mã thuốc | Tên thuốc        | Số lô    | HSD        | TT trước    | SL tồn | SL hủy  | Giá nhập lịch sử | Giá trị thiệt hại|
+-----+----------+------------------+----------+------------+-------------+--------+---------+------------------+------------------+
|  1  | TH005    | Siro Ho Bảo Thanh| LO2410X  | 10/11/2026 | Expired     |     12 |      12 |           42,000 |          504,000 |
+-----+----------+------------------+----------+------------+-------------+--------+---------+------------------+------------------+
                                                              TỔNG GIÁ TRỊ THIỆT HẠI:       504,000 VNĐ
```

| Vùng | Trường trên `BM02` | Kiểu & Định dạng | Bảng / Cột CSDL ánh xạ | Quy tắc kiểm tra |
| :--- | :--- | :--- | :--- | :--- |
| Header | Số biên bản / Ngày lập / Lý do | `string`, `dd/MM/yyyy` | `DisposalReceipt.DisposalReceiptCode`, `DocumentDate`, `DisposalReason` | Duy nhất, lý do không rỗng |
| Header | Người duyệt / Trạng thái | `int?` / `DocumentStatus` | `DisposalReceipt.ApprovedByUserId`, `Status` | **Chỉ `Admin`** được duyệt (`BR04`) |
| Grid | Lô thuốc / SL hủy / Giá vốn | `int` / `decimal` (`#,##0`) | `DisposalReceiptItem(DrugBatchId, DisposedQuantity, HistoricalCostPrice)` | Lô chưa `Disposed`; `0 < DisposedQuantity <= QuantityOnHand`; giá vốn lấy từ `DrugBatch.HistoricalCostPrice` |

### 1.3. `BM03` — Đơn Thuốc Bác Sĩ Chuẩn Bộ Y Tế (Rx — `[TV2]`)

```text
SỞ Y TẾ HÀ NỘI — BỆNH VIỆN BẠCH MAI                  Mẫu số: BM03-BYT (Rx)
Cơ sở y tế: Bệnh viện Bạch Mai                       Mã đơn: DT-202611-002
                                                     Ngày kê: 28/11/2026
                                                     Hạn lĩnh thuốc (5 ngày): 03/12/2026
                          ĐƠN THUỐC BÁC SĨ (Rx)

Họ tên bệnh nhân : [KH008] Bùi Quang Minh            SĐT: 0911000008
Tiền sử dị ứng   : Không                             Bác sĩ kê đơn: BS. Phạm Văn Khoa
Chẩn đoán        : Theo dõi tăng huyết áp định kỳ    Trạng thái: Pending / Fulfilled / Expired

+-----+----------+---------------------+--------------------+-----+--------+--------------------------------+
| STT | Mã thuốc | Tên thuốc (Rx)      | Hoạt chất          | ĐVT | SL kê  | Liều dùng & Cách dùng          |
+-----+----------+---------------------+--------------------+-----+--------+--------------------------------+
|  1  | TH007    | Amlodipin 5mg Stella| Amlodipine         | Hộp |      6 | Uống 1 viên buổi sáng          |
|  2  | TH008    | Losartan 50mg Stada | Losartan Potassium | Hộp |      4 | Uống 1 viên buổi sáng          |
+-----+----------+---------------------+--------------------+-----+--------+--------------------------------+
```

| Vùng | Trường trên `BM03` | Kiểu & Định dạng | Bảng / Cột CSDL ánh xạ | Quy tắc kiểm tra |
| :--- | :--- | :--- | :--- | :--- |
| Header | Mã đơn / Bệnh nhân / Bác sĩ / Cơ sở | `string`, `int` | `Prescription(PrescriptionCode, CustomerId, PrescribingDoctor, MedicalFacility, Diagnosis)` | Bệnh nhân `IsActive = 1`; kiểm `BR07+` dị ứng |
| Header | Ngày kê / Hạn lĩnh thuốc | `DATE` (`dd/MM/yyyy`) | `Prescription.PrescriptionDate`, `ExpiryDate` | `ExpiryDate = PrescriptionDate + 5 ngày` (`BR06`) |
| Grid | Thuốc Rx / SL kê / Liều dùng | `int`, `string` | `PrescriptionItem(DrugId, PrescribedQuantity, Dosage, UsageInstructions)` | Bắt buộc `Drug.IsPrescriptionOnly = 1`; `PrescribedQuantity > 0` |

### 1.4. `BM04` — Hóa Đơn Bán Lẻ Thuốc Nhà Thuốc GPP (`[TV2]`)

```text
NHÀ THUỐC THỰC HÀNH TỐT GPP                          Mẫu số: BM04-GPP
                                                     Số HĐ: HD-202611-002
                                                     Ngày lập: 12/11/2026 10:30
                     HÓA ĐƠN BÁN LẺ THUỐC (OTC / Rx)

Khách hàng       : [KH011] Dương Thị Phương          Hạng: VIP (1,480 điểm)
Đơn thuốc Rx kèm : DT-202611-001 (BS. Lê Thanh Tùng) Thu ngân: banhang01 (Lê Dược Sĩ)
Chiến lược giảm  : MEMBER_TIER (VIP -8%)             Thanh toán: Chuyển khoản

+-----+----------+------------------------+--------------+------------+-----+-----------+------------+
| STT | Mã thuốc | Tên thuốc              | Số lô FEFO   | HSD lô     | SL  | Đơn giá   | Thành tiền |
+-----+----------+------------------------+--------------+------------+-----+-----------+------------+
|  1  | TH004    | Amoxicillin 500mg DHG  | LOT-AM-2609A | 22/12/2026 |  20 |    55,000 |  1,100,000 |
|  2  | TH008    | Losartan 50mg Stada    | LOT-LO-2610A | 26/12/2026 |  20 |    72,000 |  1,440,000 |
+-----+----------+------------------------+--------------+------------+-----+-----------+------------+
                                                          TẠM TÍNH       :  2,540,000 VNĐ
                                                          GIẢM GIÁ (-8%) :   -203,200 VNĐ
                                                          TỔNG THANH TOÁN:  2,336,800 VNĐ
                                                          ĐIỂM TÍCH LŨY  :       +233 điểm
```

| Vùng | Trường trên `BM04` | Kiểu & Định dạng | Bảng / Cột CSDL ánh xạ | Quy tắc kiểm tra |
| :--- | :--- | :--- | :--- | :--- |
| Header | Số HĐ / Ngày lập / KH / Đơn Rx | `string`, `dd/MM/yyyy HH:mm` | `Invoice(InvoiceCode, DocumentDate, CustomerId, PrescriptionId)` | Đơn Rx bắt buộc nếu có thuốc `IsPrescriptionOnly = 1` (`BR06`) |
| Header | Chiến lược giảm / PT Thanh toán | `string` / `PaymentMethod` | `DiscountStrategyCode`, `PaymentMethod` | Nạp động từ `DiscountStrategyResolver` |
| Grid | Thuốc / Lô FEFO / SL / Giá bán / Giá vốn | `int` / `decimal` (`#,##0`) | `InvoiceItem(DrugId, DrugBatchId, Quantity, HistoricalUnitPrice, HistoricalCostPrice)` | Trừ FEFO (`BR03`), snapshot giá bán & vốn (`BR08`) |
| Footer | Tạm tính / Giảm giá / Tổng TT / Điểm | `decimal` (`#,##0`) / `int` | `Subtotal`, `DiscountAmount`, `TotalAmount`, `EarnedPoints` | `TotalAmount = Subtotal - DiscountAmount`; hủy trong 24h chỉ `Admin` (`BR09`) |

### 1.5. Biểu mẫu dự kiến mở rộng theo `BFD.pdf`
- **`BM05` — Phiếu Thanh Toán Công Nợ NCC (`3.4` — `[TV1]`)**: `PaymentCode`, `Supplier`, `DebtBeforePayment`, `PaymentAmount`, `RemainingDebt`, `PaymentMethod`, `ReferenceNumber` (`BR13`).
- **`BM06` — Phiếu Đổi / Trả Thuốc (`4.3` — `[TV2]`)**: `ReturnDocumentCode`, `OriginalInvoice`, `Customer`, `TransactionType (Return / Exchange)`, danh sách `(Drug, DrugBatch, ReturnedQuantity, HistoricalRefundUnitPrice, RestockToInventory)` (`BR15`).

---

## 2. ĐẶC TẢ USE CASES (`UC01–UC14`) & LUỒNG LIÊN PHÂN HỆ

### 2.1. Danh mục Use Cases hiện tại (`UC01–UC14`)

| Mã UC | Tên Use Case | Nhánh `BFD.pdf` | Màn hình React (UI) | Actor hợp lệ (RBAC) | Quy tắc nghiệp vụ & Ngoại lệ trọng tâm |
| :---: | :--- | :---: | :--- | :--- | :--- |
| **`UC01`** | Quản lý Danh mục Thuốc & NCC | `2.1`, `2.2` | `DrugCatalogPage`, `SupplierCatalogPage` | `Admin`, `WarehouseManager` (Ghi); `Pharmacist` (Đọc) | Khóa mềm `IsActive = 0`; chặn `Pharmacist` gọi hàm ghi bằng `UnauthorizedAccessDomainException`. |
| **`UC02`** | Lập, Duyệt & Hủy Phiếu nhập *(phức hợp)* | `3.1` | `ImportReceiptPage` **[M-D #1]** | `Admin`, `WarehouseManager` | `BR01` (`HSD > NSX`, `HSD > NgayNhap + 30 ngày`); `BR02` (duyệt ACID sinh `DrugBatch` + cộng công nợ NCC; hủy khi lô chưa xuất bán). |
| **`UC03`** | Kiểm kê & Xuất hủy thuốc *(phức hợp)* | `3.3` | `StockDisposalPage` **[M-D #2]** | Lập & Kiểm kê: `Admin`/`WarehouseManager`; **Duyệt: chỉ `Admin`** | Tab 1 kiểm kê tồn kho theo lô (`EvaluateStockCount` tự tính chênh lệch & lọc quá hạn/thiếu) chuyển sang Tab 2 Biên bản Xuất hủy; `BR04`: `RoleGuard(Admin)` tại `StockDisposalService.ApproveDisposal`. |
| **`UC04`** | Phân bổ & Hoàn tồn kho FEFO *(liên PH)* | `3.2`, `4.2` | `DrugBatchManagementPage` / gọi qua `IInventoryService` | Hệ thống TV2 trong `IUnitOfWork` | `BR03` (FEFO ưu tiên HSD sớm nhất, bỏ qua hết hạn); `BR05` (hoàn kho không vượt `InitialQuantity` & trừ ngược lô `DeductSpecificBatchStock` khi hủy đổi trả, chặn lô `Disposed`/thiếu tồn). |
| **`UC05`** | Cảnh báo Kho & Báo cáo `BC01`, `BC02` | `5.2`, `5.3` | `MainShellLayout`, `InventoryReportsPage` | `Admin`, `WarehouseManager` | Observer (`LowStockAlertObserver`, `NearExpiryAlertObserver`) + SSE + `ReportExporterFactory` xuất Excel/PDF sạch font. |
| **`UC06`** | Quản lý Khách hàng & Đơn Rx | `2.3`, `4.1` | `CustomerCatalogPage`, `PrescriptionPage` **[M-D #3]** | `Admin`, `Pharmacist` | `BR06` (thuốc `IsPrescriptionOnly = 1`, hiệu lực 5 ngày, cho phép sửa đơn `Pending` qua `UpdatePrescription`); `BR07+` (dị ứng/dị ứng chéo); `BR10` (4 hạng thành viên). |
| **`UC07`** | Bán thuốc POS OTC/Rx *(phức hợp + liên PH)* | `4.2` | `PosCheckoutPage` **[M-D #4]** | `Admin`, `Pharmacist` | Xem luồng chi tiết tại Mục 2.2 (tích hợp cảnh báo lâm sàng `ClinicalSafetyAdvisor` `BR07+`/`BR11` ngay tại POS). |
| **`UC08`** | Hủy Hóa đơn & Hoàn kho *(phức hợp + liên PH)* | `4.2` | `PosCheckoutPage` | **Chỉ `Admin`** | Xem luồng chi tiết tại Mục 2.2. |
| **`UC09`** | Quản trị Tài khoản, Hồ sơ, Đổi MK & Đăng nhập/Đăng xuất | `1.1–1.3` | `LoginPage`, `MainShellLayout`, `UserManagementPage`, `AccountSettingsModal` | **Chỉ `Admin`** (riêng Login/Hồ sơ & Đổi MK cá nhân/Logout cho mọi vai trò) | PBKDF2-SHA256 (`100.000 iterations`), Avatar Dropdown Menu trên `MainShellLayout` gồm Hồ sơ cá nhân (`UpdateOwnProfile` + ảnh đại diện), Đổi MK (`ChangeOwnPassword`) & Đăng xuất (`Logout`), chặn tài khoản `IsActive = 0`, cấm tự khóa/hạ quyền Admin. |
| **`UC10`** | Báo cáo Doanh thu, Đơn Rx & Lợi nhuận Gộp *(liên PH)* | `5.1` | `RevenueProfitReportPage` | `Admin` (`BC03–05` + Đối soát LSP), `Pharmacist` (`BC03–04`) | CTE+JOIN tối ưu (0 N+1), `BC04` là tab phân tích phụ trợ `5.1`, tích hợp nút **Đối soát Sổ chứng từ (LSP)** (`DocumentAuditEngine`) cho Admin, cập nhật realtime qua `DashboardMetricsObserver`. |
| **`UC11`** | Dự báo Nhập hàng & Kịch bản Xả kho Cận date ★ | `5.4` | `ForecastAndClearancePage` | `Admin`, `WarehouseManager` (2 tab đúng mục `5.4`) | `SmartReorderForecastService` (`DaysOfSupply`) + `BR12` (`NEAR_EXPIRY_10`) xuất Excel/PDF; cảnh báo lâm sàng `ClinicalSafetyAdvisor` (`BR07+`/`BR11`) tích hợp trực tiếp tại `PosCheckoutPage` (`4.2`). |
| **`UC12`** | Quản lý Danh mục Khuyến mãi | `2.4` | `PromotionCatalogPage` | `Admin` (CRUD), `Pharmacist` (Đọc) | `BR14`: kiểm hiệu lực ngày, `% ∈ (0, 100]`, ngưỡng đơn tối thiểu & trần giảm; tích hợp chọn trên POS. |
| **`UC13`** | Thanh toán Công nợ Nhà cung cấp | `3.4` | `SupplierDebtPaymentPage` | `Admin`, `WarehouseManager` (Hủy: `Admin`) | `BR13`: trả `0 < PaymentAmount <= CurrentDebt`, ACID cập nhật `Supplier.CurrentDebt`, phản ánh lên `BC02`. |
| **`UC14`** | Quản lý Đổi trả Thuốc *(liên PH)* | `4.3` | `ReturnExchangePage` **[M-D #5]** | `Admin`, `Pharmacist` (Hủy: `Admin`) | `BR15`: HĐ `Completed` ≤ 7 ngày, `SL trả <= SL mua - SL đã trả`, ACID hoàn kho TV1 (`RestoreBatchStock`) + trừ điểm KH; khi Admin hủy hoàn ngược lô (`DeductSpecificBatchStock`) + cộng điểm; loại `Exchange` tính chênh lệch & mở nhanh POS. |

### 2.2. Luồng đầu–cuối 02 Use Cases Liên phân hệ Trọng tâm (`UC07` & `UC08`)
- **`UC07` — Bán thuốc OTC/Rx FEFO (`TV2 ↔ TV1`)**:
  `PosCheckoutPage` (React) → `SalesController.CompleteSale` (Web API) → `PharmacyCheckoutFacade.CompleteSale` (TV2) mở `IUnitOfWork.BeginTransaction()` → gọi `IInventoryQueryService.GetDrugInfo` kiểm `IsPrescriptionOnly` (`BR06`) & `ActiveIngredient` dị ứng (`BR07+`) → gọi **`IInventoryService.AllocateAndDeductFefo(..., uow)`** (TV1 trừ `DrugBatch` theo FEFO, trả `DrugBatchId` + `HistoricalCostPrice`) → TV2 áp `IDiscountStrategy`, lưu `Invoice` + `InvoiceItem` (snapshot `HistoricalUnitPrice` & `HistoricalCostPrice`), cập nhật `Prescription = Fulfilled`, cộng điểm `Customer` (`BR10`) → `uow.Commit()` → `IPharmacyEventBus.Publish(...)` cập nhật cảnh báo kho TV1 & Dashboard TV2 qua SSE. Bất kỳ lỗi nào ở giữa đều `uow.Rollback()` khôi phục sạch `DrugBatch` TV1.
- **`UC08` — Hủy Hóa đơn & Hoàn tồn kho (`TV2 ↔ TV1`)**:
  `SalesService.CancelInvoice` (TV2) kiểm `RoleGuard(Admin)` (`BR09`) + kiểm hạn ≤ 24h & State Guard `Invoice` → mở `IUnitOfWork.BeginTransaction()` → đổi `Invoice` sang `Cancelled` → gọi **`IInventoryService.RestoreBatchStock(items, uow)`** (TV1 kiểm `BR05` và cộng hoàn đúng từng `DrugBatchId`) → TV2 trừ điểm `Customer` → `uow.Commit()` → phát `InvoiceCancelledEvent`.

---

## 3. MA TRẬN TRUY VẾT `A ↔ B` & PHẢN BIỆN NHIỄU LOẠN (`Δ`)

### 3.1. Ma trận truy vết Biểu mẫu ↔ `BFD.pdf` ↔ Màn hình React ↔ CSDL ↔ Code

| Nguồn / Biểu mẫu | Mục `BFD.pdf` | Màn hình React (UI) | Cột hiển thị chính | Bảng & Cột CSDL 3NF | Lớp Domain / Service ánh xạ |
| :--- | :---: | :--- | :--- | :--- | :--- |
| Danh mục GPP | `2.1`, `2.2`, `2.4` | `DrugCatalogPage`, `SupplierCatalogPage`, `PromotionCatalogPage` | `DrugCode`, `DrugName`, `ActiveIngredient`, `ListPrice`, `CurrentDebt`, `PromotionCode` | `Drug`, `DrugCategory`, `Supplier`, `Promotion` | `Drug`, `Supplier : PersonBase`, `Promotion`, `CatalogService`, `PromotionService` |
| `BM01` Phiếu nhập | `3.1` | `ImportReceiptPage` | `BatchNumber`, `ManufactureDate`, `ExpiryDate`, `Quantity`, `UnitImportPrice`, `TotalImportAmount` | `ImportReceipt`, `ImportReceiptItem`, `DrugBatch` | `ImportReceipt : BaseDocument`, `ProcurementService`, `DrugBatch` |
| `BM02` Xuất hủy | `3.3` | `StockDisposalPage` | `BatchNumber`, `ExpiryDate`, `QuantityOnHand`, `DisposedQuantity`, `HistoricalCostPrice`, `TotalLossAmount` | `DisposalReceipt`, `DisposalReceiptItem`, `DrugBatch` | `DisposalReceipt : BaseDocument`, `StockDisposalService` |
| Sổ lô & BC Kho | `3.2`, `5.2`, `5.3` | `DrugBatchManagementPage`, `InventoryReportsPage` | `BatchNumber`, `ExpiryDate`, `DaysRemaining`, `StockValue`, `TotalPaidInPeriod`, `CurrentDebt` | `DrugBatch`, `ImportReceipt`, `Supplier`, `SupplierDebtPayment` | `InventoryBatchService`, `InventoryReportService`, `ReportExporterFactory` |
| `BM05` Trả nợ NCC | `3.4` | `SupplierDebtPaymentPage` | `PaymentCode`, `SupplierId`, `PaymentAmount`, `PaymentMethod`, `ReferenceNumber` | `SupplierDebtPayment`, `Supplier` | `SupplierDebtPayment : BaseDocument`, `SupplierDebtPaymentService` |
| Danh mục KH | `2.3` | `CustomerCatalogPage` | `CustomerCode`, `FullName`, `AllergyHistory`, `LoyaltyPoints`, `MemberTier` | `Customer` | `Customer : PersonBase`, `CustomerService` |
| `BM03` Đơn thuốc Rx | `4.1` | `PrescriptionPage` | `PrescriptionCode`, `PrescribingDoctor`, `PrescriptionDate`, `ExpiryDate`, `Drug`, `PrescribedQuantity`, `Dosage` | `Prescription`, `PrescriptionItem` | `Prescription : BaseDocument`, `PrescriptionService` |
| `BM04` Hóa đơn POS | `4.2` | `PosCheckoutPage` | `InvoiceCode`, `DrugBatchId`, `Quantity`, `HistoricalUnitPrice`, `DiscountAmount`, `TotalAmount` | `Invoice`, `InvoiceItem` | `Invoice : BaseDocument`, `PharmacyCheckoutFacade`, `IDiscountStrategy` |
| `BM06` Đổi trả | `4.3` | `ReturnExchangePage` | `ReturnDocumentCode`, `OriginalInvoiceId`, `TransactionType`, `ReturnedQuantity`, `RestockToInventory` | `ReturnReceipt`, `ReturnReceiptItem` | `ReturnReceipt : BaseDocument`, `ReturnExchangeService` |
| Quản trị & BC Tổng | `1.1–1.3`, `5.1`, `5.4` | `LoginPage`, `UserManagementPage`, `RevenueProfitReportPage`, `ForecastAndClearancePage` | `Role`, `NetRevenue`, `COGS`, `GrossProfit`, `DaysOfSupply` | `User`, CTE+JOIN 18 bảng | `AuthUserService`, `ConsolidatedReportService`, `ClinicalSafetyAdvisor`, `SmartReorderForecastService` |

### 3.2. Các tình huống nhiễu loạn (`Δ1–Δ4`) cần nắm vững khi bảo vệ
1. **`Δ1` — Thêm bước duyệt 2 cấp cho `ImportReceipt` > 50 triệu (`Draft → PendingApproval → Completed`)**: Thêm `PendingApproval` vào `DocumentStatus`, cột `ApprovedByUserId` trên `ImportReceipt`, tách `SubmitForApproval()` và kiểm `RoleGuard(Admin)` trong `ProcurementService.ApproveImport`.
2. **`Δ2` — Đổi trả góp công nợ NCC từ `1–n` sang `n–n` (1 phiếu chi trả cho nhiều phiếu nhập)**: Giữ bảng `SupplierDebtPayment` (mục `3.4`) và thêm bảng trung gian `PaymentAllocation(SupplierDebtPaymentId, ImportReceiptId, AllocatedAmount)`.
3. **`Δ3` — Xóa cha `Drug`/`DrugBatch` bên TV1 khi TV2 đã có `InvoiceItem` / `PrescriptionItem`**: Toàn bộ 31 FK đặt `ON DELETE NO ACTION` (chống mất lịch sử giá vốn/lợi nhuận `BC05`); nghiệp vụ dùng khóa mềm `IsActive = 0`.
4. **`Δ4` — Vì sao `InvoiceItem` lưu `HistoricalUnitPrice` & `HistoricalCostPrice` thay vì JOIN `Drug.ListPrice`**: Khi giá niêm yết hoặc giá nhập lô sau thay đổi, hóa đơn lịch sử và báo cáo `BC03`/`BC05` các kỳ trước phải giữ nguyên số liệu khóa sổ kế toán (`BR08`).
