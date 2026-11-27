namespace Pharmacy.Shared.Contracts.Dtos;

/// <summary>
/// Yêu cầu hoàn trả tồn kho cho một lô cụ thể khi hủy hóa đơn hoặc đổi trả thuốc.
/// </summary>
public sealed record BatchRestoreRequest(
    int BatchId,
    int Quantity);
