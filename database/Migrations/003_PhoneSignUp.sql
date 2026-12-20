
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.[User]') AND name = N'Email' AND is_nullable = 0)
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_User_Account_Email' AND object_id = OBJECT_ID(N'dbo.[User]'))
        DROP INDEX UQ_User_Account_Email ON dbo.[User];

    ALTER TABLE dbo.[User] ALTER COLUMN Email NVARCHAR(256) NULL;
    PRINT 'User.Email is now optional.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_User_Account_Email' AND object_id = OBJECT_ID(N'dbo.[User]'))
    CREATE UNIQUE INDEX UQ_User_Account_Email ON dbo.[User] (AccountId, Email) WHERE IsDeleted = 0 AND Email IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_User_Account_Phone' AND object_id = OBJECT_ID(N'dbo.[User]'))
    CREATE UNIQUE INDEX UQ_User_Account_Phone ON dbo.[User] (AccountId, Phone) WHERE IsDeleted = 0 AND Phone IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.VerificationCode', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.VerificationCode
    (
        CodeId     BIGINT          IDENTITY(1,1) NOT NULL,
        AccountId  INT             NOT NULL,
        UserId     INT             NOT NULL,
        Channel    TINYINT         NOT NULL,
        Target     NVARCHAR(256)   NOT NULL,
        Code       NVARCHAR(10)    NOT NULL,
        ExpiresAt  DATETIME2(3)    NOT NULL,
        ConsumedAt DATETIME2(3)    NULL,
        Attempts   INT             NOT NULL CONSTRAINT DF_VerificationCode_Attempts DEFAULT (0),
        CreatedAt  DATETIME2(3)    NOT NULL CONSTRAINT DF_VerificationCode_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_VerificationCode PRIMARY KEY CLUSTERED (CodeId)
    );

    CREATE INDEX IX_VerificationCode_User ON dbo.VerificationCode (AccountId, UserId, Channel) INCLUDE (Code, ExpiresAt, ConsumedAt, Attempts);
    PRINT 'Created dbo.VerificationCode.';
END
GO
