using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

public enum ClinicalWarningSeverity
{
    Info = 1,
    Warning = 2,
    Critical = 3
}

public sealed record ClinicalSafetyWarning(
    ClinicalWarningSeverity Severity,
    string Category,
    string Title,
    string Detail,
    string Recommendation);

public sealed record ClinicalSafetyReport(
    IReadOnlyList<ClinicalSafetyWarning> Warnings)
{
    public bool HasCritical => Warnings.Any(w => w.Severity == ClinicalWarningSeverity.Critical);
    public bool HasWarnings => Warnings.Count > 0;
}

/// <summary>
/// Dịch vụ Trợ lý An toàn Lâm sàng (BR07+ &amp; BR11 — Tính năng đột phá khác biệt so với POS phổ thông):
/// Tự động kiểm tra: (1) Dị ứng trực tiếp &amp; dị ứng chéo nhóm dược lý; (2) Trùng lặp hoạt chất gây quá liều;
/// (3) Tương tác Thuốc – Thuốc giữa các thuốc trong cùng giỏ hàng/đơn thuốc.
/// </summary>
public sealed class ClinicalSafetyAdvisor
{
    private static readonly char[] IngredientSeparators = [',', ';', '|', '+', '/'];

    private sealed record InteractionRule(
        string IngredientA,
        string IngredientB,
        ClinicalWarningSeverity Severity,
        string Title,
        string Detail,
        string Recommendation);

    private static readonly InteractionRule[] InteractionRules =
    [
        new(
            "Amoxicillin",
            "Penicillin",
            ClinicalWarningSeverity.Critical,
            "Trùng nhóm kháng sinh Beta-lactam",
            "Phối hợp Amoxicillin và Penicillin V cùng lúc làm trùng phổ tác dụng và tăng nguy cơ phản vệ / rối loạn tiêu hóa.",
            "Rà soát lại đơn bác sĩ; không tự ý bán đồng thời hai kháng sinh cùng nhóm Beta-lactam."),
        new(
            "Diosmectite",
            "Amoxicillin",
            ClinicalWarningSeverity.Warning,
            "Giảm hấp thu kháng sinh do Diosmectite (Smecta)",
            "Diosmectite có đặc tính hấp phụ bề mặt mạnh, làm giảm sinh khả dụng của Amoxicillin khi uống cùng thời điểm.",
            "Hướng dẫn khách uống Smecta cách Amoxicillin tối thiểu 2 giờ."),
        new(
            "Diosmectite",
            "Penicillin",
            ClinicalWarningSeverity.Warning,
            "Giảm hấp thu Penicillin do Diosmectite (Smecta)",
            "Diosmectite hấp phụ hoạt chất đường uống khác làm giảm nồng độ kháng sinh trong máu.",
            "Hướng dẫn khách uống cách nhau tối thiểu 2 giờ."),
        new(
            "Diosmectite",
            "Amlodipine",
            ClinicalWarningSeverity.Warning,
            "Giảm hấp thu thuốc tim mạch do Diosmectite (Smecta)",
            "Dùng đồng thời Diosmectite và Amlodipine có thể làm giảm hiệu quả kiểm soát huyết áp.",
            "Uống Amlodipine trước hoặc sau Smecta tối thiểu 2 giờ."),
        new(
            "Diosmectite",
            "Losartan",
            ClinicalWarningSeverity.Warning,
            "Giảm hấp thu Losartan do Diosmectite (Smecta)",
            "Diosmectite làm cản trở hấp thu Losartan tại đường tiêu hóa.",
            "Uống Losartan cách Smecta tối thiểu 2 giờ."),
        new(
            "Aspirin",
            "Losartan",
            ClinicalWarningSeverity.Warning,
            "Tương tác Aspirin — Thuốc hạ huyết áp Losartan",
            "NSAID/Aspirin dùng cùng thuốc chẹn thụ thể Angiotensin II có thể làm giảm tác dụng hạ áp và tăng nguy cơ giảm chức năng thận ở người lớn tuổi.",
            "Khuyến cáo bệnh nhân theo dõi huyết áp định kỳ và uống đủ nước theo hướng dẫn bác sĩ."),
        new(
            "Aspirin",
            "Amlodipine",
            ClinicalWarningSeverity.Warning,
            "Lưu ý phối hợp Aspirin — Amlodipine",
            "Dùng Aspirin liều giảm đau cùng thuốc hạ áp cần theo dõi huyết áp và triệu chứng kích ứng dạ dày.",
            "Xác nhận liều tim mạch 81mg theo đơn bác sĩ và uống sau ăn."),
        new(
            "Amoxicillin",
            "Gentamicin",
            ClinicalWarningSeverity.Warning,
            "Lưu ý phối hợp Beta-lactam — Aminoglycoside",
            "Phối hợp kháng sinh nhóm Beta-lactam và Gentamicin cần giám sát chặt phác đồ và chức năng thận.",
            "Chỉ cấp phát khi có chỉ định rõ ràng của bác sĩ chuyên khoa."),
        new(
            "Aspirin",
            "Omeprazole",
            ClinicalWarningSeverity.Info,
            "Phối hợp bảo vệ dạ dày (Aspirin + Omeprazole)",
            "Omeprazole giúp giảm nguy cơ loét dạ dày do Aspirin khi dùng kéo dài.",
            "Hướng dẫn uống Omeprazole trước bữa sáng 30 phút và Aspirin sau ăn.")
    ];

    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly IKhachHangRepository _customerRepo;
    private readonly ICurrentUserContext _userContext;

    public ClinicalSafetyAdvisor(
        IInventoryQueryService inventoryQueryService,
        IKhachHangRepository customerRepo,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        ArgumentNullException.ThrowIfNull(customerRepo);
        ArgumentNullException.ThrowIfNull(userContext);

        _inventoryQueryService = inventoryQueryService;
        _customerRepo = customerRepo;
        _userContext = userContext;
    }

    /// <summary>
    /// Đánh giá toàn diện an toàn lâm sàng cho danh sách mã thuốc trong giỏ hàng và khách hàng hiện chọn.
    /// </summary>
    public ClinicalSafetyReport EvaluateCart(IReadOnlyList<int> drugIds, int? customerId = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        ArgumentNullException.ThrowIfNull(drugIds);

        var distinctIds = drugIds.Where(id => id > 0).Distinct().ToList();
        if (distinctIds.Count == 0)
        {
            return new ClinicalSafetyReport(Array.Empty<ClinicalSafetyWarning>());
        }

        KhachHang? customer = customerId.HasValue
            ? _customerRepo.GetById(customerId.Value)
            : null;

        var drugs = new List<ThuocSummaryDto>();
        foreach (int id in distinctIds)
        {
            ThuocSummaryDto? dto = _inventoryQueryService.GetDrugInfo(id);
            if (dto is not null)
            {
                drugs.Add(dto);
            }
        }

        return EvaluateDrugs(drugs, customer);
    }

    /// <summary>
    /// Hàm lõi thuần miền (không phụ thuộc DB) đánh giá dị ứng chéo, trùng hoạt chất và tương tác thuốc–thuốc.
    /// </summary>
    public static ClinicalSafetyReport EvaluateDrugs(
        IReadOnlyList<ThuocSummaryDto> drugs,
        KhachHang? customer = null)
    {
        ArgumentNullException.ThrowIfNull(drugs);

        var warnings = new List<ClinicalSafetyWarning>();
        if (drugs.Count == 0)
        {
            return new ClinicalSafetyReport(warnings.AsReadOnly());
        }

        // 1. BR07+: Kiểm tra dị ứng trực tiếp & dị ứng chéo nhóm dược lý cho khách hàng
        if (customer is not null && !string.IsNullOrWhiteSpace(customer.AllergyHistory))
        {
            foreach (ThuocSummaryDto drug in drugs)
            {
                if (customer.HasAllergyConflict(drug.ActiveIngredient))
                {
                    warnings.Add(new ClinicalSafetyWarning(
                        Severity: ClinicalWarningSeverity.Critical,
                        Category: "Dị ứng / Dị ứng chéo (BR07+)",
                        Title: $"CẤM BÁN: {drug.DrugName} xung đột dị ứng của {customer.FullName}",
                        Detail: $"Khách hàng có tiền sử dị ứng '{customer.AllergyHistory}', xung đột trực tiếp hoặc dị ứng chéo với hoạt chất '{drug.ActiveIngredient}'.",
                        Recommendation: "Loại bỏ ngay thuốc này khỏi giỏ hàng và tư vấn hoạt chất thay thế an toàn."));
                }
            }
        }

        // 2. BR11a: Phát hiện trùng lặp hoạt chất giữa >= 2 thuốc khác nhau (nguy cơ quá liều)
        var drugsByIngredient = new Dictionary<string, List<ThuocSummaryDto>>(StringComparer.OrdinalIgnoreCase);
        foreach (ThuocSummaryDto drug in drugs)
        {
            foreach (string token in ExtractNormalizedIngredients(drug.ActiveIngredient))
            {
                if (!drugsByIngredient.TryGetValue(token, out List<ThuocSummaryDto>? list))
                {
                    list = [];
                    drugsByIngredient[token] = list;
                }

                if (list.All(d => d.DrugId != drug.DrugId))
                {
                    list.Add(drug);
                }
            }
        }

        foreach (KeyValuePair<string, List<ThuocSummaryDto>> pair in drugsByIngredient)
        {
            if (pair.Value.Count < 2)
            {
                continue;
            }

            string drugNames = string.Join(" + ", pair.Value.Select(d => d.DrugName));
            bool isHighRisk = pair.Key.Contains("Paracetamol", StringComparison.OrdinalIgnoreCase)
                || pair.Key.Contains("Amoxicillin", StringComparison.OrdinalIgnoreCase)
                || pair.Key.Contains("Aspirin", StringComparison.OrdinalIgnoreCase);

            warnings.Add(new ClinicalSafetyWarning(
                Severity: isHighRisk ? ClinicalWarningSeverity.Critical : ClinicalWarningSeverity.Warning,
                Category: "Trùng hoạt chất (BR11)",
                Title: $"Trùng hoạt chất '{pair.Key}' trên {pair.Value.Count} thuốc",
                Detail: $"Các thuốc [{drugNames}] đều chứa hoạt chất '{pair.Key}', dễ gây quá liều tích lũy (đặc biệt độc gan với Paracetamol).",
                Recommendation: "Hỏi kỹ bệnh nhân và chỉ chọn 01 chế phẩm phù hợp hoặc hướng dẫn không dùng đồng thời."));
        }

        // 3. BR11b: Quét ma trận tương tác Thuốc – Thuốc giữa từng cặp thuốc trong giỏ
        var triggeredRules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < drugs.Count; i++)
        {
            for (int j = i + 1; j < drugs.Count; j++)
            {
                ThuocSummaryDto first = drugs[i];
                ThuocSummaryDto second = drugs[j];

                foreach (InteractionRule rule in InteractionRules)
                {
                    bool directMatch = ContainsIngredient(first.ActiveIngredient, rule.IngredientA)
                        && ContainsIngredient(second.ActiveIngredient, rule.IngredientB);
                    bool reverseMatch = ContainsIngredient(first.ActiveIngredient, rule.IngredientB)
                        && ContainsIngredient(second.ActiveIngredient, rule.IngredientA);

                    if (!directMatch && !reverseMatch)
                    {
                        continue;
                    }

                    string dedupeKey = $"{rule.Title}|{Math.Min(first.DrugId, second.DrugId)}-{Math.Max(first.DrugId, second.DrugId)}";
                    if (!triggeredRules.Add(dedupeKey))
                    {
                        continue;
                    }

                    warnings.Add(new ClinicalSafetyWarning(
                        Severity: rule.Severity,
                        Category: "Tương tác thuốc (BR11)",
                        Title: $"{rule.Title} ({first.DrugCode} ↔ {second.DrugCode})",
                        Detail: $"{first.DrugName} + {second.DrugName}: {rule.Detail}",
                        Recommendation: rule.Recommendation));
                }
            }
        }

        List<ClinicalSafetyWarning> ordered = warnings
            .OrderByDescending(w => w.Severity)
            .ThenBy(w => w.Category, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new ClinicalSafetyReport(ordered.AsReadOnly());
    }

    private static IEnumerable<string> ExtractNormalizedIngredients(string? activeIngredient)
    {
        if (string.IsNullOrWhiteSpace(activeIngredient))
        {
            yield break;
        }

        foreach (string raw in activeIngredient.Split(IngredientSeparators, StringSplitOptions.RemoveEmptyEntries))
        {
            string trimmed = raw.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            // Chuẩn hóa bỏ hàm lượng dạng "500mg", "1g" ở cuối nếu có để phát hiện trùng hoạt chất chính xác
            string[] words = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= 2 && words[^1].Any(char.IsDigit))
            {
                yield return string.Join(' ', words[..^1]);
            }
            else
            {
                yield return trimmed;
            }
        }
    }

    private static bool ContainsIngredient(string? activeIngredient, string keyword)
    {
        return !string.IsNullOrWhiteSpace(activeIngredient)
            && activeIngredient.Contains(keyword, StringComparison.OrdinalIgnoreCase);
    }
}
