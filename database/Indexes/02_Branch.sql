
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_Branch_Account_Code' AND object_id = OBJECT_ID(N'dbo.Branch'))
    CREATE UNIQUE INDEX UQ_Branch_Account_Code
        ON dbo.Branch (AccountId, BranchCode)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_Branch_Account' AND object_id = OBJECT_ID(N'dbo.Branch'))
    CREATE INDEX IX_Branch_Account
        ON dbo.Branch (AccountId)
        INCLUDE (BranchCode, Name, IsDefault, IsActive)
        WHERE IsDeleted = 0;
GO
