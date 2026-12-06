using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.FileServices;

/// <summary>
/// Dữ liệu một dòng nhà cung cấp được đọc từ tệp nhập khẩu (.xlsx / .csv) kèm lỗi kiểm tra hợp lệ nếu có.
/// </summary>
public sealed record SupplierImportRow(
    int RowNumber,
    string SupplierCode,
    string SupplierName,
    int? SupplierGroupId,
    string? GroupCode,
    string? TaxCode,
    string? ContactPerson,
    string? PhoneNumber,
    string? Email,
    string? Address,
    int PaymentTermDays,
    string? ValidationError);

/// <summary>
/// Tiện ích xuất và nhập danh mục nhà cung cấp qua định dạng Excel (.xlsx) và CSV.
/// </summary>
public static class SupplierCatalogFileService
{
    private static readonly string[] ExportHeaders =
    [
        "SupplierCode",
        "SupplierName",
        "GroupName",
        "TaxCode",
        "ContactPerson",
        "PhoneNumber",
        "Email",
        "Address",
        "PaymentTermDays",
        "CurrentDebt",
        "IsActive"
    ];

    public static byte[] ExportSuppliers(
        IReadOnlyList<Supplier> suppliers,
        IReadOnlyDictionary<int, string>? groupNames = null)
    {
        ArgumentNullException.ThrowIfNull(suppliers);

        using var workbook = new XLWorkbook();
        IXLWorksheet sheet = workbook.Worksheets.Add("DanhMucNhaCungCap");

        for (int c = 0; c < ExportHeaders.Length; c++)
        {
            IXLCell cell = sheet.Cell(1, c + 1);
            cell.Value = ExportHeaders[c];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        for (int i = 0; i < suppliers.Count; i++)
        {
            Supplier s = suppliers[i];
            int row = i + 2;

            string groupName = s.SupplierGroupId.HasValue
                && groupNames is not null
                && groupNames.TryGetValue(s.SupplierGroupId.Value, out string? resolved)
                ? resolved
                : string.Empty;

            sheet.Cell(row, 1).Value = s.SupplierCode;
            sheet.Cell(row, 2).Value = s.SupplierName;
            sheet.Cell(row, 3).Value = groupName;
            sheet.Cell(row, 4).Value = s.TaxCode ?? string.Empty;
            sheet.Cell(row, 5).Value = s.ContactPerson ?? string.Empty;
            sheet.Cell(row, 6).Value = s.PhoneNumber ?? string.Empty;
            sheet.Cell(row, 7).Value = s.Email ?? string.Empty;
            sheet.Cell(row, 8).Value = s.Address ?? string.Empty;
            sheet.Cell(row, 9).Value = s.PaymentTermDays;
            sheet.Cell(row, 10).Value = s.CurrentDebt;
            sheet.Cell(row, 11).Value = s.IsActive;
        }

        sheet.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public static IReadOnlyList<SupplierImportRow> ParseImportFile(Stream stream, string fileName)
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

    private static IReadOnlyList<SupplierImportRow> ParseXlsx(Stream stream)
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

        var rows = new List<SupplierImportRow>();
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

    private static IReadOnlyList<SupplierImportRow> ParseCsv(Stream stream)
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

        var rows = new List<SupplierImportRow>();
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

    private static SupplierImportRow BuildImportRow(int rowNumber, Func<string, string?> getCell)
    {
        var errors = new List<string>();

        string supplierCode = getCell("SupplierCode") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(supplierCode))
        {
            errors.Add("Thiếu mã nhà cung cấp (SupplierCode).");
        }

        string supplierName = getCell("SupplierName") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(supplierName))
        {
            errors.Add("Thiếu tên nhà cung cấp (SupplierName).");
        }

        int? supplierGroupId = null;
        string? groupCode = null;
        string? groupIdRaw = NormalizeOptional(getCell("GroupId")) ?? NormalizeOptional(getCell("SupplierGroupId"));
        string? groupCodeRaw = NormalizeOptional(getCell("GroupCode")) ?? NormalizeOptional(getCell("SupplierGroupCode"));
        string? combinedGroupRaw = NormalizeOptional(getCell("GroupCode/GroupId"));

        if (groupIdRaw is not null)
        {
            if (int.TryParse(groupIdRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedGroupId) && parsedGroupId > 0)
            {
                supplierGroupId = parsedGroupId;
            }
            else
            {
                errors.Add("Mã nhóm NCC (GroupId) không hợp lệ.");
            }
        }

        if (groupCodeRaw is not null)
        {
            groupCode = groupCodeRaw;
        }
        else if (!supplierGroupId.HasValue && combinedGroupRaw is not null)
        {
            if (int.TryParse(combinedGroupRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedCombinedId) && parsedCombinedId > 0)
            {
                supplierGroupId = parsedCombinedId;
            }
            else
            {
                groupCode = combinedGroupRaw;
            }
        }

        int paymentTermDays = 30;
        string? termRaw = NormalizeOptional(getCell("PaymentTermDays"));
        if (termRaw is not null &&
            (!int.TryParse(termRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out paymentTermDays) || paymentTermDays < 0))
        {
            errors.Add("Kỳ hạn thanh toán (PaymentTermDays) phải là số nguyên không âm.");
        }

        return new SupplierImportRow(
            RowNumber: rowNumber,
            SupplierCode: supplierCode.Trim(),
            SupplierName: supplierName.Trim(),
            SupplierGroupId: supplierGroupId,
            GroupCode: groupCode,
            TaxCode: NormalizeOptional(getCell("TaxCode")),
            ContactPerson: NormalizeOptional(getCell("ContactPerson")),
            PhoneNumber: NormalizeOptional(getCell("PhoneNumber")),
            Email: NormalizeOptional(getCell("Email")),
            Address: NormalizeOptional(getCell("Address")),
            PaymentTermDays: paymentTermDays,
            ValidationError: errors.Count > 0 ? string.Join(" ", errors) : null);
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
