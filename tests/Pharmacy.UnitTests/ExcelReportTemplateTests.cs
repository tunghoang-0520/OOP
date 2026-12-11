using ClosedXML.Excel;
using Pharmacy.Infrastructure.Exporters;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.UnitTests;

public sealed class ExcelReportTemplateTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"PharmacyExcelTplTests_{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private sealed class StubSystemConfigProvider : ISystemConfigProvider
    {
        public SystemBusinessConfig Current { get; private set; } = new(
            NearExpiryWarningDays: 30,
            PrescriptionValidityDays: 5,
            InvoiceCancelWindowHours: 24,
            ReturnWindowDays: 7,
            PharmacyName: "Nhà thuốc An Tâm GPP",
            PharmacyAddress: "123 Giải Phóng, Hà Nội",
            PharmacyHotline: "024 3869 9999",
            PharmacyTaxCode: "0109998888",
            GppCertificateNumber: "GPP-HN-2026-01",
            ChiefPharmacistName: "DS. Nguyễn Thị Lan");

        public void UpdateCurrent(SystemBusinessConfig nextConfig) => Current = nextConfig;
    }

    [Fact]
    public void Export_WithParameterlessConstructor_UsesDefaultTemplateAndClearsAllTokens()
    {
        string outPath = Path.Combine(_tempDir, "default-export.xlsx");
        var exporter = new ExcelReportExporter();
        var request = new ReportExportRequest(
            ReportTitle: "BÁO CÁO TỒN KHO MẶC ĐỊNH",
            Subtitle: "Kỳ kiểm tra: 12/2026",
            GeneratedAt: new DateTime(2026, 12, 11, 10, 30, 0),
            GeneratedBy: "Admin Test",
            Headers: ["Mã thuốc", "Tên thuốc", "Tồn kho"],
            Rows:
            [
                ["TH001", "Paracetamol 500mg", "120"],
                ["TH002", "Amoxicillin 500mg", "85"]
            ],
            SummaryTotals: new Dictionary<string, string>
            {
                ["Tổng số dòng"] = "2",
                ["Tổng tồn"] = "205"
            });

        exporter.Export(request, outPath);

        Assert.True(File.Exists(outPath));
        using var wb = new XLWorkbook(outPath);
        IXLWorksheet ws = wb.Worksheet("BaoCao");
        string allText = string.Join(" | ", ws.CellsUsed().Select(c => c.GetString()));

        Assert.DoesNotContain("{{", allText);
        Assert.Contains("BÁO CÁO TỒN KHO MẶC ĐỊNH", allText);
        Assert.Contains("Paracetamol 500mg", allText);
        Assert.Contains("Tổng tồn", allText);
        Assert.Contains("Người lập biểu", allText);
    }

    [Fact]
    public void SaveBuilderConfig_WithCustomSheetColorsAndRowNumbers_AppliesToSubsequentExports()
    {
        var provider = new FileSystemExcelReportTemplateProvider(_tempDir);
        var configProvider = new StubSystemConfigProvider();
        var builderCfg = new ExcelTemplateBuilderConfigDto(
            SheetName: "TonKhoCustom",
            OrganizationTitle: "HỆ THỐNG NHÀ THUỐC MẪU",
            HeaderSubline: "Hotline: 1900 8888",
            PrimaryColorHex: "#1D4ED8",
            AccentBackgroundHex: "#EFF6FF",
            FontFamily: "Calibri",
            BaseFontSize: 11,
            IncludeRowNumbers: true,
            EnableZebraStriping: true,
            IncludeSignatureBlock: true,
            LeftSignatureTitle: "Thủ kho",
            CenterSignatureTitle: "Kế toán",
            RightSignatureTitle: "Giám đốc",
            FooterNote: "Lưu hành nội bộ.");

        ExcelTemplateInfoDto saved = provider.SaveBuilderConfig(builderCfg, "admin01");
        Assert.Equal("BUILDER", saved.Mode);
        Assert.True(saved.IsCustom);

        string outPath = Path.Combine(_tempDir, "builder-export.xlsx");
        var exporter = new ExcelReportExporter(provider, configProvider);
        var request = new ReportExportRequest(
            ReportTitle: "BÁO CÁO TỒN KHO",
            Subtitle: "Tháng 12/2026",
            GeneratedAt: new DateTime(2026, 12, 11, 14, 0, 0),
            GeneratedBy: "Trần Thủ Kho",
            Headers: ["Mã thuốc", "Tên thuốc"],
            Rows:
            [
                ["TH001", "Thuốc A"],
                ["TH002", "Thuốc B"],
                ["TH003", "Thuốc C"]
            ]);

        exporter.Export(request, outPath);

        using var wb = new XLWorkbook(outPath);
        IXLWorksheet ws = wb.Worksheet("TonKhoCustom");
        Assert.Equal("HỆ THỐNG NHÀ THUỐC MẪU", ws.Cell(1, 1).GetString());
        Assert.Equal("STT", ws.Cell(7, 1).GetString());
        Assert.Equal("Mã thuốc", ws.Cell(7, 2).GetString());
        Assert.Equal("1", ws.Cell(8, 1).GetString());
        Assert.Equal("3", ws.Cell(10, 1).GetString());

        string allText = string.Join(" | ", ws.CellsUsed().Select(c => c.GetString()));
        Assert.Contains("Thủ kho", allText);
        Assert.Contains("Giám đốc", allText);
        Assert.Contains("Lưu hành nội bộ.", allText);
        Assert.Contains("DS. Nguyễn Thị Lan", allText);
    }

    [Fact]
    public void SaveUploadedTemplate_FillsRowsWithoutOverwritingFooterBelowTable()
    {
        var provider = new FileSystemExcelReportTemplateProvider(_tempDir);
        var configProvider = new StubSystemConfigProvider();

        byte[] customTemplateBytes;
        using (var tplWb = new XLWorkbook())
        {
            IXLWorksheet ws = tplWb.Worksheets.Add("MauRieng");
            ws.Cell(1, 1).Value = "{{PHARMACY_NAME}} - MST: {{PHARMACY_TAX_CODE}}";
            ws.Cell(2, 1).Value = "{{REPORT_TITLE}}";
            ws.Cell(4, 1).Value = "{{TABLE_HEADER}}";
            ws.Cell(4, 1).Style.Font.Bold = true;
            ws.Cell(5, 1).Value = "{{TABLE_DATA}}";
            ws.Cell(7, 1).Value = "{{SUMMARY_START}}";
            ws.Cell(9, 1).Value = "CHỮ KÝ XÁC NHẬN CUỐI BÁO CÁO";
            using var ms = new MemoryStream();
            tplWb.SaveAs(ms);
            customTemplateBytes = ms.ToArray();
        }

        ExcelTemplateInfoDto info = provider.SaveUploadedTemplate(customTemplateBytes, "mau-rieng.xlsx", "admin01");
        Assert.Equal("UPLOADED_XLSX", info.Mode);
        Assert.Equal("mau-rieng.xlsx", info.FileName);

        var rows = Enumerable.Range(1, 15)
            .Select(i => (IReadOnlyList<string>)[$"TH{i:000}", $"Thuốc số {i}", (i * 10).ToString()])
            .ToList();

        string outPath = Path.Combine(_tempDir, "uploaded-export.xlsx");
        var exporter = new ExcelReportExporter(provider, configProvider);
        exporter.Export(
            new ReportExportRequest(
                ReportTitle: "BÁO CÁO KIỂM TRA 15 DÒNG",
                Subtitle: "Phụ đề",
                GeneratedAt: DateTime.Now,
                GeneratedBy: "Admin",
                Headers: ["Mã", "Tên", "SL"],
                Rows: rows,
                SummaryTotals: new Dictionary<string, string> { ["Tổng cộng"] = "15 mặt hàng" }),
            outPath);

        using var outWb = new XLWorkbook(outPath);
        IXLWorksheet outWs = outWb.Worksheet("MauRieng");
        string allText = string.Join(" | ", outWs.CellsUsed().Select(c => c.GetString()));

        Assert.Contains("Nhà thuốc An Tâm GPP - MST: 0109998888", allText);
        Assert.Contains("Thuốc số 15", allText);
        Assert.Contains("Tổng cộng", allText);
        Assert.Contains("CHỮ KÝ XÁC NHẬN CUỐI BÁO CÁO", allText);
        Assert.DoesNotContain("{{", allText);

        ExcelTemplateInfoDto resetInfo = provider.ResetToDefault("admin01");
        Assert.Equal("DEFAULT", resetInfo.Mode);
        Assert.False(resetInfo.IsCustom);
    }

    [Fact]
    public void SaveUploadedTemplate_WhenMissingTableMarkerOrInvalidFile_ShouldThrowValidationDomainException()
    {
        var provider = new FileSystemExcelReportTemplateProvider(_tempDir);

        byte[] noMarkerBytes;
        using (var wb = new XLWorkbook())
        {
            wb.Worksheets.Add("Sheet1").Cell(1, 1).Value = "{{REPORT_TITLE}}";
            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            noMarkerBytes = ms.ToArray();
        }

        Assert.Throws<ValidationDomainException>(() =>
            provider.SaveUploadedTemplate(noMarkerBytes, "missing-marker.xlsx", "admin"));

        Assert.Throws<ValidationDomainException>(() =>
            provider.SaveUploadedTemplate([1, 2, 3, 4], "corrupt.xlsx", "admin"));

        Assert.Throws<ValidationDomainException>(() =>
            provider.SaveUploadedTemplate(noMarkerBytes, "wrong.csv", "admin"));
    }
}
