using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.FileServices;

/// <summary>
/// Dữ liệu một dòng thuốc được đọc từ tệp nhập khẩu (.xlsx / .csv) kèm lỗi kiểm tra hợp lệ nếu có.
/// </summary>
public sealed record DrugImportRow(
    int RowNumber,
    string DrugCode,
    string? Barcode,
    string? ShortName,
    string DrugName,
    int DrugGroupId,
    string ActiveIngredient,
    string Unit,
    decimal ListPrice,
    int MinimumStockLevel,
    string? StorageCondition,
    string? StorageLocation,
    bool IsPrescriptionDrug,
    bool IsReturnable,
    string? NationalDrugCode,
    string? RegistrationNumber,
    string? DosageForm,
    string? Concentration,
    string? Manufacturer,
    string? CountryOfOrigin,
    string? ValidationError);

/// <summary>
/// Tiện ích xuất và nhập danh mục thuốc qua định dạng Excel (.xlsx) và CSV (UTF-8 BOM).
/// </summary>
public static class DrugCatalogFileService
{
    private static readonly string[] ExportHeaders =
    [
        "DrugCode",
        "Barcode",
        "ShortName",
        "DrugName",
        "DrugGroupId",
        "ActiveIngredient",
        "Unit",
        "ListPrice",
        "MinimumStockLevel",
        "TotalAvailableStock",
        "StorageCondition",
        "StorageLocation",
        "IsPrescriptionDrug",
        "IsReturnable",
        "IsActive",
        "NationalDrugCode",
        "RegistrationNumber",
        "DosageForm",
        "Concentration",
        "Manufacturer",
        "CountryOfOrigin"
    ];

    public static byte[] ExportDrugs(IReadOnlyList<DrugSummaryDto> drugs, string format)
    {
        ArgumentNullException.ThrowIfNull(drugs);

        string normalizedFormat = (format ?? string.Empty).Trim().ToLowerInvariant();
        return normalizedFormat switch
        {
            "xlsx" or "excel" => ExportXlsx(drugs),
            "csv" => ExportCsv(drugs),
            _ => throw new ValidationDomainException($"Định dạng xuất '{format}' không được hỗ trợ. Chỉ hỗ trợ 'xlsx' hoặc 'csv'.")
        };
    }

    public static IReadOnlyList<DrugImportRow> ParseImportFile(Stream stream, string fileName)
    {
        ArgumentNullException.ThrowIfNull(stream);

        string extension = Path.GetExtension(fileName ?? string.Empty).Trim().ToLowerInvariant();
        return extension switch
        {
            ".xlsx" => ParseXlsx(stream),
            ".csv" => ParseCsv(stream),
            _ => throw new ValidationDomainException("Định dạng tệp nhập không hợp lệ. Vui lòng chọn tệp .xlsx hoặc .csv.")
        };
    }

    private static byte[] ExportXlsx(IReadOnlyList<DrugSummaryDto> drugs)
    {
        using var workbook = new XLWorkbook();
        IXLWorksheet sheet = workbook.Worksheets.Add("DanhMucThuoc");

        for (int c = 0; c < ExportHeaders.Length; c++)
        {
            IXLCell cell = sheet.Cell(1, c + 1);
            cell.Value = ExportHeaders[c];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        for (int i = 0; i < drugs.Count; i++)
        {
            DrugSummaryDto d = drugs[i];
            int row = i + 2;

            sheet.Cell(row, 1).Value = d.DrugCode;
            sheet.Cell(row, 2).Value = d.Barcode ?? string.Empty;
            sheet.Cell(row, 3).Value = d.ShortName ?? string.Empty;
            sheet.Cell(row, 4).Value = d.DrugName;
            sheet.Cell(row, 5).Value = d.DrugGroupId;
            sheet.Cell(row, 6).Value = d.ActiveIngredient;
            sheet.Cell(row, 7).Value = d.Unit;
            sheet.Cell(row, 8).Value = d.ListPrice;
            sheet.Cell(row, 9).Value = d.MinimumStockLevel;
            sheet.Cell(row, 10).Value = d.TotalAvailableStock;
            sheet.Cell(row, 11).Value = d.StorageCondition;
            sheet.Cell(row, 12).Value = d.StorageLocation ?? string.Empty;
            sheet.Cell(row, 13).Value = d.IsPrescriptionDrug;
            sheet.Cell(row, 14).Value = d.IsReturnable;
            sheet.Cell(row, 15).Value = d.IsActive;
            sheet.Cell(row, 16).Value = d.NationalDrugCode ?? string.Empty;
            sheet.Cell(row, 17).Value = d.RegistrationNumber ?? string.Empty;
            sheet.Cell(row, 18).Value = d.DosageForm ?? string.Empty;
            sheet.Cell(row, 19).Value = d.Concentration ?? string.Empty;
            sheet.Cell(row, 20).Value = d.Manufacturer ?? string.Empty;
            sheet.Cell(row, 21).Value = d.CountryOfOrigin ?? string.Empty;
        }

        sheet.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static byte[] ExportCsv(IReadOnlyList<DrugSummaryDto> drugs)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", ExportHeaders));

        foreach (DrugSummaryDto d in drugs)
        {
            string[] fields =
            [
                EscapeCsv(d.DrugCode),
                EscapeCsv(d.Barcode),
                EscapeCsv(d.ShortName),
                EscapeCsv(d.DrugName),
                d.DrugGroupId.ToString(CultureInfo.InvariantCulture),
                EscapeCsv(d.ActiveIngredient),
                EscapeCsv(d.Unit),
                d.ListPrice.ToString("0.##", CultureInfo.InvariantCulture),
                d.MinimumStockLevel.ToString(CultureInfo.InvariantCulture),
                d.TotalAvailableStock.ToString(CultureInfo.InvariantCulture),
                EscapeCsv(d.StorageCondition),
                EscapeCsv(d.StorageLocation),
                d.IsPrescriptionDrug ? "true" : "false",
                d.IsReturnable ? "true" : "false",
                d.IsActive ? "true" : "false",
                EscapeCsv(d.NationalDrugCode),
                EscapeCsv(d.RegistrationNumber),
                EscapeCsv(d.DosageForm),
                EscapeCsv(d.Concentration),
                EscapeCsv(d.Manufacturer),
                EscapeCsv(d.CountryOfOrigin)
            ];

            sb.AppendLine(string.Join(",", fields));
        }

        byte[] preamble = Encoding.UTF8.GetPreamble();
        byte[] content = Encoding.UTF8.GetBytes(sb.ToString());
        byte[] result = new byte[preamble.Length + content.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(content, 0, result, preamble.Length, content.Length);
        return result;
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
        }

        return value;
    }

    private static IReadOnlyList<DrugImportRow> ParseXlsx(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        IXLWorksheet? sheet = workbook.Worksheets.FirstOrDefault();
        if (sheet is null)
        {
            throw new ValidationDomainException("Tệp Excel không có trang tính nào.");
        }

        IXLRange? usedRange = sheet.RangeUsed();
        if (usedRange is null)
        {
            return [];
        }

        int firstRow = usedRange.FirstRow().RowNumber();
        int lastRow = usedRange.LastRow().RowNumber();
        int firstCol = usedRange.FirstColumn().ColumnNumber();
        int lastCol = usedRange.LastColumn().ColumnNumber();

        var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int c = firstCol; c <= lastCol; c++)
        {
            string header = sheet.Cell(firstRow, c).GetString().Trim();
            if (!string.IsNullOrWhiteSpace(header) && !headerMap.ContainsKey(header))
            {
                headerMap[header] = c;
            }
        }

        if (headerMap.Count == 0)
        {
            throw new ValidationDomainException("Không tìm thấy dòng tiêu đề hợp lệ trong tệp Excel.");
        }

        var rows = new List<DrugImportRow>();
        for (int r = firstRow + 1; r <= lastRow; r++)
        {
            bool hasAnyValue = false;
            for (int c = firstCol; c <= lastCol; c++)
            {
                if (!string.IsNullOrWhiteSpace(sheet.Cell(r, c).GetString()))
                {
                    hasAnyValue = true;
                    break;
                }
            }

            if (!hasAnyValue)
            {
                continue;
            }

            string? GetCell(string colName) =>
                headerMap.TryGetValue(colName, out int colIdx)
                    ? sheet.Cell(r, colIdx).GetString().Trim()
                    : null;

            rows.Add(BuildImportRow(r, GetCell));
        }

        return rows;
    }

    private static IReadOnlyList<DrugImportRow> ParseCsv(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        string content = reader.ReadToEnd();
        List<List<string>> parsedLines = ParseCsvContent(content);
        if (parsedLines.Count == 0)
        {
            return [];
        }

        List<string> headers = parsedLines[0];
        var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int c = 0; c < headers.Count; c++)
        {
            string header = headers[c].Trim().TrimStart('\uFEFF');
            if (!string.IsNullOrWhiteSpace(header) && !headerMap.ContainsKey(header))
            {
                headerMap[header] = c;
            }
        }

        if (headerMap.Count == 0)
        {
            throw new ValidationDomainException("Không tìm thấy dòng tiêu đề hợp lệ trong tệp CSV.");
        }

        var rows = new List<DrugImportRow>();
        for (int i = 1; i < parsedLines.Count; i++)
        {
            List<string> line = parsedLines[i];
            if (line.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            string? GetCell(string colName) =>
                headerMap.TryGetValue(colName, out int colIdx) && colIdx < line.Count
                    ? line[colIdx].Trim()
                    : null;

            rows.Add(BuildImportRow(i + 1, GetCell));
        }

        return rows;
    }

    private static List<List<string>> ParseCsvContent(string content)
    {
        var lines = new List<List<string>>();
        var currentRow = new List<string>();
        var currentField = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < content.Length; i++)
        {
            char ch = content[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < content.Length && content[i + 1] == '"')
                    {
                        currentField.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    currentField.Append(ch);
                }
            }
            else if (ch == '"')
            {
                inQuotes = true;
            }
            else if (ch == ',')
            {
                currentRow.Add(currentField.ToString());
                currentField.Clear();
            }
            else if (ch == '\r' || ch == '\n')
            {
                if (ch == '\r' && i + 1 < content.Length && content[i + 1] == '\n')
                {
                    i++;
                }

                currentRow.Add(currentField.ToString());
                currentField.Clear();
                lines.Add(currentRow);
                currentRow = new List<string>();
            }
            else
            {
                currentField.Append(ch);
            }
        }

        if (currentField.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(currentField.ToString());
            lines.Add(currentRow);
        }

        return lines;
    }

    private static DrugImportRow BuildImportRow(int rowNumber, Func<string, string?> getCell)
    {
        var errors = new List<string>();

        string drugCode = getCell("DrugCode") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(drugCode))
        {
            errors.Add("Thiếu mã thuốc (DrugCode).");
        }

        string drugName = getCell("DrugName") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(drugName))
        {
            errors.Add("Thiếu tên thuốc (DrugName).");
        }

        string? groupRaw = getCell("DrugGroupId");
        if (!int.TryParse(groupRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int drugGroupId) || drugGroupId <= 0)
        {
            errors.Add("Mã nhóm thuốc (DrugGroupId) không hợp lệ.");
        }

        string activeIngredient = getCell("ActiveIngredient") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(activeIngredient))
        {
            errors.Add("Thiếu hoạt chất (ActiveIngredient).");
        }

        string unit = getCell("Unit") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(unit))
        {
            errors.Add("Thiếu đơn vị tính (Unit).");
        }

        string? priceRaw = getCell("ListPrice");
        if (!decimal.TryParse(priceRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal listPrice) || listPrice <= 0)
        {
            errors.Add("Giá bán niêm yết (ListPrice) phải lớn hơn 0.");
        }

        string? minStockRaw = getCell("MinimumStockLevel");
        int minimumStockLevel = 0;
        if (!string.IsNullOrWhiteSpace(minStockRaw) &&
            (!int.TryParse(minStockRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out minimumStockLevel) || minimumStockLevel < 0))
        {
            errors.Add("Định mức tồn tối thiểu (MinimumStockLevel) không hợp lệ.");
        }

        bool isPrescriptionDrug = ParseBool(getCell("IsPrescriptionDrug"), defaultValue: false);
        bool isReturnable = ParseBool(getCell("IsReturnable"), defaultValue: true);

        return new DrugImportRow(
            RowNumber: rowNumber,
            DrugCode: drugCode.Trim(),
            Barcode: NormalizeOptional(getCell("Barcode")),
            ShortName: NormalizeOptional(getCell("ShortName")),
            DrugName: drugName.Trim(),
            DrugGroupId: drugGroupId,
            ActiveIngredient: activeIngredient.Trim(),
            Unit: unit.Trim(),
            ListPrice: listPrice,
            MinimumStockLevel: minimumStockLevel,
            StorageCondition: NormalizeOptional(getCell("StorageCondition")),
            StorageLocation: NormalizeOptional(getCell("StorageLocation")),
            IsPrescriptionDrug: isPrescriptionDrug,
            IsReturnable: isReturnable,
            NationalDrugCode: NormalizeOptional(getCell("NationalDrugCode")),
            RegistrationNumber: NormalizeOptional(getCell("RegistrationNumber")),
            DosageForm: NormalizeOptional(getCell("DosageForm")),
            Concentration: NormalizeOptional(getCell("Concentration")),
            Manufacturer: NormalizeOptional(getCell("Manufacturer")),
            CountryOfOrigin: NormalizeOptional(getCell("CountryOfOrigin")),
            ValidationError: errors.Count > 0 ? string.Join(" ", errors) : null);
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool ParseBool(string? raw, bool defaultValue)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return defaultValue;
        }

        return raw.Trim().ToLowerInvariant() switch
        {
            "true" or "1" or "có" or "co" or "yes" or "y" or "x" => true,
            "false" or "0" or "không" or "khong" or "no" or "n" => false,
            _ => defaultValue
        };
    }
}
