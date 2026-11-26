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

    public string MaKhachHang => MaDoiTuong;
    public DateTime? NgaySinh { get; private set; }
    public string? TienSuDiUng { get; private set; }
    public int DiemTichLuy { get; private set; }
    public CustomerTier HangThanhVien { get; private set; }

    public KhachHang(
        string maKhachHang,
        string hoTen,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null,
        DateTime? ngaySinh = null,
        string? tienSuDiUng = null,
        int diemTichLuy = 0,
        CustomerTier? hangThanhVien = null,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(maKhachHang, hoTen, soDienThoai, email, diaChi, isActive, id, createdAt, updatedAt)
    {
        if (diemTichLuy < 0)
        {
            throw new ValidationDomainException("Điểm tích lũy của khách hàng không được âm.");
        }

        DateTime referenceDate = (createdAt ?? DateTime.Now).Date;
        NgaySinh = ValidateBirthDate(ngaySinh, referenceDate);
        TienSuDiUng = NormalizeAllergyHistory(tienSuDiUng);
        DiemTichLuy = diemTichLuy;

        CustomerTier expectedTier = CalculateTier(diemTichLuy);
        if (hangThanhVien.HasValue)
        {
            if (!Enum.IsDefined(typeof(CustomerTier), hangThanhVien.Value))
            {
                throw new ValidationDomainException($"Hạng thành viên '{hangThanhVien.Value}' không hợp lệ.");
            }

            if (hangThanhVien.Value != expectedTier)
            {
                throw new ValidationDomainException(
                    $"Hạng thành viên ({hangThanhVien.Value}) không khớp điểm tích lũy ({diemTichLuy} điểm -> {expectedTier}) (BR10).");
            }
        }

        HangThanhVien = expectedTier;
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

        DiemTichLuy = checked(DiemTichLuy + earnedPoints);
        HangThanhVien = CalculateTier(DiemTichLuy);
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

        if (points == 0 || DiemTichLuy == 0)
        {
            return 0;
        }

        int actualDeducted = Math.Min(DiemTichLuy, points);
        DiemTichLuy -= actualDeducted;
        HangThanhVien = CalculateTier(DiemTichLuy);
        MarkUpdated(now);
        return actualDeducted;
    }

    /// <summary>
    /// Tách danh sách hoạt chất dị ứng đã chuẩn hóa của khách hàng (BR07).
    /// </summary>
    public IReadOnlyList<string> GetAllergens()
    {
        if (string.IsNullOrWhiteSpace(TienSuDiUng))
        {
            return Array.Empty<string>();
        }

        var allergens = TienSuDiUng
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
        if (string.IsNullOrWhiteSpace(TienSuDiUng) || string.IsNullOrWhiteSpace(activeIngredient))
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
                $"Khách hàng {HoTen} ({MaKhachHang}) có tiền sử dị ứng '{TienSuDiUng}', xung đột với hoạt chất '{activeIngredient.Trim()}' (BR07).");
        }
    }

    public void UpdateMedicalProfile(DateTime? ngaySinh, string? tienSuDiUng, DateTime? now = null)
    {
        DateTime referenceDate = (now ?? DateTime.Now).Date;
        NgaySinh = ValidateBirthDate(ngaySinh, referenceDate);
        TienSuDiUng = NormalizeAllergyHistory(tienSuDiUng);
        MarkUpdated(now);
    }

    public override string GetDisplayProfile()
    {
        string status = IsActive ? "Hoạt động" : "Ngừng theo dõi";
        return $"[Khách hàng] {MaKhachHang} - {HoTen} | Hạng: {HangThanhVien} ({DiemTichLuy} điểm) | {status}";
    }

    public override string GetContactSummary()
    {
        string allergy = string.IsNullOrWhiteSpace(TienSuDiUng) ? "Không" : TienSuDiUng;
        return $"{base.GetContactSummary()} | Hạng: {HangThanhVien} ({DiemTichLuy} điểm) | Dị ứng: {allergy}";
    }

    private static DateTime? ValidateBirthDate(DateTime? ngaySinh, DateTime referenceDate)
    {
        if (!ngaySinh.HasValue)
        {
            return null;
        }

        DateTime birthDate = ngaySinh.Value.Date;
        if (birthDate.Year < 1900 || birthDate > referenceDate)
        {
            throw new ValidationDomainException($"Ngày sinh ({birthDate:dd/MM/yyyy}) không hợp lệ.");
        }

        return birthDate;
    }

    private static string? NormalizeAllergyHistory(string? tienSuDiUng)
    {
        if (string.IsNullOrWhiteSpace(tienSuDiUng))
        {
            return null;
        }

        string trimmed = tienSuDiUng.Trim();
        if (trimmed.Length > 400)
        {
            throw new ValidationDomainException("Tiền sử dị ứng không được vượt quá 400 ký tự.");
        }

        return trimmed;
    }
}
