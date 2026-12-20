
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_Account_AccountCode' AND object_id = OBJECT_ID(N'dbo.Account'))
    CREATE UNIQUE INDEX UQ_Account_AccountCode
        ON dbo.Account (AccountCode)
        WHERE IsDeleted = 0;
GO
