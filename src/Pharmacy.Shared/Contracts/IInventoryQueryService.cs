using Pharmacy.Shared.Contracts.Dtos;

namespace Pharmacy.Shared.Contracts;

/// <summary>
/// Hợp đồng chỉ đọc thông tin thuốc & tồn khả dụng do TV1 cung cấp cho TV2 (tách riêng theo ISP).
/// </summary>
public interface IInventoryQueryService
{
    ThuocSummaryDto? GetDrugInfo(int thuocId);

    IReadOnlyList<ThuocSummaryDto> SearchAvailableDrugs(
        string? keyword = null,
        int? nhomThuocId = null,
        bool? isPrescriptionOnly = null);
}
