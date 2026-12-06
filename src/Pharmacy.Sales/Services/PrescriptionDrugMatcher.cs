using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Bộ đối chiếu tên thuốc / hoạt chất trích xuất từ đơn AI/QR với danh mục thuốc khả dụng trong kho.
/// </summary>
public sealed class PrescriptionDrugMatcher
{
    private static readonly Regex DosageNoiseRegex = new(
        @"\b\d+(?:[.,]\d+)?\s*(?:mg|mcg|µg|ug|g|kg|ml|l|iu|ui|mmol|meq|%)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex NonAlphaNumRegex = new(
        @"[^a-z0-9\s]+",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex PackGridRegex = new(
        @"(?<!\d)(\d{1,3})\s*(?:vỉ|vi)?\s*[xX×]\s*(\d{1,3})\s*(?:viên|vien|v)?(?!\d)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex PackTabletCountRegex = new(
        @"\b(\d{1,4})\s*(?:v|viên|vien)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly IInventoryQueryService _inventoryQueryService;

    public PrescriptionDrugMatcher(IInventoryQueryService inventoryQueryService)
    {
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        _inventoryQueryService = inventoryQueryService;
    }

    public IReadOnlyList<MatchedPrescriptionItemDto> MatchItems(IReadOnlyList<PrescriptionScanItemInput> extractedItems)
    {
        ArgumentNullException.ThrowIfNull(extractedItems);

        IReadOnlyList<DrugSummaryDto> catalog = _inventoryQueryService.SearchAvailableDrugs();
        var results = new List<MatchedPrescriptionItemDto>(extractedItems.Count);

        foreach (PrescriptionScanItemInput item in extractedItems)
        {
            int safeQty = item.Quantity > 0 ? item.Quantity : 1;
            (DrugSummaryDto? match, string confidence, string reason) = FindBestMatch(item, catalog);
            (int convertedQty, string? conversionNote) = ConvertQuantityByUnit(safeQty, item.Unit, match);

            results.Add(new MatchedPrescriptionItemDto(
                ExtractedName: item.DrugName,
                ExtractedDosage: item.Dosage,
                Quantity: convertedQty,
                UsageInstructions: item.UsageInstructions,
                MatchedDrugId: match?.DrugId,
                MatchedDrugCode: match?.DrugCode,
                MatchedDrugName: match?.DrugName,
                MatchedActiveIngredient: match?.ActiveIngredient,
                MatchedUnit: match?.Unit,
                MatchedListPrice: match?.ListPrice,
                AvailableStock: match?.TotalAvailableStock,
                MatchConfidence: confidence,
                MatchReason: reason,
                ExtractedQuantity: safeQty,
                ExtractedUnit: item.Unit,
                ConversionNote: conversionNote));
        }

        return results.AsReadOnly();
    }

    private static (DrugSummaryDto? Match, string Confidence, string Reason) FindBestMatch(
        PrescriptionScanItemInput item,
        IReadOnlyList<DrugSummaryDto> catalog)
    {
        if (string.IsNullOrWhiteSpace(item.DrugName) || catalog.Count == 0)
        {
            return (null, "Unmatched", "Không có tên thuốc để đối chiếu.");
        }

        string rawName = item.DrugName.Trim();
        string normExtracted = NormalizeText(rawName);
        string normBase = NormalizeText(DosageNoiseRegex.Replace(rawName, string.Empty));
        string normIngredient = string.IsNullOrWhiteSpace(item.ActiveIngredient)
            ? string.Empty
            : NormalizeText(item.ActiveIngredient);
        IReadOnlyList<string> queryStrengths = ExtractStrengths($"{rawName} {item.Dosage}");

        // 1. Khớp chính xác mã thuốc hoặc tên thuốc
        foreach (DrugSummaryDto drug in catalog)
        {
            if (string.Equals(drug.DrugCode, rawName, StringComparison.OrdinalIgnoreCase))
            {
                return (drug, "Exact", $"Khớp chính xác mã thuốc {drug.DrugCode}.");
            }

            if (string.Equals(NormalizeText(drug.DrugName), normExtracted, StringComparison.Ordinal))
            {
                return (drug, "Exact", $"Khớp chính xác tên thuốc '{drug.DrugName}'.");
            }
        }

        // 2. Chấm điểm tương đồng theo tên thuốc, hoạt chất, hàm lượng và lỗi chính tả OCR
        DrugSummaryDto? bestDrug = null;
        int bestScore = 0;
        string bestReason = string.Empty;

        string[] queryTokens = Tokenize(normBase.Length > 0 ? normBase : normExtracted);

        foreach (DrugSummaryDto drug in catalog)
        {
            string drugNorm = NormalizeText(drug.DrugName);
            string ingredientNorm = NormalizeText(drug.ActiveIngredient);
            string drugBaseNorm = NormalizeText(DosageNoiseRegex.Replace(drug.DrugName, string.Empty));
            string[] drugTokens = Tokenize(drugBaseNorm);
            string[] ingredientTokens = Tokenize(ingredientNorm);

            int score = 0;
            string reason = string.Empty;

            if (normBase.Length >= 3 && drugNorm.Contains(normBase, StringComparison.Ordinal))
            {
                score += 80;
                reason = $"Tên thuốc '{drug.DrugName}' chứa cụm '{rawName}'.";
            }
            else if (drugBaseNorm.Length >= 3 && !string.IsNullOrEmpty(normExtracted) && normExtracted.Contains(drugBaseNorm, StringComparison.Ordinal))
            {
                score += 70;
                reason = $"Tên trích xuất chứa tên thuốc '{drug.DrugName}'.";
            }

            if (!string.IsNullOrEmpty(normIngredient) && ingredientNorm.Contains(normIngredient, StringComparison.Ordinal))
            {
                score += 65;
                reason = string.IsNullOrEmpty(reason)
                    ? $"Khớp hoạt chất '{drug.ActiveIngredient}'."
                    : reason;
            }
            else if (!string.IsNullOrEmpty(normBase) && ingredientNorm.Contains(normBase, StringComparison.Ordinal))
            {
                score += 60;
                reason = string.IsNullOrEmpty(reason)
                    ? $"Khớp hoạt chất '{drug.ActiveIngredient}'."
                    : reason;
            }

            if (queryTokens.Length > 0)
            {
                double tokenSum = 0;
                int matchedCount = 0;
                foreach (string qt in queryTokens)
                {
                    double bestToken = 0;
                    foreach (string target in drugTokens.Concat(ingredientTokens))
                    {
                        if (string.Equals(qt, target, StringComparison.Ordinal))
                        {
                            bestToken = 1.0;
                            break;
                        }
                        if (target.StartsWith(qt, StringComparison.Ordinal) || qt.StartsWith(target, StringComparison.Ordinal))
                        {
                            bestToken = Math.Max(bestToken, 0.85);
                            continue;
                        }
                        double sim = LevenshteinSimilarity(qt, target);
                        if (sim >= 0.72)
                        {
                            bestToken = Math.Max(bestToken, sim * 0.9);
                        }
                    }

                    if (bestToken > 0)
                    {
                        matchedCount++;
                        tokenSum += bestToken;
                    }
                }

                int fuzzyTokenScore = (int)Math.Round((tokenSum / queryTokens.Length) * 65);
                if (fuzzyTokenScore > score)
                {
                    score = fuzzyTokenScore;
                    reason = $"Khớp tương đồng {matchedCount}/{queryTokens.Length} từ khóa với '{drug.DrugName}' ({drug.ActiveIngredient}).";
                }
            }

            if (score > 0 && queryStrengths.Count > 0)
            {
                IReadOnlyList<string> drugStrengths = ExtractStrengths(drug.DrugName);
                if (drugStrengths.Count > 0)
                {
                    if (queryStrengths.Any(qs => drugStrengths.Contains(qs, StringComparer.Ordinal)))
                    {
                        score += 25;
                        reason = string.IsNullOrEmpty(reason)
                            ? $"Khớp hàm lượng ({string.Join(", ", queryStrengths)})."
                            : $"{reason} Khớp đúng hàm lượng.";
                    }
                    else
                    {
                        score = Math.Max(0, score - 30);
                    }
                }
            }

            if (score > 0 && drug.TotalAvailableStock > 0)
            {
                score += 10;
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestDrug = drug;
                bestReason = reason;
            }
        }

        if (bestDrug is null || bestScore < 30)
        {
            return (null, "Unmatched", $"Không tìm thấy thuốc phù hợp trong kho cho '{rawName}'.");
        }

        string confidence = bestScore >= 75 ? "High" : "Medium";
        return (bestDrug, confidence, bestReason);
    }

    private static string[] Tokenize(string normalized)
    {
        return normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 2 || t is "a" or "b" or "c" or "d" or "e" or "k")
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    private static string NormalizeText(string input)
    {
        string decomposed = input.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (char c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c == 'đ' ? 'd' : c == 'Đ' ? 'd' : char.ToLowerInvariant(c));
            }
        }

        string cleaned = NonAlphaNumRegex.Replace(sb.ToString(), " ");
        return Regex.Replace(cleaned, @"\s+", " ").Trim();
    }

    private static IReadOnlyList<string> ExtractStrengths(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        string compactThousands = Regex.Replace(text, @"(?<=\d)\.(?=\d{3}\b)", string.Empty);
        var list = new List<string>();
        foreach (Match match in DosageNoiseRegex.Matches(compactThousands))
        {
            string normalized = Regex.Replace(match.Value.ToLowerInvariant().Replace(',', '.'), @"\s+", string.Empty);
            if (normalized.EndsWith("g", StringComparison.Ordinal)
                && !normalized.EndsWith("mg", StringComparison.Ordinal)
                && !normalized.EndsWith("mcg", StringComparison.Ordinal)
                && !normalized.EndsWith("ug", StringComparison.Ordinal)
                && !normalized.EndsWith("µg", StringComparison.Ordinal)
                && !normalized.EndsWith("kg", StringComparison.Ordinal)
                && decimal.TryParse(normalized[..^1], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal grams))
            {
                decimal mg = grams * 1000m;
                normalized = $"{mg.ToString("0.###", CultureInfo.InvariantCulture)}mg";
            }
            list.Add(normalized);
        }

        return list;
    }

    private static (int ConvertedQuantity, string? ConversionNote) ConvertQuantityByUnit(
        int extractedQty,
        string? extractedUnit,
        DrugSummaryDto? match)
    {
        if (match is null || string.IsNullOrWhiteSpace(extractedUnit) || string.IsNullOrWhiteSpace(match.Unit))
        {
            return (extractedQty, null);
        }

        string? srcUnit = NormalizePackagingUnit(extractedUnit);
        string? dstUnit = NormalizePackagingUnit(match.Unit);
        if (srcUnit is null || dstUnit is null || srcUnit == dstUnit)
        {
            return (extractedQty, null);
        }

        (int blistersPerBox, int tabletsPerBlister, int tabletsPerBox) = ExtractPackagingInfo(match);

        if (srcUnit == "vien" && dstUnit == "hop")
        {
            if (tabletsPerBox > 0)
            {
                int boxes = Math.Max(1, (int)Math.Ceiling((double)extractedQty / tabletsPerBox));
                return (boxes, $"Quy đổi: {extractedQty} {extractedUnit.Trim()} → {boxes} {match.Unit} ({tabletsPerBox} viên/hộp)");
            }
            return (extractedQty, $"Đơn kê {extractedQty} {extractedUnit.Trim()}, kho bán theo {match.Unit} (vui lòng kiểm tra SL).");
        }

        if (srcUnit == "vi" && dstUnit == "hop")
        {
            if (blistersPerBox > 0)
            {
                int boxes = Math.Max(1, (int)Math.Ceiling((double)extractedQty / blistersPerBox));
                return (boxes, $"Quy đổi: {extractedQty} {extractedUnit.Trim()} → {boxes} {match.Unit} ({blistersPerBox} vỉ/hộp)");
            }
            return (extractedQty, $"Đơn kê {extractedQty} {extractedUnit.Trim()}, kho bán theo {match.Unit} (vui lòng kiểm tra SL).");
        }

        if (srcUnit == "vien" && dstUnit == "vi")
        {
            if (tabletsPerBlister > 0)
            {
                int blisters = Math.Max(1, (int)Math.Ceiling((double)extractedQty / tabletsPerBlister));
                return (blisters, $"Quy đổi: {extractedQty} {extractedUnit.Trim()} → {blisters} {match.Unit} ({tabletsPerBlister} viên/vỉ)");
            }
            return (extractedQty, $"Đơn kê {extractedQty} {extractedUnit.Trim()}, kho bán theo {match.Unit} (vui lòng kiểm tra SL).");
        }

        if (srcUnit == "hop" && dstUnit == "vi" && blistersPerBox > 0)
        {
            int blisters = extractedQty * blistersPerBox;
            return (blisters, $"Quy đổi: {extractedQty} {extractedUnit.Trim()} → {blisters} {match.Unit} ({blistersPerBox} vỉ/hộp)");
        }

        if (srcUnit == "hop" && dstUnit == "vien" && tabletsPerBox > 0)
        {
            int tablets = extractedQty * tabletsPerBox;
            return (tablets, $"Quy đổi: {extractedQty} {extractedUnit.Trim()} → {tablets} {match.Unit} ({tabletsPerBox} viên/hộp)");
        }

        if (srcUnit == "vi" && dstUnit == "vien" && tabletsPerBlister > 0)
        {
            int tablets = extractedQty * tabletsPerBlister;
            return (tablets, $"Quy đổi: {extractedQty} {extractedUnit.Trim()} → {tablets} {match.Unit} ({tabletsPerBlister} viên/vỉ)");
        }

        return (extractedQty, $"Đơn kê {extractedQty} {extractedUnit.Trim()}, kho bán theo {match.Unit} (vui lòng kiểm tra SL).");
    }

    private static (int BlistersPerBox, int TabletsPerBlister, int TabletsPerBox) ExtractPackagingInfo(DrugSummaryDto drug)
    {
        string source = $"{drug.DrugName} {drug.DosageForm}";
        Match grid = PackGridRegex.Match(source);
        if (grid.Success
            && int.TryParse(grid.Groups[1].Value, out int blisters)
            && int.TryParse(grid.Groups[2].Value, out int perBlister)
            && blisters > 0
            && perBlister > 0)
        {
            return (blisters, perBlister, blisters * perBlister);
        }

        Match tabletMatch = PackTabletCountRegex.Match(source);
        if (tabletMatch.Success && int.TryParse(tabletMatch.Groups[1].Value, out int totalTablets) && totalTablets > 0)
        {
            return (0, 0, totalTablets);
        }

        return (0, 0, 0);
    }

    private static string? NormalizePackagingUnit(string rawUnit)
    {
        string norm = NormalizeText(rawUnit);
        if (string.IsNullOrEmpty(norm)) return null;

        if (norm is "v" or "vien" || norm.StartsWith("vien ", StringComparison.Ordinal))
            return "vien";
        if (norm is "vi" || norm.StartsWith("vi ", StringComparison.Ordinal))
            return "vi";
        if (norm is "h" or "hop" or "box" || norm.StartsWith("hop ", StringComparison.Ordinal))
            return "hop";
        if (norm is "goi")
            return "goi";
        if (norm is "chai" or "lo")
            return "chai_lo";
        if (norm is "tuyp" or "tube")
            return "tuyp";
        if (norm is "ong")
            return "ong";

        return norm;
    }

    private static double LevenshteinSimilarity(string a, string b)
    {
        int maxLen = Math.Max(a.Length, b.Length);
        if (maxLen == 0)
        {
            return 1.0;
        }

        int[,] d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(
                    Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        }

        return 1.0 - (double)d[a.Length, b.Length] / maxLen;
    }
}
