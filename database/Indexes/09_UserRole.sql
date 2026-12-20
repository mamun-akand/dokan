
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_UserRole_Account_User' AND object_id = OBJECT_ID(N'dbo.UserRole'))
    CREATE INDEX IX_UserRole_Account_User
        ON dbo.UserRole (AccountId, UserId)
        INCLUDE (RoleId, IsActive)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_UserRole_Account_Role' AND object_id = OBJECT_ID(N'dbo.UserRole'))
    CREATE INDEX IX_UserRole_Account_Role
        ON dbo.UserRole (AccountId, RoleId)
        INCLUDE (UserId)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_UserRole_User_Role' AND object_id = OBJECT_ID(N'dbo.UserRole'))
    CREATE UNIQUE INDEX UQ_UserRole_User_Role
        ON dbo.UserRole (AccountId, UserId, RoleId)
        WHERE IsDeleted = 0;
GO
