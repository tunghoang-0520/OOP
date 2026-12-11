namespace Pharmacy.Shared.Contracts.Dtos;

/// <summary>
/// Mô tả một thẻ placeholder được hỗ trợ trong khung mẫu báo cáo Excel (.xlsx).
/// </summary>
public sealed record ExcelTemplatePlaceholderDto(
    string Token,
    string Label,
    string Description,
    bool Required);

/// <summary>
/// Cấu hình dựng nhanh khung mẫu báo cáo Excel trên giao diện Admin.
/// </summary>
public sealed record ExcelTemplateBuilderConfigDto(
    string SheetName = "BaoCao",
    string OrganizationTitle = "",
    string HeaderSubline = "",
    string PrimaryColorHex = "#0F766E",
    string AccentBackgroundHex = "#F0FDFA",
    string FontFamily = "Arial",
    int BaseFontSize = 10,
    bool IncludeRowNumbers = false,
    bool EnableZebraStriping = true,
    bool IncludeSignatureBlock = true,
    string LeftSignatureTitle = "Người lập biểu",
    string CenterSignatureTitle = "Dược sĩ phụ trách",
    string RightSignatureTitle = "Quản lý nhà thuốc",
    string FooterNote = "Báo cáo được xuất tự động từ hệ thống PharmCare Pro GPP.");

/// <summary>
/// Thông tin trạng thái khung mẫu báo cáo Excel hiện hành.
/// </summary>
public sealed record ExcelTemplateInfoDto(
    string Mode,
    string FileName,
    long FileSizeBytes,
    bool IsCustom,
    DateTime? UpdatedAt,
    string? UpdatedByName,
    ExcelTemplateBuilderConfigDto BuilderConfig,
    IReadOnlyList<ExcelTemplatePlaceholderDto> SupportedPlaceholders);
