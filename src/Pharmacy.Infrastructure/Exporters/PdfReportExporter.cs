using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Exceptions;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Pharmacy.Infrastructure.Exporters;

/// <summary>
/// Bộ xuất báo cáo PDF (.pdf) sử dụng QuestPDF có nhúng font Arial Unicode sạch dấu tiếng Việt.
/// </summary>
public sealed class PdfReportExporter : IReportExporter
{
    private static readonly object FontLock = new();
    private static bool _fontsInitialized;
    private static string _registeredFontFamily = "Arial";

    public string FormatCode => "PDF";
    public string DisplayName => "PDF (.pdf)";
    public string FileExtension => ".pdf";

    public void Export(ReportExportRequest request, string outputFilePath)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(outputFilePath))
        {
            throw new ValidationDomainException("Đường dẫn tệp xuất PDF không được để trống.");
        }

        if (request.Headers.Count == 0)
        {
            throw new ValidationDomainException("Báo cáo xuất PDF phải có ít nhất một cột tiêu đề.");
        }

        EnsureQuestPdfConfigured();

        try
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(outputFilePath));
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(request.Headers.Count >= 7 ? PageSizes.A4.Landscape() : PageSizes.A4);
                    page.Margin(24);
                    page.DefaultTextStyle(style => style
                        .FontFamily(_registeredFontFamily)
                        .FontSize(9f)
                        .FontColor("#0F172A"));

                    page.Header().Column(headerCol =>
                    {
                        headerCol.Item().Text(request.ReportTitle)
                            .FontSize(15)
                            .Bold()
                            .FontColor("#0F766E");

                        if (!string.IsNullOrWhiteSpace(request.Subtitle))
                        {
                            headerCol.Item().PaddingTop(2).Text(request.Subtitle)
                                .FontSize(10)
                                .Italic()
                                .FontColor("#334155");
                        }

                        headerCol.Item().PaddingTop(4).PaddingBottom(6).BorderBottom(1).BorderColor("#CBD5E1")
                            .Text($"Ngày xuất: {request.GeneratedAt:dd/MM/yyyy HH:mm} | Người xuất: {request.GeneratedBy}")
                            .FontSize(8.5f)
                            .FontColor("#64748B");
                    });

                    page.Content().PaddingVertical(10).Column(contentCol =>
                    {
                        contentCol.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                for (int i = 0; i < request.Headers.Count; i++)
                                {
                                    columns.RelativeColumn();
                                }
                            });

                            table.Header(header =>
                            {
                                foreach (string headerText in request.Headers)
                                {
                                    header.Cell()
                                        .Background("#0F766E")
                                        .Padding(5)
                                        .Text(headerText)
                                        .Bold()
                                        .FontSize(8.5f)
                                        .FontColor(Colors.White);
                                }
                            });

                            for (int r = 0; r < request.Rows.Count; r++)
                            {
                                string rowBg = r % 2 == 1 ? "#F8FAFC" : "#FFFFFF";
                                IReadOnlyList<string> rowData = request.Rows[r];

                                for (int c = 0; c < request.Headers.Count; c++)
                                {
                                    string val = c < rowData.Count ? rowData[c] : string.Empty;
                                    table.Cell()
                                        .Background(rowBg)
                                        .BorderBottom(0.5f)
                                        .BorderColor("#E2E8F0")
                                        .Padding(4)
                                        .Text(val)
                                        .FontSize(8.5f);
                                }
                            }
                        });

                        if (request.SummaryTotals is { Count: > 0 })
                        {
                            contentCol.Item().PaddingTop(12).Background("#F0FDFA").Border(0.75f).BorderColor("#99F6E4").Padding(8)
                                .Column(summaryCol =>
                                {
                                    summaryCol.Item().Text("TỔNG HỢP SỐ LIỆU").Bold().FontColor("#0F766E").FontSize(9.5f);
                                    foreach (KeyValuePair<string, string> total in request.SummaryTotals)
                                    {
                                        summaryCol.Item().PaddingTop(2).Row(row =>
                                        {
                                            row.RelativeItem(2).Text(total.Key).SemiBold();
                                            row.RelativeItem(1).AlignRight().Text(total.Value).Bold();
                                        });
                                    }
                                });
                        }
                    });

                    page.Footer().AlignRight().Text(text =>
                    {
                        text.Span("Hệ thống Quản lý Nhà thuốc MI4090 — Trang ").FontSize(8).FontColor("#64748B");
                        text.CurrentPageNumber().FontSize(8).FontColor("#64748B");
                        text.Span(" / ").FontSize(8).FontColor("#64748B");
                        text.TotalPages().FontSize(8).FontColor("#64748B");
                    });
                });
            }).GeneratePdf(outputFilePath);
        }
        catch (IOException ex)
        {
            throw new DataAccessException($"Không thể ghi tệp PDF '{outputFilePath}': {ex.Message}", ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new DataAccessException($"Không có quyền ghi tệp PDF '{outputFilePath}': {ex.Message}", ex);
        }
    }

    private static void EnsureQuestPdfConfigured()
    {
        if (_fontsInitialized)
        {
            return;
        }

        lock (FontLock)
        {
            if (_fontsInitialized)
            {
                return;
            }

            QuestPDF.Settings.License = LicenseType.Community;

            string appFontsDir = Path.Combine(AppContext.BaseDirectory, "Resource", "Fonts");
            string systemFontsDir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

            string? regularFont = ResolveFontFile("arial.ttf", appFontsDir, systemFontsDir);
            string? boldFont = ResolveFontFile("arialbd.ttf", appFontsDir, systemFontsDir);

            if (regularFont is not null)
            {
                using FileStream regularStream = File.OpenRead(regularFont);
                FontManager.RegisterFontFromStream(regularStream);

                if (boldFont is not null)
                {
                    using FileStream boldStream = File.OpenRead(boldFont);
                    FontManager.RegisterFontFromStream(boldStream);
                }

                _registeredFontFamily = "Arial";
            }
            else
            {
                _registeredFontFamily = "Calibri";
            }

            _fontsInitialized = true;
        }
    }

    private static string? ResolveFontFile(string fileName, params string[] searchDirs)
    {
        foreach (string dir in searchDirs)
        {
            if (string.IsNullOrWhiteSpace(dir))
            {
                continue;
            }

            string candidate = Path.Combine(dir, fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}
