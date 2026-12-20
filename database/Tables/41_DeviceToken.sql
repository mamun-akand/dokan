
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.DeviceToken', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DeviceToken
    (
        DeviceTokenId   BIGINT          IDENTITY(1,1) NOT NULL,
        AccountId       INT             NOT NULL,
        UserId          INT             NOT NULL,

        Token           NVARCHAR(400)   NOT NULL,
        Platform        NVARCHAR(20)    NOT NULL CONSTRAINT DF_DeviceToken_Platform DEFAULT (N'android'),
        Language        NVARCHAR(5)     NOT NULL CONSTRAINT DF_DeviceToken_Language DEFAULT (N'en'),
        Sound           NVARCHAR(30)    NOT NULL CONSTRAINT DF_DeviceToken_Sound DEFAULT (N'chime'),

        CreatedAt       DATETIME2(3)    NOT NULL CONSTRAINT DF_DeviceToken_CreatedAt DEFAULT (SYSUTCDATETIME()),
        LastSeenAt      DATETIME2(3)    NOT NULL CONSTRAINT DF_DeviceToken_LastSeenAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_DeviceToken PRIMARY KEY CLUSTERED (DeviceTokenId)
    );

    CREATE UNIQUE INDEX UQ_DeviceToken_Token ON dbo.DeviceToken (Token);

    CREATE INDEX IX_DeviceToken_Account_User ON dbo.DeviceToken (AccountId, UserId) INCLUDE (Token, Language);

    PRINT 'Created dbo.DeviceToken.';
END
ELSE
    PRINT 'dbo.DeviceToken already exists - skipped.';
GO
