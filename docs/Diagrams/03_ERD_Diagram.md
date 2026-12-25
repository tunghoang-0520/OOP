# Sơ đồ Thực thể – Liên kết (ERD — 17 Bảng Chuẩn 3NF)

> Đồng bộ 1–1 với [01_TaoLuocDo_3NF.sql](../../Database/01_TaoLuocDo_3NF.sql) và [03_BoSungQuyDoiDonViVaDinhMuc.sql](../../Database/03_BoSungQuyDoiDonViVaDinhMuc.sql).  
> Quy ước đặt tên: khóa `INT` PK/FK dùng tiền tố `Id*`, mã nghiệp vụ `NVARCHAR` dùng tiền tố `Ma*`. Toàn bộ khóa ngoại dùng `ON DELETE NO ACTION` (riêng `QuyDoiDonViThuoc → Thuoc` dùng `ON DELETE CASCADE`) để bảo toàn lịch sử kiểm toán.

```mermaid
erDiagram
    NguoiDung {
        int IdNguoiDung PK
        nvarchar MaNguoiDung UK
        nvarchar TenDangNhap UK
        nvarchar MatKhauBam
        nvarchar HoTen
        tinyint VaiTro
        bit DangHoatDong
    }

    MaTranPhanQuyen {
        varchar MaChucNang PK
        int ThuTuHienThi
        nvarchar TenNhom
        nvarchar TenChucNang
        varchar DuongDan
        nvarchar QuyenQuanTriVien
        nvarchar QuyenThuKho
        nvarchar QuyenDuocSi
        bit KhoaQuanTriVien
    }

    NhaCungCap {
        int IdNhaCungCap PK
        nvarchar MaNhaCungCap UK
        nvarchar TenNhaCungCap
        nvarchar MaSoThue
        nvarchar SoDienThoai
        int HanThanhToanNgay
        decimal CongNoHienTai
        bit DangHoatDong
    }

    Thuoc {
        int IdThuoc PK
        nvarchar MaThuoc UK
        nvarchar MaVach UK
        nvarchar TenThuoc
        nvarchar HoatChat
        nvarchar DonViTinh
        decimal GiaNiemYet
        int DinhMucTonToiThieu
        int DinhMucTonToiDa
        bit LaThuocKeDon
        bit DuocPhepDoiTra
        bit DangHoatDong
    }

    QuyDoiDonViThuoc {
        int IdQuyDoiDonViThuoc PK
        int IdThuoc FK
        nvarchar TenDonVi
        int HeSoQuyDoi
        decimal GiaBan
        bit LaDonViCoSo
    }

    PhieuNhap {
        int IdPhieuNhap PK
        nvarchar MaPhieuNhap UK
        datetime2 NgayLap
        int IdNhaCungCap FK
        int IdNguoiLap FK
        tinyint TrangThai
        decimal SoTienChietKhau
        decimal PhanTramVat
        decimal SoTienVat
        decimal SoTienDaThanhToan
        decimal TongTienNhap
    }

    ChiTietPhieuNhap {
        int IdChiTietPhieuNhap PK
        int IdPhieuNhap FK
        int IdThuoc FK
        nvarchar SoLo
        date NgaySanXuat
        date HanSuDung
        int SoLuong
        decimal DonGiaNhap
    }

    LoThuoc {
        int IdLoThuoc PK
        int IdThuoc FK
        int IdPhieuNhap FK
        nvarchar SoLo
        date NgaySanXuat
        date HanSuDung
        int SoLuongNhapBanDau
        int SoLuongTon
        decimal GiaVonLichSu
        tinyint TrangThai
    }

    PhieuXuatHuy {
        int IdPhieuXuatHuy PK
        nvarchar MaPhieuXuatHuy UK
        datetime2 NgayLap
        int IdNguoiLap FK
        int IdNguoiDuyet FK
        tinyint LoaiXuatHuy
        tinyint TrangThai
        decimal TongGiaTriThietHai
    }

    ChiTietPhieuXuatHuy {
        int IdChiTietPhieuXuatHuy PK
        int IdPhieuXuatHuy FK
        int IdLoThuoc FK
        int SoLuongXuatHuy
        decimal GiaVonLichSu
    }

    PhieuThanhToanCongNo {
        int IdPhieuThanhToanCongNo PK
        nvarchar MaPhieuThanhToan UK
        int IdNhaCungCap FK
        int IdNguoiLap FK
        int IdNguoiHuy FK
        datetime2 NgayThanhToan
        decimal SoTienThanhToan
        tinyint PhuongThucThanhToan
        tinyint TrangThai
    }

    KhachHang {
        int IdKhachHang PK
        nvarchar MaKhachHang UK
        nvarchar HoTen
        nvarchar SoDienThoai
        int DiemTichLuy
        tinyint HangKhachHang
        bit DangHoatDong
    }

    KhuyenMai {
        int IdKhuyenMai PK
        nvarchar MaKhuyenMai UK
        nvarchar TenChuongTrinh
        tinyint LoaiGiamGia
        decimal GiaTriGiam
        decimal GiamToiDa
        decimal DonHangToiThieu
        tinyint PhamViApDung
        int IdThuocApDung FK
        tinyint HangKhachHangToiThieu
        int GioiHanLuotDung
        int SoLuotDaDung
        date NgayBatDau
        date NgayKetThuc
        bit DangHoatDong
    }

    HoaDon {
        int IdHoaDon PK
        nvarchar MaHoaDon UK
        datetime2 NgayLap
        int IdKhachHang FK
        int IdNguoiLap FK
        int IdNguoiHuy FK
        tinyint PhuongThucThanhToan
        nvarchar MaChienLuocGiamGia
        decimal TamTinh
        decimal SoTienGiam
        decimal TongThanhToan
        int DiemTichLuyNhanDuoc
        tinyint TrangThai
    }

    ChiTietHoaDon {
        int IdChiTietHoaDon PK
        int IdHoaDon FK
        int IdThuoc FK
        int IdLoThuoc FK
        int SoLuong
        decimal DonGiaBanLichSu
        decimal GiaVonLichSu
    }

    PhieuDoiTra {
        int IdPhieuDoiTra PK
        nvarchar MaPhieuDoiTra UK
        int IdHoaDonGoc FK
        int IdKhachHang FK
        int IdNguoiLap FK
        datetime2 NgayLap
        nvarchar LyDo
        decimal TongTienHoan
        tinyint TrangThai
    }

    ChiTietPhieuDoiTra {
        int IdChiTietPhieuDoiTra PK
        int IdPhieuDoiTra FK
        int IdThuoc FK
        int IdLoThuoc FK
        int SoLuongTra
        decimal DonGiaHoanLichSu
        bit HoanTonVeKho
    }

    %% Quan he Shared / TV2 (KhoThuoc)
    Thuoc ||--o{ QuyDoiDonViThuoc : "co quy doi DVT"
    NhaCungCap ||--o{ PhieuNhap : "cung cap"
    NguoiDung ||--o{ PhieuNhap : "lap phieu nhap"
    PhieuNhap ||--|{ ChiTietPhieuNhap : "gom dong nhap"
    Thuoc ||--o{ ChiTietPhieuNhap : "nhap thuoc (n-n #1)"
    Thuoc ||--o{ LoThuoc : "co lo FEFO"
    PhieuNhap ||--o{ LoThuoc : "sinh lo"

    NguoiDung ||--o{ PhieuXuatHuy : "lap phieu huy"
    NguoiDung |o--o{ PhieuXuatHuy : "duyet huy"
    PhieuXuatHuy ||--|{ ChiTietPhieuXuatHuy : "gom dong huy"
    LoThuoc ||--o{ ChiTietPhieuXuatHuy : "xuat huy lo (n-n #2)"

    NhaCungCap ||--o{ PhieuThanhToanCongNo : "nhan thanh toan no"
    NguoiDung ||--o{ PhieuThanhToanCongNo : "lap phieu chi"
    NguoiDung |o--o{ PhieuThanhToanCongNo : "huy phieu chi"

    %% Quan he TV1 (BanHang) & Xuyen phan he TV1 -> TV2
    Thuoc |o--o{ KhuyenMai : "ap dung KM (Cross FK)"
    KhachHang |o--o{ HoaDon : "mua hang"
    NguoiDung ||--o{ HoaDon : "lap hoa don"
    NguoiDung |o--o{ HoaDon : "huy hoa don"
    HoaDon ||--|{ ChiTietHoaDon : "gom dong hoa don"
    Thuoc ||--o{ ChiTietHoaDon : "ban thuoc (Cross FK, n-n #3)"
    LoThuoc ||--o{ ChiTietHoaDon : "tru lo FEFO (Cross FK)"

    HoaDon ||--o{ PhieuDoiTra : "hoa don goc"
    KhachHang |o--o{ PhieuDoiTra : "doi tra"
    NguoiDung ||--o{ PhieuDoiTra : "lap phieu tra"
    PhieuDoiTra ||--|{ ChiTietPhieuDoiTra : "gom dong tra"
    Thuoc ||--o{ ChiTietPhieuDoiTra : "tra thuoc (Cross FK, n-n #4)"
    LoThuoc ||--o{ ChiTietPhieuDoiTra : "hoan lo (Cross FK)"
```

## Chú thích kỹ thuật 3NF & Thuộc tính lịch sử

| Bảng trung gian (n–n) | Thuộc tính lịch sử snapshot | Mục đích |
| :--- | :--- | :--- |
| `ChiTietPhieuNhap` | `DonGiaNhap`, `SoLo`, `HanSuDung` | Lưu đơn giá nhập từng lô tại thời điểm nhập |
| `ChiTietPhieuXuatHuy` | `GiaVonLichSu`, `SoLuongXuatHuy` | Tính chính xác giá trị tổn thất xuất hủy |
| `ChiTietHoaDon` | `DonGiaBanLichSu`, `GiaVonLichSu` | Chống sai lệch doanh thu & giá vốn COGS (BC05) khi giá niêm yết thay đổi |
| `ChiTietPhieuDoiTra` | `DonGiaHoanLichSu`, `HoanTonVeKho` | Hoàn tiền đúng giá thực trả trên hóa đơn gốc |

- **5 FK xuyên phân hệ (`TV1 → TV2`):** `KhuyenMai.IdThuocApDung → Thuoc`, `ChiTietHoaDon.IdThuoc → Thuoc`, `ChiTietHoaDon.IdLoThuoc → LoThuoc`, `ChiTietPhieuDoiTra.IdThuoc → Thuoc`, `ChiTietPhieuDoiTra.IdLoThuoc → LoThuoc`.
- **Tổng số bảng:** **17 bảng** (Shared: `NguoiDung`, `MaTranPhanQuyen`; TV2 Kho thuốc: 9 bảng; TV1 Bán hàng: 6 bảng).
