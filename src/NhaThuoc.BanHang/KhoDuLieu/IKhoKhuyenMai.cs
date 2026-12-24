using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.DungChung.HopDong;

namespace NhaThuoc.BanHang.KhoDuLieu;

/// <summary>
/// Hợp đồng truy xuất dữ liệu bảng dbo.KhuyenMai (BFD 2.4, BR14).
/// </summary>
public interface IKhoKhuyenMai
{
    KhuyenMai? LayTheoId(int idKhuyenMai, IDonViCongViec? donViCongViec = null);
    KhuyenMai? LayTheoMa(string maKhuyenMai, IDonViCongViec? donViCongViec = null);

    IReadOnlyList<KhuyenMai> TimKiem(
        string? tuKhoa = null,
        LoaiGiamGiaKhuyenMai? loaiGiamGia = null,
        bool? dangHoatDong = null,
        DateTime? ngayHieuLuc = null,
        IDonViCongViec? donViCongViec = null);

    int ThemMoi(KhuyenMai khuyenMai, IDonViCongViec? donViCongViec = null);
    void CapNhat(KhuyenMai khuyenMai, IDonViCongViec? donViCongViec = null);
    void Xoa(int idKhuyenMai, IDonViCongViec? donViCongViec = null);
    void TangLuotSuDung(int idKhuyenMai, DateTime ngayCapNhat, IDonViCongViec? donViCongViec = null);
    void GiamLuotSuDung(int idKhuyenMai, DateTime ngayCapNhat, IDonViCongViec? donViCongViec = null);
}
