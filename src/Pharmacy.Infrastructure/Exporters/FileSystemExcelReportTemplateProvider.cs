using System.Text.Json;
using ClosedXML.Excel;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Exporters;

/// <summary>
/// Lưu trữ và quản lý khung mẫu báo cáo Excel (.xlsx) trên hệ thống tệp tin, an toàn đa luồng.
/// </summary>
public sealed class FileSystemExcelReportTemplateProvider : IExcelReportTemplateProvider, IDisposable
{
    private const long MaxTemplateFileBytes = 5 * 1024 * 1024;
    private const string TemplateFileName = "excel-report-template.xlsx";
    private const string MetadataFileName = "excel-report-template.meta.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string _storageDirectory;
    private readonly string _templatePath;
    private readonly string _metadataPath;
    private readonly ReaderWriterLockSlim _lock = new();

    private sealed record TemplateMetadata(
        string Mode,
        string FileName,
        long FileSizeBytes,
        DateTime UpdatedAt,
        string UpdatedByName,
        ExcelTemplateBuilderConfigDto BuilderConfig);

    public FileSystemExcelReportTemplateProvider(string storageDirectory)
    {
        if (string.IsNullOrWhiteSpace(storageDirectory))
        {
            throw new ArgumentException("Thư mục lưu khung mẫu Excel không được để trống.", nameof(storageDirectory));
        }

        _storageDirectory = Path.GetFullPath(storageDirectory);
        _templatePath = Path.Combine(_storageDirectory, TemplateFileName);
        _metadataPath = Path.Combine(_storageDirectory, MetadataFileName);
    }

    public Stream OpenTemplateStream()
    {
        byte[] bytes = GetCurrentTemplateBytes(out _);
        return new MemoryStream(bytes, writable: false);
    }

    public byte[] GetCurrentTemplateBytes(out string fileName)
    {
        _lock.EnterReadLock();
        try
        {
            if (File.Exists(_templatePath))
            {
                TemplateMetadata? meta = TryReadMetadataUnsafe();
                fileName = !string.IsNullOrWhiteSpace(meta?.FileName)
                    ? meta.FileName
                    : DefaultExcelTemplateBuilder.BuilderTemplateFileName;
                return File.ReadAllBytes(_templatePath);
            }

            fileName = DefaultExcelTemplateBuilder.DefaultTemplateFileName;
            return DefaultExcelTemplateBuilder.BuildTemplateBytes();
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    public ExcelTemplateInfoDto GetTemplateInfo()
    {
        _lock.EnterReadLock();
        try
        {
            return BuildInfoUnsafe();
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    public ExcelTemplateInfoDto SaveUploadedTemplate(byte[] xlsxBytes, string originalFileName, string updatedByName)
    {
        if (xlsxBytes is null || xlsxBytes.Length == 0)
        {
            throw new ValidationDomainException("Tệp khung mẫu Excel tải lên đang trống.");
        }

        if (xlsxBytes.Length > MaxTemplateFileBytes)
        {
            throw new ValidationDomainException("Kích thước tệp khung mẫu Excel không được vượt quá 5 MB.");
        }

        string safeFileName = Path.GetFileName(string.IsNullOrWhiteSpace(originalFileName)
            ? "custom-template.xlsx"
            : originalFileName.Trim());

        if (!string.Equals(Path.GetExtension(safeFileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationDomainException("Định dạng tệp không hợp lệ. Chỉ hỗ trợ tệp Excel (.xlsx).");
        }

        ValidateUploadedWorkbook(xlsxBytes);

        string actor = string.IsNullOrWhiteSpace(updatedByName) ? "Admin" : updatedByName.Trim();

        _lock.EnterWriteLock();
        try
        {
            Directory.CreateDirectory(_storageDirectory);
            ExcelTemplateBuilderConfigDto existingBuilder = TryReadMetadataUnsafe()?.BuilderConfig
                ?? DefaultExcelTemplateBuilder.CreateDefaultConfig();

            var meta = new TemplateMetadata(
                Mode: "UPLOADED_XLSX",
                FileName: safeFileName,
                FileSizeBytes: xlsxBytes.LongLength,
                UpdatedAt: DateTime.Now,
                UpdatedByName: actor,
                BuilderConfig: existingBuilder);

            WriteAtomic(_templatePath, xlsxBytes);
            WriteAtomic(_metadataPath, JsonSerializer.SerializeToUtf8Bytes(meta, JsonOptions));

            return BuildInfoUnsafe();
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    public ExcelTemplateInfoDto SaveBuilderConfig(ExcelTemplateBuilderConfigDto config, string updatedByName)
    {
        ExcelTemplateBuilderConfigDto normalized = DefaultExcelTemplateBuilder.ValidateAndNormalize(config);
        byte[] bytes = DefaultExcelTemplateBuilder.BuildTemplateBytes(normalized);
        string actor = string.IsNullOrWhiteSpace(updatedByName) ? "Admin" : updatedByName.Trim();

        _lock.EnterWriteLock();
        try
        {
            Directory.CreateDirectory(_storageDirectory);

            var meta = new TemplateMetadata(
                Mode: "BUILDER",
                FileName: DefaultExcelTemplateBuilder.BuilderTemplateFileName,
                FileSizeBytes: bytes.LongLength,
                UpdatedAt: DateTime.Now,
                UpdatedByName: actor,
                BuilderConfig: normalized);

            WriteAtomic(_templatePath, bytes);
            WriteAtomic(_metadataPath, JsonSerializer.SerializeToUtf8Bytes(meta, JsonOptions));

            return BuildInfoUnsafe();
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    public ExcelTemplateInfoDto ResetToDefault(string updatedByName)
    {
        _lock.EnterWriteLock();
        try
        {
            if (File.Exists(_templatePath))
            {
                File.Delete(_templatePath);
            }

            if (File.Exists(_metadataPath))
            {
                File.Delete(_metadataPath);
            }

            return BuildInfoUnsafe();
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    private static void ValidateUploadedWorkbook(byte[] xlsxBytes)
    {
        try
        {
            using var ms = new MemoryStream(xlsxBytes, writable: false);
            using var workbook = new XLWorkbook(ms);

            if (workbook.Worksheets.Count == 0)
            {
                throw new ValidationDomainException("Tệp Excel khung mẫu phải có ít nhất một trang tính (worksheet).");
            }

            bool hasTableMarker = workbook.Worksheets.Any(ws =>
                ws.CellsUsed(c =>
                {
                    string text = c.GetString();
                    return text.Contains("{{TABLE_START}}", StringComparison.Ordinal) ||
                           text.Contains("{{TABLE_HEADER}}", StringComparison.Ordinal);
                }).Any());

            if (!hasTableMarker)
            {
                throw new ValidationDomainException(
                    "Khung mẫu Excel bắt buộc phải chứa thẻ {{TABLE_START}} hoặc {{TABLE_HEADER}} để hệ thống biết vị trí điền dữ liệu bảng.");
            }
        }
        catch (ValidationDomainException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ValidationDomainException($"Tệp Excel (.xlsx) không hợp lệ hoặc bị hỏng: {ex.Message}");
        }
    }

    private ExcelTemplateInfoDto BuildInfoUnsafe()
    {
        if (File.Exists(_templatePath))
        {
            var fileInfo = new FileInfo(_templatePath);
            TemplateMetadata? meta = TryReadMetadataUnsafe();
            ExcelTemplateBuilderConfigDto builderConfig = meta?.BuilderConfig
                ?? DefaultExcelTemplateBuilder.CreateDefaultConfig();
            string mode = meta?.Mode is "UPLOADED_XLSX" or "BUILDER" ? meta.Mode : "UPLOADED_XLSX";
            string fileName = !string.IsNullOrWhiteSpace(meta?.FileName)
                ? meta.FileName
                : DefaultExcelTemplateBuilder.BuilderTemplateFileName;

            return new ExcelTemplateInfoDto(
                Mode: mode,
                FileName: fileName,
                FileSizeBytes: fileInfo.Length,
                IsCustom: true,
                UpdatedAt: meta?.UpdatedAt ?? fileInfo.LastWriteTime,
                UpdatedByName: meta?.UpdatedByName,
                BuilderConfig: builderConfig,
                SupportedPlaceholders: DefaultExcelTemplateBuilder.SupportedPlaceholders);
        }

        byte[] defaultBytes = DefaultExcelTemplateBuilder.BuildTemplateBytes();
        return new ExcelTemplateInfoDto(
            Mode: "DEFAULT",
            FileName: DefaultExcelTemplateBuilder.DefaultTemplateFileName,
            FileSizeBytes: defaultBytes.LongLength,
            IsCustom: false,
            UpdatedAt: null,
            UpdatedByName: null,
            BuilderConfig: DefaultExcelTemplateBuilder.CreateDefaultConfig(),
            SupportedPlaceholders: DefaultExcelTemplateBuilder.SupportedPlaceholders);
    }

    private TemplateMetadata? TryReadMetadataUnsafe()
    {
        if (!File.Exists(_metadataPath))
        {
            return null;
        }

        try
        {
            byte[] raw = File.ReadAllBytes(_metadataPath);
            return JsonSerializer.Deserialize<TemplateMetadata>(raw, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    private static void WriteAtomic(string destinationPath, byte[] bytes)
    {
        string tempPath = $"{destinationPath}.{Guid.NewGuid():N}.tmp";
        File.WriteAllBytes(tempPath, bytes);
        File.Move(tempPath, destinationPath, overwrite: true);
    }

    public void Dispose()
    {
        _lock.Dispose();
    }
}
