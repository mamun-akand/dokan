
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_Role_Account_Code' AND object_id = OBJECT_ID(N'dbo.Role'))
    CREATE UNIQUE INDEX UQ_Role_Account_Code
        ON dbo.Role (AccountId, RoleCode)
        WHERE IsDeleted = 0;
GO
