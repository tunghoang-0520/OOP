# Sơ đồ Phân rã Chức năng (BFD — Business Function Diagram)

> Đồng bộ 1–1 với `KhungGiaoDienChinh.tsx` (6 nhóm chức năng cấp 2) và mã nguồn hiện tại.

```mermaid
flowchart TD
    ROOT["HỆ THỐNG QUẢN LÝ NHÀ THUỐC GPP (MI4090)"]

    ROOT --> F1["F1. Quản trị Hệ thống (Shared/TV1)"]
    ROOT --> F2["F2. Quản lý Danh mục (TV1 & TV2)"]
    ROOT --> F3["F3. Quản lý Kho thuốc (TV2)"]
    ROOT --> F4["F4. Quản lý Bán thuốc (TV1)"]
    ROOT --> F5["F5. Báo cáo Kho (TV2)"]
    ROOT --> F6["F6. Báo cáo Doanh thu & Tổng hợp (TV1)"]

    F1 --> F11["F1.1 Đăng nhập / Đăng xuất & Cookie Auth"]
    F1 --> F12["F1.2 Đổi mật khẩu cá nhân"]
    F1 --> F13["F1.3 Quản lý Tài khoản & Vai trò"]
    F1 --> F14["F1.4 Ma trận Phân quyền RBAC động"]

    F2 --> F21["F2.1 Danh mục Thuốc & Quy đổi ĐVT (TV2)"]
    F2 --> F22["F2.2 Danh mục Nhà cung cấp (TV2)"]
    F2 --> F23["F2.3 Danh mục Khách hàng & Tích điểm (TV1)"]
    F2 --> F24["F2.4 Chương trình Khuyến mãi (TV1)"]

    F3 --> F31["F3.1 Nhập kho thuốc (Nhap -> HoanTat)"]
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

| Mã BFD | Chức năng | TV | Trang React (`src/pharmacy-web/src/`) | Controller (`NhaThuoc.WebApi`) | Service / Facade |
| :---: | :--- | :---: | :--- | :--- | :--- |
| F1.1 | Đăng nhập / Đăng xuất | Shared/TV1 | `TrangDangNhap.tsx` | `XacThucController` (`/api/xac-thuc`) | `DichVuXacThucNguoiDung` |
| F1.2 | Đổi mật khẩu | Shared/TV1 | `TrangDoiMatKhau.tsx` | `XacThucController` (`/api/xac-thuc`) | `DichVuXacThucNguoiDung` |
| F1.3 | Quản lý Tài khoản | TV1 | `TrangQuanLyNguoiDung.tsx` | `NguoiDungController` (`/api/nguoi-dung`) | `DichVuXacThucNguoiDung` |
| F1.4 | Phân quyền RBAC | TV1 | `TrangQuanLyPhanQuyen.tsx` | `MaTranPhanQuyenController` (`/api/phan-quyen`) | `BoLocMaTranPhanQuyenFilter` |
| F2.1 | Danh mục Thuốc & ĐVT | TV2 | `TrangDanhMucThuoc.tsx` | `DanhMucController` (`/api/danh-muc`) | `DichVuDanhMuc` |
| F2.2 | Nhà cung cấp | TV2 | `TrangDanhMucNhaCungCap.tsx` | `DanhMucController` (`/api/danh-muc`) | `DichVuDanhMuc` |
| F2.3 | Khách hàng | TV1 | `TrangDanhMucKhachHang.tsx` | `KhachHangController` (`/api/khach-hang`) | `DichVuKhachHang` |
| F2.4 | Khuyến mãi | TV1 | `TrangDanhMucKhuyenMai.tsx` | `KhuyenMaiController` (`/api/khuyen-mai`) | `DichVuKhuyenMai` |
| F3.1 | Nhập kho | TV2 | `TrangPhieuNhapKho.tsx` | `PhieuNhapController` (`/api/phieu-nhap`) | `DichVuNhapHang` |
| F3.2 | Lô thuốc FEFO | TV2 | `TrangQuanLyLoThuoc.tsx` | `LoThuocController` (`/api/lo-thuoc`) | `DichVuLoThuoc` |
| F3.3 | Kiểm kê & Xuất hủy | TV2 | `TrangXuatHuyKho.tsx` | `XuatHuyController` (`/api/xuat-huy`) | `DichVuXuatHuyKho` |
| F3.4 | Công nợ NCC | TV2 | `TrangThanhToanCongNoNcc.tsx` | `ThanhToanCongNoController` (`/api/thanh-toan-cong-no`) | `DichVuThanhToanCongNo` |
| F4.1 | Bán thuốc POS & VietQR | TV1 | `TrangBanHangTaiQuay.tsx` | `BanHangController` (`/api/ban-hang`), `VietQrController` (`/api/vietqr`) | `ThanhToanFacade`, `DichVuVietQr` |
| F4.2 | Hóa đơn | TV1 | `TrangQuanLyHoaDon.tsx` | `BanHangController` (`/api/ban-hang`) | `ThanhToanFacade`, `DichVuBanHang` |
| F4.3 | Đổi / Trả hàng | TV1 | `TrangDoiTraHang.tsx` | `DoiTraController` (`/api/doi-tra`) | `DichVuDoiTra` |
| F5.1 | BC01 Tồn kho | TV2 | `TrangBaoCaoTonKhoCanHan.tsx` | `BaoCaoController` (`/api/bao-cao`) | `DichVuBaoCaoKho` |
| F5.2 | BC02 Nhập & Công nợ | TV2 | `TrangBaoCaoNhapHangCongNo.tsx` | `BaoCaoController` (`/api/bao-cao`) | `DichVuBaoCaoKho` |
| F6.1 | BC03 Doanh thu | TV1 | `TrangBaoCaoDoanhThu.tsx` | `BaoCaoController` (`/api/bao-cao`) | `DichVuBaoCaoTongHop` |
| F6.2 | BC04 Đơn thuốc | TV1 | `TrangBaoCaoDonThuoc.tsx` | `BaoCaoController` (`/api/bao-cao`) | `DichVuBaoCaoTongHop` |
| F6.3 | BC05 Lợi nhuận gộp | Liên PH | `TrangBaoCaoLoiNhuan.tsx` | `BaoCaoController` (`/api/bao-cao`) | `DichVuBaoCaoTongHop`, `BoKiemToanChungTu` |
| F6.4 | Dashboard & Cảnh báo | Liên PH | `TrangBangDieuKhien.tsx` | `SuKienController` (`/api/su-kien`), `BaoCaoController` | `TrucSuKienNhaThuoc`, Observers |
