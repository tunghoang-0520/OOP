using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Patterns;

public sealed record VietQrPayloadResult(
    string QrPayload,
    string BankBin,
    string BankShortName,
    string AccountNumber,
    string AccountName,
    decimal Amount,
    string InvoiceCode,
    string TransferContent);

/// <summary>
/// Bộ sinh chuỗi chuẩn EMVCo Merchant-Presented QR / NAPAS 247 (QRIBFTTA) kèm CRC-16/CCITT-FALSE.
/// Hoạt động 100% offline, không phụ thuộc dịch vụ bên thứ ba.
/// </summary>
public sealed partial class VietQrPayloadBuilder
{
    public const string NapasAid = "A000000727";
    public const string ServiceCodeAccount = "QRIBFTTA";
    public const string CurrencyCodeVnd = "704";
    public const string CountryCodeVn = "VN";
    public const int MaxTransferContentLength = 50;

    public static VietQrPayloadResult Build(
        string bankBin,
        string bankShortName,
        string accountNumber,
        string accountName,
        string? transferPrefix,
        string invoiceCode,
        decimal amount)
    {
        string trimmedBankBin = bankBin?.Trim() ?? string.Empty;
        string trimmedBankShortName = bankShortName?.Trim() ?? string.Empty;
        string trimmedAccountNumber = accountNumber?.Trim() ?? string.Empty;
        string trimmedAccountName = accountName?.Trim() ?? string.Empty;

        if (!BankBinRegex().IsMatch(trimmedBankBin))
        {
            throw new ValidationDomainException("Mã BIN ngân hàng (Napas) trong appsettings.json phải gồm đúng 6 chữ số.");
        }

        if (!AccountNumberRegex().IsMatch(trimmedAccountNumber))
        {
            throw new ValidationDomainException("Số tài khoản ngân hàng trong appsettings.json phải từ 4 đến 30 ký tự chữ hoặc số.");
        }

        if (string.IsNullOrWhiteSpace(trimmedBankShortName) || string.IsNullOrWhiteSpace(trimmedAccountName))
        {
            throw new ValidationDomainException("Thiếu tên ngân hàng hoặc tên chủ tài khoản VietQR trong appsettings.json.");
        }

        if (string.IsNullOrWhiteSpace(invoiceCode))
        {
            throw new ValidationDomainException("Mã hóa đơn để sinh mã VietQR không được để trống.");
        }

        if (amount <= 0m)
        {
            throw new ValidationDomainException("Số tiền thanh toán VietQR phải lớn hơn 0.");
        }

        long roundedAmount = (long)Math.Round(amount, 0, MidpointRounding.AwayFromZero);
        if (roundedAmount <= 0)
        {
            throw new ValidationDomainException("Số tiền thanh toán VietQR sau làm tròn phải lớn hơn 0.");
        }

        string trimmedInvoiceCode = invoiceCode.Trim();
        string transferContent = NormalizeTransferContent(transferPrefix, trimmedInvoiceCode);

        string bankInfo =
            FormatTlv("00", trimmedBankBin) +
            FormatTlv("01", trimmedAccountNumber);

        string merchantAccountInfo =
            FormatTlv("00", NapasAid) +
            FormatTlv("01", bankInfo) +
            FormatTlv("02", ServiceCodeAccount);

        var sb = new StringBuilder();
        sb.Append(FormatTlv("00", "01")); // Payload Format Indicator
        sb.Append(FormatTlv("01", "12")); // Point of Initiation Method: 12 = Dynamic QR
        sb.Append(FormatTlv("38", merchantAccountInfo));
        sb.Append(FormatTlv("53", CurrencyCodeVnd));
        sb.Append(FormatTlv("54", roundedAmount.ToString(CultureInfo.InvariantCulture)));
        sb.Append(FormatTlv("58", CountryCodeVn));

        if (!string.IsNullOrEmpty(transferContent))
        {
            string additionalData = FormatTlv("08", transferContent);
            sb.Append(FormatTlv("62", additionalData));
        }

        sb.Append("6304");
        string payloadWithoutCrc = sb.ToString();
        ushort crc = ComputeCrc16CcittFalse(payloadWithoutCrc);
        string fullPayload = payloadWithoutCrc + crc.ToString("X4", CultureInfo.InvariantCulture);

        return new VietQrPayloadResult(
            QrPayload: fullPayload,
            BankBin: trimmedBankBin,
            BankShortName: trimmedBankShortName,
            AccountNumber: trimmedAccountNumber,
            AccountName: trimmedAccountName,
            Amount: roundedAmount,
            InvoiceCode: trimmedInvoiceCode,
            TransferContent: transferContent);
    }

    [GeneratedRegex(@"^\d{6}$")]
    private static partial Regex BankBinRegex();

    [GeneratedRegex(@"^[A-Za-z0-9]{4,30}$")]
    private static partial Regex AccountNumberRegex();

    public static string NormalizeTransferContent(string? prefix, string invoiceCode)
    {
        string raw = string.IsNullOrWhiteSpace(prefix)
            ? invoiceCode.Trim()
            : $"{prefix.Trim()} {invoiceCode.Trim()}";

        string replaced = raw.Replace('đ', 'd').Replace('Đ', 'D');
        string decomposed = replaced.Normalize(NormalizationForm.FormD);

        var ascii = new StringBuilder(decomposed.Length);
        bool previousWasSpace = false;

        foreach (char c in decomposed)
        {
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(c);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if ((c >= 'A' && c <= 'Z') ||
                (c >= 'a' && c <= 'z') ||
                (c >= '0' && c <= '9') ||
                c == '-' ||
                c == '_')
            {
                ascii.Append(c);
                previousWasSpace = false;
            }
            else if (char.IsWhiteSpace(c))
            {
                if (!previousWasSpace && ascii.Length > 0)
                {
                    ascii.Append(' ');
                    previousWasSpace = true;
                }
            }
        }

        string normalized = ascii.ToString().Trim();
        if (normalized.Length > MaxTransferContentLength)
        {
            normalized = normalized[..MaxTransferContentLength].TrimEnd();
        }

        return normalized;
    }

    /// <summary>
    /// Tính CRC-16/CCITT-FALSE (poly 0x1021, init 0xFFFF, không reflect, không XOR cuối).
    /// Vector chuẩn EMVCo: "123456789" -> 0x29B1.
    /// </summary>
    public static ushort ComputeCrc16CcittFalse(string input)
    {
        byte[] bytes = Encoding.ASCII.GetBytes(input);
        ushort crc = 0xFFFF;

        foreach (byte b in bytes)
        {
            crc ^= (ushort)(b << 8);
            for (int i = 0; i < 8; i++)
            {
                crc = (crc & 0x8000) != 0
                    ? (ushort)((crc << 1) ^ 0x1021)
                    : (ushort)(crc << 1);
            }
        }

        return crc;
    }

    private static string FormatTlv(string id, string value)
    {
        return $"{id}{value.Length:D2}{value}";
    }
}
