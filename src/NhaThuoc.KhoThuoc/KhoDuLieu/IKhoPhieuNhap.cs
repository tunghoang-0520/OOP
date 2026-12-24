using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.KhoThuoc.MienNghiepVu;

namespace NhaThuoc.KhoThuoc.KhoDuLieu;

public interface IKhoPhieuNhap
{
    PhieuNhap? LayTheoId(int idPhieuNhap, IDonViCongViec? donViCongViec = null);
    IReadOnlyList<PhieuNhap> LayTatCa(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        int? idNhaCungCap = null,
        TrangThaiChungTu? trangThai = null,
        IDonViCongViec? donViCongViec = null);

    int Them(PhieuNhap phieuNhap, IDonViCongViec? donViCongViec = null);
    void CapNhat(PhieuNhap phieuNhap, IDonViCongViec? donViCongViec = null);
    IReadOnlyList<DongBaoCaoNhapHangNcc> LayDongBaoCaoNhapHang(
        DateTime tuNgay,
        DateTime denNgay,
        int? idNhaCungCap = null,
        IDonViCongViec? donViCongViec = null);
}
