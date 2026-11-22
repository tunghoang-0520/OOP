namespace Pharmacy.Shared.Contracts.Dtos;

/// <summary>
/// Thông tin tóm tắt thuốc & tồn khả dụng truyền sang phân hệ Bán thuốc.
/// </summary>
public sealed record ThuocSummaryDto(
    int ThuocId,
    string MaThuoc,
    string TenThuoc,
    int NhomThuocId,
    string HoatChat,
    string DonViTinh,
    decimal GiaBanNiemYet,
    int DinhMucTonToiThieu,
    bool IsPrescriptionOnly,
    int TongTonKhaDung,
    bool IsActive);
