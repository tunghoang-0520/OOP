# PharmCare Pro — Hệ thống Quản lý Nhà thuốc Chuẩn GPP (BTL MI4090)

Ứng dụng quản lý nhà thuốc **3 tầng (Modular Monolith)** xây dựng trên **.NET 8 Web API + React 19 / TypeScript (Vite) + SQL Server (17 bảng 3NF)**, đảm bảo **0 phụ thuộc vòng**, **ACID Transaction xuyên phân hệ**, **RBAC 3 vai trò tại tầng Service**, và **`85/85` kiểm thử tự động PASS**.

## Thông tin nhóm & Phân công dọc

- **Học phần:** Lập trình hướng đối tượng (`MI4090`) — **Nhóm 6 (Mã lớp: `174374`)**
- **Giảng viên hướng dẫn:** TS. Trần Ngọc Thăng

| Thành viên | MSSV – Họ tên | GitHub | Phân hệ sở hữu dọc |
| :---: | :--- | :--- | :--- |
| **TV1** | `202418868` – Lâm Quý Đô | `lamquydo` | Bán hàng (`Pharmacy.Sales`): Auth/RBAC, Khách hàng, Khuyến mãi, POS/VietQR, Hóa đơn, Đổi/Trả, `BC03–BC05`, Dashboard |
| **TV2** | `202419012` – Hoàng Vũ Tùng | `tunghoang-0520` | Kho thuốc (`Pharmacy.Inventory`): Thuốc & ĐVT, NCC, Nhập kho, Lô FEFO, Kiểm kê/Xuất hủy, Công nợ NCC, `BC01–BC02` |

---

## Hồ sơ nộp & Tài liệu

| Hạng mục | Đường dẫn |
| :--- | :--- |
| Báo cáo BTL (PDF) | [`docs/baocao/main.pdf`](docs/baocao/main.pdf) |
| Slide bảo vệ (PDF) | [`docs/slide/main.pdf`](docs/slide/main.pdf) |
| Phiếu Checklist tự đánh giá | [`docs/Checklist_BTL_HTTTQL_v2026.md`](docs/Checklist_BTL_HTTTQL_v2026.md) |
| Ma trận ca kiểm thử (`85/85 PASS`) | [`docs/Test_Matrix.md`](docs/Test_Matrix.md) |
| Bộ sơ đồ phân tích & thiết kế (Mermaid + PDF) | [`docs/Diagrams/`](docs/Diagrams/) |
| Hướng dẫn chấm & tự kiểm toán | [`docs/huongdanchamdiem.md`](docs/huongdanchamdiem.md) |
| Video demo (3–5 phút) | *(Dán link video tại đây)* |

---

## Kiến trúc tổng thể

```text
src/
├── pharmacy-web/             # Giao diện React + Vite + TypeScript (6 nhóm menu, 21 màn hình)
├── Pharmacy.WebApi/          # REST API, RBAC Filter, Middleware & Composition Root
├── Pharmacy.Shared/          # BaseEntity, BaseDocument, PersonBase, Contracts, Events, Exceptions
├── Pharmacy.Inventory/       # TV2 — Kho, FEFO, Nhập/Hủy, Công nợ NCC, ReportExporterFactory
├── Pharmacy.Sales/           # TV1 — POS, Hóa đơn, Đổi/Trả, Strategy giảm giá, CheckoutFacade
└── Pharmacy.Infrastructure/  # SqlUnitOfWork, 14 SQL Repos (Parameterized), PBKDF2, Excel/PDF
tests/
├── Pharmacy.UnitTests/       # 68 Unit Tests (Headless, Mock chéo, 0 DB)
└── Pharmacy.IntegrationTests/# 17 Integration Tests (SQL thật: luồng TV1↔TV2, Rollback, BC, RBAC)
```

---

## Yêu cầu môi trường

- **.NET 8 SDK**
- **SQL Server / SQLEXPRESS** (kèm `sqlcmd`)
- **Node.js 18+** (kèm `npm`)

---

## Chạy nhanh Clean-Room (PowerShell tại thư mục gốc)

### Lần đầu (3 lệnh)
```powershell
.\Database\ResetDatabase.ps1
npm --prefix src\pharmacy-web install; npm --prefix src\pharmacy-web run build
dotnet run --project src\Pharmacy.WebApi
```
Backend tự đọc cấu hình mẫu [`src/Pharmacy.WebApi/appsettings.example.json`](src/Pharmacy.WebApi/appsettings.example.json) (`.\SQLEXPRESS`), phục vụ luôn giao diện tại `http://localhost:5000` và tự mở trình duyệt.

### Các lần sau (1 lệnh)
```powershell
dotnet run --project src\Pharmacy.WebApi
```

### Tùy chọn
- **SQL instance khác `.\SQLEXPRESS`:** chạy `.\Database\ResetDatabase.ps1 -ServerInstance "<instance>"`, sao chép `appsettings.example.json` thành `appsettings.json` và sửa `ConnectionStrings:PharmacyDb`.
- **Dev Frontend (Hot Reload):** `npm --prefix src\pharmacy-web run dev` → `http://localhost:5173`.
- **Đổi cổng / tắt tự mở trình duyệt:** đặt biến môi trường `ASPNETCORE_URLS` hoặc `PHARMACY_NO_BROWSER=1`.
- **Đóng gói bản phát hành:** chạy `.\BuildRelease.ps1` để tạo `package\PharmCarePro-win-x64.zip`.

---

## Cơ sở dữ liệu (`Database/`)

Chạy tuần tự qua `.\Database\ResetDatabase.ps1` (khởi tạo **17 bảng 3NF**, **27 FK**, **34 index**, dữ liệu mẫu `>120` dòng liên thông):
- `01_CreateSchema_3NF.sql` — Schema 3NF, ràng buộc `CHECK`/`UNIQUE`/`FK`
- `02_SeedData_120Plus.sql` — Dữ liệu mẫu liên thông TV1 ↔ TV2
- `03_AddInventoryRulesAndUnitConversions.sql` — Bảng quy đổi ĐVT `DrugUnitConversion`
- `04_SeedBoundaryTestData.sql` — Dữ liệu biên kiểm thử
- `05_ConvertTabletDrugsToBasePill.sql` — Chuẩn hóa đơn vị tính cơ sở

---

## Tài khoản mẫu (`dbo.[User]`)

| Username | Mật khẩu | Vai trò | Trạng thái |
| :--- | :--- | :--- | :--- |
| `admin` | `Admin@123` | Quản trị viên (`Role = 1`) | Hoạt động |
| `kho01` | `Kho@123` | Thủ kho (`Role = 2`) | Hoạt động |
| `banhang01`, `banhang02` | `BanHang@123` | Dược sĩ / Bán hàng (`Role = 3`) | Hoạt động |
| `nv_nghi` | — | Dược sĩ / Bán hàng (`Role = 3`) | Đã khóa (`IsActive = 0`) |

*Trong CSDL, mật khẩu được lưu dưới dạng băm một chiều có salt `PBKDF2-SHA256` (`Pbkdf2PasswordHasher`).*

---

## Kiểm thử tự động (`85/85 PASS`)

```powershell
dotnet test PharmacyManagement.sln
```
- `Pharmacy.UnitTests`: **68/68 PASS** (`0 failed, 0 skipped`, chạy headless không cần SQL Server)
- `Pharmacy.IntegrationTests`: **17/17 PASS** (`0 failed, 0 skipped`, trên SQL Server thật)
