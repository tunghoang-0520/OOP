namespace Pharmacy.Shared.Contracts.Dtos;

/// <summary>
/// Yêu cầu hoàn trả tồn kho cho một lô cụ thể khi hủy hóa đơn.
/// </summary>
public sealed record BatchRestoreRequest(
    int LoThuocId,
    int SoLuongHoan);
