namespace NhaThuoc.DungChung.HopDong.DuLieuTruyen;

/// <summary>
/// Dữ liệu chuẩn đầu vào cho các bộ xuất báo cáo Excel/PDF/CSV.
/// </summary>
public sealed record YeuCauXuatBaoCao(
    string TieuDeBaoCao,
    string PhuDe,
    DateTime ThoiDiemTao,
    string NguoiTao,
    IReadOnlyList<string> TieuDeCot,
    IReadOnlyList<IReadOnlyList<string>> CacDong,
    IReadOnlyDictionary<string, string>? TongHopSoLieu = null);
