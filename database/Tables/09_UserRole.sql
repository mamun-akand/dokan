
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.UserRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserRole
    (
        UserRoleId    INT             IDENTITY(1,1) NOT NULL,
        AccountId     INT             NOT NULL,
        BranchId      INT             NOT NULL CONSTRAINT DF_UserRole_BranchId DEFAULT (0),

        UserId        INT             NOT NULL,
        RoleId        INT             NOT NULL,

        IsActive      BIT             NOT NULL CONSTRAINT DF_UserRole_IsActive  DEFAULT (1),
        IsDeleted     BIT             NOT NULL CONSTRAINT DF_UserRole_IsDeleted DEFAULT (0),
        CreatedAt     DATETIME2(3)    NOT NULL CONSTRAINT DF_UserRole_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy     INT             NOT NULL,
        UpdatedAt     DATETIME2(3)    NULL,
        UpdatedBy     INT             NULL,

        CONSTRAINT PK_UserRole PRIMARY KEY CLUSTERED (UserRoleId)
    );

    PRINT 'Created dbo.UserRole.';
END
ELSE
    PRINT 'dbo.UserRole already exists - skipped.';
GO
