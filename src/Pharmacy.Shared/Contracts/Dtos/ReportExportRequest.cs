namespace Pharmacy.Shared.Contracts.Dtos;

/// <summary>
/// Dữ liệu chuẩn đầu vào cho các bộ xuất báo cáo Excel/PDF/CSV.
/// </summary>
public sealed record ReportExportRequest(
    string ReportTitle,
    string Subtitle,
    DateTime GeneratedAt,
    string GeneratedBy,
    IReadOnlyList<string> Headers,
    IReadOnlyList<IReadOnlyList<string>> Rows,
    IReadOnlyDictionary<string, string>? SummaryTotals = null);
