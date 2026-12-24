namespace NhaThuoc.DungChung.HopDong.DuLieuTruyen;

/// <summary>
/// Yêu cầu trừ tồn kho ngược lại cho một lô cụ thể (ví dụ khi Quản trị viên hủy phiếu đổi trả đã hoàn kho — BR15).
/// </summary>
public sealed record YeuCauTruTonLo(
    int IdLoThuoc,
    int SoLuong);
