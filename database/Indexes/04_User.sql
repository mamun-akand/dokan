
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_User_Account_Email' AND object_id = OBJECT_ID(N'dbo.[User]'))
    CREATE UNIQUE INDEX UQ_User_Account_Email
        ON dbo.[User] (AccountId, Email)
        WHERE IsDeleted = 0 AND Email IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_User_Account_UserName' AND object_id = OBJECT_ID(N'dbo.[User]'))
    CREATE UNIQUE INDEX UQ_User_Account_UserName
        ON dbo.[User] (AccountId, UserName)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_User_Account_UserType' AND object_id = OBJECT_ID(N'dbo.[User]'))
    CREATE INDEX IX_User_Account_UserType
        ON dbo.[User] (AccountId, UserType)
        INCLUDE (UserName, Email, FullName, BranchId, IsActive)
        WHERE IsDeleted = 0;
GO
