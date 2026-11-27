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

    public string Code { get; protected set; }
    public string FullName { get; protected set; }
    public string? PhoneNumber { get; protected set; }
    public string? Email { get; protected set; }
    public string? Address { get; protected set; }
    public bool IsActive { get; protected set; }

    protected PersonBase(
        string code,
        string fullName,
        string? phoneNumber = null,
        string? email = null,
        string? address = null,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ValidationDomainException("Mã đối tượng không được để trống.");
        }

        Code = code.Trim();
        FullName = ValidateName(fullName);
        PhoneNumber = ValidatePhone(phoneNumber);
        Email = ValidateEmail(email);
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        IsActive = isActive;
    }

    public void UpdateContactInfo(string fullName, string? phoneNumber, string? email, string? address, DateTime? now = null)
    {
        FullName = ValidateName(fullName);
        PhoneNumber = ValidatePhone(phoneNumber);
        Email = ValidateEmail(email);
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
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
        var parts = new List<string> { $"{FullName} ({Code})" };

        if (!string.IsNullOrWhiteSpace(PhoneNumber))
        {
            parts.Add($"SĐT: {PhoneNumber}");
        }

        if (!string.IsNullOrWhiteSpace(Email))
        {
            parts.Add($"Email: {Email}");
        }

        if (!string.IsNullOrWhiteSpace(Address))
        {
            parts.Add($"Đ/c: {Address}");
        }

        return string.Join(" | ", parts);
    }

    private static string ValidateName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ValidationDomainException("Họ tên / tên đối tác không được để trống.");
        }

        return fullName.Trim();
    }

    private static string? ValidatePhone(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return null;
        }

        var trimmed = phoneNumber.Trim();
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
            var address = new MailAddress(trimmed);
            if (!string.Equals(address.Address, trimmed, StringComparison.OrdinalIgnoreCase) || !trimmed.Contains('.'))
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
