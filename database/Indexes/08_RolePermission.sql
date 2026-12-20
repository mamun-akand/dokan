
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_RolePermission_Account_Role' AND object_id = OBJECT_ID(N'dbo.RolePermission'))
    CREATE INDEX IX_RolePermission_Account_Role
        ON dbo.RolePermission (AccountId, RoleId)
        INCLUDE (PermissionId, IsActive)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_RolePermission_Role_Permission' AND object_id = OBJECT_ID(N'dbo.RolePermission'))
    CREATE UNIQUE INDEX UQ_RolePermission_Role_Permission
        ON dbo.RolePermission (AccountId, RoleId, PermissionId)
        WHERE IsDeleted = 0;
GO
