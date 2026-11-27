using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Thực thể Khách hàng kế thừa PersonBase (cây kế thừa LSP #2).
/// Cài đặt BR07 (kiểm tra xung đột dị ứng hoạt chất) và BR10 (tích/trừ điểm &amp; tự động thăng/hạ hạng).
/// </summary>
public sealed class KhachHang : PersonBase
{
    public const decimal AmountPerPoint = 10_000m;
    public const int SilverMinPoints = 100;
    public const int GoldMinPoints = 500;
    public const int VipMinPoints = 1000;

    private static readonly char[] AllergenSeparators = [',', ';', '|', '\r', '\n'];
    private static readonly char[] IngredientSeparators = [',', ';', '|', '+', '/'];

    /// <summary>
    /// Nhóm hoạt chất có nguy cơ dị ứng chéo dược lý (BR07+):
    /// Ví dụ: khách dị ứng Penicillin tự động được bảo vệ khi mua Amoxicillin/Augmentin (họ Beta-lactam).
    /// </summary>
    private static readonly string[][] CrossReactivityFamilies =
    [
        ["Penicillin", "Amoxicillin", "Ampicillin", "Augmentin"],
        ["Aspirin", "Ibuprofen", "Naproxen", "Diclofenac", "NSAID"]
    ];

    public string CustomerCode => Code;
    public DateTime? DateOfBirth { get; private set; }
    public string? AllergyHistory { get; private set; }
    public int LoyaltyPoints { get; private set; }
    public CustomerTier MemberTier { get; private set; }

    public KhachHang(
        string customerCode,
        string fullName,
        string? phoneNumber = null,
        string? email = null,
        string? address = null,
        DateTime? dateOfBirth = null,
        string? allergyHistory = null,
        int loyaltyPoints = 0,
        CustomerTier? memberTier = null,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(customerCode, fullName, phoneNumber, email, address, isActive, id, createdAt, updatedAt)
    {
        if (loyaltyPoints < 0)
        {
            throw new ValidationDomainException("Điểm tích lũy của khách hàng không được âm.");
        }

        DateTime referenceDate = (createdAt ?? DateTime.Now).Date;
        DateOfBirth = ValidateBirthDate(dateOfBirth, referenceDate);
        AllergyHistory = NormalizeAllergyHistory(allergyHistory);
        LoyaltyPoints = loyaltyPoints;

        CustomerTier expectedTier = CalculateTier(loyaltyPoints);
        if (memberTier.HasValue)
        {
            if (!Enum.IsDefined(typeof(CustomerTier), memberTier.Value))
            {
                throw new ValidationDomainException($"Hạng thành viên '{memberTier.Value}' không hợp lệ.");
            }

            if (memberTier.Value != expectedTier)
            {
                throw new ValidationDomainException(
                    $"Hạng thành viên ({memberTier.Value}) không khớp điểm tích lũy ({loyaltyPoints} điểm -> {expectedTier}) (BR10).");
            }
        }

        MemberTier = expectedTier;
    }

    /// <summary>
    /// Quy đổi điểm tích lũy sang hạng thành viên theo BR10:
    /// Standard (&lt; 100), Silver (100..499), Gold (500..999), VIP (&gt;= 1000).
    /// </summary>
    public static CustomerTier CalculateTier(int points)
    {
        if (points < 0)
        {
            throw new ValidationDomainException("Điểm tích lũy không được âm.");
        }

        if (points >= VipMinPoints)
        {
            return CustomerTier.VIP;
        }

        if (points >= GoldMinPoints)
        {
            return CustomerTier.Gold;
        }

        if (points >= SilverMinPoints)
        {
            return CustomerTier.Silver;
        }

        return CustomerTier.Standard;
    }

    /// <summary>
    /// Quy đổi số tiền thanh toán thành số điểm tích lũy (1 điểm / 10.000 VNĐ — BR10).
    /// </summary>
    public static int CalculatePointsFromAmount(decimal paidAmount)
    {
        if (paidAmount < 0m)
        {
            throw new ValidationDomainException("Số tiền thanh toán để tích điểm không được âm.");
        }

        return (int)decimal.Floor(paidAmount / AmountPerPoint);
    }

    /// <summary>
    /// Tích điểm từ số tiền thanh toán và tự động thăng hạng thành viên (BR10).
    /// Trả về số điểm thực tế vừa được cộng.
    /// </summary>
    public int EarnPoints(decimal paidAmount, DateTime? now = null)
    {
        int earnedPoints = CalculatePointsFromAmount(paidAmount);
        if (earnedPoints == 0)
        {
            return 0;
        }

        LoyaltyPoints = checked(LoyaltyPoints + earnedPoints);
        MemberTier = CalculateTier(LoyaltyPoints);
        MarkUpdated(now);
        return earnedPoints;
    }

    /// <summary>
    /// Trừ điểm khi hủy hóa đơn và tự động tính lại hạng thành viên, bảo đảm điểm không âm (BR10).
    /// Trả về số điểm thực tế đã bị trừ.
    /// </summary>
    public int DeductPoints(int points, DateTime? now = null)
    {
        if (points < 0)
        {
            throw new ValidationDomainException("Số điểm trừ không được âm.");
        }

        if (points == 0 || LoyaltyPoints == 0)
        {
            return 0;
        }

        int actualDeducted = Math.Min(LoyaltyPoints, points);
        LoyaltyPoints -= actualDeducted;
        MemberTier = CalculateTier(LoyaltyPoints);
        MarkUpdated(now);
        return actualDeducted;
    }

    /// <summary>
    /// Tách danh sách hoạt chất dị ứng đã chuẩn hóa của khách hàng (BR07).
    /// </summary>
    public IReadOnlyList<string> GetAllergens()
    {
        if (string.IsNullOrWhiteSpace(AllergyHistory))
        {
            return Array.Empty<string>();
        }

        var allergens = AllergyHistory
            .Split(AllergenSeparators, StringSplitOptions.RemoveEmptyEntries)
            .Select(token => token.Trim())
            .Where(token => token.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return allergens.AsReadOnly();
    }

    /// <summary>
    /// Kiểm tra xung đột dị ứng giữa tiền sử dị ứng khách hàng và hoạt chất thuốc không phân biệt hoa thường (BR07).
    /// </summary>
    public bool HasAllergyConflict(string? activeIngredient)
    {
        if (string.IsNullOrWhiteSpace(AllergyHistory) || string.IsNullOrWhiteSpace(activeIngredient))
        {
            return false;
        }

        string normalizedDrugIngredient = activeIngredient.Trim();
        string[] drugTokens = normalizedDrugIngredient
            .Split(IngredientSeparators, StringSplitOptions.RemoveEmptyEntries)
            .Select(token => token.Trim())
            .Where(token => token.Length > 0)
            .ToArray();

        foreach (string allergen in GetAllergens())
        {
            if (normalizedDrugIngredient.Contains(allergen, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            foreach (string drugToken in drugTokens)
            {
                if (allergen.Contains(drugToken, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (SharesCrossReactivityFamily(allergen, drugToken))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool SharesCrossReactivityFamily(string allergen, string drugIngredientToken)
    {
        foreach (string[] family in CrossReactivityFamilies)
        {
            bool allergenInFamily = family.Any(member =>
                allergen.Contains(member, StringComparison.OrdinalIgnoreCase));
            if (!allergenInFamily)
            {
                continue;
            }

            bool drugInFamily = family.Any(member =>
                drugIngredientToken.Contains(member, StringComparison.OrdinalIgnoreCase));
            if (drugInFamily)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Cưỡng chế quy tắc BR07: ném AllergyConflictException nếu hoạt chất xung đột với tiền sử dị ứng.
    /// </summary>
    public void EnsureNoAllergyConflict(string? activeIngredient)
    {
        if (HasAllergyConflict(activeIngredient))
        {
            throw new AllergyConflictException(
                Id,
                activeIngredient!.Trim(),
                $"Khách hàng {FullName} ({CustomerCode}) có tiền sử dị ứng '{AllergyHistory}', xung đột với hoạt chất '{activeIngredient.Trim()}' (BR07).");
        }
    }

    public void UpdateMedicalProfile(DateTime? dateOfBirth, string? allergyHistory, DateTime? now = null)
    {
        DateTime referenceDate = (now ?? DateTime.Now).Date;
        DateOfBirth = ValidateBirthDate(dateOfBirth, referenceDate);
        AllergyHistory = NormalizeAllergyHistory(allergyHistory);
        MarkUpdated(now);
    }

    public override string GetDisplayProfile()
    {
        string status = IsActive ? "Hoạt động" : "Ngừng theo dõi";
        return $"[Khách hàng] {CustomerCode} - {FullName} | Hạng: {MemberTier} ({LoyaltyPoints} điểm) | {status}";
    }

    public override string GetContactSummary()
    {
        string allergy = string.IsNullOrWhiteSpace(AllergyHistory) ? "Không" : AllergyHistory;
        return $"{base.GetContactSummary()} | Hạng: {MemberTier} ({LoyaltyPoints} điểm) | Dị ứng: {allergy}";
    }

    private static DateTime? ValidateBirthDate(DateTime? dateOfBirth, DateTime referenceDate)
    {
        if (!dateOfBirth.HasValue)
        {
            return null;
        }

        DateTime birthDate = dateOfBirth.Value.Date;
        if (birthDate.Year < 1900 || birthDate > referenceDate)
        {
            throw new ValidationDomainException($"Ngày sinh ({birthDate:dd/MM/yyyy}) không hợp lệ.");
        }

        return birthDate;
    }

    private static string? NormalizeAllergyHistory(string? allergyHistory)
    {
        if (string.IsNullOrWhiteSpace(allergyHistory))
        {
            return null;
        }

        string trimmed = allergyHistory.Trim();
        if (trimmed.Length > 400)
        {
            throw new ValidationDomainException("Tiền sử dị ứng không được vượt quá 400 ký tự.");
        }

        return trimmed;
    }
}
