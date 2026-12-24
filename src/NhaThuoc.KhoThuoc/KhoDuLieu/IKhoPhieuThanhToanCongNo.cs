using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.KhoThuoc.MienNghiepVu;

namespace NhaThuoc.KhoThuoc.KhoDuLieu;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Phiếu thanh toán công nợ Nhà cung cấp (Mục 3.4 BFD.pdf).
/// </summary>
public interface IKhoPhieuThanhToanCongNo
{
    PhieuThanhToanCongNo? LayTheoId(int idPhieuThanhToanCongNo, IDonViCongViec? donViCongViec = null);
    PhieuThanhToanCongNo? LayTheoMa(string maPhieuThanhToan, IDonViCongViec? donViCongViec = null);
    IReadOnlyList<PhieuThanhToanCongNo> LayTatCa(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        int? idNhaCungCap = null,
        TrangThaiChungTu? trangThai = null,
        IDonViCongViec? donViCongViec = null);

    IReadOnlyDictionary<int, decimal> LayTongTienDaThanhToanHoanTatTheoNcc(
        DateTime tuNgay,
        DateTime denNgay,
        int? idNhaCungCap = null,
        IDonViCongViec? donViCongViec = null);

    int Them(PhieuThanhToanCongNo phieuThanhToan, IDonViCongViec? donViCongViec = null);
    void CapNhat(PhieuThanhToanCongNo phieuThanhToan, IDonViCongViec? donViCongViec = null);
}
