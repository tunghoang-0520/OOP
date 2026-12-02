using System.Security.Cryptography;
using System.Text;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Upload;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Exceptions;
using DriveFile = Google.Apis.Drive.v3.Data.File;

namespace Pharmacy.Infrastructure.Config;

public sealed record GoogleDriveStatusDto(
    bool IsAppConfigured,
    bool IsConnected,
    string ConnectedEmail,
    string FolderName,
    string FolderId,
    bool AutoUpload);

public sealed record GoogleDriveFileInfo(
    string DriveFileId,
    string FileName,
    long SizeBytes,
    DateTime CreatedAt);

public interface IGoogleDriveBackupStorage
{
    GoogleDriveStatusDto GetStatus();
    string BuildAuthorizationUrl(string? redirectUriOverride, string state);
    Task<GoogleDriveStatusDto> CompleteAuthorizationAsync(string code, string? redirectUriOverride, int actorUserId, CancellationToken cancellationToken = default);
    Task DisconnectAsync(int actorUserId, CancellationToken cancellationToken = default);
    Task<GoogleDriveFileInfo> UploadFileAsync(string localFilePath, string fileName, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GoogleDriveFileInfo>> ListFilesAsync(CancellationToken cancellationToken = default);
    Task DownloadFileAsync(string driveFileId, string destinationPath, CancellationToken cancellationToken = default);
    Task DeleteFileAsync(string driveFileId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Dịch vụ lưu trữ bản sao lưu trên Google Drive thông qua Google Drive API v3 (OAuth 2.0).
/// </summary>
public sealed class GoogleDriveBackupStorage : IGoogleDriveBackupStorage
{
    private const string TokenPrefix = "GDRIVE_TOK_V1:";
    private static readonly string[] Scopes = [DriveService.Scope.DriveFile];

    private readonly PharmacyAppConfig _appConfig;
    private readonly ISystemSettingRepository _settingRepo;
    private readonly ISystemConfigProvider _configProvider;

    public GoogleDriveBackupStorage(
        PharmacyAppConfig appConfig,
        ISystemSettingRepository settingRepo,
        ISystemConfigProvider configProvider)
    {
        _appConfig = appConfig ?? throw new ArgumentNullException(nameof(appConfig));
        _settingRepo = settingRepo ?? throw new ArgumentNullException(nameof(settingRepo));
        _configProvider = configProvider ?? throw new ArgumentNullException(nameof(configProvider));
    }

    public GoogleDriveStatusDto GetStatus()
    {
        GoogleDriveConfig driveConfig = _appConfig.EffectiveGoogleDrive;
        SystemBusinessConfig current = _configProvider.Current;
        bool isConnected = driveConfig.IsConfigured &&
                           !string.IsNullOrWhiteSpace(current.GoogleDriveEncryptedRefreshToken);

        return new GoogleDriveStatusDto(
            IsAppConfigured: driveConfig.IsConfigured,
            IsConnected: isConnected,
            ConnectedEmail: isConnected ? current.GoogleDriveConnectedEmail : string.Empty,
            FolderName: current.GoogleDriveFolderName,
            FolderId: isConnected ? current.GoogleDriveFolderId : string.Empty,
            AutoUpload: current.GoogleDriveAutoUpload);
    }

    public string BuildAuthorizationUrl(string? redirectUriOverride, string state)
    {
        GoogleDriveConfig driveConfig = EnsureAppConfigured();
        string redirectUri = ResolveRedirectUri(driveConfig, redirectUriOverride);

        using var flow = CreateFlow(driveConfig);
        var request = flow.CreateAuthorizationCodeRequest(redirectUri);
        request.State = state;
        return request.Build().AbsoluteUri;
    }

    public async Task<GoogleDriveStatusDto> CompleteAuthorizationAsync(
        string code,
        string? redirectUriOverride,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ValidationDomainException("Mã xác thực OAuth từ Google không hợp lệ.");
        }

        GoogleDriveConfig driveConfig = EnsureAppConfigured();
        string redirectUri = ResolveRedirectUri(driveConfig, redirectUriOverride);

        using var flow = CreateFlow(driveConfig);
        TokenResponse token = await flow.ExchangeCodeForTokenAsync(
            userId: "pharmcare-admin",
            code: code.Trim(),
            redirectUri: redirectUri,
            taskCancellationToken: cancellationToken);

        if (string.IsNullOrWhiteSpace(token.RefreshToken))
        {
            throw new BusinessRuleException(
                "Google không trả về Refresh Token. Vui lòng thử ngắt kết nối ứng dụng trong tài khoản Google và cấp quyền lại.");
        }

        var credential = new UserCredential(flow, "pharmcare-admin", token);
        using var driveService = CreateDriveService(credential);

        var aboutReq = driveService.About.Get();
        aboutReq.Fields = "user(emailAddress)";
        var about = await aboutReq.ExecuteAsync(cancellationToken);
        string email = about.User?.EmailAddress?.Trim() ?? string.Empty;

        SystemBusinessConfig current = _configProvider.Current;
        string folderId = await EnsureFolderExistsAsync(driveService, current.GoogleDriveFolderName, current.GoogleDriveFolderId, cancellationToken);
        string encryptedRefreshToken = ProtectToken(token.RefreshToken, driveConfig.ClientSecret);

        PersistDriveSettings(
            email: email,
            folderId: folderId,
            encryptedRefreshToken: encryptedRefreshToken,
            actorUserId: actorUserId);

        return GetStatus();
    }

    public async Task DisconnectAsync(int actorUserId, CancellationToken cancellationToken = default)
    {
        GoogleDriveConfig driveConfig = _appConfig.EffectiveGoogleDrive;
        SystemBusinessConfig current = _configProvider.Current;

        if (driveConfig.IsConfigured && !string.IsNullOrWhiteSpace(current.GoogleDriveEncryptedRefreshToken))
        {
            try
            {
                string refreshToken = UnprotectToken(current.GoogleDriveEncryptedRefreshToken, driveConfig.ClientSecret);
                using var flow = CreateFlow(driveConfig);
                await flow.RevokeTokenAsync("pharmcare-admin", refreshToken, cancellationToken);
            }
            catch
            {
                // Best-effort revoke; always clear local stored credentials.
            }
        }

        PersistDriveSettings(
            email: string.Empty,
            folderId: string.Empty,
            encryptedRefreshToken: string.Empty,
            actorUserId: actorUserId);
    }

    public async Task<GoogleDriveFileInfo> UploadFileAsync(
        string localFilePath,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(localFilePath))
        {
            throw new BusinessRuleException($"Không tìm thấy tệp cục bộ '{localFilePath}' để tải lên Google Drive.");
        }

        using DriveService driveService = await CreateAuthenticatedDriveServiceAsync(cancellationToken);
        SystemBusinessConfig current = _configProvider.Current;
        string folderId = await EnsureFolderExistsAsync(driveService, current.GoogleDriveFolderName, current.GoogleDriveFolderId, cancellationToken);

        if (!string.Equals(folderId, current.GoogleDriveFolderId, StringComparison.Ordinal))
        {
            PersistFolderId(folderId);
        }

        var metadata = new DriveFile
        {
            Name = fileName,
            Parents = [folderId]
        };

        string contentType = fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            ? "application/json"
            : "application/octet-stream";

        await using var stream = new FileStream(localFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var uploadRequest = driveService.Files.Create(metadata, stream, contentType);
        uploadRequest.Fields = "id, name, size, createdTime";

        IUploadProgress progress = await uploadRequest.UploadAsync(cancellationToken);
        if (progress.Status != UploadStatus.Completed)
        {
            throw new BusinessRuleException(
                $"Tải tệp '{fileName}' lên Google Drive thất bại: {progress.Exception?.Message ?? progress.Status.ToString()}");
        }

        DriveFile uploaded = uploadRequest.ResponseBody
            ?? throw new BusinessRuleException("Google Drive không trả về thông tin tệp sau khi tải lên.");

        return new GoogleDriveFileInfo(
            DriveFileId: uploaded.Id,
            FileName: uploaded.Name ?? fileName,
            SizeBytes: uploaded.Size ?? new FileInfo(localFilePath).Length,
            CreatedAt: uploaded.CreatedTimeDateTimeOffset?.LocalDateTime ?? DateTime.Now);
    }

    public async Task<IReadOnlyList<GoogleDriveFileInfo>> ListFilesAsync(CancellationToken cancellationToken = default)
    {
        GoogleDriveStatusDto status = GetStatus();
        if (!status.IsConnected)
        {
            return [];
        }

        using DriveService driveService = await CreateAuthenticatedDriveServiceAsync(cancellationToken);
        SystemBusinessConfig current = _configProvider.Current;
        string folderId = await EnsureFolderExistsAsync(driveService, current.GoogleDriveFolderName, current.GoogleDriveFolderId, cancellationToken);
        if (!string.Equals(folderId, current.GoogleDriveFolderId, StringComparison.Ordinal))
        {
            PersistFolderId(folderId);
        }

        var listRequest = driveService.Files.List();
        listRequest.Q = $"'{folderId}' in parents and trashed = false and name contains 'backup-'";
        listRequest.Fields = "files(id, name, size, createdTime)";
        listRequest.OrderBy = "createdTime desc";
        listRequest.PageSize = 200;

        var result = await listRequest.ExecuteAsync(cancellationToken);
        if (result.Files is null || result.Files.Count == 0)
        {
            return [];
        }

        return result.Files
            .Where(f => !string.IsNullOrWhiteSpace(f.Id) && !string.IsNullOrWhiteSpace(f.Name))
            .Select(f => new GoogleDriveFileInfo(
                DriveFileId: f.Id!,
                FileName: f.Name!,
                SizeBytes: f.Size ?? 0L,
                CreatedAt: f.CreatedTimeDateTimeOffset?.LocalDateTime ?? DateTime.Now))
            .ToList();
    }

    public async Task DownloadFileAsync(string driveFileId, string destinationPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(driveFileId))
        {
            throw new ValidationDomainException("Mã tệp Google Drive không hợp lệ.");
        }

        using DriveService driveService = await CreateAuthenticatedDriveServiceAsync(cancellationToken);
        var getRequest = driveService.Files.Get(driveFileId.Trim());

        string? parentDir = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrWhiteSpace(parentDir))
        {
            Directory.CreateDirectory(parentDir);
        }

        await using var fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
        await getRequest.DownloadAsync(fileStream, cancellationToken);
    }

    public async Task DeleteFileAsync(string driveFileId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(driveFileId))
        {
            throw new ValidationDomainException("Mã tệp Google Drive không hợp lệ.");
        }

        using DriveService driveService = await CreateAuthenticatedDriveServiceAsync(cancellationToken);
        await driveService.Files.Delete(driveFileId.Trim()).ExecuteAsync(cancellationToken);
    }

    private async Task<DriveService> CreateAuthenticatedDriveServiceAsync(CancellationToken cancellationToken)
    {
        GoogleDriveConfig driveConfig = EnsureAppConfigured();
        SystemBusinessConfig current = _configProvider.Current;

        if (string.IsNullOrWhiteSpace(current.GoogleDriveEncryptedRefreshToken))
        {
            throw new BusinessRuleException("Chưa kết nối tài khoản Google Drive. Vui lòng kết nối trước khi thao tác.");
        }

        string refreshToken = UnprotectToken(current.GoogleDriveEncryptedRefreshToken, driveConfig.ClientSecret);
        var flow = CreateFlow(driveConfig);
        var tokenResponse = new TokenResponse { RefreshToken = refreshToken };
        var credential = new UserCredential(flow, "pharmcare-admin", tokenResponse);
        await credential.RefreshTokenAsync(cancellationToken);
        return CreateDriveService(credential);
    }

    private static async Task<string> EnsureFolderExistsAsync(
        DriveService driveService,
        string folderName,
        string? existingFolderId,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(existingFolderId))
        {
            try
            {
                var checkReq = driveService.Files.Get(existingFolderId);
                checkReq.Fields = "id, trashed";
                DriveFile existing = await checkReq.ExecuteAsync(cancellationToken);
                if (existing is not null && existing.Trashed != true && !string.IsNullOrWhiteSpace(existing.Id))
                {
                    return existing.Id;
                }
            }
            catch
            {
                // Folder deleted or inaccessible; search or recreate below.
            }
        }

        string safeName = string.IsNullOrWhiteSpace(folderName)
            ? SystemBusinessConfig.DefaultGoogleDriveFolderName
            : folderName.Trim().Replace("'", "\\'");

        var searchReq = driveService.Files.List();
        searchReq.Q = $"mimeType = 'application/vnd.google-apps.folder' and name = '{safeName}' and trashed = false";
        searchReq.Fields = "files(id, name)";
        searchReq.PageSize = 5;

        var searchRes = await searchReq.ExecuteAsync(cancellationToken);
        DriveFile? found = searchRes.Files?.FirstOrDefault();
        if (found is not null && !string.IsNullOrWhiteSpace(found.Id))
        {
            return found.Id;
        }

        var folderMetadata = new DriveFile
        {
            Name = string.IsNullOrWhiteSpace(folderName) ? SystemBusinessConfig.DefaultGoogleDriveFolderName : folderName.Trim(),
            MimeType = "application/vnd.google-apps.folder"
        };

        var createReq = driveService.Files.Create(folderMetadata);
        createReq.Fields = "id";
        DriveFile created = await createReq.ExecuteAsync(cancellationToken);
        return created.Id ?? throw new BusinessRuleException("Không thể tạo thư mục sao lưu trên Google Drive.");
    }

    private void PersistDriveSettings(string email, string folderId, string encryptedRefreshToken, int actorUserId)
    {
        DateTime now = DateTime.Now;
        IReadOnlyList<SystemSettingWriteItem> items =
        [
            new SystemSettingWriteItem(SystemSettingKeys.GoogleDriveConnectedEmail, email, "Email tài khoản Google đã liên kết"),
            new SystemSettingWriteItem(SystemSettingKeys.GoogleDriveFolderId, folderId, "ID thư mục lưu trữ trên Google Drive"),
            new SystemSettingWriteItem(SystemSettingKeys.GoogleDriveEncryptedRefreshToken, encryptedRefreshToken, "Refresh Token OAuth 2.0 đã mã hóa của Google Drive")
        ];
        _settingRepo.UpsertMany(items, actorUserId, now);

        SystemBusinessConfig current = _configProvider.Current;
        _configProvider.UpdateCurrent(current with
        {
            GoogleDriveConnectedEmail = email,
            GoogleDriveFolderId = folderId,
            GoogleDriveEncryptedRefreshToken = encryptedRefreshToken
        });
    }

    private void PersistFolderId(string folderId)
    {
        _settingRepo.UpsertMany(
            [new SystemSettingWriteItem(SystemSettingKeys.GoogleDriveFolderId, folderId, "ID thư mục lưu trữ trên Google Drive")],
            updatedByUserId: 1,
            updatedAt: DateTime.Now);

        _configProvider.UpdateCurrent(_configProvider.Current with { GoogleDriveFolderId = folderId });
    }

    private GoogleDriveConfig EnsureAppConfigured()
    {
        GoogleDriveConfig driveConfig = _appConfig.EffectiveGoogleDrive;
        if (!driveConfig.IsConfigured)
        {
            throw new BusinessRuleException(
                "Chưa cấu hình GoogleDrive:ClientId và GoogleDrive:ClientSecret trong appsettings.json.");
        }

        return driveConfig;
    }

    private static string ResolveRedirectUri(GoogleDriveConfig driveConfig, string? redirectUriOverride)
    {
        if (!string.IsNullOrWhiteSpace(redirectUriOverride))
        {
            return redirectUriOverride.Trim();
        }

        if (!string.IsNullOrWhiteSpace(driveConfig.RedirectUri))
        {
            return driveConfig.RedirectUri.Trim();
        }

        throw new ValidationDomainException("Thiếu cấu hình GoogleDrive:RedirectUri.");
    }

    private static GoogleAuthorizationCodeFlow CreateFlow(GoogleDriveConfig driveConfig)
    {
        return new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets
            {
                ClientId = driveConfig.ClientId,
                ClientSecret = driveConfig.ClientSecret
            },
            Scopes = Scopes
        });
    }

    private static DriveService CreateDriveService(UserCredential credential)
    {
        return new DriveService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "PharmCare Pro"
        });
    }

    private static string ProtectToken(string plainToken, string secret)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] key = Rfc2898DeriveBytes.Pbkdf2(secret + "|PHARMCARE_GDRIVE", salt, 100_000, HashAlgorithmName.SHA256, 32);

        using var aes = Aes.Create();
        aes.Key = key;
        aes.GenerateIV();

        using var ms = new MemoryStream();
        ms.Write(salt, 0, salt.Length);
        ms.Write(aes.IV, 0, aes.IV.Length);
        using (var crypto = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
        using (var writer = new StreamWriter(crypto, Encoding.UTF8))
        {
            writer.Write(plainToken);
        }

        return TokenPrefix + Convert.ToBase64String(ms.ToArray());
    }

    private static string UnprotectToken(string protectedToken, string secret)
    {
        if (!protectedToken.StartsWith(TokenPrefix, StringComparison.Ordinal))
        {
            return protectedToken;
        }

        string base64 = protectedToken[TokenPrefix.Length..];
        byte[] allBytes = Convert.FromBase64String(base64);
        byte[] salt = allBytes[..16];
        byte[] iv = allBytes[16..32];
        byte[] cipherBytes = allBytes[32..];

        byte[] key = Rfc2898DeriveBytes.Pbkdf2(secret + "|PHARMCARE_GDRIVE", salt, 100_000, HashAlgorithmName.SHA256, 32);

        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = iv;

        using var ms = new MemoryStream(cipherBytes);
        using var crypto = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read);
        using var reader = new StreamReader(crypto, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
