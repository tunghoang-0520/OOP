using ClosedXML.Excel;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Exporters;

/// <summary>
/// Bộ xuất báo cáo Excel (.xlsx) sử dụng ClosedXML chuẩn tiếng Việt UTF-8.
/// </summary>
public sealed class ExcelReportExporter : IReportExporter
{
    public string FormatCode => "EXCEL";
    public string DisplayName => "Excel (.xlsx)";
    public string FileExtension => ".xlsx";

    public void Export(ReportExportRequest request, string outputFilePath)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(outputFilePath))
        {
            throw new ValidationDomainException("Đường dẫn tệp xuất Excel không được để trống.");
        }

        if (request.Headers.Count == 0)
        {
            throw new ValidationDomainException("Báo cáo xuất Excel phải có ít nhất một cột tiêu đề.");
        }

        try
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(outputFilePath));
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using var workbook = new XLWorkbook();
            IXLWorksheet sheet = workbook.Worksheets.Add("BaoCao");
            int colCount = request.Headers.Count;

            sheet.Cell(1, 1).Value = request.ReportTitle;
            IXLRange titleRange = sheet.Range(1, 1, 1, colCount);
            titleRange.Merge();
            titleRange.Style.Font.Bold = true;
            titleRange.Style.Font.FontSize = 14;
            titleRange.Style.Font.FontColor = XLColor.White;
            titleRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
            titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            sheet.Row(1).Height = 28;

            sheet.Cell(2, 1).Value = request.Subtitle;
            sheet.Range(2, 1, 2, colCount).Merge();
            sheet.Cell(2, 1).Style.Font.Italic = true;

            sheet.Cell(3, 1).Value =
                $"Ngày xuất: {request.GeneratedAt:dd/MM/yyyy HH:mm} | Người xuất: {request.GeneratedBy}";
            sheet.Range(3, 1, 3, colCount).Merge();
            sheet.Cell(3, 1).Style.Font.FontColor = XLColor.FromHtml("#475569");

            int headerRow = 5;
            for (int c = 0; c < colCount; c++)
            {
                IXLCell cell = sheet.Cell(headerRow, c + 1);
                cell.Value = request.Headers[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }

            int currentRow = headerRow + 1;
            foreach (IReadOnlyList<string> rowData in request.Rows)
            {
                for (int c = 0; c < colCount; c++)
                {
                    string value = c < rowData.Count ? rowData[c] : string.Empty;
                    IXLCell cell = sheet.Cell(currentRow, c + 1);
                    cell.Value = value;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
                }

                currentRow++;
            }

            if (request.SummaryTotals is { Count: > 0 })
            {
                currentRow++;
                foreach (KeyValuePair<string, string> total in request.SummaryTotals)
                {
                    sheet.Cell(currentRow, 1).Value = total.Key;
                    sheet.Cell(currentRow, 1).Style.Font.Bold = true;
                    sheet.Cell(currentRow, 2).Value = total.Value;
                    sheet.Cell(currentRow, 2).Style.Font.Bold = true;
                    currentRow++;
                }
            }

            sheet.Columns().AdjustToContents();
            workbook.SaveAs(outputFilePath);
        }
        catch (IOException ex)
        {
            throw new DataAccessException($"Không thể ghi tệp Excel '{outputFilePath}': {ex.Message}", ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new DataAccessException($"Không có quyền ghi tệp Excel '{outputFilePath}': {ex.Message}", ex);
        }
    }
}
