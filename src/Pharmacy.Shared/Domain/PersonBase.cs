using System.Net.Mail;
using System.Text.RegularExpressions;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Shared.Domain;

/// <summary>
/// Lớp cha trừu tượng cho các đối tượng con người/đối tác (NhaCungCap, KhachHang, NguoiDung).
/// Cây kế thừa LSP thứ hai trong Shared Kernel.
/// </summary>
public abstract class PersonBase : BaseEntity
{
    private static readonly Regex PhonePattern = new(@"^[0-9+\-\s]{8,15}$", RegexOptions.Compiled);

    public string MaDoiTuong { get; protected set; }
    public string HoTen { get; protected set; }
    public string? SoDienThoai { get; protected set; }
    public string? Email { get; protected set; }
    public string? DiaChi { get; protected set; }
    public bool IsActive { get; protected set; }

    protected PersonBase(
        string maDoiTuong,
        string hoTen,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (string.IsNullOrWhiteSpace(maDoiTuong))
        {
            throw new ValidationDomainException("Mã đối tượng không được để trống.");
        }

        MaDoiTuong = maDoiTuong.Trim();
        HoTen = ValidateName(hoTen);
        SoDienThoai = ValidatePhone(soDienThoai);
        Email = ValidateEmail(email);
        DiaChi = string.IsNullOrWhiteSpace(diaChi) ? null : diaChi.Trim();
        IsActive = isActive;
    }

    public void UpdateContactInfo(string hoTen, string? soDienThoai, string? email, string? diaChi, DateTime? now = null)
    {
        HoTen = ValidateName(hoTen);
        SoDienThoai = ValidatePhone(soDienThoai);
        Email = ValidateEmail(email);
        DiaChi = string.IsNullOrWhiteSpace(diaChi) ? null : diaChi.Trim();
        MarkUpdated(now);
    }

    public void Deactivate(DateTime? now = null)
    {
        IsActive = false;
        MarkUpdated(now);
    }

    public void Activate(DateTime? now = null)
    {
        IsActive = true;
        MarkUpdated(now);
    }

    public abstract string GetDisplayProfile();

    /// <summary>
    /// Trả về chuỗi tóm tắt thông tin liên hệ thống nhất cho mọi lớp con kế thừa PersonBase (LSP #2).
    /// </summary>
    public virtual string GetContactSummary()
    {
        var parts = new List<string> { $"{HoTen} ({MaDoiTuong})" };

        if (!string.IsNullOrWhiteSpace(SoDienThoai))
        {
            parts.Add($"SĐT: {SoDienThoai}");
        }

        if (!string.IsNullOrWhiteSpace(Email))
        {
            parts.Add($"Email: {Email}");
        }

        if (!string.IsNullOrWhiteSpace(DiaChi))
        {
            parts.Add($"Đ/c: {DiaChi}");
        }

        return string.Join(" | ", parts);
    }

    private static string ValidateName(string hoTen)
    {
        if (string.IsNullOrWhiteSpace(hoTen))
        {
            throw new ValidationDomainException("Họ tên / tên đối tác không được để trống.");
        }

        return hoTen.Trim();
    }

    private static string? ValidatePhone(string? soDienThoai)
    {
        if (string.IsNullOrWhiteSpace(soDienThoai))
        {
            return null;
        }

        var trimmed = soDienThoai.Trim();
        var digitCount = trimmed.Count(char.IsDigit);
        if (!PhonePattern.IsMatch(trimmed) || digitCount is < 8 or > 15)
        {
            throw new ValidationDomainException($"Số điện thoại '{trimmed}' không hợp lệ (cần 8–15 chữ số).");
        }

        return trimmed;
    }

    private static string? ValidateEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var trimmed = email.Trim();
        try
        {
            var addr = new MailAddress(trimmed);
            if (!string.Equals(addr.Address, trimmed, StringComparison.OrdinalIgnoreCase) || !trimmed.Contains('.'))
            {
                throw new ValidationDomainException($"Địa chỉ email '{trimmed}' không hợp lệ.");
            }

            return trimmed;
        }
        catch (FormatException)
        {
            throw new ValidationDomainException($"Địa chỉ email '{trimmed}' không hợp lệ.");
        }
    }
}
