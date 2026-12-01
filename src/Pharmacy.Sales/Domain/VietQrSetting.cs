using System.Text.RegularExpressions;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Cấu hình tài khoản ngân hàng nhận tiền VietQR mặc định cho quầy POS.
/// </summary>
public sealed partial class VietQrSetting : BaseEntity
{
    public const int MaxBankShortNameLength = 50;
    public const int MaxAccountNameLength = 120;
    public const int MaxTransferPrefixLength = 20;

    public string BankBin { get; private set; }
    public string BankShortName { get; private set; }
    public string AccountNumber { get; private set; }
    public string AccountName { get; private set; }
    public string? TransferPrefix { get; private set; }
    public int? UpdatedByUserId { get; private set; }

    public VietQrSetting(
        string bankBin,
        string bankShortName,
        string accountNumber,
        string accountName,
        string? transferPrefix = null,
        int? updatedByUserId = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        BankBin = ValidateBankBin(bankBin);
        BankShortName = ValidateRequiredText(bankShortName, "Tên ngân hàng", MaxBankShortNameLength);
        AccountNumber = ValidateAccountNumber(accountNumber);
        AccountName = ValidateRequiredText(accountName, "Tên chủ tài khoản", MaxAccountNameLength);
        TransferPrefix = NormalizeOptionalPrefix(transferPrefix);
        UpdatedByUserId = ValidateUpdatedByUserId(updatedByUserId);
    }

    public void Update(
        string bankBin,
        string bankShortName,
        string accountNumber,
        string accountName,
        string? transferPrefix,
        int? updatedByUserId,
        DateTime? now = null)
    {
        BankBin = ValidateBankBin(bankBin);
        BankShortName = ValidateRequiredText(bankShortName, "Tên ngân hàng", MaxBankShortNameLength);
        AccountNumber = ValidateAccountNumber(accountNumber);
        AccountName = ValidateRequiredText(accountName, "Tên chủ tài khoản", MaxAccountNameLength);
        TransferPrefix = NormalizeOptionalPrefix(transferPrefix);
        UpdatedByUserId = ValidateUpdatedByUserId(updatedByUserId);
        MarkUpdated(now);
    }

    private static string ValidateBankBin(string? bankBin)
    {
        string trimmed = bankBin?.Trim() ?? string.Empty;
        if (!BankBinRegex().IsMatch(trimmed))
        {
            throw new ValidationDomainException("Mã BIN ngân hàng (Napas) phải gồm đúng 6 chữ số.");
        }

        return trimmed;
    }

    private static string ValidateAccountNumber(string? accountNumber)
    {
        string trimmed = accountNumber?.Trim() ?? string.Empty;
        if (!AccountNumberRegex().IsMatch(trimmed))
        {
            throw new ValidationDomainException("Số tài khoản ngân hàng phải từ 4 đến 30 ký tự chữ hoặc số, không chứa khoảng trắng.");
        }

        return trimmed;
    }

    private static string ValidateRequiredText(string? value, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationDomainException($"{fieldName} không được để trống.");
        }

        string trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ValidationDomainException($"{fieldName} không được vượt quá {maxLength} ký tự.");
        }

        return trimmed;
    }

    private static string? NormalizeOptionalPrefix(string? transferPrefix)
    {
        if (string.IsNullOrWhiteSpace(transferPrefix))
        {
            return null;
        }

        string trimmed = transferPrefix.Trim();
        if (trimmed.Length > MaxTransferPrefixLength)
        {
            throw new ValidationDomainException($"Tiền tố nội dung chuyển khoản không được vượt quá {MaxTransferPrefixLength} ký tự.");
        }

        return trimmed;
    }

    private static int? ValidateUpdatedByUserId(int? updatedByUserId)
    {
        if (updatedByUserId.HasValue && updatedByUserId.Value <= 0)
        {
            throw new ValidationDomainException("Mã người cập nhật cấu hình VietQR phải lớn hơn 0.");
        }

        return updatedByUserId;
    }

    [GeneratedRegex(@"^\d{6}$")]
    private static partial Regex BankBinRegex();

    [GeneratedRegex(@"^[A-Za-z0-9]{4,30}$")]
    private static partial Regex AccountNumberRegex();
}
