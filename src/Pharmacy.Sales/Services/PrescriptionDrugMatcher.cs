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

            results.Add(new MatchedPrescriptionItemDto(
                ExtractedName: item.DrugName,
                ExtractedDosage: item.Dosage,
                Quantity: safeQty,
                UsageInstructions: item.UsageInstructions,
                MatchedDrugId: match?.DrugId,
                MatchedDrugCode: match?.DrugCode,
                MatchedDrugName: match?.DrugName,
                MatchedActiveIngredient: match?.ActiveIngredient,
                MatchedUnit: match?.Unit,
                MatchedListPrice: match?.ListPrice,
                AvailableStock: match?.TotalAvailableStock,
                MatchConfidence: confidence,
                MatchReason: reason));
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
            string[] drugTokens = Tokenize(NormalizeText(DosageNoiseRegex.Replace(drug.DrugName, string.Empty)));
            string[] ingredientTokens = Tokenize(ingredientNorm);

            int score = 0;
            string reason = string.Empty;

            if (!string.IsNullOrEmpty(normBase) && drugNorm.Contains(normBase, StringComparison.Ordinal))
            {
                score += 80;
                reason = $"Tên thuốc '{drug.DrugName}' chứa cụm '{rawName}'.";
            }
            else if (!string.IsNullOrEmpty(normExtracted) && normExtracted.Contains(NormalizeText(DosageNoiseRegex.Replace(drug.DrugName, string.Empty)), StringComparison.Ordinal))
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
            .Where(t => t.Length >= 3)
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
            list.Add(Regex.Replace(match.Value.ToLowerInvariant().Replace(',', '.'), @"\s+", string.Empty));
        }

        return list;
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
