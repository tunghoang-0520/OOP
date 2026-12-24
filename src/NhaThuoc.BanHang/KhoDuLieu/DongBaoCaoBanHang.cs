using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.BanHang.KhoDuLieu;

/// <summary>
/// Dữ liệu báo cáo BC03: Doanh thu theo ngày và nhân viên
/// (đã loại trừ đơn DaHuy/Nhap và trừ phần tiền hoàn đổi trả HoanTat — BR15).
/// </summary>
public sealed record DongBaoCaoDoanhThu(
    DateTime Ngay,
    int IdNguoiLap,
    string MaNguoiDung,
    string TenNhanVien,
    int SoHoaDon,
    decimal TongTamTinh,
    decimal TongGiamGia,
    decimal DoanhThuThuan,
    decimal TongGiaVon,
    decimal LoiNhuanGop,
    decimal TongTienHoanDoiTra = 0m);

/// <summary>
/// Dữ liệu chi tiết báo cáo BC04: Báo cáo Đơn thuốc (lọc theo thuốc kê đơn Rx / OTC trên hóa đơn HoanTat).
/// </summary>
public sealed record DongBaoCaoDonThuoc(
    int IdHoaDon,
    string MaHoaDon,
    DateTime NgayLap,
    string? MaKhachHang,
    string TenKhachHang,
    string MaNhanVien,
    string TenNhanVien,
    int IdThuoc,
    string MaThuoc,
    string TenThuoc,
    string HoatChat,
    string DonViTinh,
    string SoLo,
    bool LaThuocKeDon,
    int SoLuong,
    decimal DonGiaBanLichSu,
    decimal ThanhTien);

/// <summary>
/// Kết quả tổng hợp &amp; chi tiết báo cáo BC04: Báo cáo Đơn thuốc.
/// </summary>
public sealed record KetQuaBaoCaoDonThuoc(
    DateTime TuNgay,
    DateTime DenNgay,
    string CheDoLoc,
    int TongSoHoaDon,
    int SoHoaDonKeDon,
    int SoHoaDonChiOtc,
    int TongSoLuongThuocKeDon,
    decimal DoanhThuThuocKeDon,
    decimal DoanhThuThuocOtc,
    decimal TyTrongDoanhThuRxPhanTram,
    IReadOnlyList<DongBaoCaoDonThuoc> ChiTiet);

/// <summary>
/// Chi tiết Nhập – Xuất – Tồn &amp; Xuất hủy theo từng thuốc trong báo cáo tổng hợp BC05 (liên phân hệ TV1 ↔ TV2).
/// </summary>
public sealed record DongLoiNhuanKhoTongHop(
    int IdThuoc,
    string MaThuoc,
    string TenThuoc,
    string DonViTinh,
    int TongSoLuongNhap,
    decimal TongGiaTriNhap,
    int TongSoLuongBan,
    decimal TongDoanhSoGop,
    decimal TongGiaVonBan,
    int TongSoLuongXuatHuy,
    decimal TongThietHaiXuatHuy,
    int SoLuongTonHienTai);

/// <summary>
/// Tổng hợp Lợi nhuận gộp &amp; Nhập – Xuất – Tồn toàn nhà thuốc (BC05 liên phân hệ TV1 ↔ TV2).
/// Công thức: DoanhThuThuan (thuần sau đổi trả) = TongThanhToan(HoanTat) - TongTienHoanDoiTra(HoanTat);
/// LoiNhuanGop = DoanhThuThuan - TongGiaVon (đã trừ COGS hàng hoàn kho) - TongThietHaiXuatHuy (HoanTat TV1).
/// </summary>
public sealed record TomTatLoiNhuanTongHopDto(
    DateTime TuNgay,
    DateTime DenNgay,
    int SoHoaDonHoanTat,
    int SoHoaDonDaHuy,
    decimal TongTamTinh,
    decimal TongGiamGia,
    decimal DoanhThuThuan,
    decimal TongGiaVon,
    decimal TongThietHaiXuatHuy,
    decimal TongGiaTriNhap,
    decimal LoiNhuanGop,
    decimal BienLoiNhuanGopPhanTram,
    IReadOnlyList<DongLoiNhuanKhoTongHop> ChiTietThuoc,
    decimal TongTienHoanDoiTra = 0m);

/// <summary>
/// Tóm tắt hóa đơn phục vụ màn hình Quản lý hóa đơn (1 query SQL JOIN, không N+1).
/// </summary>
public sealed record TomTatQuanLyHoaDonDto(
    int Id,
    string MaHoaDon,
    DateTime NgayLap,
    int? IdKhachHang,
    string TenKhachHang,
    string? SoDienThoaiKhachHang,
    int IdNguoiLap,
    string TenNguoiLap,
    PhuongThucThanhToan PhuongThucThanhToan,
    string MaChienLuocGiamGia,
    decimal TamTinh,
    decimal SoTienGiam,
    decimal TongThanhToan,
    int DiemTichLuyNhanDuoc,
    TrangThaiChungTu TrangThai,
    string? LyDoHuy,
    string? TenNguoiHuy,
    DateTime? ThoiDiemHuy,
    string? GhiChu,
    int SoDongChiTiet);

/// <summary>
/// Dòng chi tiết hóa đơn phục vụ màn hình Quản lý hóa đơn.
/// </summary>
public sealed record DongQuanLyHoaDonDto(
    int IdThuoc,
    string MaThuoc,
    string TenThuoc,
    string DonViTinh,
    int IdLoThuoc,
    int SoLuong,
    decimal DonGiaBanLichSu,
    decimal GiaVonLichSu,
    decimal ThanhTien);

/// <summary>
/// Chi tiết đầy đủ hóa đơn phục vụ màn hình Quản lý hóa đơn.
/// </summary>
public sealed record ChiTietQuanLyHoaDonDto(
    TomTatQuanLyHoaDonDto TieuDe,
    IReadOnlyList<DongQuanLyHoaDonDto> ChiTiet);
