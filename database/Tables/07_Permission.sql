
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Permission', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Permission
    (
        PermissionId    INT             IDENTITY(1,1) NOT NULL,
        AccountId       INT             NOT NULL CONSTRAINT DF_Permission_AccountId DEFAULT (0),
        BranchId        INT             NOT NULL CONSTRAINT DF_Permission_BranchId  DEFAULT (0),

        PermissionCode  NVARCHAR(100)   NOT NULL,
        Module          NVARCHAR(50)    NOT NULL,
        Name            NVARCHAR(200)   NOT NULL,
        Description     NVARCHAR(500)   NULL,

        IsActive        BIT             NOT NULL CONSTRAINT DF_Permission_IsActive  DEFAULT (1),
        IsDeleted       BIT             NOT NULL CONSTRAINT DF_Permission_IsDeleted DEFAULT (0),
        CreatedAt       DATETIME2(3)    NOT NULL CONSTRAINT DF_Permission_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy       INT             NOT NULL,
        UpdatedAt       DATETIME2(3)    NULL,
        UpdatedBy       INT             NULL,

        CONSTRAINT PK_Permission PRIMARY KEY CLUSTERED (PermissionId)
    );

    PRINT 'Created dbo.Permission.';
END
ELSE
    PRINT 'dbo.Permission already exists - skipped.';
GO
