using System.Security.Cryptography;
using System.Text;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Config;

// Mã hóa / giải mã AES-256 (PBKDF2 SHA-256) cho tệp .bak.zip.enc và cấu hình .json.enc
internal static class BackupEncryptionHelper
{
    public const string TextEncryptedHeader = "PHARMCARE_ENC_V1:";
    private static readonly byte[] BinaryEncryptedHeader = Encoding.ASCII.GetBytes("PHARMCARE_BIN_ENC_V1:");

    public static string ResolveDecryptionPassword(string? backupDecryptionPassword, SystemBusinessConfig config)
    {
        string password = !string.IsNullOrWhiteSpace(backupDecryptionPassword)
            ? backupDecryptionPassword.Trim()
            : config.BackupEncryptionPassword;

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ValidationDomainException("Tệp sao lưu đã được mã hóa. Vui lòng nhập mật khẩu giải mã tệp backup.");
        }

        return password;
    }

    public static bool IsBinaryEncryptedFile(string filePath)
    {
        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (fs.Length < BinaryEncryptedHeader.Length)
        {
            return false;
        }

        byte[] header = new byte[BinaryEncryptedHeader.Length];
        int read = fs.Read(header, 0, header.Length);
        return read == BinaryEncryptedHeader.Length && header.AsSpan().SequenceEqual(BinaryEncryptedHeader);
    }

    public static async Task EncryptFileAsync(
        string inputFilePath,
        string outputFilePath,
        string password,
        CancellationToken cancellationToken = default)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);

        using var aes = Aes.Create();
        aes.Key = key;
        aes.GenerateIV();

        await using var outStream = new FileStream(outputFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
        await outStream.WriteAsync(BinaryEncryptedHeader, cancellationToken);
        await outStream.WriteAsync(salt, cancellationToken);
        await outStream.WriteAsync(aes.IV, cancellationToken);

        await using var crypto = new CryptoStream(outStream, aes.CreateEncryptor(), CryptoStreamMode.Write);
        await using var inStream = new FileStream(inputFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        await inStream.CopyToAsync(crypto, cancellationToken);
        await crypto.FlushFinalBlockAsync(cancellationToken);
    }

    public static async Task DecryptFileAsync(
        string inputFilePath,
        string outputFilePath,
        string password,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var inStream = new FileStream(inputFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            byte[] headerBuf = new byte[BinaryEncryptedHeader.Length];
            await inStream.ReadExactlyAsync(headerBuf, cancellationToken);
            if (!headerBuf.AsSpan().SequenceEqual(BinaryEncryptedHeader))
            {
                throw new ValidationDomainException("Định dạng tệp sao lưu mã hóa không hợp lệ.");
            }

            byte[] salt = new byte[16];
            byte[] iv = new byte[16];
            await inStream.ReadExactlyAsync(salt, cancellationToken);
            await inStream.ReadExactlyAsync(iv, cancellationToken);

            byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);

            using var aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;

            await using var crypto = new CryptoStream(inStream, aes.CreateDecryptor(), CryptoStreamMode.Read);
            await using var outStream = new FileStream(outputFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
            await crypto.CopyToAsync(outStream, cancellationToken);
        }
        catch (ValidationDomainException)
        {
            throw;
        }
        catch (Exception)
        {
            BackupRetentionPolicyHelper.TryDeleteFile(outputFilePath);
            throw new ValidationDomainException("Mật khẩu giải mã file sao lưu không chính xác hoặc tệp đã bị hỏng.");
        }
    }

    public static string EncryptString(string plainText, string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);

        using var aes = Aes.Create();
        aes.Key = key;
        aes.GenerateIV();

        using MemoryStream ms = new();
        ms.Write(salt, 0, salt.Length);
        ms.Write(aes.IV, 0, aes.IV.Length);
        using (var crypto = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
        using (var writer = new StreamWriter(crypto, Encoding.UTF8))
        {
            writer.Write(plainText);
        }

        return TextEncryptedHeader + Convert.ToBase64String(ms.ToArray());
    }

    public static string DecryptString(string cipherPayload, string password)
    {
        try
        {
            string base64 = cipherPayload[TextEncryptedHeader.Length..];
            byte[] allBytes = Convert.FromBase64String(base64);
            byte[] salt = allBytes[..16];
            byte[] iv = allBytes[16..32];
            byte[] cipherBytes = allBytes[32..];

            byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);

            using var aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;

            using var ms = new MemoryStream(cipherBytes);
            using var crypto = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read);
            using var reader = new StreamReader(crypto, Encoding.UTF8);
            return reader.ReadToEnd();
        }
        catch (Exception)
        {
            throw new ValidationDomainException("Mật khẩu giải mã file sao lưu không chính xác hoặc tệp đã bị hỏng.");
        }
    }
}
