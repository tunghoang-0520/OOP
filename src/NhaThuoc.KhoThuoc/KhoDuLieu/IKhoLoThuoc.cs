using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.KhoThuoc.MienNghiepVu;

namespace NhaThuoc.KhoThuoc.KhoDuLieu;

public interface IKhoLoThuoc
{
    LoThuoc? LayTheoId(int idLoThuoc, IDonViCongViec? donViCongViec = null);
    IReadOnlyList<LoThuoc> LayCacLoDuocPhepBanTheoThuoc(int idThuoc, DateTime ngayBan, IDonViCongViec? donViCongViec = null);
    IReadOnlyList<LoThuoc> LayTheoIdPhieuNhap(int idPhieuNhap, IDonViCongViec? donViCongViec = null);
    IReadOnlyList<DongBaoCaoLoTonKho> LayDongBaoCaoTonKho(
        int? idThuoc = null,
        TrangThaiLoThuoc? trangThai = null,
        IDonViCongViec? donViCongViec = null);

    IReadOnlyList<DongQuanLyLoThuoc> LayDongQuanLyLo(
        string? tuKhoa = null,
        int? idThuoc = null,
        TrangThaiLoThuoc? trangThai = null,
        bool chiConTon = false,
        IDonViCongViec? donViCongViec = null);

    IReadOnlyList<LoThuoc> LayCacLoDangBanDaHetHan(DateTime ngayThamChieu, IDonViCongViec? donViCongViec = null);

    int LayTongTonKhaDung(int idThuoc, DateTime tinhDenNgay, IDonViCongViec? donViCongViec = null);
    int Them(LoThuoc loThuoc, IDonViCongViec? donViCongViec = null);
    void CapNhat(LoThuoc loThuoc, IDonViCongViec? donViCongViec = null);
}
