using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Exporters;

/// <summary>
/// Trình dựng khung mẫu Excel (.xlsx) chuẩn cho PharmCare Pro GPP từ cấu hình mặc định hoặc cấu hình Admin.
/// </summary>
public static partial class DefaultExcelTemplateBuilder
{
    public const string DefaultTemplateFileName = "khung-bao-cao-mac-dinh.xlsx";
    public const string BuilderTemplateFileName = "khung-bao-cao-tuy-chinh.xlsx";

    private const int TemplateColumnSpan = 8;

    public static IReadOnlyList<ExcelTemplatePlaceholderDto> SupportedPlaceholders { get; } =
    [
        new("{{PHARMACY_NAME}}", "Tên nhà thuốc", "Tên nhà thuốc từ Cấu hình hệ thống", false),
        new("{{PHARMACY_ADDRESS}}", "Địa chỉ nhà thuốc", "Địa chỉ chi nhánh nhà thuốc", false),
        new("{{PHARMACY_PHONE}}", "Hotline / SĐT", "Số điện thoại hotline nhà thuốc", false),
        new("{{PHARMACY_TAX_CODE}}", "Mã số thuế", "Mã số thuế doanh nghiệp", false),
        new("{{GPP_NUMBER}}", "Số chứng nhận GPP", "Số chứng nhận đạt chuẩn GPP", false),
        new("{{CHIEF_PHARMACIST}}", "Dược sĩ phụ trách", "Họ tên dược sĩ phụ trách chuyên môn", false),
        new("{{REPORT_TITLE}}", "Tiêu đề báo cáo", "Tên báo cáo (BC01, BC02, Doanh thu...)", false),
        new("{{SUBTITLE}}", "Phụ đề / Kỳ báo cáo", "Khoảng thời gian hoặc điều kiện lọc báo cáo", false),
        new("{{GENERATED_AT}}", "Thời điểm xuất", "Ngày giờ xuất báo cáo (dd/MM/yyyy HH:mm)", false),
        new("{{GENERATED_BY}}", "Người xuất báo cáo", "Họ tên / tài khoản người thực hiện xuất", false),
        new("{{TABLE_START}}", "Điểm đặt bảng (gộp)", "Tự sinh cả dòng tiêu đề và dữ liệu từ ô này (thay thế cho {{TABLE_HEADER}})", true),
        new("{{TABLE_HEADER}}", "Dòng tiêu đề bảng", "Dòng mẫu dùng để điền tên cột và sao chép định dạng tiêu đề", true),
        new("{{TABLE_DATA}}", "Dòng dữ liệu bảng", "Dòng mẫu dùng để chèn các dòng dữ liệu và giữ nguyên chân trang bên dưới", false),
        new("{{SUMMARY_START}}", "Vùng tổng hợp cuối bảng", "Vị trí điền các dòng tổng cộng (SummaryTotals) nếu báo cáo có tổng", false)
    ];

    public static ExcelTemplateBuilderConfigDto CreateDefaultConfig() => new();

    public static ExcelTemplateBuilderConfigDto ValidateAndNormalize(ExcelTemplateBuilderConfigDto? config)
    {
        ExcelTemplateBuilderConfigDto src = config ?? CreateDefaultConfig();

        string primaryHex = NormalizeHexColor(src.PrimaryColorHex, "Màu chủ đạo");
        string accentHex = NormalizeHexColor(src.AccentBackgroundHex, "Màu nền phụ");

        if (src.BaseFontSize is < 8 or > 16)
        {
            throw new ValidationDomainException("Cỡ chữ cơ bản phải nằm trong khoảng từ 8 đến 16.");
        }

        string fontFamily = string.IsNullOrWhiteSpace(src.FontFamily) ? "Arial" : src.FontFamily.Trim();
        if (fontFamily.Length > 60)
        {
            throw new ValidationDomainException("Tên font chữ không được vượt quá 60 ký tự.");
        }

        string orgTitle = (src.OrganizationTitle ?? string.Empty).Trim();
        if (orgTitle.Length > 200)
        {
            throw new ValidationDomainException("Tiêu đề đơn vị không được vượt quá 200 ký tự.");
        }

        string headerSubline = (src.HeaderSubline ?? string.Empty).Trim();
        if (headerSubline.Length > 250)
        {
            throw new ValidationDomainException("Dòng thông tin phụ đầu trang không được vượt quá 250 ký tự.");
        }

        string leftSig = NormalizeSignatureTitle(src.LeftSignatureTitle, "Người lập biểu");
        string centerSig = NormalizeSignatureTitle(src.CenterSignatureTitle, "Dược sĩ phụ trách");
        string rightSig = NormalizeSignatureTitle(src.RightSignatureTitle, "Quản lý nhà thuốc");

        string footerNote = (src.FooterNote ?? string.Empty).Trim();
        if (footerNote.Length > 300)
        {
            throw new ValidationDomainException("Ghi chú chân trang không được vượt quá 300 ký tự.");
        }

        string sheetName = SanitizeSheetName(src.SheetName);

        return new ExcelTemplateBuilderConfigDto(
            SheetName: sheetName,
            OrganizationTitle: orgTitle,
            HeaderSubline: headerSubline,
            PrimaryColorHex: primaryHex,
            AccentBackgroundHex: accentHex,
            FontFamily: fontFamily,
            BaseFontSize: src.BaseFontSize,
            IncludeRowNumbers: src.IncludeRowNumbers,
            EnableZebraStriping: src.EnableZebraStriping,
            IncludeSignatureBlock: src.IncludeSignatureBlock,
            LeftSignatureTitle: leftSig,
            CenterSignatureTitle: centerSig,
            RightSignatureTitle: rightSig,
            FooterNote: footerNote);
    }

    public static byte[] BuildTemplateBytes(ExcelTemplateBuilderConfigDto? config = null)
    {
        ExcelTemplateBuilderConfigDto cfg = ValidateAndNormalize(config);

        using var workbook = new XLWorkbook();
        workbook.Style.Font.FontName = cfg.FontFamily;
        workbook.Style.Font.FontSize = cfg.BaseFontSize;

        IXLWorksheet sheet = workbook.Worksheets.Add(cfg.SheetName);
        XLColor primaryColor = XLColor.FromHtml(cfg.PrimaryColorHex);
        XLColor accentColor = XLColor.FromHtml(cfg.AccentBackgroundHex);
        XLColor mutedText = XLColor.FromHtml("#475569");
        XLColor borderGray = XLColor.FromHtml("#CBD5E1");

        // Row 1: Tên đơn vị / nhà thuốc
        string orgValue = string.IsNullOrWhiteSpace(cfg.OrganizationTitle)
            ? "{{PHARMACY_NAME}}"
            : cfg.OrganizationTitle;
        sheet.Cell(1, 1).Value = orgValue;
        IXLRange orgRange = sheet.Range(1, 1, 1, TemplateColumnSpan);
        orgRange.Merge();
        orgRange.Style.Font.Bold = true;
        orgRange.Style.Font.FontSize = Math.Min(cfg.BaseFontSize + 2, 16);
        orgRange.Style.Font.FontColor = primaryColor;
        orgRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        orgRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        sheet.Row(1).Height = 20;

        // Row 2: Địa chỉ / Hotline
        string sublineValue = string.IsNullOrWhiteSpace(cfg.HeaderSubline)
            ? "Địa chỉ: {{PHARMACY_ADDRESS}} | Hotline: {{PHARMACY_PHONE}}"
            : cfg.HeaderSubline;
        sheet.Cell(2, 1).Value = sublineValue;
        IXLRange sublineRange = sheet.Range(2, 1, 2, TemplateColumnSpan);
        sublineRange.Merge();
        sublineRange.Style.Font.FontSize = Math.Max(cfg.BaseFontSize - 1, 8);
        sublineRange.Style.Font.FontColor = mutedText;
        sublineRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        sublineRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        sheet.Row(2).Height = 18;

        // Row 3: Tiêu đề báo cáo
        sheet.Cell(3, 1).Value = "{{REPORT_TITLE}}";
        IXLRange titleRange = sheet.Range(3, 1, 3, TemplateColumnSpan);
        titleRange.Merge();
        titleRange.Style.Font.Bold = true;
        titleRange.Style.Font.FontSize = Math.Min(cfg.BaseFontSize + 4, 18);
        titleRange.Style.Font.FontColor = XLColor.White;
        titleRange.Style.Fill.BackgroundColor = primaryColor;
        titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        sheet.Row(3).Height = 28;

        // Row 4: Phụ đề
        sheet.Cell(4, 1).Value = "{{SUBTITLE}}";
        IXLRange subtitleRange = sheet.Range(4, 1, 4, TemplateColumnSpan);
        subtitleRange.Merge();
        subtitleRange.Style.Font.Italic = true;
        subtitleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        subtitleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        sheet.Row(4).Height = 18;

        // Row 5: Metadata xuất báo cáo
        sheet.Cell(5, 1).Value = "Ngày xuất: {{GENERATED_AT}} | Người xuất: {{GENERATED_BY}}";
        IXLRange metaRange = sheet.Range(5, 1, 5, TemplateColumnSpan);
        metaRange.Merge();
        metaRange.Style.Font.FontColor = mutedText;
        metaRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        metaRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        sheet.Row(5).Height = 18;

        // Row 6: Spacer
        sheet.Row(6).Height = 8;

        // Row 7: Dòng tiêu đề bảng mẫu
        IXLCell headerMarkerCell = sheet.Cell(7, 1);
        headerMarkerCell.Value = "{{TABLE_HEADER}}";
        headerMarkerCell.Style.Font.Bold = true;
        headerMarkerCell.Style.Font.FontColor = XLColor.White;
        headerMarkerCell.Style.Fill.BackgroundColor = primaryColor;
        headerMarkerCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        headerMarkerCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        headerMarkerCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        headerMarkerCell.Style.Border.OutsideBorderColor = primaryColor;
        sheet.Row(7).Height = 22;

        // Row 8: Dòng dữ liệu bảng mẫu
        IXLCell dataMarkerCell = sheet.Cell(8, 1);
        dataMarkerCell.Value = "{{TABLE_DATA}}";
        dataMarkerCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        dataMarkerCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        dataMarkerCell.Style.Border.OutsideBorderColor = borderGray;
        sheet.Row(8).Height = 19;

        // Row 9: Spacer
        sheet.Row(9).Height = 8;

        // Row 10: Vùng tổng hợp
        IXLCell summaryMarkerCell = sheet.Cell(10, 1);
        summaryMarkerCell.Value = "{{SUMMARY_START}}";
        summaryMarkerCell.Style.Font.Bold = true;
        summaryMarkerCell.Style.Fill.BackgroundColor = accentColor;
        summaryMarkerCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        summaryMarkerCell.Style.Border.OutsideBorderColor = borderGray;
        summaryMarkerCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        sheet.Row(10).Height = 20;

        int footerRow = 12;
        if (cfg.IncludeSignatureBlock)
        {
            sheet.Cell(12, 6).Value = "Ngày ..... tháng ..... năm ........";
            IXLRange dateRange = sheet.Range(12, 6, 12, 8);
            dateRange.Merge();
            dateRange.Style.Font.Italic = true;
            dateRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            WriteSignatureColumn(sheet, 13, 1, 2, cfg.LeftSignatureTitle, "{{GENERATED_BY}}");
            WriteSignatureColumn(sheet, 13, 4, 5, cfg.CenterSignatureTitle, "{{CHIEF_PHARMACIST}}");
            WriteSignatureColumn(sheet, 13, 7, 8, cfg.RightSignatureTitle, string.Empty);

            footerRow = 19;
        }

        if (!string.IsNullOrWhiteSpace(cfg.FooterNote))
        {
            sheet.Cell(footerRow, 1).Value = cfg.FooterNote;
            IXLRange footerRange = sheet.Range(footerRow, 1, footerRow, TemplateColumnSpan);
            footerRange.Merge();
            footerRange.Style.Font.Italic = true;
            footerRange.Style.Font.FontSize = Math.Max(cfg.BaseFontSize - 1, 8);
            footerRange.Style.Font.FontColor = XLColor.FromHtml("#64748B");
            footerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        }

        sheet.Columns(1, TemplateColumnSpan).Width = 18;
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.FitToPages(1, 0);

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static void WriteSignatureColumn(
        IXLWorksheet sheet,
        int titleRow,
        int colStart,
        int colEnd,
        string title,
        string namePlaceholder)
    {
        sheet.Cell(titleRow, colStart).Value = title;
        IXLRange titleRange = sheet.Range(titleRow, colStart, titleRow, colEnd);
        titleRange.Merge();
        titleRange.Style.Font.Bold = true;
        titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        sheet.Cell(titleRow + 1, colStart).Value = "(Ký, ghi rõ họ tên)";
        IXLRange hintRange = sheet.Range(titleRow + 1, colStart, titleRow + 1, colEnd);
        hintRange.Merge();
        hintRange.Style.Font.Italic = true;
        hintRange.Style.Font.FontSize = 9;
        hintRange.Style.Font.FontColor = XLColor.FromHtml("#64748B");
        hintRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        if (!string.IsNullOrWhiteSpace(namePlaceholder))
        {
            sheet.Cell(titleRow + 4, colStart).Value = namePlaceholder;
            IXLRange nameRange = sheet.Range(titleRow + 4, colStart, titleRow + 4, colEnd);
            nameRange.Merge();
            nameRange.Style.Font.Bold = true;
            nameRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }
    }

    private static string NormalizeHexColor(string? raw, string fieldName)
    {
        string value = (raw ?? string.Empty).Trim();
        if (!HexColorRegex().IsMatch(value))
        {
            throw new ValidationDomainException($"{fieldName} phải là mã màu HEX hợp lệ (ví dụ: #0F766E).");
        }

        return value.ToUpperInvariant();
    }

    private static string NormalizeSignatureTitle(string? raw, string fallback)
    {
        string value = string.IsNullOrWhiteSpace(raw) ? fallback : raw.Trim();
        if (value.Length > 80)
        {
            throw new ValidationDomainException("Tiêu đề ô chữ ký không được vượt quá 80 ký tự.");
        }

        return value;
    }

    private static string SanitizeSheetName(string? raw)
    {
        string cleaned = (raw ?? string.Empty).Trim();
        foreach (char invalid in new[] { ':', '\\', '/', '?', '*', '[', ']' })
        {
            cleaned = cleaned.Replace(invalid.ToString(), string.Empty, StringComparison.Ordinal);
        }

        cleaned = cleaned.Trim();
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            return "BaoCao";
        }

        return cleaned.Length > 31 ? cleaned[..31] : cleaned;
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex HexColorRegex();
}
