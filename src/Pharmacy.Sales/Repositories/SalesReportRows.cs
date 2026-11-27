using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Dữ liệu báo cáo BC03: Doanh thu theo ngày, nhân viên và phân loại OTC vs Rx
/// (đã loại trừ đơn Cancelled/Draft và trừ phần tiền hoàn đổi trả Completed — BR15).
/// </summary>
public sealed record RevenueReportRow(
    DateTime Ngay,
    int NguoiLapId,
    string MaNguoiDung,
    string TenNhanVien,
    bool IsPrescriptionSale,
    int SoHoaDon,
    decimal TongTamTinh,
    decimal TongGiamGia,
    decimal DoanhThuThuc,
    decimal TongGiaVon,
    decimal LoiNhuanGop,
    decimal TienHoanDoiTra = 0m);

/// <summary>
/// Dữ liệu báo cáo BC04: Thống kê Khách hàng &amp; tình hình tiêu thụ Đơn thuốc bác sĩ (Rx).
/// </summary>
public sealed record CustomerPrescriptionReportRow(
    int KhachHangId,
    string MaKhachHang,
    string HoTen,
    string? SoDienThoai,
    CustomerTier HangThanhVien,
    int DiemTichLuy,
    string? TienSuDiUng,
    int SoDonRxTong,
    int SoDonRxDaCapPhat,
    int SoDonRxChoCapPhat,
    int SoDonRxHetHan,
    int SoHoaDonHoanTat,
    decimal TongChiTieu);

/// <summary>
/// Chi tiết Nhập – Xuất – Tồn &amp; Xuất hủy theo từng thuốc trong báo cáo tổng hợp BC05 (liên phân hệ TV1 ↔ TV2).
/// </summary>
public sealed record ConsolidatedInventoryProfitRow(
    int ThuocId,
    string MaThuoc,
    string TenThuoc,
    string DonViTinh,
    bool IsPrescriptionOnly,
    int TongSoLuongNhap,
    decimal TongGiaTriNhap,
    int TongSoLuongBan,
    decimal TongTienBanTruocGiam,
    decimal TongGiaVonBan,
    int TongSoLuongXuatHuy,
    decimal TongThietHaiXuatHuy,
    int TonKhoHienTai);

/// <summary>
/// Tổng hợp Lợi nhuận gộp &amp; Nhập – Xuất – Tồn toàn nhà thuốc (BC05 liên phân hệ TV1 ↔ TV2).
/// Công thức: DoanhThuThuc (thuần sau đổi trả) = TongThanhToan(Completed) - TongTienHoanDoiTra(Completed);
/// LoiNhuanGop = DoanhThuThuc - TongGiaVonCogs (đã trừ COGS hàng hoàn kho) - TongThietHaiXuatHuy (Approved TV1).
/// </summary>
public sealed record ConsolidatedProfitSummaryDto(
    DateTime FromDate,
    DateTime ToDate,
    int SoHoaDonHoanTat,
    int SoHoaDonBiHuy,
    decimal TongTamTinh,
    decimal TongGiamGia,
    decimal DoanhThuThuc,
    decimal TongGiaVonCogs,
    decimal TongThietHaiXuatHuy,
    decimal TongGiaTriNhapKho,
    decimal LoiNhuanGop,
    decimal TySuatLoiNhuanPhanTram,
    IReadOnlyList<ConsolidatedInventoryProfitRow> ChiTietTheoThuoc,
    decimal TongTienHoanDoiTra = 0m);
