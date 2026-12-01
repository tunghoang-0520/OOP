using Pharmacy.Sales.Services;

namespace Pharmacy.Sales.Contracts;

/// <summary>
/// Hợp đồng dịch vụ AI OCR trích xuất thông tin thuốc từ hình ảnh đơn thuốc.
/// </summary>
public interface IPrescriptionOcrProvider
{
    Task<PrescriptionOcrExtraction> ExtractFromImageAsync(
        byte[] imageBytes,
        string mimeType,
        CancellationToken cancellationToken = default);
}
