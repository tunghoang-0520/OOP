# Tài liệu Tra cứu Nhanh Ôn thi OOP — PharmacyManagement

Tài liệu này ánh xạ trực tiếp **4 tính chất OOP**, **5 nguyên lý SOLID** và **các Design Pattern** vào đúng tên `interface`/`class` và file trong project để bạn tra cứu nhanh khi làm bài trắc nghiệm cuối kỳ.

---

## 1. Kiến trúc phân tầng (Layered / Modular Architecture)

| Tầng / Project | Vai trò | Thành phần tiêu biểu |
| :--- | :--- | :--- |
| `Pharmacy.Shared` | Lõi dùng chung: Contracts, DTOs, Domain Base, Events, Exceptions, Security | `IUnitOfWork`, `IInventoryService`, `IInventoryQueryService`, `IPharmacyEventBus`, `RoleGuard` |
| `Pharmacy.Inventory` | Nghiệp vụ Kho & Danh mục thuốc (TV1) | `Drug`, `DrugBatch`, `CatalogService`, `FefoAllocator`, `ReportExporterFactory` |
| `Pharmacy.Sales` | Nghiệp vụ Bán hàng, POS, Khuyến mãi, Ca làm việc (TV2) | `Invoice`, `Customer`, `PharmacyCheckoutFacade`, `IDiscountStrategy`, `PharmacyEventBus` |
| `Pharmacy.Infrastructure` | Cài đặt kỹ thuật: SQL Repositories, FileServices (Excel/PDF), Exporters, Config, AI | `SqlUnitOfWork`, `SystemSettingService`, `DrugCatalogFileService`, `ExcelReportExporter`, `PdfReportExporter` |
| `Pharmacy.WebApi` | Tầng giao tiếp HTTP: Controllers (chia theo `Sales/`, `Inventory/`, `System/`), `Contracts/`, `Services/` | `CatalogController`, `CatalogImportCoordinator`, `SalesController` |

---

## 2. Bốn tính chất OOP trong Project

1. **Đóng gói (Encapsulation)**:
   - Các Domain Entity (`Invoice`, `DrugBatch`, `Customer`, `Drug`) giữ `private set` cho trạng thái quan trọng (tồn kho, điểm tích lũy, trạng thái hóa đơn) và chỉ cho phép thay đổi qua method có kiểm tra bất biến (ví dụ `invoice.Complete(...)`, `invoice.Cancel(...)`, `customer.EarnPoints(...)`).
2. **Kế thừa (Inheritance)**:
   - Hệ thống Exception phân cấp từ `PharmacyDomainException` (trong `Pharmacy.Shared/Exceptions/`) xuống các lớp con chuyên biệt như `ValidationDomainException`, `BusinessRuleException`, `UnauthorizedAccessDomainException`, `InsufficientStockException`.
   - Các Controller kế thừa `ControllerBase` của ASP.NET Core.
3. **Đa hình (Polymorphism)**:
   - `IDiscountStrategy.CalculateDiscount(...)` được cài đặt khác nhau ở `NoDiscountStrategy`, `MemberTierDiscountStrategy`, `BulkOrderDiscountStrategy`, `CatalogPromotionDiscountStrategy`, `MemberTierAndPromotionDiscountStrategy`.
   - `IReportExporter` được cài đặt đa hình bởi `ExcelReportExporter` và `PdfReportExporter`.
4. **Trừu tượng hóa (Abstraction)**:
   - Các nghiệp vụ chỉ phụ thuộc vào `interface` trong `Pharmacy.Shared` (`IUnitOfWork`, `IInventoryService`, `IInventoryQueryService`, `IPharmacyEventBus`, `IInvoiceRepository`) mà không biết chi tiết SQL hay thư viện bên dưới.

---

## 3. Năm nguyên lý SOLID trong Project

| Nguyên lý | Ý nghĩa ngắn | Ví dụ chuẩn trong Project |
| :--- | :--- | :--- |
| **S** — Single Responsibility (SRP) | Mỗi class/controller chỉ đảm nhận 1 trách nhiệm | `CatalogController` chỉ nhận HTTP & check quyền; vòng lặp import tách sang `CatalogImportCoordinator`. `SystemSettingService` tách DTO sang `SystemSettingDtos.cs`. |
| **O** — Open/Closed (OCP) | Mở rộng tính năng mới bằng cách thêm class mới, không sửa code cũ | Thêm khuyến mãi mới chỉ cần tạo class implement `IDiscountStrategy` thay vì sửa `Invoice.ApplyDiscount(...)`. |
| **L** — Liskov Substitution (LSP) | Lớp con thay thế được lớp cha/interface mà không làm sai hành vi | Bất kỳ `IDiscountStrategy` hay `IReportExporter` nào đều thay thế được cho nhau khi truyền vào `Invoice` hoặc `ReportsController`. |
| **I** — Interface Segregation (ISP) | Tách interface lớn thành các interface nhỏ theo nhu cầu bên gọi | Tách `IInventoryQueryService` (chỉ đọc thông tin thuốc) khỏi `IInventoryService` (cập nhật/trừ kho FEFO) để `PharmacyCheckoutFacade` đọc dữ liệu gọn nhẹ. |
| **D** — Dependency Inversion (DIP) | Module cấp cao phụ thuộc abstraction, không phụ thuộc implementation | `PharmacyCheckoutFacade` (`Pharmacy.Sales`) chỉ phụ thuộc `IUnitOfWork`, `IInventoryService`, `IInvoiceRepository` (abstraction), còn `SqlUnitOfWork` (`Pharmacy.Infrastructure`) được inject từ DI. |

---

## 4. Các Design Pattern trọng tâm cần nhớ khi thi

| Pattern | Phân loại | Class & File trong Project | Vai trò & Điểm nhận diện |
| :--- | :--- | :--- | :--- |
| **Facade** | Structural | [PharmacyCheckoutFacade.cs](../src/Pharmacy.Sales/Patterns/PharmacyCheckoutFacade.cs) | Gom luồng phức tạp xuyên phân hệ (`CompleteSale`, `CancelInvoice`) qua 1 đầu mối đơn giản: Validate → Strategy → Kho FEFO → ACID Transaction → Observer. |
| **Strategy** | Behavioral | [IDiscountStrategy.cs](../src/Pharmacy.Sales/Patterns/IDiscountStrategy.cs), [DiscountStrategyResolver.cs](../src/Pharmacy.Sales/Patterns/DiscountStrategyResolver.cs), [PrescriptionQrParserStrategies.cs](../src/Pharmacy.Sales/Patterns/PrescriptionQrParserStrategies.cs) | Đóng gói họ thuật toán tính giảm giá / parse QR có thể hoán đổi linh hoạt lúc runtime (`CalculateDiscount`). |
| **Observer** | Behavioral | [PharmacyEventBus.cs](../src/Pharmacy.Sales/Patterns/PharmacyEventBus.cs), [DashboardMetricsObserver.cs](../src/Pharmacy.Sales/Patterns/DashboardMetricsObserver.cs), [LowStockAlertObserver.cs](../src/Pharmacy.Inventory/Patterns/LowStockAlertObserver.cs) | Sau khi transaction commit, phát event (`InvoiceCompletedEvent`, `CustomerTierChangedEvent`) để các observer tự cập nhật dashboard/cảnh báo mà không làm phình Facade. |
| **Factory** | Creational | [ReportExporterFactory.cs](../src/Pharmacy.Inventory/Patterns/ReportExporterFactory.cs) | Tạo đối tượng `IReportExporter` phù hợp (`ExcelReportExporter` hoặc `PdfReportExporter`) dựa theo định dạng yêu cầu mà caller không cần `new` trực tiếp. |
| **Builder** | Creational | [VietQrPayloadBuilder.cs](../src/Pharmacy.Sales/Patterns/VietQrPayloadBuilder.cs) | Lắp ráp từng trường của chuỗi payload chuẩn VietQR/EMVCo theo từng bước rõ ràng. |
| **Repository + Unit of Work** | Architectural / Data | `IInvoiceRepository`, `ICustomerRepository`, `IUnitOfWork` (`SqlUnitOfWork`) | Tách truy vấn dữ liệu khỏi Domain; `IUnitOfWork` đảm bảo **ACID Transaction** (`BeginTransaction` → `Commit` / `Rollback`) khi trừ kho TV1 và lưu hóa đơn TV2 cùng lúc. |
