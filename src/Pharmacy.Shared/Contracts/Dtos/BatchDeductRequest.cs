namespace Pharmacy.Shared.Contracts.Dtos;

/// <summary>
/// Yêu cầu trừ tồn kho ngược lại cho một lô cụ thể (ví dụ khi Admin hủy phiếu đổi trả đã hoàn kho — BR15).
/// </summary>
public sealed record BatchDeductRequest(
    int BatchId,
    int Quantity);
