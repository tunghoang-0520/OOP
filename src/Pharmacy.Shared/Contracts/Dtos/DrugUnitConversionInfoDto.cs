namespace Pharmacy.Shared.Contracts.Dtos;

/// <summary>
/// Thông tin quy đổi đơn vị tính dùng chung cho POS checkout xác thực phía máy chủ.
/// </summary>
public sealed record DrugUnitConversionInfoDto(
    int Id,
    int DrugId,
    string UnitName,
    int ConversionFactor,
    decimal SellingPrice,
    bool IsBaseUnit);
