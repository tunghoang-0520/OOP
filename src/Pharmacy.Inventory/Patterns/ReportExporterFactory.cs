using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Patterns;

public sealed record ReportFormatOption(
    string FormatCode,
    string DisplayName,
    string FileExtension);

/// <summary>
/// GoF Factory Method tạo IReportExporter theo mã định dạng (EXCEL, PDF, CSV...).
/// Mở rộng định dạng mới qua Register mà không sửa code cũ (Live OCP).
/// </summary>
public class ReportExporterFactory
{
    private readonly Dictionary<string, (ReportFormatOption Option, Func<IReportExporter> Creator)> _registry =
        new(StringComparer.OrdinalIgnoreCase);

    public ReportExporterFactory(IEnumerable<IReportExporter>? initialExporters = null)
    {
        if (initialExporters is null)
        {
            return;
        }

        foreach (IReportExporter exporter in initialExporters)
        {
            Register(exporter);
        }
    }

    public void Register(IReportExporter exporter)
    {
        ArgumentNullException.ThrowIfNull(exporter);
        Register(exporter.FormatCode, exporter.DisplayName, exporter.FileExtension, () => exporter);
    }

    public void Register(Func<IReportExporter> creator)
    {
        ArgumentNullException.ThrowIfNull(creator);
        IReportExporter sample = creator()
            ?? throw new ValidationDomainException("Factory creator trả về bộ xuất báo cáo rỗng.");
        Register(sample.FormatCode, sample.DisplayName, sample.FileExtension, creator);
    }

    public void Register(string formatCode, string displayName, string fileExtension, Func<IReportExporter> creator)
    {
        ArgumentNullException.ThrowIfNull(creator);

        if (string.IsNullOrWhiteSpace(formatCode))
        {
            throw new ValidationDomainException("Mã định dạng xuất báo cáo không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ValidationDomainException("Tên hiển thị định dạng xuất báo cáo không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(fileExtension))
        {
            throw new ValidationDomainException("Phần mở rộng tệp báo cáo không được để trống.");
        }

        string normalizedCode = formatCode.Trim().ToUpperInvariant();
        string normalizedExt = fileExtension.Trim().StartsWith('.') ? fileExtension.Trim() : $".{fileExtension.Trim()}";
        var option = new ReportFormatOption(normalizedCode, displayName.Trim(), normalizedExt);
        _registry[normalizedCode] = (option, creator);
    }

    public virtual IReportExporter Create(string formatCode)
    {
        if (string.IsNullOrWhiteSpace(formatCode))
        {
            throw new ValidationDomainException("Vui lòng chọn định dạng xuất báo cáo.");
        }

        string normalizedCode = formatCode.Trim().ToUpperInvariant();
        if (!_registry.TryGetValue(normalizedCode, out var entry))
        {
            throw new BusinessRuleException($"Định dạng xuất báo cáo '{formatCode}' chưa được hỗ trợ.");
        }

        return entry.Creator();
    }

    public bool Supports(string formatCode)
    {
        return !string.IsNullOrWhiteSpace(formatCode) && _registry.ContainsKey(formatCode.Trim());
    }

    public IReadOnlyList<ReportFormatOption> GetSupportedFormats()
    {
        return _registry.Values
            .Select(x => x.Option)
            .OrderBy(x => x.FormatCode, StringComparer.OrdinalIgnoreCase)
            .ToList()
            .AsReadOnly();
    }
}
