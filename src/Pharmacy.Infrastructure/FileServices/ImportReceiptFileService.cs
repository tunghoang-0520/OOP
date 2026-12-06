using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.FileServices;

/// <summary>
/// Dữ liệu một dòng chi tiết phiếu nhập kho được đọc từ tệp (.xlsx / .csv) kèm lỗi kiểm tra hợp lệ nếu có.
/// </summary>
public sealed record ImportLineImportRow(
    int RowNumber,
    string DrugCode,
    string BatchNumber,
    DateTime ManufactureDate,
    DateTime ExpiryDate,
    int Quantity,
    decimal UnitImportPrice,
    string? ValidationError);

/// <summary>
/// Tiện ích đọc và kiểm tra dữ liệu chi tiết phiếu nhập kho từ tệp Excel (.xlsx) và CSV (UTF-8).
/// </summary>
public static class ImportReceiptFileService
{
    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd",
        "dd/MM/yyyy",
        "d/M/yyyy",
        "yyyy/MM/dd",
        "MM/dd/yyyy",
        "M/d/yyyy"
    ];

    public static IReadOnlyList<ImportLineImportRow> ParseImportFile(Stream stream, string fileName)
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

    private static IReadOnlyList<ImportLineImportRow> ParseXlsx(Stream stream)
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

        var rows = new List<ImportLineImportRow>();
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

            string? GetCell(string colName)
            {
                if (!headerMap.TryGetValue(colName, out int colIdx))
                {
                    return null;
                }

                IXLCell cell = sheet.Cell(r, colIdx);
                if (cell.DataType == XLDataType.DateTime)
                {
                    return cell.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }

                return cell.GetString().Trim();
            }

            rows.Add(BuildImportRow(r, GetCell));
        }

        return rows;
    }

    private static IReadOnlyList<ImportLineImportRow> ParseCsv(Stream stream)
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

        var rows = new List<ImportLineImportRow>();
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

    private static ImportLineImportRow BuildImportRow(int rowNumber, Func<string, string?> getCell)
    {
        var errors = new List<string>();

        string drugCode = (getCell("DrugCode") ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(drugCode))
        {
            errors.Add("Thiếu mã thuốc (DrugCode).");
        }

        string batchNumber = (getCell("BatchNumber") ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(batchNumber))
        {
            errors.Add("Thiếu số lô (BatchNumber).");
        }

        DateTime manufactureDate = default;
        string? mfgRaw = getCell("ManufactureDate");
        if (string.IsNullOrWhiteSpace(mfgRaw) || !TryParseDate(mfgRaw, out manufactureDate))
        {
            errors.Add("Ngày sản xuất (ManufactureDate) không hợp lệ.");
        }

        DateTime expiryDate = default;
        string? expRaw = getCell("ExpiryDate");
        if (string.IsNullOrWhiteSpace(expRaw) || !TryParseDate(expRaw, out expiryDate))
        {
            errors.Add("Hạn sử dụng (ExpiryDate) không hợp lệ.");
        }

        if (manufactureDate != default && expiryDate != default && expiryDate <= manufactureDate)
        {
            errors.Add("Hạn sử dụng phải lớn hơn ngày sản xuất.");
        }

        int quantity = 0;
        string? qtyRaw = getCell("Quantity");
        if (string.IsNullOrWhiteSpace(qtyRaw) ||
            !int.TryParse(qtyRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out quantity) ||
            quantity <= 0)
        {
            errors.Add("Số lượng (Quantity) phải là số nguyên dương.");
        }

        decimal unitImportPrice = 0m;
        string? priceRaw = getCell("UnitImportPrice");
        if (string.IsNullOrWhiteSpace(priceRaw) ||
            !decimal.TryParse(priceRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out unitImportPrice) ||
            unitImportPrice < 0m)
        {
            errors.Add("Đơn giá nhập (UnitImportPrice) phải là số không âm.");
        }

        return new ImportLineImportRow(
            RowNumber: rowNumber,
            DrugCode: drugCode,
            BatchNumber: batchNumber,
            ManufactureDate: manufactureDate.Date,
            ExpiryDate: expiryDate.Date,
            Quantity: quantity,
            UnitImportPrice: unitImportPrice,
            ValidationError: errors.Count > 0 ? string.Join(" ", errors) : null);
    }

    private static bool TryParseDate(string raw, out DateTime result)
    {
        string trimmed = raw.Trim();
        if (DateTime.TryParseExact(trimmed, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out result))
        {
            return true;
        }

        return DateTime.TryParse(trimmed, CultureInfo.GetCultureInfo("vi-VN"), DateTimeStyles.None, out result)
            || DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out result);
    }
}
