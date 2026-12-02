using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Export;

/// <summary>
/// Dữ liệu một dòng khách hàng được đọc từ tệp nhập khẩu (.xlsx / .csv) kèm lỗi kiểm tra hợp lệ nếu có.
/// </summary>
public sealed record CustomerImportRow(
    int RowNumber,
    string CustomerCode,
    string FullName,
    string? PhoneNumber,
    DateTime? DateOfBirth,
    byte? Gender,
    string? Address,
    string? CitizenId,
    string? HealthInsuranceNumber,
    string? AllergyNotes,
    string? ValidationError);

/// <summary>
/// Tiện ích xuất và nhập danh mục khách hàng qua định dạng Excel (.xlsx) và CSV (UTF-8 BOM).
/// </summary>
public static class CustomerCatalogFileService
{
    private static readonly string[] ExportHeaders =
    [
        "CustomerCode",
        "FullName",
        "PhoneNumber",
        "DateOfBirth",
        "Gender",
        "Address",
        "CitizenId",
        "HealthInsuranceNumber",
        "AllergyNotes",
        "MemberTier",
        "LoyaltyPoints",
        "CurrentDebt",
        "IsActive"
    ];

    public static byte[] ExportCustomers(IReadOnlyList<Customer> customers, string format)
    {
        ArgumentNullException.ThrowIfNull(customers);

        string normalizedFormat = (format ?? string.Empty).Trim().ToLowerInvariant();
        return normalizedFormat switch
        {
            "xlsx" or "excel" => ExportXlsx(customers),
            "csv" => ExportCsv(customers),
            _ => throw new ValidationDomainException($"Định dạng xuất '{format}' không được hỗ trợ. Chỉ hỗ trợ 'xlsx' hoặc 'csv'.")
        };
    }

    public static IReadOnlyList<CustomerImportRow> ParseImportFile(Stream stream, string fileName)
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

    private static byte[] ExportXlsx(IReadOnlyList<Customer> customers)
    {
        using var workbook = new XLWorkbook();
        IXLWorksheet sheet = workbook.Worksheets.Add("DanhMucKhachHang");

        for (int c = 0; c < ExportHeaders.Length; c++)
        {
            IXLCell cell = sheet.Cell(1, c + 1);
            cell.Value = ExportHeaders[c];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        for (int i = 0; i < customers.Count; i++)
        {
            Customer c = customers[i];
            int row = i + 2;

            sheet.Cell(row, 1).Value = c.CustomerCode;
            sheet.Cell(row, 2).Value = c.FullName;
            sheet.Cell(row, 3).Value = c.PhoneNumber ?? string.Empty;
            sheet.Cell(row, 4).Value = c.DateOfBirth?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;
            sheet.Cell(row, 5).Value = c.Gender.HasValue ? c.Gender.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
            sheet.Cell(row, 6).Value = c.Address ?? string.Empty;
            sheet.Cell(row, 7).Value = c.CitizenId ?? string.Empty;
            sheet.Cell(row, 8).Value = c.HealthInsuranceNumber ?? string.Empty;
            sheet.Cell(row, 9).Value = c.AllergyNotes ?? string.Empty;
            sheet.Cell(row, 10).Value = c.MemberTier.ToString();
            sheet.Cell(row, 11).Value = c.LoyaltyPoints;
            sheet.Cell(row, 12).Value = c.CurrentDebt;
            sheet.Cell(row, 13).Value = c.IsActive;
        }

        sheet.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static byte[] ExportCsv(IReadOnlyList<Customer> customers)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", ExportHeaders));

        foreach (Customer c in customers)
        {
            string[] fields =
            [
                EscapeCsv(c.CustomerCode),
                EscapeCsv(c.FullName),
                EscapeCsv(c.PhoneNumber),
                EscapeCsv(c.DateOfBirth?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                c.Gender.HasValue ? c.Gender.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
                EscapeCsv(c.Address),
                EscapeCsv(c.CitizenId),
                EscapeCsv(c.HealthInsuranceNumber),
                EscapeCsv(c.AllergyNotes),
                EscapeCsv(c.MemberTier.ToString()),
                c.LoyaltyPoints.ToString(CultureInfo.InvariantCulture),
                c.CurrentDebt.ToString("0.##", CultureInfo.InvariantCulture),
                c.IsActive ? "true" : "false"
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

    private static IReadOnlyList<CustomerImportRow> ParseXlsx(Stream stream)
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

        var rows = new List<CustomerImportRow>();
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

    private static IReadOnlyList<CustomerImportRow> ParseCsv(Stream stream)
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

        var rows = new List<CustomerImportRow>();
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

    private static CustomerImportRow BuildImportRow(int rowNumber, Func<string, string?> getCell)
    {
        var errors = new List<string>();

        string customerCode = getCell("CustomerCode") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(customerCode))
        {
            errors.Add("Thiếu mã khách hàng (CustomerCode).");
        }

        string fullName = getCell("FullName") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(fullName))
        {
            errors.Add("Thiếu họ tên khách hàng (FullName).");
        }

        DateTime? dateOfBirth = null;
        string? dobRaw = NormalizeOptional(getCell("DateOfBirth"));
        if (dobRaw is not null)
        {
            string[] formats = ["yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "MM/dd/yyyy", "dd-MM-yyyy"];
            if (DateTime.TryParseExact(dobRaw, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedExact))
            {
                dateOfBirth = parsedExact.Date;
            }
            else if (DateTime.TryParse(dobRaw, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedAny))
            {
                dateOfBirth = parsedAny.Date;
            }
            else
            {
                errors.Add("Ngày sinh (DateOfBirth) không hợp lệ (hỗ trợ yyyy-MM-dd hoặc dd/MM/yyyy).");
            }
        }

        byte? gender = null;
        string? genderRaw = NormalizeOptional(getCell("Gender"));
        if (genderRaw is not null)
        {
            gender = genderRaw.ToLowerInvariant() switch
            {
                "1" or "nam" or "male" or "m" => (byte)1,
                "2" or "nữ" or "nu" or "female" or "f" => (byte)2,
                "3" or "khác" or "khac" or "other" => (byte)3,
                _ => null
            };

            if (!gender.HasValue)
            {
                errors.Add("Giới tính (Gender) không hợp lệ (1=Nam, 2=Nữ, 3=Khác).");
            }
        }

        return new CustomerImportRow(
            RowNumber: rowNumber,
            CustomerCode: customerCode.Trim(),
            FullName: fullName.Trim(),
            PhoneNumber: NormalizeOptional(getCell("PhoneNumber")),
            DateOfBirth: dateOfBirth,
            Gender: gender,
            Address: NormalizeOptional(getCell("Address")),
            CitizenId: NormalizeOptional(getCell("CitizenId")),
            HealthInsuranceNumber: NormalizeOptional(getCell("HealthInsuranceNumber")),
            AllergyNotes: NormalizeOptional(getCell("AllergyNotes")),
            ValidationError: errors.Count > 0 ? string.Join(" ", errors) : null);
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
