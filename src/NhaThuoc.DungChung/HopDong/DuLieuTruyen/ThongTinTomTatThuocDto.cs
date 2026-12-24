namespace NhaThuoc.DungChung.HopDong.DuLieuTruyen;

/// <summary>
/// Thông tin tóm tắt thuốc và tồn khả dụng truyền sang phân hệ Bán thuốc.
/// </summary>
public sealed record ThongTinTomTatThuocDto(
    int IdThuoc,
    string MaThuoc,
    string TenThuoc,
    string HoatChat,
    string DonViTinh,
    decimal GiaNiemYet,
    int DinhMucTonToiThieu,
    int TongTonKhaDung,
    bool DangHoatDong,
    string DieuKienBaoQuan = "Thường",
    bool DuocPhepDoiTra = true,
    string? MaVach = null,
    int? DinhMucTonToiDa = null,
    string? SoDangKy = null,
    string? DangBaoChe = null,
    string? HamLuong = null,
    string? NhaSanXuat = null,
    bool LaThuocKeDon = false,
    string? ViTriLuuTru = null);
