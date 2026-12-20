
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.[User]', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.[User]
    (
        UserId            INT                 IDENTITY(1,1) NOT NULL,
        AccountId         INT                 NOT NULL,
        BranchId          INT                 NOT NULL CONSTRAINT DF_User_BranchId DEFAULT (0),

        UserName          NVARCHAR(100)       NOT NULL,
        Email             NVARCHAR(256)       NULL,
        Phone             NVARCHAR(30)        NULL,
        FullName          NVARCHAR(200)       NOT NULL,

        PasswordHash      NVARCHAR(500)       NOT NULL,
        SecurityStamp     UNIQUEIDENTIFIER    NOT NULL CONSTRAINT DF_User_SecurityStamp DEFAULT (NEWID()),

        UserType          TINYINT             NOT NULL,

        IsEmailConfirmed  BIT                 NOT NULL CONSTRAINT DF_User_IsEmailConfirmed DEFAULT (0),
        IsPhoneConfirmed  BIT                 NOT NULL CONSTRAINT DF_User_IsPhoneConfirmed DEFAULT (0),
        LastLoginAt       DATETIME2(3)        NULL,
        AccessFailedCount INT                 NOT NULL CONSTRAINT DF_User_AccessFailedCount DEFAULT (0),
        LockoutEndAt      DATETIME2(3)        NULL,

        IsActive          BIT                 NOT NULL CONSTRAINT DF_User_IsActive  DEFAULT (1),
        IsDeleted         BIT                 NOT NULL CONSTRAINT DF_User_IsDeleted DEFAULT (0),
        CreatedAt         DATETIME2(3)        NOT NULL CONSTRAINT DF_User_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy         INT                 NOT NULL,
        UpdatedAt         DATETIME2(3)        NULL,
        UpdatedBy         INT                 NULL,

        CONSTRAINT PK_User PRIMARY KEY CLUSTERED (UserId),
        CONSTRAINT CK_User_UserType CHECK (UserType IN (1, 2))
    );

    PRINT 'Created dbo.[User].';
END
ELSE
    PRINT 'dbo.[User] already exists - skipped.';
GO
