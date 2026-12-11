using ClosedXML.Excel;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Exporters;

/// <summary>
/// Bộ xuất báo cáo Excel (.xlsx) sử dụng ClosedXML điền dữ liệu trực tiếp vào khung mẫu dùng chung.
/// </summary>
public sealed class ExcelReportExporter : IReportExporter
{
    private const string TableHeaderToken = "{{TABLE_HEADER}}";
    private const string TableDataToken = "{{TABLE_DATA}}";
    private const string TableStartToken = "{{TABLE_START}}";
    private const string SummaryStartToken = "{{SUMMARY_START}}";

    private readonly IExcelReportTemplateProvider? _templateProvider;
    private readonly ISystemConfigProvider? _systemConfigProvider;

    public ExcelReportExporter(
        IExcelReportTemplateProvider? templateProvider = null,
        ISystemConfigProvider? systemConfigProvider = null)
    {
        _templateProvider = templateProvider;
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

            ExcelTemplateInfoDto? templateInfo = _templateProvider?.GetTemplateInfo();
            bool includeRowNumbers = templateInfo is not null &&
                                     templateInfo.Mode != "UPLOADED_XLSX" &&
                                     templateInfo.BuilderConfig.IncludeRowNumbers;
            bool enableZebra = templateInfo is null ||
                               (templateInfo.Mode != "UPLOADED_XLSX" && templateInfo.BuilderConfig.EnableZebraStriping);
            string accentHex = templateInfo?.BuilderConfig.AccentBackgroundHex ?? "#F0FDFA";

            using Stream templateStream = _templateProvider?.OpenTemplateStream()
                ?? new MemoryStream(DefaultExcelTemplateBuilder.BuildTemplateBytes(), writable: false);
            using var workbook = new XLWorkbook(templateStream);

            Dictionary<string, string> scalarTokens = BuildScalarTokens(request, _systemConfigProvider?.Current);
            ReplaceScalarTokens(workbook, scalarTokens);

            IXLWorksheet sheet = ResolveTargetWorksheet(workbook);
            (IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows) = PrepareTableData(
                request.Headers,
                request.Rows,
                includeRowNumbers);

            int colCount = headers.Count;
            int headerRowIndex = PopulateTable(sheet, headers, rows, enableZebra, accentHex);

            if (headerRowIndex > 1)
            {
                ExpandTopBannerMergedRanges(sheet, headerRowIndex, Math.Max(colCount, 6));
            }

            PopulateSummaryTotals(sheet, request.SummaryTotals);

            int totalWidthCols = Math.Max(colCount, 8);
            sheet.Columns(1, totalWidthCols).AdjustToContents(10.0, 48.0);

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

    private static Dictionary<string, string> BuildScalarTokens(
        ReportExportRequest request,
        SystemBusinessConfig? sysConfig)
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

        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["{{PHARMACY_NAME}}"] = pharmacyName,
            ["{{PHARMACY_ADDRESS}}"] = pharmacyAddress,
            ["{{PHARMACY_PHONE}}"] = pharmacyPhone,
            ["{{PHARMACY_TAX_CODE}}"] = sysConfig?.PharmacyTaxCode ?? string.Empty,
            ["{{GPP_NUMBER}}"] = sysConfig?.GppCertificateNumber ?? string.Empty,
            ["{{CHIEF_PHARMACIST}}"] = sysConfig?.ChiefPharmacistName ?? string.Empty,
            ["{{REPORT_TITLE}}"] = request.ReportTitle ?? string.Empty,
            ["{{SUBTITLE}}"] = request.Subtitle ?? string.Empty,
            ["{{GENERATED_AT}}"] = request.GeneratedAt.ToString("dd/MM/yyyy HH:mm"),
            ["{{GENERATED_BY}}"] = request.GeneratedBy ?? string.Empty
        };
    }

    private static void ReplaceScalarTokens(XLWorkbook workbook, IReadOnlyDictionary<string, string> tokens)
    {
        foreach (IXLWorksheet ws in workbook.Worksheets)
        {
            foreach (IXLCell cell in ws.CellsUsed())
            {
                if (cell.HasFormula || cell.DataType != XLDataType.Text)
                {
                    continue;
                }

                string text = cell.GetString();
                if (!text.Contains("{{", StringComparison.Ordinal))
                {
                    continue;
                }

                string updated = text;
                foreach (KeyValuePair<string, string> kv in tokens)
                {
                    if (updated.Contains(kv.Key, StringComparison.Ordinal))
                    {
                        updated = updated.Replace(kv.Key, kv.Value, StringComparison.Ordinal);
                    }
                }

                if (!string.Equals(text, updated, StringComparison.Ordinal))
                {
                    cell.Value = updated;
                }
            }
        }
    }

    private static IXLWorksheet ResolveTargetWorksheet(XLWorkbook workbook)
    {
        foreach (IXLWorksheet ws in workbook.Worksheets)
        {
            if (FindTokenCell(ws, TableHeaderToken) is not null ||
                FindTokenCell(ws, TableStartToken) is not null)
            {
                return ws;
            }
        }

        return workbook.Worksheets.First();
    }

    private static (IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string>> Rows) PrepareTableData(
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows,
        bool includeRowNumbers)
    {
        if (!includeRowNumbers)
        {
            return (headers, rows);
        }

        var numberedHeaders = new List<string>(headers.Count + 1) { "STT" };
        numberedHeaders.AddRange(headers);

        var numberedRows = new List<IReadOnlyList<string>>(rows.Count);
        for (int i = 0; i < rows.Count; i++)
        {
            var row = new List<string>(rows[i].Count + 1) { (i + 1).ToString() };
            row.AddRange(rows[i]);
            numberedRows.Add(row);
        }

        return (numberedHeaders, numberedRows);
    }

    private static int PopulateTable(
        IXLWorksheet sheet,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows,
        bool enableZebra,
        string accentHex)
    {
        int colCount = headers.Count;
        IXLCell? headerMarker = FindTokenCell(sheet, TableHeaderToken);
        if (headerMarker is not null)
        {
            int headerRow = headerMarker.Address.RowNumber;
            int startCol = headerMarker.Address.ColumnNumber;

            UnmergeRowTouching(sheet, headerRow);
            IXLStyle headerStyle = headerMarker.Style;

            for (int c = 0; c < colCount; c++)
            {
                IXLCell cell = sheet.Cell(headerRow, startCol + c);
                cell.Value = headers[c];
                cell.Style = headerStyle;
            }

            IXLCell? dataMarker = FindTokenCell(sheet, TableDataToken);
            int dataRow;
            IXLStyle dataStyle;

            if (dataMarker is not null)
            {
                dataRow = dataMarker.Address.RowNumber;
                UnmergeRowTouching(sheet, dataRow);
                dataStyle = dataMarker.Style;
                dataMarker.Value = string.Empty;
            }
            else
            {
                sheet.Row(headerRow).InsertRowsBelow(1);
                dataRow = headerRow + 1;
                dataStyle = sheet.Cell(dataRow, startCol).Style;
                dataStyle.Border.OutsideBorder = XLBorderStyleValues.Thin;
                dataStyle.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
            }

            if (rows.Count > 1)
            {
                sheet.Row(dataRow).InsertRowsBelow(rows.Count - 1);
            }

            WriteDataRows(sheet, dataRow, startCol, colCount, rows, dataStyle, enableZebra, accentHex);
            return headerRow;
        }

        IXLCell? tableStartMarker = FindTokenCell(sheet, TableStartToken);
        if (tableStartMarker is not null)
        {
            int startRow = tableStartMarker.Address.RowNumber;
            int startCol = tableStartMarker.Address.ColumnNumber;
            UnmergeRowTouching(sheet, startRow);

            IXLStyle baseStyle = tableStartMarker.Style;
            if (rows.Count > 0)
            {
                sheet.Row(startRow).InsertRowsBelow(rows.Count);
            }

            for (int c = 0; c < colCount; c++)
            {
                IXLCell cell = sheet.Cell(startRow, startCol + c);
                cell.Value = headers[c];
                cell.Style = baseStyle;
                cell.Style.Font.Bold = true;
                if (cell.Style.Fill.BackgroundColor == XLColor.NoColor)
                {
                    cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
                    cell.Style.Font.FontColor = XLColor.White;
                }
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }

            IXLStyle fallbackDataStyle = sheet.Cell(startRow + 1, startCol).Style;
            fallbackDataStyle.Border.OutsideBorder = XLBorderStyleValues.Thin;
            fallbackDataStyle.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");

            WriteDataRows(sheet, startRow + 1, startCol, colCount, rows, fallbackDataStyle, enableZebra, accentHex);
            return startRow;
        }

        // Fallback cuối cùng nếu file upload không có marker (dù validate đã chặn trước)
        int appendStartRow = (sheet.LastRowUsed()?.RowNumber() ?? 0) + 2;
        for (int c = 0; c < colCount; c++)
        {
            IXLCell cell = sheet.Cell(appendStartRow, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
        }

        IXLStyle defaultStyle = sheet.Cell(appendStartRow + 1, 1).Style;
        WriteDataRows(sheet, appendStartRow + 1, 1, colCount, rows, defaultStyle, enableZebra, accentHex);
        return appendStartRow;
    }

    private static void WriteDataRows(
        IXLWorksheet sheet,
        int startRow,
        int startCol,
        int colCount,
        IReadOnlyList<IReadOnlyList<string>> rows,
        IXLStyle templateStyle,
        bool enableZebra,
        string accentHex)
    {
        XLColor zebraColor = XLColor.FromHtml(accentHex);

        for (int r = 0; r < rows.Count; r++)
        {
            IReadOnlyList<string> rowData = rows[r];
            int targetRow = startRow + r;
            bool isOddRow = enableZebra && r % 2 == 1;

            for (int c = 0; c < colCount; c++)
            {
                string value = c < rowData.Count ? rowData[c] : string.Empty;
                IXLCell cell = sheet.Cell(targetRow, startCol + c);
                cell.Style = templateStyle;
                cell.Value = value;

                if (isOddRow)
                {
                    cell.Style.Fill.BackgroundColor = zebraColor;
                }
            }
        }
    }

    private static void PopulateSummaryTotals(
        IXLWorksheet sheet,
        IReadOnlyDictionary<string, string>? summaryTotals)
    {
        IXLCell? summaryMarker = FindTokenCell(sheet, SummaryStartToken);
        if (summaryMarker is null)
        {
            return;
        }

        int summaryRow = summaryMarker.Address.RowNumber;
        int summaryCol = summaryMarker.Address.ColumnNumber;
        UnmergeRowTouching(sheet, summaryRow);
        IXLStyle summaryStyle = summaryMarker.Style;

        if (summaryTotals is null || summaryTotals.Count == 0)
        {
            summaryMarker.Value = string.Empty;
            return;
        }

        if (summaryTotals.Count > 1)
        {
            sheet.Row(summaryRow).InsertRowsBelow(summaryTotals.Count - 1);
        }

        int idx = 0;
        foreach (KeyValuePair<string, string> total in summaryTotals)
        {
            int targetRow = summaryRow + idx;

            IXLCell keyCell = sheet.Cell(targetRow, summaryCol);
            keyCell.Style = summaryStyle;
            keyCell.Style.Font.Bold = true;
            keyCell.Value = total.Key;

            IXLCell valCell = sheet.Cell(targetRow, summaryCol + 1);
            valCell.Style = summaryStyle;
            valCell.Style.Font.Bold = true;
            valCell.Value = total.Value;

            idx++;
        }
    }

    private static void ExpandTopBannerMergedRanges(IXLWorksheet sheet, int headerRowIndex, int targetColSpan)
    {
        var rangesToExpand = sheet.MergedRanges
            .Where(r =>
                r.RangeAddress.FirstAddress.RowNumber < headerRowIndex &&
                r.RangeAddress.FirstAddress.RowNumber == r.RangeAddress.LastAddress.RowNumber &&
                r.RangeAddress.FirstAddress.ColumnNumber == 1 &&
                r.RangeAddress.LastAddress.ColumnNumber >= 4 &&
                r.RangeAddress.LastAddress.ColumnNumber < targetColSpan)
            .Select(r => r.RangeAddress.FirstAddress.RowNumber)
            .Distinct()
            .ToList();

        foreach (int rowNum in rangesToExpand)
        {
            IXLRange? existing = sheet.MergedRanges
                .FirstOrDefault(r => r.RangeAddress.FirstAddress.RowNumber == rowNum &&
                                     r.RangeAddress.FirstAddress.ColumnNumber == 1);
            if (existing is null)
            {
                continue;
            }

            IXLStyle style = sheet.Cell(rowNum, 1).Style;
            existing.Unmerge();
            IXLRange expanded = sheet.Range(rowNum, 1, rowNum, targetColSpan);
            expanded.Merge();
            expanded.Style = style;
        }
    }

    private static void UnmergeRowTouching(IXLWorksheet sheet, int rowNumber)
    {
        var touching = sheet.MergedRanges
            .Where(r => r.RangeAddress.FirstAddress.RowNumber <= rowNumber &&
                        r.RangeAddress.LastAddress.RowNumber >= rowNumber)
            .ToList();

        foreach (IXLRange range in touching)
        {
            range.Unmerge();
        }
    }

    private static IXLCell? FindTokenCell(IXLWorksheet sheet, string token)
    {
        return sheet.CellsUsed(c =>
            !c.HasFormula &&
            c.DataType == XLDataType.Text &&
            c.GetString().Contains(token, StringComparison.Ordinal))
            .FirstOrDefault();
    }
}
