using ClosedXML.Excel;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Exporters;

/// <summary>
/// Bộ xuất báo cáo Excel (.xlsx) sử dụng ClosedXML tạo workbook trực tiếp.
/// </summary>
public sealed class ExcelReportExporter : IReportExporter
{
    private static readonly XLColor HeaderFillColor = XLColor.FromHtml("#0F766E");
    private static readonly XLColor ZebraFillColor = XLColor.FromHtml("#F0FDFA");
    private static readonly XLColor BorderColor = XLColor.FromHtml("#CBD5E1");

    private readonly ISystemConfigProvider? _systemConfigProvider;

    public ExcelReportExporter(ISystemConfigProvider? systemConfigProvider = null)
    {
        _systemConfigProvider = systemConfigProvider;
    }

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
            IXLWorksheet sheet = workbook.Worksheets.Add("Báo cáo");

            int colCount = request.Headers.Count;
            int bannerSpan = Math.Max(colCount, 2);
            int row = RenderHeaderBlock(sheet, request, _systemConfigProvider?.Current, bannerSpan);

            row = RenderTable(sheet, row, request.Headers, request.Rows);

            if (request.SummaryTotals is not null && request.SummaryTotals.Count > 0)
            {
                RenderSummaryTotals(sheet, row + 1, request.SummaryTotals);
            }

            sheet.Columns(1, bannerSpan).AdjustToContents(10.0, 48.0);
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

    private static int RenderHeaderBlock(
        IXLWorksheet sheet,
        ReportExportRequest request,
        SystemBusinessConfig? sysConfig,
        int span)
    {
        string pharmacyName = !string.IsNullOrWhiteSpace(sysConfig?.PharmacyName)
            ? sysConfig.PharmacyName
            : SystemBusinessConfig.DefaultPharmacyName;
        string pharmacyAddress = !string.IsNullOrWhiteSpace(sysConfig?.PharmacyAddress)
            ? sysConfig.PharmacyAddress
            : SystemBusinessConfig.DefaultPharmacyAddress;
        string pharmacyPhone = !string.IsNullOrWhiteSpace(sysConfig?.PharmacyHotline)
            ? sysConfig.PharmacyHotline
            : SystemBusinessConfig.DefaultPharmacyHotline;

        int row = 1;

        IXLRange nameRange = sheet.Range(row, 1, row, span).Merge();
        nameRange.Value = pharmacyName;
        nameRange.Style.Font.Bold = true;
        nameRange.Style.Font.FontSize = 13;
        nameRange.Style.Font.FontColor = HeaderFillColor;
        row++;

        IXLRange contactRange = sheet.Range(row, 1, row, span).Merge();
        contactRange.Value = $"{pharmacyAddress} | Hotline: {pharmacyPhone}";
        contactRange.Style.Font.FontSize = 9.5;
        contactRange.Style.Font.FontColor = XLColor.FromHtml("#475569");
        row += 2;

        IXLRange titleRange = sheet.Range(row, 1, row, span).Merge();
        titleRange.Value = request.ReportTitle ?? string.Empty;
        titleRange.Style.Font.Bold = true;
        titleRange.Style.Font.FontSize = 15;
        titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        row++;

        if (!string.IsNullOrWhiteSpace(request.Subtitle))
        {
            IXLRange subtitleRange = sheet.Range(row, 1, row, span).Merge();
            subtitleRange.Value = request.Subtitle;
            subtitleRange.Style.Font.Italic = true;
            subtitleRange.Style.Font.FontSize = 10;
            subtitleRange.Style.Font.FontColor = XLColor.FromHtml("#475569");
            subtitleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            row++;
        }

        string generatedBy = string.IsNullOrWhiteSpace(request.GeneratedBy) ? string.Empty : $" | Người xuất: {request.GeneratedBy}";
        IXLRange metaRange = sheet.Range(row, 1, row, span).Merge();
        metaRange.Value = $"Ngày xuất: {request.GeneratedAt:dd/MM/yyyy HH:mm}{generatedBy}";
        metaRange.Style.Font.FontSize = 9.5;
        metaRange.Style.Font.FontColor = XLColor.FromHtml("#64748B");
        metaRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        row += 2;

        return row;
    }

    private static int RenderTable(
        IXLWorksheet sheet,
        int headerRow,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows)
    {
        int colCount = headers.Count;

        for (int c = 0; c < colCount; c++)
        {
            IXLCell cell = sheet.Cell(headerRow, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = HeaderFillColor;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.OutsideBorderColor = BorderColor;
        }

        sheet.Row(headerRow).Height = 22;

        int currentRow = headerRow + 1;
        for (int r = 0; r < rows.Count; r++)
        {
            IReadOnlyList<string> rowData = rows[r];
            bool isOddRow = r % 2 == 1;

            for (int c = 0; c < colCount; c++)
            {
                IXLCell cell = sheet.Cell(currentRow, c + 1);
                cell.Value = c < rowData.Count ? rowData[c] : string.Empty;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = BorderColor;

                if (isOddRow)
                {
                    cell.Style.Fill.BackgroundColor = ZebraFillColor;
                }
            }

            currentRow++;
        }

        return currentRow;
    }

    private static void RenderSummaryTotals(
        IXLWorksheet sheet,
        int startRow,
        IReadOnlyDictionary<string, string> summaryTotals)
    {
        int currentRow = startRow;
        foreach (KeyValuePair<string, string> total in summaryTotals)
        {
            IXLCell keyCell = sheet.Cell(currentRow, 1);
            keyCell.Value = total.Key;
            keyCell.Style.Font.Bold = true;
            keyCell.Style.Fill.BackgroundColor = ZebraFillColor;
            keyCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            keyCell.Style.Border.OutsideBorderColor = BorderColor;

            IXLCell valCell = sheet.Cell(currentRow, 2);
            valCell.Value = total.Value;
            valCell.Style.Font.Bold = true;
            valCell.Style.Fill.BackgroundColor = ZebraFillColor;
            valCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            valCell.Style.Border.OutsideBorderColor = BorderColor;

            currentRow++;
        }
    }
}
