using NhaThuoc.DungChung.HopDong.DuLieuTruyen;

namespace NhaThuoc.DungChung.HopDong;

/// <summary>
/// Hợp đồng chỉ đọc thông tin thuốc và tồn kho.
/// </summary>
public interface IDichVuTruyVanKho
{
    ThongTinTomTatThuocDto? LayThongTinThuoc(int idThuoc);

    IReadOnlyList<ThongTinTomTatThuocDto> TimKiemThuocKhaDung(string? tuKhoa = null);

    IReadOnlyList<ThongTinQuyDoiDonViDto> LayQuyDoiDonViThuoc(int idThuoc) => Array.Empty<ThongTinQuyDoiDonViDto>();
}
