using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.BanHang.KhoDuLieu;

/// <summary>
/// Hợp đồng truy xuất dữ liệu bảng dbo.PhieuDoiTra &amp; dbo.ChiTietPhieuDoiTra (BFD 4.3, BR15).
/// </summary>
public interface IKhoPhieuDoiTra
{
    PhieuDoiTra? LayTheoId(int idPhieuDoiTra, IDonViCongViec? donViCongViec = null);
    PhieuDoiTra? LayTheoMa(string maPhieuDoiTra, IDonViCongViec? donViCongViec = null);
    IReadOnlyList<PhieuDoiTra> LayTheoIdHoaDonGoc(int idHoaDonGoc, IDonViCongViec? donViCongViec = null);

    /// <summary>
    /// Tổng hợp số lượng đã trả (của các phiếu đổi trả HoanTat) theo từng IdLoThuoc trên một hóa đơn gốc (0 N+1).
    /// </summary>
    IReadOnlyDictionary<int, int> LaySoLuongDaTraTheoHoaDon(int idHoaDonGoc, IDonViCongViec? donViCongViec = null);

    IReadOnlyList<PhieuDoiTra> TimKiem(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        int? idHoaDonGoc = null,
        TrangThaiChungTu? trangThai = null,
        string? tuKhoa = null,
        IDonViCongViec? donViCongViec = null);

    int ThemMoi(PhieuDoiTra phieuDoiTra, IDonViCongViec? donViCongViec = null);
    void CapNhatTrangThai(PhieuDoiTra phieuDoiTra, IDonViCongViec? donViCongViec = null);
}
