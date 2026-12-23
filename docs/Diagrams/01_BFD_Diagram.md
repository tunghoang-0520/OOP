# Sơ đồ Phân rã Chức năng (BFD — Business Function Diagram)

> Đồng bộ 1–1 với `MainShellLayout.tsx` (6 nhóm chức năng cấp 2) và mã nguồn nhánh `main` hiện tại.

```mermaid
flowchart TD
    ROOT["HỆ THỐNG QUẢN LÝ NHÀ THUỐC GPP (MI4090)"]

    ROOT --> F1["F1. Quản trị Hệ thống (Shared/TV2)"]
    ROOT --> F2["F2. Quản lý Danh mục (TV1 & TV2)"]
    ROOT --> F3["F3. Quản lý Kho thuốc (TV1)"]
    ROOT --> F4["F4. Quản lý Bán thuốc (TV2)"]
    ROOT --> F5["F5. Báo cáo Kho (TV1)"]
    ROOT --> F6["F6. Báo cáo Doanh thu & Tổng hợp (TV2)"]

    F1 --> F11["F1.1 Đăng nhập / Đăng xuất & JWT"]
    F1 --> F12["F1.2 Đổi mật khẩu cá nhân"]
    F1 --> F13["F1.3 Quản lý Tài khoản & Vai trò"]
    F1 --> F14["F1.4 Ma trận Phân quyền RBAC động"]

    F2 --> F21["F2.1 Danh mục Thuốc & Quy đổi ĐVT (TV1)"]
    F2 --> F22["F2.2 Danh mục Nhà cung cấp (TV1)"]
    F2 --> F23["F2.3 Danh mục Khách hàng & Tích điểm (TV2)"]
    F2 --> F24["F2.4 Chương trình Khuyến mãi (TV2)"]

    F3 --> F31["F3.1 Nhập kho thuốc (Draft -> Completed)"]
    F3 --> F32["F3.2 Quản lý Lô thuốc & Hạn dùng (FEFO)"]
    F3 --> F33["F3.3 Kiểm kê & Xuất hủy lô hỏng/hết hạn"]
    F3 --> F34["F3.4 Thanh toán Công nợ NCC (BR13)"]

    F4 --> F41["F4.1 Bán thuốc POS & Thanh toán VietQR"]
    F4 --> F42["F4.2 Quản lý & Hủy Hóa đơn (BR08, BR09)"]
    F4 --> F43["F4.3 Đổi / Trả hàng & Hoàn kho (BR15)"]

    F5 --> F51["F5.1 BC01 - Báo cáo Tồn kho & Cận hạn"]
    F5 --> F52["F5.2 BC02 - Báo cáo Nhập hàng & Công nợ NCC"]

    F6 --> F61["F6.1 BC03 - Báo cáo Doanh thu"]
    F6 --> F62["F6.2 BC04 - Báo cáo Đơn thuốc (Rx / OTC)"]
    F6 --> F63["F6.3 BC05 - Báo cáo Lợi nhuận gộp (TV1 <-> TV2)"]
    F6 --> F64["F6.4 Dashboard & Cảnh báo Realtime (SSE)"]
```

## Bảng ánh xạ `BFD ↔ Giao diện React ↔ Controller ↔ Service`

| Mã BFD | Chức năng | TV | Trang React (`src/pharmacy-web/src/`) | Controller (`Pharmacy.WebApi`) | Service / Facade |
| :---: | :--- | :---: | :--- | :--- | :--- |
| F1.1 | Đăng nhập / Đăng xuất | Shared/TV2 | `LoginPage.tsx` | `AuthController` | `AuthUserService` |
| F1.2 | Đổi mật khẩu | Shared/TV2 | `ChangePasswordPage.tsx` | `AuthController` | `AuthUserService` |
| F1.3 | Quản lý Tài khoản | TV2 | `UserManagementPage.tsx` | `UsersController` | `AuthUserService` |
| F1.4 | Phân quyền RBAC | TV2 | `PermissionManagementPage.tsx` | `RbacMatrixController` | `RbacMatrixActionFilter` |
| F2.1 | Danh mục Thuốc & ĐVT | TV1 | `DrugCatalogPage.tsx` | `CatalogController` | `CatalogService` |
| F2.2 | Nhà cung cấp | TV1 | `SupplierCatalogPage.tsx` | `CatalogController` | `CatalogService` |
| F2.3 | Khách hàng | TV2 | `CustomerCatalogPage.tsx` | `CustomersController` | `CustomerService` |
| F2.4 | Khuyến mãi | TV2 | `PromotionCatalogPage.tsx` | `PromotionsController` | `PromotionService` |
| F3.1 | Nhập kho | TV1 | `ImportReceiptPage.tsx` | `ImportsController` | `ProcurementService` |
| F3.2 | Lô thuốc FEFO | TV1 | `DrugBatchManagementPage.tsx` | `BatchesController` | `InventoryBatchService` |
| F3.3 | Kiểm kê & Xuất hủy | TV1 | `StockDisposalPage.tsx` | `DisposalsController` | `StockDisposalService` |
| F3.4 | Công nợ NCC | TV1 | `SupplierDebtPaymentPage.tsx` | `DebtPaymentsController` | `SupplierDebtPaymentService` |
| F4.1 | Bán thuốc POS & VietQR | TV2 | `PosCheckoutPage.tsx` | `SalesController`, `VietQrController` | `PharmacyCheckoutFacade`, `VietQrService` |
| F4.2 | Hóa đơn | TV2 | `InvoiceManagementPage.tsx` | `SalesController` | `PharmacyCheckoutFacade`, `SalesService` |
| F4.3 | Đổi / Trả hàng | TV2 | `ReturnExchangePage.tsx` | `ReturnsController` | `ReturnExchangeService` |
| F5.1 | BC01 Tồn kho | TV1 | `StockExpiryReportPage.tsx` | `ReportsController` | `InventoryReportService` |
| F5.2 | BC02 Nhập & Công nợ | TV1 | `ProcurementDebtReportPage.tsx` | `ReportsController` | `InventoryReportService` |
| F6.1 | BC03 Doanh thu | TV2 | `RevenueReportPage.tsx` | `ReportsController` | `ConsolidatedReportService` |
| F6.2 | BC04 Đơn thuốc | TV2 | `PrescriptionReportPage.tsx` | `ReportsController` | `ConsolidatedReportService` |
| F6.3 | BC05 Lợi nhuận gộp | Liên PH | `ProfitSummaryReportPage.tsx` | `ReportsController` | `ConsolidatedReportService`, `DocumentAuditEngine` |
| F6.4 | Dashboard & Cảnh báo | Liên PH | `DashboardPage.tsx` | `EventsController` / `ReportsController` | `PharmacyEventBus`, Observers |

