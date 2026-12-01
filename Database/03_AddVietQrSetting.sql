SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.VietQrSetting', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.VietQrSetting
    (
        VietQrSettingId   INT IDENTITY(1,1) NOT NULL,
        SingletonKey      TINYINT           NOT NULL CONSTRAINT DF_VietQrSetting_SingletonKey DEFAULT (1),
        BankBin           VARCHAR(6)        NOT NULL,
        BankShortName     NVARCHAR(50)      NOT NULL,
        AccountNumber     VARCHAR(30)       NOT NULL,
        AccountName       NVARCHAR(120)     NOT NULL,
        TransferPrefix    NVARCHAR(20)      NULL,
        UpdatedByUserId   INT               NULL,
        CreatedAt         DATETIME2(0)      NOT NULL CONSTRAINT DF_VietQrSetting_CreatedAt DEFAULT (SYSDATETIME()),
        UpdatedAt         DATETIME2(0)      NULL,

        CONSTRAINT PK_VietQrSetting PRIMARY KEY CLUSTERED (VietQrSettingId),
        CONSTRAINT UQ_VietQrSetting_SingletonKey UNIQUE (SingletonKey),
        CONSTRAINT CK_VietQrSetting_SingletonKey CHECK (SingletonKey = 1),
        CONSTRAINT CK_VietQrSetting_BankBin CHECK (LEN(BankBin) = 6 AND BankBin NOT LIKE '%[^0-9]%'),
        CONSTRAINT CK_VietQrSetting_AccountNumber CHECK (LEN(LTRIM(RTRIM(AccountNumber))) >= 4),
        CONSTRAINT FK_VietQrSetting_UpdatedByUser FOREIGN KEY (UpdatedByUserId)
            REFERENCES dbo.[User](UserId) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.VietQrSetting WHERE SingletonKey = 1)
BEGIN
    DECLARE @AdminUserId INT = (SELECT TOP 1 UserId FROM dbo.[User] WHERE Role = 1 ORDER BY UserId);

    INSERT INTO dbo.VietQrSetting
        (SingletonKey, BankBin, BankShortName, AccountNumber, AccountName, TransferPrefix, UpdatedByUserId)
    VALUES
        (1, '970436', N'Vietcombank', '0123456789', N'NHA THUOC PHARMCARE PRO', N'PHARMCARE', @AdminUserId);
END;
GO
