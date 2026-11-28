using Pharmacy.Inventory.Patterns;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;

namespace Pharmacy.WebApi.Services;

/// <summary>
/// Trợ giúp xuất file báo cáo qua GoF Factory Method (ReportExporterFactory) và trả về byte stream cho HTTP response.
/// </summary>
public static class ReportExportStreamHelper
{
    public static (byte[] Bytes, string ContentType, string FileName) ExportToBytes(
        ReportExporterFactory factory,
        string formatCode,
        ReportExportRequest request,
        string filePrefix)
    {
        IReportExporter exporter = factory.Create(formatCode);
        string ext = exporter.FileExtension.StartsWith('.') ? exporter.FileExtension : $".{exporter.FileExtension}";
        string tempPath = Path.Combine(Path.GetTempPath(), $"pharmcare_{Guid.NewGuid():N}{ext}");

        try
        {
            exporter.Export(request, tempPath);
            byte[] bytes = File.ReadAllBytes(tempPath);
            string downloadName = $"{filePrefix}_{DateTime.Now:yyyyMMdd_HHmmss}{ext}";
            string contentType = ext.ToLowerInvariant() switch
            {
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".pdf" => "application/pdf",
                ".csv" => "text/csv; charset=utf-8",
                _ => "application/octet-stream"
            };
            return (bytes, contentType, downloadName);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch (IOException)
                {
                    // Bỏ qua lỗi dọn file tạm
                }
            }
        }
    }
}
