
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Role', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Role
    (
        RoleId        INT             IDENTITY(1,1) NOT NULL,
        AccountId     INT             NOT NULL,
        BranchId      INT             NOT NULL CONSTRAINT DF_Role_BranchId DEFAULT (0),

        RoleCode      NVARCHAR(50)    NOT NULL,
        Name          NVARCHAR(200)   NOT NULL,
        Description   NVARCHAR(500)   NULL,
        IsSystemRole  BIT             NOT NULL CONSTRAINT DF_Role_IsSystemRole DEFAULT (0),

        IsActive      BIT             NOT NULL CONSTRAINT DF_Role_IsActive  DEFAULT (1),
        IsDeleted     BIT             NOT NULL CONSTRAINT DF_Role_IsDeleted DEFAULT (0),
        CreatedAt     DATETIME2(3)    NOT NULL CONSTRAINT DF_Role_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy     INT             NOT NULL,
        UpdatedAt     DATETIME2(3)    NULL,
        UpdatedBy     INT             NULL,

        CONSTRAINT PK_Role PRIMARY KEY CLUSTERED (RoleId)
    );

    PRINT 'Created dbo.Role.';
END
ELSE
    PRINT 'dbo.Role already exists - skipped.';
GO
