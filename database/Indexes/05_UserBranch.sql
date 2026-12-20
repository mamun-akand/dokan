
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_UserBranch_Account_User' AND object_id = OBJECT_ID(N'dbo.UserBranch'))
    CREATE INDEX IX_UserBranch_Account_User
        ON dbo.UserBranch (AccountId, UserId)
        INCLUDE (BranchId, IsDefault, IsActive)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_UserBranch_User_Branch' AND object_id = OBJECT_ID(N'dbo.UserBranch'))
    CREATE UNIQUE INDEX UQ_UserBranch_User_Branch
        ON dbo.UserBranch (AccountId, UserId, BranchId)
        WHERE IsDeleted = 0;
GO
