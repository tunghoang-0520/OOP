namespace NhaThuoc.DungChung.HopDong.DuLieuTruyen;

/// <summary>
/// Yêu cầu hoàn trả tồn kho cho một lô cụ thể khi hủy hóa đơn hoặc đổi trả thuốc.
/// </summary>
public sealed record YeuCauHoanTonLo(
    int IdLoThuoc,
    int SoLuong);
