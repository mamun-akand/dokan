
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.RefreshToken', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RefreshToken
    (
        RefreshTokenId      BIGINT          IDENTITY(1,1) NOT NULL,
        AccountId           INT             NOT NULL,
        BranchId            INT             NOT NULL CONSTRAINT DF_RefreshToken_BranchId DEFAULT (0),
        UserId              INT             NOT NULL,

        TokenHash           NVARCHAR(200)   NOT NULL,
        ExpiresAt           DATETIME2(3)    NOT NULL,
        RevokedAt           DATETIME2(3)    NULL,
        ReplacedByTokenHash NVARCHAR(200)   NULL,

        CreatedByIp         NVARCHAR(64)    NULL,
        RevokedByIp         NVARCHAR(64)    NULL,

        CreatedAt           DATETIME2(3)    NOT NULL CONSTRAINT DF_RefreshToken_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_RefreshToken PRIMARY KEY CLUSTERED (RefreshTokenId)
    );

    PRINT 'Created dbo.RefreshToken.';
END
ELSE
    PRINT 'dbo.RefreshToken already exists - skipped.';
GO
