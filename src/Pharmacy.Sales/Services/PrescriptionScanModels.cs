namespace Pharmacy.Sales.Services;

/// <summary>
/// Một dòng thuốc thô trích xuất được từ ảnh đơn thuốc (AI OCR) hoặc mã QR.
/// </summary>
public sealed record PrescriptionScanItemInput(
    string DrugName,
    string? Dosage = null,
    int Quantity = 1,
    string? UsageInstructions = null,
    string? ActiveIngredient = null,
    string? Unit = null);

/// <summary>
/// Kết quả trích xuất thô từ nhà cung cấp OCR hoặc bộ phân tích QR.
/// </summary>
public sealed record PrescriptionOcrExtraction(
    string SourceMode,
    string? PrescribingDoctor,
    string? MedicalFacility,
    string? Diagnosis,
    IReadOnlyList<PrescriptionScanItemInput> Items,
    string? RawText = null,
    bool IsDemoFallback = false,
    string? WarningMessage = null);

/// <summary>
/// Một dòng thuốc sau khi đã đối chiếu với danh mục thuốc trong kho nhà thuốc.
/// </summary>
public sealed record MatchedPrescriptionItemDto(
    string ExtractedName,
    string? ExtractedDosage,
    int Quantity,
    string? UsageInstructions,
    int? MatchedDrugId,
    string? MatchedDrugCode,
    string? MatchedDrugName,
    string? MatchedActiveIngredient,
    string? MatchedUnit,
    decimal? MatchedListPrice,
    int? AvailableStock,
    string MatchConfidence,
    string? MatchReason,
    int ExtractedQuantity = 1,
    string? ExtractedUnit = null,
    string? ConversionNote = null);

/// <summary>
/// Kết quả quét đơn AI / QR trả về cho màn hình POS Bán thuốc.
/// </summary>
public sealed record PrescriptionScanResult(
    string SourceMode,
    string? PrescribingDoctor,
    string? MedicalFacility,
    string? Diagnosis,
    IReadOnlyList<MatchedPrescriptionItemDto> Items,
    bool IsDemoFallback = false,
    string? WarningMessage = null,
    string? RawText = null);
