using NhaThuoc.DungChung.HopDong;
using NhaThuoc.KhoThuoc.MienNghiepVu;

namespace NhaThuoc.KhoThuoc.KhoDuLieu;

public interface IKhoNhaCungCap
{
    NhaCungCap? LayTheoId(int idNhaCungCap, IDonViCongViec? donViCongViec = null);
    NhaCungCap? LayTheoMa(string maNhaCungCap, IDonViCongViec? donViCongViec = null);
    IReadOnlyList<NhaCungCap> LayTatCa(
        string? tuKhoa = null,
        bool baoGomNgungHoatDong = false,
        IDonViCongViec? donViCongViec = null);
    int Them(NhaCungCap nhaCungCap, IDonViCongViec? donViCongViec = null);
    void CapNhat(NhaCungCap nhaCungCap, IDonViCongViec? donViCongViec = null);
}
