using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.KhoThuoc.KhoDuLieu;

/// <summary>
/// Dữ liệu đọc phẳng cho báo cáo BC01 (Báo cáo Tồn kho).
/// </summary>
public sealed record DongBaoCaoLoTonKho(
    int IdLoThuoc,
    int IdThuoc,
    string MaThuoc,
    string TenThuoc,
    string HoatChat,
    string DonViTinh,
    string SoLo,
    DateTime NgaySanXuat,
    DateTime HanSuDung,
    int SoLuongNhapBanDau,
    int SoLuongTon,
    decimal GiaVonLichSu,
    decimal GiaNiemYet,
    TrangThaiLoThuoc TrangThai,
    int DinhMucTonToiThieu);

/// <summary>
/// Dữ liệu đọc phẳng cho báo cáo BC02 (Nhập hàng theo kỳ &amp; Công nợ NCC).
/// </summary>
public sealed record DongBaoCaoNhapHangNcc(
    int IdPhieuNhap,
    string MaPhieuNhap,
    DateTime NgayLap,
    int IdNhaCungCap,
    string MaNhaCungCap,
    string TenNhaCungCap,
    decimal CongNoHienTai,
    TrangThaiChungTu TrangThai,
    decimal TongTienNhap,
    int SoDongChiTiet,
    decimal SoTienDaThanhToan = 0m);

/// <summary>
/// Dữ liệu đọc phẳng phục vụ màn hình Quản lý Lô thuốc chuyên biệt (Mục 3.2 BFD.pdf).
/// </summary>
public sealed record DongQuanLyLoThuoc(
    int IdLoThuoc,
    int IdThuoc,
    string MaThuoc,
    string TenThuoc,
    string HoatChat,
    string DonViTinh,
    int IdPhieuNhap,
    string MaPhieuNhap,
    DateTime NgayNhap,
    string MaNhaCungCap,
    string TenNhaCungCap,
    string SoLo,
    DateTime NgaySanXuat,
    DateTime HanSuDung,
    int SoLuongNhapBanDau,
    int SoLuongTon,
    decimal GiaVonLichSu,
    decimal GiaNiemYet,
    TrangThaiLoThuoc TrangThai,
    int DinhMucTonToiThieu);
