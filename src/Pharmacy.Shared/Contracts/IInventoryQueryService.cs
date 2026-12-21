using Pharmacy.Shared.Contracts.Dtos;

namespace Pharmacy.Shared.Contracts;

/// <summary>
/// Hợp đồng chỉ đọc thông tin thuốc và tồn kho
/// </summary>
public interface IInventoryQueryService
{
    DrugSummaryDto? GetDrugInfo(int drugId);

    IReadOnlyList<DrugSummaryDto> SearchAvailableDrugs(string? keyword = null);

    IReadOnlyList<DrugUnitConversionInfoDto> GetDrugUnitConversions(int drugId) => Array.Empty<DrugUnitConversionInfoDto>();
}
