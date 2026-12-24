using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.KhoThuoc.MienNghiepVu;

namespace NhaThuoc.KhoThuoc.KhoDuLieu;

public interface IKhoPhieuXuatHuy
{
    PhieuXuatHuy? LayTheoId(int idPhieuXuatHuy, IDonViCongViec? donViCongViec = null);
    IReadOnlyList<PhieuXuatHuy> LayTatCa(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        TrangThaiChungTu? trangThai = null,
        IDonViCongViec? donViCongViec = null);

    int Them(PhieuXuatHuy phieuXuatHuy, IDonViCongViec? donViCongViec = null);
    void CapNhat(PhieuXuatHuy phieuXuatHuy, IDonViCongViec? donViCongViec = null);
}
