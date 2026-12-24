using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.BanHang.KhoDuLieu;

/// <summary>
/// Hợp đồng truy vấn báo cáo phân hệ Bán hàng &amp; Báo cáo Tổng hợp liên phân hệ TV1 ↔ TV2 (BC03, BC04, BC05).
/// </summary>
public interface IKhoBaoCaoTongHop
{
    /// <summary>
    /// BC03: Doanh thu theo khoảng ngày và nhân viên (chỉ tính HĐ HoanTat, loại trừ DaHuy/Nhap).
    /// </summary>
    IReadOnlyList<DongBaoCaoDoanhThu> LayBaoCaoDoanhThu(
        DateTime tuNgay,
        DateTime denNgay,
        int? idNguoiLap = null,
        IDonViCongViec? donViCongViec = null);

    /// <summary>
    /// BC04: Báo cáo Đơn thuốc (thống kê hóa đơn &amp; dòng thuốc kê đơn Rx / OTC đã bán).
    /// </summary>
    KetQuaBaoCaoDonThuoc LayBaoCaoDonThuoc(
        DateTime tuNgay,
        DateTime denNgay,
        string boLocRx = "RX",
        string? tuKhoa = null,
        IDonViCongViec? donViCongViec = null);

    /// <summary>
    /// BC05 (Liên phân hệ TV1 ↔ TV2): Tổng hợp Nhập–Xuất–Tồn &amp; Lợi nhuận gộp = Doanh thu thực - COGS - Thiệt hại xuất hủy.
    /// </summary>
    TomTatLoiNhuanTongHopDto LayBaoCaoLoiNhuanTongHop(
        DateTime tuNgay,
        DateTime denNgay,
        IDonViCongViec? donViCongViec = null);
}
