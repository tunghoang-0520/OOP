using Pharmacy.Shared.Contracts.Dtos;

namespace Pharmacy.Shared.Contracts;

/// <summary>
/// Hợp đồng chỉ đọc thông tin thuốc và tồn khả dụng do TV1 cung cấp cho TV2 (tách riêng theo ISP).
/// </summary>
public interface IInventoryQueryService
{
    ThuocSummaryDto? GetDrugInfo(int drugId);

    IReadOnlyList<ThuocSummaryDto> SearchAvailableDrugs(
        string? keyword = null,
        int? drugGroupId = null,
        bool? isPrescriptionOnly = null);
}
