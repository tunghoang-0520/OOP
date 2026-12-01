using Pharmacy.Sales.Contracts;
using Pharmacy.Sales.Patterns;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dịch vụ điều phối Quét đơn AI (OCR ảnh đơn thuốc) và phân tích QR để nạp thuốc nhanh vào giỏ hàng POS.
/// </summary>
public sealed class PrescriptionScanService
{
    public const int MaxImageBytes = 10 * 1024 * 1024;

    private readonly IPrescriptionOcrProvider _ocrProvider;
    private readonly IEnumerable<IPrescriptionQrParserStrategy> _qrStrategies;
    private readonly PrescriptionDrugMatcher _matcher;
    private readonly ICurrentUserContext _userContext;

    public PrescriptionScanService(
        IPrescriptionOcrProvider ocrProvider,
        IEnumerable<IPrescriptionQrParserStrategy> qrStrategies,
        PrescriptionDrugMatcher matcher,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(ocrProvider);
        ArgumentNullException.ThrowIfNull(qrStrategies);
        ArgumentNullException.ThrowIfNull(matcher);
        ArgumentNullException.ThrowIfNull(userContext);

        _ocrProvider = ocrProvider;
        _qrStrategies = qrStrategies;
        _matcher = matcher;
        _userContext = userContext;
    }

    public async Task<PrescriptionScanResult> ScanImageAsync(
        byte[] imageBytes,
        string mimeType,
        CancellationToken cancellationToken = default,
        string? extractedQrText = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (imageBytes is null || imageBytes.Length == 0)
        {
            throw new ValidationDomainException("Tệp ảnh đơn thuốc không được để trống.");
        }

        if (imageBytes.Length > MaxImageBytes)
        {
            throw new ValidationDomainException("Dung lượng ảnh đơn thuốc không được vượt quá 10 MB.");
        }

        if (string.IsNullOrWhiteSpace(mimeType) || !mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationDomainException("Định dạng tệp tải lên phải là hình ảnh (PNG, JPG, WEBP).");
        }

        if (!string.IsNullOrWhiteSpace(extractedQrText))
        {
            IPrescriptionQrParserStrategy? qrStrategy = _qrStrategies.FirstOrDefault(s => s.CanParse(extractedQrText));
            if (qrStrategy is not null)
            {
                try
                {
                    PrescriptionOcrExtraction qrExtraction = qrStrategy.Parse(extractedQrText);
                    if (qrExtraction.Items.Count > 0)
                    {
                        IReadOnlyList<MatchedPrescriptionItemDto> qrMatched = _matcher.MatchItems(qrExtraction.Items);
                        return new PrescriptionScanResult(
                            SourceMode: qrExtraction.SourceMode,
                            PrescribingDoctor: qrExtraction.PrescribingDoctor,
                            MedicalFacility: qrExtraction.MedicalFacility,
                            Diagnosis: qrExtraction.Diagnosis,
                            Items: qrMatched,
                            IsDemoFallback: qrExtraction.IsDemoFallback,
                            WarningMessage: qrExtraction.WarningMessage,
                            RawText: qrExtraction.RawText);
                    }
                }
                catch (ValidationDomainException)
                {
                    // Nếu QR nhúng không thuộc định dạng đơn thuốc đầy đủ, tiếp tục đọc ảnh bằng AI Vision
                }
            }
        }

        PrescriptionOcrExtraction extraction = await _ocrProvider.ExtractFromImageAsync(imageBytes, mimeType, cancellationToken);
        IReadOnlyList<MatchedPrescriptionItemDto> matched = _matcher.MatchItems(extraction.Items);

        return new PrescriptionScanResult(
            SourceMode: extraction.SourceMode,
            PrescribingDoctor: extraction.PrescribingDoctor,
            MedicalFacility: extraction.MedicalFacility,
            Diagnosis: extraction.Diagnosis,
            Items: matched,
            IsDemoFallback: extraction.IsDemoFallback,
            WarningMessage: extraction.WarningMessage,
            RawText: extraction.RawText);
    }

    public PrescriptionScanResult ParseQrPayload(string qrPayload)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (string.IsNullOrWhiteSpace(qrPayload))
        {
            throw new ValidationDomainException("Nội dung mã QR không được để trống.");
        }

        IPrescriptionQrParserStrategy? strategy = _qrStrategies.FirstOrDefault(s => s.CanParse(qrPayload));
        if (strategy is null)
        {
            throw new ValidationDomainException(
                "Định dạng mã QR không được hỗ trợ. Hỗ trợ JSON đơn thuốc, chuỗi 'RX:TenThuoc|SoLuong' hoặc URL có tham số drugs.");
        }

        PrescriptionOcrExtraction extraction = strategy.Parse(qrPayload);
        IReadOnlyList<MatchedPrescriptionItemDto> matched = _matcher.MatchItems(extraction.Items);

        return new PrescriptionScanResult(
            SourceMode: extraction.SourceMode,
            PrescribingDoctor: extraction.PrescribingDoctor,
            MedicalFacility: extraction.MedicalFacility,
            Diagnosis: extraction.Diagnosis,
            Items: matched,
            IsDemoFallback: extraction.IsDemoFallback,
            WarningMessage: extraction.WarningMessage,
            RawText: extraction.RawText);
    }
}
