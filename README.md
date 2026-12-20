# Hệ thống Quản lý Nhà thuốc GPP (BTL MI4090)

Ứng dụng quản lý nhà thuốc đạt chuẩn GPP, hỗ trợ quản lý kho – nhập hàng theo nguyên tắc FEFO, bán hàng (kê đơn / không kê đơn), chiết khấu động và báo cáo tổng hợp. Dự án được phân chia theo 2 mảng chức năng chính:

- **TV1 — Kho & Nhập hàng**: Danh mục thuốc, nhà cung cấp, phiếu nhập/xuất, quản lý lô & hạn dùng (FEFO), cảnh báo tồn kho/cận hạn và công nợ NCC.
- **TV2 — Bán hàng & Báo cáo tổng hợp**: Hóa đơn bán lẻ/kê đơn, khách hàng, chiến lược chiết khấu, hủy hóa đơn trong khung thời gian cho phép, nhật ký sự kiện và báo cáo doanh thu/tổng hợp.

---

## 1. Kiến trúc hệ thống

Giải pháp `PharmacyManagement.sln` được tổ chức theo kiến trúc **3 tầng tách biệt rõ ràng**:

- **Domain / Shared & Business Modules**
  - `src/Pharmacy.Shared` — Thực thể nền, interface chung, hằng số, exception và các lớp cơ sở dùng chung giữa các module.
  - `src/Pharmacy.Inventory` — Nghiệp vụ Kho & Nhập hàng (TV1): thuốc, lô thuốc (FEFO), phiếu nhập/trả, nhà cung cấp.
  - `src/Pharmacy.Sales` — Nghiệp vụ Bán hàng & Báo cáo tổng hợp (TV2): hóa đơn, khách hàng, đơn thuốc, chiến lược giảm giá, thống kê báo cáo.
- **Infrastructure**
  - `src/Pharmacy.Infrastructure` — Kết nối SQL Server, repository/truy vấn dữ liệu, băm mật khẩu PBKDF2-SHA256 và tích hợp hạ tầng.
- **Presentation**
  - `src/Pharmacy.WebApi` — ASP.NET Core Web API (.NET 8), xác thực Cookie (`PharmCare.Session`), phân quyền RBAC (`RbacMatrixActionFilter`), mặc định lắng nghe tại `http://localhost:5000`.
  - `src/pharmacy-web` — Giao diện web React 19 + TypeScript + Vite 6 + Tailwind CSS 4, chạy dev server tại `http://localhost:5173` (proxy `/api` và `/uploads` về `http://localhost:5000`).

---

## 2. Thiết kế OOP & Design Patterns đã triển khai

### 5 mẫu thiết kế GoF
1. **Factory Method** — Khởi tạo các bộ xuất báo cáo (`ExcelReportExporter`, `PdfReportExporter`) qua hợp đồng `IReportExporter` mà không phụ thuộc lớp cụ thể.
2. **Facade** — Đơn giản hóa các luồng thao tác phức tạp liên quan nhiều service (nhập kho, lập hóa đơn, thanh toán/báo cáo) thông qua một điểm vào thống nhất (`PharmacyCheckoutFacade`).
3. **Strategy (hỗ trợ Live OCP #2)** — Tách rời và mở rộng linh hoạt các chính sách chiết khấu (`IDiscountStrategy`) mà không sửa mã lõi:
   - `NoDiscount` (không giảm giá)
   - `MemberTier` (chiết khấu theo hạng thành viên)
   - `BulkOrder` (chiết khấu theo đơn hàng số lượng lớn)
4. **Observer** — Phát thông báo sự kiện nghiệp vụ giữa các thành phần một cách lỏng lẻo (`PharmacyEventBus`, `LowStockAlertObserver`, `NearExpiryAlertObserver`, `DashboardMetricsObserver`).
5. **Builder** — Xây dựng chuỗi thanh toán VietQR chuẩn EMVCo/NAPAS 247 (TLV + CRC16-CCITT) qua `VietQrPayloadBuilder`.

### 2 hệ phân cấp kế thừa đảm bảo LSP (Cross-Module)
- `BaseDocument` — Lớp cơ sở dùng chung cho các loại chứng từ xuyên suốt module Kho và Bán hàng.
- `PersonBase` — Lớp cơ sở dùng chung cho các đối tượng con người (người dùng, khách hàng, v.v.).

---

## 3. Yêu cầu môi trường (Prerequisites)

- **.NET 8 SDK**
- **SQL Server / SQLEXPRESS** kèm công cụ dòng lệnh **`sqlcmd`**
- **Node.js 18+** (kèm `npm`)

---

## 4. Hướng dẫn chạy nhanh (Quickstart ≤ 3 phút)

Chạy các lệnh sau từ thư mục gốc của dự án trên PowerShell:

### Bước 1: Tạo / Reset cơ sở dữ liệu
```powershell
.\Database\ResetDatabase.ps1
```

### Bước 2: Cấu hình chuỗi kết nối cho Backend
Sao chép file mẫu và cập nhật `ConnectionStrings:PharmacyDb` nếu instance SQL Server của bạn khác `.\SQLEXPRESS`:
```powershell
Copy-Item src\Pharmacy.WebApi\appsettings.example.json src\Pharmacy.WebApi\appsettings.json
```

Cấu hình mặc định trong `appsettings.example.json`:
```json
{
  "ConnectionStrings": {
    "PharmacyDb": "Server=.\\SQLEXPRESS;Database=PharmacyManagementDB;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "AppSettings": {
    "NearExpiryWarningDays": 30,
    "PrescriptionValidityDays": 5,
    "InvoiceCancelWindowHours": 24,
    "CommandTimeoutSeconds": 30,
    "LogDirectory": "logs"
  }
}
```

### Bước 3: Chạy Backend Web API
```powershell
dotnet run --project src\Pharmacy.WebApi\Pharmacy.WebApi.csproj
```
API mặc định chạy tại: `http://localhost:5000` (có thể ghi đè bằng biến môi trường `ASPNETCORE_URLS`).

### Bước 4: Chạy Frontend Web
Mở một cửa sổ PowerShell mới:
```powershell
cd src\pharmacy-web
npm install
npm run dev
```
Truy cập ứng dụng tại: `http://localhost:5173`.

---

## 5. Tài khoản mẫu (Seeded Accounts)

Dữ liệu khởi tạo trong `Database/02_SeedData_120Plus.sql` gồm 5 tài khoản thuộc bảng `dbo.[User]`:

| Mã ND | Username | Họ tên | Role | Trạng thái |
| :--- | :--- | :--- | :--- | :--- |
| `ND001` | `admin` | Nguyễn Quản Trị | Quản trị viên (`Role = 1`) | Hoạt động |
| `ND002` | `kho01` | Trần Thủ Kho | Thủ kho (`Role = 2`) | Hoạt động |
| `ND003` | `banhang01` | Lê Dược Sĩ | Bán hàng / Dược sĩ (`Role = 3`) | Hoạt động |
| `ND005` | `banhang02` | Phạm Dược Sĩ Nam | Bán hàng / Dược sĩ (`Role = 3`) | Hoạt động |
| `ND004` | `nv_nghi` | Phạm Nghỉ Việc | Bán hàng / Dược sĩ (`Role = 3`) | Đã vô hiệu hóa (`IsActive = 0`) |

> **Lưu ý về mật khẩu:** File seed không lưu mật khẩu dạng plaintext. Các giá trị `PasswordHash` được mã hóa theo định dạng `PBKDF2-SHA256$100000$<salt>$<hash>` và định nghĩa trực tiếp trong `Database/02_SeedData_120Plus.sql` (cột `PasswordHash` của bảng `dbo.[User]`). Để đặt lại hoặc kiểm tra hash, hãy tham chiếu phần `1. USERS` trong file SQL này.

---

## 6. Chạy kiểm thử (Tests)

Chạy **Unit Tests**:
```powershell
dotnet test tests\Pharmacy.UnitTests\Pharmacy.UnitTests.csproj
```

Chạy **Integration Tests**:
```powershell
dotnet test tests\Pharmacy.IntegrationTests\Pharmacy.IntegrationTests.csproj
```
