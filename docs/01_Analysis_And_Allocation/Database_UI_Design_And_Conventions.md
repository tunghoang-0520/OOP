# THIẾT KẾ CSDL, GIAO DIỆN, BIỂU MẪU, QUY ƯỚC CODE & PHÂN CÔNG TIẾN ĐỘ (SLIDE 12–27)
## Đề tài: Hệ thống Thông tin Quản lý Nhà thuốc GPP (`PharmacyManagement`)

> **Căn cứ chuẩn hóa**: Bộ tài liệu *Hướng dẫn Xây dựng Hệ thống Thông tin Quản lý* (GV. Trần Ngọc Thăng — SAMI, ĐH Bách Khoa Hà Nội, Slide 12–27) kết hợp Rubric MI4090 mức A.

---

## 1. THIẾT KẾ CSDL: CHUYỂN ĐỔI TỪ CONCEPTUAL ERD (SLIDE 12) → MÔ HÌNH QUAN HỆ 3NF (SLIDE 16–17)

### 1.1. Phân loại Thực thể (Slide 12)
| Phân loại | Số lượng | Danh sách thực thể gốc | Vai trò trong nghiệp vụ Nhà thuốc GPP |
| :--- | :---: | :--- | :--- |
| **Thực thể Cụ thể** *(Concrete)* | **5** | `User`, `Supplier`, `Drug`, `DrugBatch`, `Customer` | Đối tượng vật lý / con người / tổ chức / lô hàng tồn tại thực tế. |
| **Thực thể Trừu tượng** *(Abstract / Event)* | **5** | `DrugCategory`, `ImportReceipt`, `DisposalReceipt`, `Prescription`, `Invoice` | Phân loại quản trị và các chứng từ giao dịch phát sinh theo thời gian. |
| **Liên kết `n–n` có thuộc tính** *(Tách thành 4 bảng phụ ở Bước III)* | **4** | `ImportReceiptItem`, `DisposalReceiptItem`, `PrescriptionItem`, `InvoiceItem` | Lưu chi tiết số lượng, liều dùng, số lô và **snapshot giá bán / giá vốn lịch sử** tại thời điểm giao dịch. |

> **Sơ đồ & Lược đồ đối chiếu**:
> - Sơ đồ BFD & nguồn Draw.io: [`docs/Diagrams/BFD.pdf`](../Diagrams/BFD.pdf) · [`docs/Diagrams/diagram.drawio`](../Diagrams/diagram.drawio).
> - Lược đồ quan hệ 18 bảng 3NF, **31 khóa ngoại** (100% đặt tên tiếng Anh khớp 1-1 với Domain Entities): [`Database/01_CreateSchema_3NF.sql`](../../Database/01_CreateSchema_3NF.sql).
> - Lộ trình mở rộng từ `14 → 18` bảng (thêm `SupplierDebtPayment`, `Promotion`, `ReturnReceipt`, `ReturnReceiptItem`) để phủ 18/18 chức năng `BFD.pdf`: xem [`BFD_Analysis_And_Task_Allocation.md`](BFD_Analysis_And_Task_Allocation.md).

### 1.2. Thẩm định Chuẩn hóa 3NF & Giải trình 04 Điểm Đánh đổi Có Kiểm soát (Slide 17)
Toàn bộ 18 bảng đạt chuẩn **1NF → 2NF → 3NF** (mọi bảng có khóa chính `INT IDENTITY(1,1)`, khóa nghiệp vụ `UNIQUE`, mọi FK dùng `ON DELETE NO ACTION` chống xóa dây chuyền mất lịch sử, 28+ Non-Clustered Indexes cho FEFO & Báo cáo). Đồng thời hệ thống chủ đích áp dụng **4 điểm thiết kế tối ưu có ràng buộc bảo toàn** (thường được hỏi trong vấn đáp CSDL):

1. **`InvoiceItem` lưu đồng thời `DrugId` và `DrugBatchId` (Controlled Denormalization)**:
   - Dù `DrugBatchId → DrugId` có thể suy ra qua bảng `DrugBatch`, việc giữ `DrugId` kèm `FK_InvoiceItem_Drug` và `IX_InvoiceItem_DrugId` giúp báo cáo liên phân hệ `BC05` và dự báo `DaysOfSupply` nhóm theo thuốc cực nhanh mà không cần JOIN nhiều lớp; nhất quán dữ liệu được đảm bảo tuyệt đối bởi `PharmacyCheckoutFacade` (vì `DrugBatchId` luôn được `FefoAllocator` cấp phát từ chính `DrugId`).
2. **`Customer` lưu cả `LoyaltyPoints` và `MemberTier`**:
   - Để lọc/thống kê khách hàng theo hạng thành viên bằng Index (`IX_Customer_MemberTier_IsActive`), hệ thống lưu `MemberTier` song song với ràng buộc cứng `CK_Customer_Tier_Points` ngay trong SQL Server và tính lại tự động trong `Customer.EarnPoints`/`DeductPoints` (0 bao giờ lệch điểm – hạng).
3. **Các cột tổng tiền lưu trữ (`ImportReceipt.TotalImportAmount`, `DisposalReceipt.TotalLossAmount`, `Invoice.Subtotal/DiscountAmount/TotalAmount`)**:
   - Đóng vai trò số liệu khóa sổ kế toán tại thời điểm duyệt/hoàn tất chứng từ, được bảo vệ bằng `CHECK (TotalAmount = Subtotal - DiscountAmount)` và bất biến trong Rich Domain Entity.
4. **Bản số `Prescription (0..1) ──< (0..n) Invoice`**:
   - Về nghiệp vụ `BR06`, mỗi đơn thuốc Rx chỉ có tối đa **1** hóa đơn `Completed`; tuy nhiên nếu hóa đơn đó bị `Admin` hủy (`Cancelled`) rồi lập lại hóa đơn mới từ cùng đơn Rx (hoặc tra cứu lịch sử), việc giữ quan hệ `0..1 : 0..n` ở mức CSDL (thay vì `UNIQUE` cứng trên `Invoice.PrescriptionId`) và kiểm tra trạng thái `Pending → Fulfilled` trong Domain là hợp lý và an toàn hơn.

---

## 2. THIẾT KẾ GIAO DIỆN & BIỂU MẪU (SLIDE 15, 18–20)

### 2.1. Sơ đồ Điều hướng Màn hình (`LoginForm → MainShellForm ↔ 11 Form chức năng`)
```mermaid
flowchart LR
    LOGIN["LoginForm<br/>(Xác thực PBKDF2)"] -->|"Đăng nhập thành công"| SHELL["MainShellForm<br/>(Sidebar RBAC + Alert Drawer)"]

    SHELL --> DM["Nhóm Danh mục (F1.2)<br/>• DrugCatalogForm<br/>• SupplierCatalogForm<br/>• CustomerCatalogForm"]
    SHELL --> KHO["Nhóm Kho & Hủy (F1.3 — TV1)<br/>• ImportReceiptForm [M-D #1]<br/>• StockDisposalForm [M-D #2]"]
    SHELL --> BAN["Nhóm Rx & POS (F1.4 — TV2)<br/>• PrescriptionForm [M-D #3]<br/>• PosCheckoutForm [M-D #4] (tích hợp Lâm sàng BR07+/BR11)<br/>• ReturnExchangeForm [M-D #5]"]
    SHELL --> QTB["Nhóm Quản trị & Báo cáo (F1.1, F1.5)<br/>• UserManagementForm<br/>• InventoryExpiryReportForm (BC01–02)<br/>• RevenueProfitReportForm (BC03–05 + Đối soát LSP)<br/>• ClinicalAdvisorAndForecastForm (Dự báo & Xả kho — 2 Tab)"]
```

### 2.2. Ánh xạ 17 Màn hình React Clinical Clarity + `Pharmacy.WebApi` ↔ Nút BFD ↔ Mẫu thiết kế (Slide 18–20)
> **Cập nhật kiến trúc Presentation**: Tầng UI đã được chuyển đổi hoàn toàn sang **React 19 + TypeScript + Tailwind CSS** (`src/pharmacy-web`, bộ thiết kế *Stitch Clinical Clarity — PharmCare Pro*, 100% offline `@fontsource` + `lucide-react`) nối qua **ASP.NET Core Web API** (`src/Pharmacy.WebApi`, 15 Controllers + Cookie RBAC + SSE Realtime), giữ nguyên **0 dòng sửa đổi** trong `Shared`, `Inventory`, `Sales`, `Infrastructure`.
Toàn bộ 17 màn hình sử dụng thống nhất Design System *Clinical Clarity* (`#00685F`, `#F8F9FF`, `Inter` / `Plus Jakarta Sans` / `JetBrains Mono`), format chuẩn (`#,##0 đ`, `dd/MM/yyyy`), và Validation 2 lớp (Client form + `DomainExceptionMiddleware`).

| # | Tên Form WinForms | Mã BFD | Vai trò (60/40) | Mẫu giao diện | Bảng CSDL chính tác động |
| :-: | :--- | :---: | :---: | :--- | :--- |
| 1 | `LoginForm` | `F1.1.1` | User | Dialog xác thực | `User` |
| 2 | `MainShellForm` | `F1.1.3` | User | Shell điều hướng RBAC + Drawer cảnh báo | `DrugBatch`, `Drug` (qua Observer) |
| 3 | `UserManagementForm` | `F1.1.2` | Admin | Danh mục quản trị + Reset/Khóa TK | `User` |
| 4 | `DrugCatalogForm` | `F1.2.1` | Admin/User | Danh mục Master–Detail + Lọc đa tiêu chí | `DrugCategory`, `Drug`, `DrugBatch` |
| 5 | `SupplierCatalogForm` | `F1.2.2` | Admin | Danh mục Master–Detail + Công nợ | `Supplier` |
| 6 | `CustomerCatalogForm` | `F1.2.3` | User | Danh mục Master–Detail + Dị ứng & Hạng | `Customer` |
| 7 | `ImportReceiptForm` | `F1.3.1` | Admin | **Nghiệp vụ Master–Detail #1** | `ImportReceipt`, `ImportReceiptItem`, `DrugBatch`, `Supplier` |
| 8 | `StockDisposalForm` | `F1.3.2` | Admin | **Nghiệp vụ Master–Detail #2** | `DisposalReceipt`, `DisposalReceiptItem`, `DrugBatch` |
| 9 | `PrescriptionForm` | `F1.4.1` | User | **Nghiệp vụ Master–Detail #3** | `Prescription`, `PrescriptionItem`, `Customer`, `Drug` |
| 10 | `PosCheckoutForm` | `F1.4.2` | User/Admin | **Nghiệp vụ Master–Detail #4 (POS)** | `Invoice`, `InvoiceItem`, `DrugBatch`, `Prescription`, `Customer` |
| 11 | `ClinicalAdvisorAndForecastForm` | `5.4` | Admin / WarehouseManager | 2 Tab (Dự báo `DaysOfSupply` & Xả kho `BR12`) + KPI Cards + Excel/PDF | Đọc liên bảng (`Drug`, `DrugBatch`, `Invoice`, `ReturnReceipt`) |
| 12 | `InventoryExpiryReportForm` | `5.2`, `5.3` | Admin / WarehouseManager | Báo cáo 2 Tab (`BC01`, `BC02`) + Xuất Excel/PDF | `Drug`, `DrugBatch`, `Supplier`, `ImportReceipt`, `SupplierDebtPayment` |
| 13 | `RevenueProfitReportForm` | `5.1` | User/Admin | Báo cáo 3 Tab (`BC03`, `BC04` phụ trợ `5.1`, `BC05`) + Đối soát LSP + Excel/PDF | Toàn bộ 18 bảng (CTE + JOIN) |

### 2.3. Tổng hợp Biểu mẫu & Báo cáo (60% Admin / 40% User — Slide 15)
- **4 Biểu mẫu chứng từ gốc**: `BM01` Phiếu nhập kho, `BM02` Biên bản xuất hủy, `BM03` Đơn thuốc Rx, `BM04` Hóa đơn bán lẻ (chi tiết tại [`Business_Analysis_And_Forms.md`](Business_Analysis_And_Forms.md)). *(Lộ trình mở rộng theo [`BFD.pdf`](../Diagrams/BFD.pdf) bổ sung `BM05` Phiếu thanh toán công nợ & `BM06` Phiếu đổi trả, cùng 4 Form mới `PromotionCatalogForm`, `DrugBatchManagementForm`, `SupplierDebtPaymentForm`, `ReturnExchangeForm`.)*
- **5 Báo cáo thống kê (Excel `.xlsx` via ClosedXML & PDF `.pdf` via QuestPDF Unicode)**: `BC01` Tồn kho theo lô & cận date, `BC02` Nhập hàng & công nợ NCC, `BC03` Doanh thu ca/OTC-Rx, `BC04` Khách hàng & Đơn Rx, `BC05` Tổng hợp Nhập–Xuất–Tồn & Lợi nhuận gộp TV1↔TV2 (đối chứng số liệu tại [`Seed_Data_Expected_Reports.md`](../02_Data_And_Testing/Seed_Data_Expected_Reports.md)).

---

## 3. CHUẨN HÓA SOLUTION & NAMING CONVENTION (KẾ THỪA SLIDE 24–25 CHO .NET 8)

Nhóm kế thừa tinh thần rõ ràng, đồng nhất từ Slide 24–25 (*"Đủ dài – dễ hiểu – tránh nhầm lẫn"*) và hiện đại hóa theo chuẩn **C# / .NET 8 & Clean Architecture**:

| Hạng mục | Gợi ý Slide 24–25 (WinForms cổ điển) | Quy ước chuẩn hóa áp dụng trong `PharmacyManagement` (.NET 8) |
| :--- | :--- | :--- |
| **Thư mục Solution** | `Database/`, `Dlllib/`, `Resource/` | `Database/` (DDL, Seed, Reset), `Resource/Fonts/` (Unicode PDF), `src/` (5 projects), `tests/` (2 projects), `docs/`; thư viện bên thứ 3 quản lý tự động qua NuGet (`ClosedXML`, `QuestPDF`, `Microsoft.Data.SqlClient`, `xUnit`, `Moq`) thay cho copy `.dll` thủ công vào `Dlllib/`. |
| **Tên Form** | `frm000_dang_nhap`, `frm001_dm_...`, `frm002_nv_...` | `LoginForm`, `MainShellForm`, `frm_dm_<TenDanhMuc>`, `frm_nv_<TenNghiepVu>`, `frm_bc_<TenBaoCao>` (nhất quán 100% ở cả TV1 & TV2). |
| **Tên Control UI** | `m_txt_...`, `m_cbo_...`, `m_lbl_...` | Prefix trường `private`: `_txt...`, `_cbo...`, `_dgv...`, `_lbl...`, `_btn...`, `_dtp...`, `_nud...`, `_clb...` (chuẩn C# modern field naming). |
| **Tên Lớp / Biến / Bảng** | `US_TABLE`, `DS_TABLE`, `TABLE_NAME` | Lớp Rich Domain `PascalCase` (`ImportReceipt`, `DrugBatch`, `Invoice`), Interface tiền tố `I` (`IInventoryService`), Bảng SQL 3NF `PascalCase` tiếng Anh trùng 1-1 với Domain (`dbo.ImportReceipt`, `dbo.DrugBatch`, `dbo.Invoice`, `dbo.[User]`) để đảm bảo **0% Drift** khi đọc code và truy vết SQL. |

---

## 4. BẢNG PHÂN CÔNG TIẾN ĐỘ THỰC HIỆN THEO GIAI ĐOẠN `T1–T5` (SLIDE 27)

*(Ký hiệu theo Slide 27: `X` = Công việc trọng tâm đang triển khai chính; `O` = Giai đoạn chuẩn bị / kiểm thử lặp / bàn giao & bảo trì.)*

| Hạng mục thực hiện | `T1` (Tuần 1: Khảo sát & Hợp đồng) | `T2` (Tuần 2: Phân tích & TK CSDL/GD) | `T3` (Tuần 3: Cài đặt GĐ1 Core & DAL) | `T4` (Tuần 4: Cài đặt GĐ2 UI & Mở rộng) | `T5` (Tuần 5: Kiểm thử, Audit & Bảo vệ) | Người phụ trách |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **1. Khảo sát (`4W+1H`, 5 HT, 4 BM)** | **X** | O | O | O | O | Chung (TV1 + TV2) |
| **2. Phân tích (BFD 5 đỉnh, DFD 0–2, ERD)** | **X** | **X** | O | O | O | Chung (TV1 + TV2) |
| **3. Thiết kế CSDL (14 bảng 3NF, Seed 178 dòng)** | O | **X** | O | O | O | TV1 (8 bảng) + TV2 (6 bảng) |
| **4. Thiết kế Giao diện & Biểu mẫu (13 Forms)** | O | **X** | O | O | O | TV1 (`UITheme`/Shell/5 Form) + TV2 (Login/6 Form) |
| **5. Cài đặt GĐ1 (Domain, Services, GoF, SQL)** | O | O | **X** | O | O | TV1 (`Inventory`) + TV2 (`Sales`) |
| **6. Cài đặt GĐ2 (WinForms, BC01–05, Tính năng ★)** | O | O | O | **X** | O | TV1 + TV2 (Tích hợp `CompositionRoot`) |
| **7. Kiểm thử (64/64 Tests, Mutation, Clean-Room)** | O | O | O | O | **X** | Chung (`UT01–UT36`, `IT01–IT15`) |
