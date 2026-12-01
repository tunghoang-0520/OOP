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

### 2.1. Sơ đồ Điều hướng Màn hình (`LoginPage → MainShellLayout ↔ 15 Màn hình chức năng`)
```mermaid
flowchart LR
    LOGIN["LoginPage (/login)<br/>(Cookie Auth PBKDF2)"] -->|"Đăng nhập thành công"| SHELL["MainShellLayout (/)<br/>(DashboardPage + Sidebar RBAC + SSE Alert Drawer)"]

    SHELL --> DM["Nhóm Danh mục<br/>• DrugCatalogPage (/drugs)<br/>• SupplierCatalogPage (/suppliers)<br/>• CustomerCatalogPage (/customers)<br/>• PromotionCatalogPage (/promotions)"]
    SHELL --> KHO["Nhóm Kho & Hủy (TV1)<br/>• ImportReceiptPage (/imports) [M-D #1]<br/>• DrugBatchManagementPage (/batches)<br/>• StockDisposalPage (/disposals) [M-D #2]<br/>• SupplierDebtPaymentPage (/debt-payments)"]
    SHELL --> BAN["Nhóm Rx, POS & Đổi trả (TV2)<br/>• PrescriptionPage (/prescriptions) [M-D #3]<br/>• PosCheckoutPage (/pos) [M-D #4] (BR07+/BR11)<br/>• ReturnExchangePage (/returns) [M-D #5]"]
    SHELL --> QTB["Nhóm Quản trị & Báo cáo<br/>• UserManagementPage (/users)<br/>• InventoryReportsPage (/reports/inventory & /procurement)<br/>• RevenueProfitReportPage (/reports/revenue, BC03–05 + LSP)<br/>• ForecastAndClearancePage (/reports/forecast, 2 Tab)"]
```

### 2.2. Ánh xạ 17 Màn hình React Clinical Clarity + `Pharmacy.WebApi` ↔ Nút BFD ↔ Mẫu thiết kế (Slide 18–20)
> **Kiến trúc Presentation**: Tầng UI sử dụng **React 19 + TypeScript + Tailwind CSS v4** (`src/pharmacy-web`, bộ thiết kế *Stitch Clinical Clarity — PharmCare Pro*, 100% offline `@fontsource` + `lucide-react`) nối qua **ASP.NET Core Web API** (`src/Pharmacy.WebApi`, 15 Controllers + Cookie RBAC + SSE Realtime), giữ nguyên **0 dòng sửa đổi** trong `Shared`, `Inventory`, `Sales`, `Infrastructure`.
Toàn bộ 17 màn hình sử dụng thống nhất Design System *Clinical Clarity* (`#00685F`, `#F8F9FF`, `Inter` / `Plus Jakarta Sans` / `JetBrains Mono`), format chuẩn (`#,##0 đ`, `dd/MM/yyyy`), và Validation 2 lớp (Client form + `DomainExceptionMiddleware`).

| # | Màn hình React & Route | Mã BFD | Vai trò (60/40) | Mẫu giao diện | Bảng CSDL chính tác động |
| :-: | :--- | :---: | :---: | :--- | :--- |
| 1 | `LoginPage` (`/login`) | `1.3` | User | Trang xác thực Cookie PBKDF2 | `User` |
| 2 | `MainShellLayout` + `DashboardPage` (`/`) | `1.3` | User | Shell điều hướng RBAC + KPI + Drawer cảnh báo SSE + Avatar Dropdown Menu (`AccountSettingsModal` 2 tab) | `DrugBatch`, `Drug`, `Invoice` (qua Observer) |
| 3 | `UserManagementPage` (`/users`) | `1.1`, `1.2` | Admin | Danh mục quản trị + Reset/Khóa TK | `User` |
| 4 | `DrugCatalogPage` (`/drugs`) | `2.1` | Admin/User | Danh mục Master–Detail + Lọc đa tiêu chí + Modal Nhóm thuốc | `DrugCategory`, `Drug`, `DrugBatch` |
| 5 | `SupplierCatalogPage` (`/suppliers`) | `2.2` | Admin | Danh mục Master–Detail + Công nợ | `Supplier` |
| 6 | `CustomerCatalogPage` (`/customers`) | `2.3` | User | Danh mục Master–Detail + Dị ứng & Hạng | `Customer` |
| 7 | `PromotionCatalogPage` (`/promotions`) | `2.4` | Admin/User | Danh mục Khuyến mãi (`BR14`) | `Promotion` |
| 8 | `ImportReceiptPage` (`/imports`) | `3.1` | Admin | **Nghiệp vụ Master–Detail #1** | `ImportReceipt`, `ImportReceiptItem`, `DrugBatch`, `Supplier` |
| 9 | `DrugBatchManagementPage` (`/batches`) | `3.2` | Admin/User | Quản lý lô chuyên biệt & Quét hết hạn | `DrugBatch`, `Drug` |
| 10 | `StockDisposalPage` (`/disposals`) | `3.3` | Admin | **Nghiệp vụ Master–Detail #2** (2 Tab Kiểm kê → Xuất hủy) | `DisposalReceipt`, `DisposalReceiptItem`, `DrugBatch` |
| 11 | `SupplierDebtPaymentPage` (`/debt-payments`) | `3.4` | Admin | Thanh toán công nợ NCC (`BR13`) | `SupplierDebtPayment`, `Supplier` |
| 12 | `PrescriptionPage` (`/prescriptions`) | `4.1` | User | **Nghiệp vụ Master–Detail #3** | `Prescription`, `PrescriptionItem`, `Customer`, `Drug` |
| 13 | `PosCheckoutPage` (`/pos`) | `4.2` | User/Admin | **Nghiệp vụ Master–Detail #4 (POS)** | `Invoice`, `InvoiceItem`, `DrugBatch`, `Prescription`, `Customer`, `Promotion` |
| 14 | `ReturnExchangePage` (`/returns`) | `4.3` | User/Admin | **Nghiệp vụ Master–Detail #5 (Đổi trả)** | `ReturnReceipt`, `ReturnReceiptItem`, `Invoice`, `DrugBatch`, `Customer` |
| 15 | `ForecastAndClearancePage` (`/reports/forecast`) | `5.4` | Admin / WarehouseManager | 2 Tab (Dự báo `DaysOfSupply` & Xả kho `BR12`) + KPI Cards + Excel/PDF | Đọc liên bảng (`Drug`, `DrugBatch`, `Invoice`, `ReturnReceipt`) |
| 16 | `InventoryReportsPage` (`/reports/inventory`, `/reports/procurement`) | `5.2`, `5.3` | Admin / WarehouseManager | Báo cáo 2 Tab (`BC01`, `BC02`) + Xuất Excel/PDF | `Drug`, `DrugBatch`, `Supplier`, `ImportReceipt`, `SupplierDebtPayment` |
| 17 | `RevenueProfitReportPage` (`/reports/revenue`) | `5.1` | User/Admin | Báo cáo 3 Tab (`BC03`, `BC04` phụ trợ `5.1`, `BC05`) + Đối soát LSP + Excel/PDF | Toàn bộ 18 bảng (CTE + JOIN) |

### 2.3. Tổng hợp Biểu mẫu & Báo cáo (60% Admin / 40% User — Slide 15)
- **4 Biểu mẫu chứng từ gốc + 2 Biểu mẫu mở rộng**: `BM01` Phiếu nhập kho, `BM02` Biên bản xuất hủy, `BM03` Đơn thuốc Rx, `BM04` Hóa đơn bán lẻ (chi tiết tại [`Business_Analysis_And_Forms.md`](Business_Analysis_And_Forms.md)), cùng `BM05` Phiếu thanh toán công nợ & `BM06` Phiếu đổi trả (`PromotionCatalogPage`, `DrugBatchManagementPage`, `SupplierDebtPaymentPage`, `ReturnExchangePage`).
- **5 Báo cáo thống kê (Excel `.xlsx` via ClosedXML & PDF `.pdf` via QuestPDF Unicode)**: `BC01` Tồn kho theo lô & cận date, `BC02` Nhập hàng & công nợ NCC, `BC03` Doanh thu ca/OTC-Rx, `BC04` Khách hàng & Đơn Rx, `BC05` Tổng hợp Nhập–Xuất–Tồn & Lợi nhuận gộp TV1↔TV2 (đối chứng số liệu tại [`Seed_Data_Expected_Reports.md`](../02_Data_And_Testing/Seed_Data_Expected_Reports.md)).

---

## 3. CHUẨN HÓA SOLUTION & NAMING CONVENTION (KẾ THỪA SLIDE 24–25 CHO .NET 8 + REACT)

Nhóm kế thừa tinh thần rõ ràng, đồng nhất từ Slide 24–25 (*"Đủ dài – dễ hiểu – tránh nhầm lẫn"*) và hiện đại hóa theo chuẩn **C# / .NET 8 Web API & React 19 TypeScript**:

| Hạng mục | Gợi ý Slide 24–25 (WinForms cổ điển) | Quy ước chuẩn hóa áp dụng trong `PharmacyManagement` (.NET 8 + React 19) |
| :--- | :--- | :--- |
| **Thư mục Solution** | `Database/`, `Dlllib/`, `Resource/` | `Database/` (DDL, Seed, Reset), `Resource/Fonts/` (Unicode PDF), `src/` (5 `.csproj` + `pharmacy-web`), `tests/` (3 `.csproj`), `docs/`; thư viện bên thứ 3 quản lý tự động qua NuGet (`ClosedXML`, `QuestPDF`, `Microsoft.Data.SqlClient`, `xUnit`, `Moq`) & npm (`react`, `tailwindcss`, `@tanstack/react-query`) thay cho copy `.dll` thủ công vào `Dlllib/`. |
| **Tên Màn hình & Controller** | `frm000_dang_nhap`, `frm001_dm_...`, `frm002_nv_...` | Backend: `<NghiepVu>Controller.cs` (`ImportsController`, `SalesController`, ...); Frontend: `LoginPage.tsx`, `MainShellLayout.tsx`, `<TenNghiepVu>Page.tsx` (`DrugCatalogPage.tsx`, `ImportReceiptPage.tsx`, `PosCheckoutPage.tsx`, ...) nhất quán ở cả TV1 & TV2. |
| **Tên Component & Helper UI** | `m_txt_...`, `m_cbo_...`, `m_lbl_...` | React Components `PascalCase.tsx` (`DataTable.tsx`, `KpiCard.tsx`, `ExportFormatToolbar.tsx`), Hooks/Contexts/Utils `camelCase.ts` (`apiClient.ts`, `formatters.ts`), kiểu TypeScript tách rõ theo domain. |
| **Tên Lớp / Biến / Bảng** | `US_TABLE`, `DS_TABLE`, `TABLE_NAME` | Lớp Rich Domain `PascalCase` (`ImportReceipt`, `DrugBatch`, `Invoice`), Interface tiền tố `I` (`IInventoryService`), Bảng SQL 3NF `PascalCase` tiếng Anh trùng 1-1 với Domain (`dbo.ImportReceipt`, `dbo.DrugBatch`, `dbo.Invoice`, `dbo.[User]`) để đảm bảo **0% Drift** khi đọc code và truy vết SQL. |

---

## 4. BẢNG PHÂN CÔNG TIẾN ĐỘ THỰC HIỆN THEO GIAI ĐOẠN `T1–T5` (SLIDE 27)

*(Ký hiệu theo Slide 27: `X` = Công việc trọng tâm đang triển khai chính; `O` = Giai đoạn chuẩn bị / kiểm thử lặp / bàn giao & bảo trì.)*

| Hạng mục thực hiện | `T1` (Tuần 1: Khảo sát & Hợp đồng) | `T2` (Tuần 2: Phân tích & TK CSDL/GD) | `T3` (Tuần 3: Cài đặt GĐ1 Core & DAL) | `T4` (Tuần 4: Cài đặt GĐ2 UI & Mở rộng) | `T5` (Tuần 5: Kiểm thử, Audit & Bảo vệ) | Người phụ trách |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **1. Khảo sát (`4W+1H`, 5 HT, 4 BM)** | **X** | O | O | O | O | Chung (TV1 + TV2) |
| **2. Phân tích (BFD 5 đỉnh, DFD 0–2, ERD)** | **X** | **X** | O | O | O | Chung (TV1 + TV2) |
| **3. Thiết kế CSDL (18 bảng 3NF, Seed 190 dòng)** | O | **X** | O | O | O | TV1 (9 bảng) + TV2 (9 bảng/Shared) |
| **4. Thiết kế Giao diện & Biểu mẫu (17 màn hình React)** | O | **X** | O | O | O | TV1 (7 Page) + TV2 (8 Page) + Shell |
| **5. Cài đặt GĐ1 (Domain, Services, GoF, SQL)** | O | O | **X** | O | O | TV1 (`Inventory`) + TV2 (`Sales`) |
| **6. Cài đặt GĐ2 (Web API + React, BC01–05, Tính năng ★)** | O | O | O | **X** | O | TV1 + TV2 (Tích hợp `PharmacyComposition`) |
| **7. Kiểm thử (69/69 Tests, Mutation, Clean-Room)** | O | O | O | O | **X** | Chung (`UT01–UT36`, `IT01–IT15`, `WT01–WT05`) |
