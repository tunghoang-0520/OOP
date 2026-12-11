using Pharmacy.Shared.Contracts.Dtos;

namespace Pharmacy.Shared.Contracts;

/// <summary>
/// Cung cấp và quản lý khung mẫu Excel (.xlsx) dùng chung cho toàn bộ các báo cáo xuất Excel.
/// </summary>
public interface IExcelReportTemplateProvider
{
    Stream OpenTemplateStream();

    ExcelTemplateInfoDto GetTemplateInfo();

    byte[] GetCurrentTemplateBytes(out string fileName);

    ExcelTemplateInfoDto SaveUploadedTemplate(byte[] xlsxBytes, string originalFileName, string updatedByName);

    ExcelTemplateInfoDto SaveBuilderConfig(ExcelTemplateBuilderConfigDto config, string updatedByName);

    ExcelTemplateInfoDto ResetToDefault(string updatedByName);
}
