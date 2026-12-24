using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.KhoThuoc.KhoDuLieu;

public interface IKhoThuoc
{
    Thuoc? LayTheoId(int idThuoc, IDonViCongViec? donViCongViec = null);
    Thuoc? LayTheoMa(string maThuoc, IDonViCongViec? donViCongViec = null);
    Thuoc? LayTheoMaVach(string maVach, IDonViCongViec? donViCongViec = null);
    ThongTinTomTatThuocDto? LayTomTatTheoId(int idThuoc, DateTime? tinhDenNgay = null, IDonViCongViec? donViCongViec = null);
    IReadOnlyList<ThongTinTomTatThuocDto> TimKiem(
        string? tuKhoa = null,
        bool chiDuoiDinhMucToiThieu = false,
        bool baoGomNgungHoatDong = false,
        DateTime? tinhDenNgay = null,
        IDonViCongViec? donViCongViec = null,
        bool? laThuocKeDon = null);

    int Them(Thuoc thuoc, IDonViCongViec? donViCongViec = null);
    void CapNhat(Thuoc thuoc, IDonViCongViec? donViCongViec = null);
}
