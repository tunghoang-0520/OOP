using Pharmacy.Shared.Contracts.Dtos;

namespace Pharmacy.Shared.Contracts;

/// <summary>
/// Hợp đồng xuất báo cáo dùng cho Factory Method (mở điểm Live OCP).
/// </summary>
public interface IReportExporter
{
    string FormatCode { get; }
    string DisplayName { get; }
    string FileExtension { get; }

    void Export(ReportExportRequest request, string outputFilePath);
}
