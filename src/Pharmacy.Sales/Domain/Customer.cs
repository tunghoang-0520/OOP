using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Thực thể Khách hàng kế thừa PersonBase (cây kế thừa LSP #2).
/// Cài đặt BR10 (tích/trừ điểm &amp; tự động thăng/hạ hạng).
/// </summary>
public sealed class Customer : PersonBase
{
    public const decimal AmountPerPoint = 10_000m;
    public const int SilverMinPoints = 100;
    public const int GoldMinPoints = 500;
    public const int VipMinPoints = 1000;

    public string CustomerCode => Code;
    public DateTime? DateOfBirth { get; private set; }
    public byte? Gender { get; private set; }
    public string? CitizenId { get; private set; }
    public string? HealthInsuranceNumber { get; private set; }
    public string? AllergyNotes { get; private set; }
    public decimal CurrentDebt { get; private set; }
    public int LoyaltyPoints { get; private set; }
    public CustomerTier MemberTier { get; private set; }

    public Customer(
        string customerCode,
        string fullName,
        string? phoneNumber = null,
        int loyaltyPoints = 0,
        CustomerTier? memberTier = null,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null,
        DateTime? dateOfBirth = null,
        byte? gender = null,
        string? address = null,
        string? citizenId = null,
        string? healthInsuranceNumber = null,
        string? allergyNotes = null,
        decimal currentDebt = 0m)
        : base(customerCode, fullName, phoneNumber, email: null, address: address, isActive, id, createdAt, updatedAt)
    {
        if (loyaltyPoints < 0)
        {
            throw new ValidationDomainException("Điểm tích lũy của khách hàng không được âm.");
        }

        DateOfBirth = dateOfBirth?.Date;
        Gender = ValidateGender(gender);
        CitizenId = NormalizeOptionalText(citizenId);
        HealthInsuranceNumber = NormalizeOptionalText(healthInsuranceNumber);
        AllergyNotes = NormalizeOptionalText(allergyNotes);
        CurrentDebt = ValidateCurrentDebt(currentDebt);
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
    /// Cập nhật toàn bộ hồ sơ hành chính và lâm sàng (dị ứng, BHYT, công nợ) của khách hàng.
    /// </summary>
    public void UpdateProfile(
        string fullName,
        string? phoneNumber,
        string? address,
        DateTime? dateOfBirth,
        byte? gender,
        string? citizenId,
        string? healthInsuranceNumber,
        string? allergyNotes,
        decimal currentDebt,
        DateTime? now = null)
    {
        UpdateContactInfo(fullName, phoneNumber, Email, address, now);
        DateOfBirth = dateOfBirth?.Date;
        Gender = ValidateGender(gender);
        CitizenId = NormalizeOptionalText(citizenId);
        HealthInsuranceNumber = NormalizeOptionalText(healthInsuranceNumber);
        AllergyNotes = NormalizeOptionalText(allergyNotes);
        CurrentDebt = ValidateCurrentDebt(currentDebt);
        MarkUpdated(now);
    }

    private static byte? ValidateGender(byte? gender)
    {
        if (gender.HasValue && gender.Value is not (1 or 2 or 3))
        {
            throw new ValidationDomainException("Giới tính không hợp lệ (chấp nhận 1: Nam, 2: Nữ, 3: Khác).");
        }

        return gender;
    }

    private static decimal ValidateCurrentDebt(decimal currentDebt)
    {
        if (currentDebt < 0m)
        {
            throw new ValidationDomainException("Công nợ khách hàng không được âm.");
        }

        return currentDebt;
    }

    private static string? NormalizeOptionalText(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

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
    public static int CalculatePointsFromAmount(decimal paidAmount, decimal? amountPerPoint = null)
    {
        if (paidAmount < 0m)
        {
            throw new ValidationDomainException("Số tiền thanh toán để tích điểm không được âm.");
        }

        decimal effectiveAmountPerPoint = amountPerPoint is > 0m ? amountPerPoint.Value : AmountPerPoint;
        return (int)decimal.Floor(paidAmount / effectiveAmountPerPoint);
    }

    /// <summary>
    /// Tích điểm từ số tiền thanh toán và tự động thăng hạng thành viên (BR10).
    /// Trả về số điểm thực tế vừa được cộng.
    /// </summary>
    public int EarnPoints(decimal paidAmount, DateTime? now = null, decimal? amountPerPoint = null)
    {
        int earnedPoints = CalculatePointsFromAmount(paidAmount, amountPerPoint);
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
    /// Hoàn lại điểm đã quy đổi khi hủy hóa đơn và tự động tính lại hạng thành viên (BR09/BR10).
    /// Trả về số điểm thực tế đã được hoàn.
    /// </summary>
    public int RestorePoints(int points, DateTime? now = null)
    {
        if (points < 0)
        {
            throw new ValidationDomainException("Số điểm hoàn lại không được âm.");
        }

        if (points == 0)
        {
            return 0;
        }

        LoyaltyPoints = checked(LoyaltyPoints + points);
        MemberTier = CalculateTier(LoyaltyPoints);
        MarkUpdated(now);
        return points;
    }

    public override string GetDisplayProfile()
    {
        string status = IsActive ? "Hoạt động" : "Ngừng theo dõi";
        return $"[Khách hàng] {CustomerCode} - {FullName} | Hạng: {MemberTier} ({LoyaltyPoints} điểm) | {status}";
    }

    public override string GetContactSummary()
    {
        return $"{base.GetContactSummary()} | Hạng: {MemberTier} ({LoyaltyPoints} điểm)";
    }
}
