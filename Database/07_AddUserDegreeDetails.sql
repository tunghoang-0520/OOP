IF COL_LENGTH(N'dbo.[User]', N'Degree') IS NULL
BEGIN
    ALTER TABLE dbo.[User] ADD Degree NVARCHAR(120) NULL;
END
GO

IF COL_LENGTH(N'dbo.[User]', N'DegreeNumber') IS NULL
BEGIN
    ALTER TABLE dbo.[User] ADD DegreeNumber NVARCHAR(60) NULL;
END
GO

IF COL_LENGTH(N'dbo.[User]', N'DegreeIssuedBy') IS NULL
BEGIN
    ALTER TABLE dbo.[User] ADD DegreeIssuedBy NVARCHAR(150) NULL;
END
GO

IF COL_LENGTH(N'dbo.[User]', N'DegreeIssuedDate') IS NULL
BEGIN
    ALTER TABLE dbo.[User] ADD DegreeIssuedDate DATE NULL;
END
GO

IF COL_LENGTH(N'dbo.[User]', N'DegreeImageUrl') IS NULL
BEGIN
    ALTER TABLE dbo.[User] ADD DegreeImageUrl NVARCHAR(300) NULL;
END
GO
