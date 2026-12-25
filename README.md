# PharmCare Pro — Hệ thống Quản lý Nhà thuốc Chuẩn GPP (BTL MI4090)

Ứng dụng quản lý nhà thuốc **3 tầng (Modular Monolith)** xây dựng trên **.NET 8 Web API + React 19 / TypeScript (Vite) + SQL Server (17 bảng 3NF)**, đảm bảo **0 phụ thuộc vòng**, **ACID Transaction xuyên phân hệ**, **RBAC 3 vai trò tại tầng Service**, và **`85/85` kiểm thử tự động PASS**.

## Thông tin nhóm & Phân công dọc

- **Học phần:** Lập trình hướng đối tượng (`MI4090`) — **Nhóm 6 (Mã lớp: `174374`)**
- **Giảng viên hướng dẫn:** TS. Trần Ngọc Thăng

| Thành viên | MSSV – Họ tên | GitHub | Phân hệ sở hữu dọc |
| :---: | :--- | :--- | :--- |
| **TV1** | `202418868` – Lâm Quý Đô | `lamquydo` | Bán hàng (`NhaThuoc.BanHang`): Xác thực/RBAC, Khách hàng, Khuyến mãi, POS/VietQR, Hóa đơn, Đổi/Trả, `BC03–BC05`, Dashboard |
| **TV2** | `202419012` – Hoàng Vũ Tùng | `tunghoang-0520` | Kho thuốc (`NhaThuoc.KhoThuoc`): Thuốc & ĐVT, NCC, Nhập kho, Lô FEFO, Kiểm kê/Xuất hủy, Công nợ NCC, `BC01–BC02` |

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
| Video demo (3–5 phút) | [docs/Demo_PharmCarePro.mp4](docs/Demo_PharmCarePro.mp4) |
| Gói nộp bài đầy đủ (ZIP) | [`Nhom6_174374_PharmCarePro.zip`](Nhom6_174374_PharmCarePro.zip) |

---

## Kiến trúc tổng thể

```text
src/
├── pharmacy-web/             # Giao diện React + Vite + TypeScript (6 nhóm menu, 21 màn hình)
├── NhaThuoc.WebApi/          # REST API (/api/xac-thuc, /api/ban-hang, ...), BoLocMaTranPhanQuyenFilter, CauHinhPhuThuoc
├── NhaThuoc.DungChung/       # ThucTheCoSo, ChungTuCoSo, DoiTuongNguoiCoSo, HopDong, SuKien, NgoaiLeNghiepVuNhaThuoc
├── NhaThuoc.KhoThuoc/        # TV2 — Kho, BoPhanBoFefo, DichVuNhapHang/XuatHuyKho/ThanhToanCongNo, NhaMayXuatBaoCaoFactory
├── NhaThuoc.BanHang/         # TV1 — POS, HoaDon, DichVuDoiTra, IChienLuocGiamGiaStrategy, ThanhToanFacade
└── NhaThuoc.HaTang/          # DonViCongViecSql, 14 Kho*Sql (Parameterized), BoBamMatKhauPbkdf2, BoXuatExcel/BoXuatPdf
tests/
├── NhaThuoc.KiemThuDonVi/    # 68 Unit Tests (Headless, Mock chéo, 0 DB)
└── NhaThuoc.KiemThuTichHop/  # 17 Integration Tests (SQL thật: luồng TV1↔TV2, Rollback, BC, RBAC)
```

> *Quy ước đặt tên:* Solution (`QuanLyNhaThuoc.sln`), 7 project, 17 bảng SQL (`QuanLyNhaThuocDB`, khóa PK/FK `Id*`, mã nghiệp vụ `Ma*`), namespace, base class, enum, contracts, repositories, controllers, services, GoF patterns và 8 sơ đồ Mermaid (`docs/Diagrams/01`–`08`) đều dùng tiếng Việt không dấu đồng bộ (`ThanhToanFacade`, `TrucSuKienNhaThuoc`, `IChienLuocGiamGiaStrategy`, `NhaMayXuatBaoCaoFactory`, `BoPhanBoFefo`, `BoKiemToanChungTu`, `DonViCongViecSql`, `BoBamMatKhauPbkdf2`, `BoXuLyNgoaiLeNghiepVuMiddleware`, ...).

---

## Yêu cầu môi trường

- **.NET 8 SDK**
- **SQL Server / SQLEXPRESS** (kèm `sqlcmd`)
- **Node.js 18+** (kèm `npm`)

---

## Chạy nhanh Clean-Room (PowerShell tại thư mục gốc)

### Lần đầu (3 lệnh)
```powershell
.\Database\KhoiTaoLaiCSDL.ps1
npm --prefix src\pharmacy-web install; npm --prefix src\pharmacy-web run build
dotnet run --project src\NhaThuoc.WebApi
```
Backend tự đọc cấu hình mẫu [`src/NhaThuoc.WebApi/appsettings.example.json`](src/NhaThuoc.WebApi/appsettings.example.json) (`.\SQLEXPRESS`), phục vụ luôn giao diện tại `http://localhost:5000` và tự mở trình duyệt.

### Các lần sau (1 lệnh)
```powershell
dotnet run --project src\NhaThuoc.WebApi
```

### Tùy chọn
- **SQL instance khác `.\SQLEXPRESS`:** chạy `.\Database\KhoiTaoLaiCSDL.ps1 -ServerInstance "<instance>"`, sao chép `appsettings.example.json` thành `appsettings.json` và sửa `ConnectionStrings:PharmacyDb`.
- **Dev Frontend (Hot Reload):** `npm --prefix src\pharmacy-web run dev` → `http://localhost:5173`.
- **Đổi cổng / tắt tự mở trình duyệt:** đặt biến môi trường `ASPNETCORE_URLS` hoặc `PHARMACY_NO_BROWSER=1`.
- **Đóng gói bản phát hành & gói nộp bài:** chạy `.\BuildRelease.ps1` để tạo `package\PharmCarePro-win-x64.zip`; gói nộp tổng hợp đã đóng gói tại [`Nhom6_174374_PharmCarePro.zip`](Nhom6_174374_PharmCarePro.zip).

---

## Cơ sở dữ liệu (`Database/`)

Chạy tuần tự qua `.\Database\KhoiTaoLaiCSDL.ps1` (khởi tạo **17 bảng 3NF**, **27 FK**, **34 index**, dữ liệu mẫu `>120` dòng liên thông):
- `01_TaoLuocDo_3NF.sql` — Lược đồ 3NF, ràng buộc `CHECK`/`UNIQUE`/`FK`
- `02_DuLieuMau_120Plus.sql` — Dữ liệu mẫu liên thông TV1 ↔ TV2
- `03_BoSungQuyDoiDonViVaDinhMuc.sql` — Bảng quy đổi ĐVT `QuyDoiDonViThuoc` và định mức tồn kho
- `04_DuLieuBienKiemThu.sql` — Dữ liệu biên kiểm thử
- `05_ChuanHoaDonViCoSoVien.sql` — Chuẩn hóa đơn vị tính cơ sở (viên)

---

## Tài khoản mẫu (`dbo.NguoiDung`)

| `TenDangNhap` | Mật khẩu | Vai trò | Trạng thái |
| :--- | :--- | :--- | :--- |
| `admin` | `Admin@123` | `QuanTriVien` (`VaiTro = 1`) | Hoạt động |
| `kho01` | `Kho@123` | `ThuKho` (`VaiTro = 2`) | Hoạt động |
| `banhang01`, `banhang02` | `BanHang@123` | `DuocSi` (`VaiTro = 3`) | Hoạt động |
| `nv_nghi` | — | `DuocSi` (`VaiTro = 3`) | Đã khóa (`DangHoatDong = 0`) |

*Trong CSDL, mật khẩu được lưu dưới dạng băm một chiều có salt `PBKDF2-SHA256` (`BoBamMatKhauPbkdf2`).*

---

## Kiểm thử tự động (`85/85 PASS`)

```powershell
dotnet test QuanLyNhaThuoc.sln
```
- `NhaThuoc.KiemThuDonVi`: **68/68 PASS** (`0 failed, 0 skipped`, chạy headless không cần SQL Server)
- `NhaThuoc.KiemThuTichHop`: **17/17 PASS** (`0 failed, 0 skipped`, trên SQL Server thật)
