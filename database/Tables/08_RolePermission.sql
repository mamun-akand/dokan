
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.RolePermission', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RolePermission
    (
        RolePermissionId INT            IDENTITY(1,1) NOT NULL,
        AccountId        INT            NOT NULL,
        BranchId         INT            NOT NULL CONSTRAINT DF_RolePermission_BranchId DEFAULT (0),

        RoleId           INT            NOT NULL,
        PermissionId     INT            NOT NULL,

        IsActive         BIT            NOT NULL CONSTRAINT DF_RolePermission_IsActive  DEFAULT (1),
        IsDeleted        BIT            NOT NULL CONSTRAINT DF_RolePermission_IsDeleted DEFAULT (0),
        CreatedAt        DATETIME2(3)   NOT NULL CONSTRAINT DF_RolePermission_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy        INT            NOT NULL,
        UpdatedAt        DATETIME2(3)   NULL,
        UpdatedBy        INT            NULL,

        CONSTRAINT PK_RolePermission PRIMARY KEY CLUSTERED (RolePermissionId)
    );

    PRINT 'Created dbo.RolePermission.';
END
ELSE
    PRINT 'dbo.RolePermission already exists - skipped.';
GO
