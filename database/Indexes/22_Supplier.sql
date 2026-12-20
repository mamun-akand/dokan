
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_Supplier_Account_Code' AND object_id = OBJECT_ID(N'dbo.Supplier'))
    CREATE UNIQUE INDEX UQ_Supplier_Account_Code
        ON dbo.Supplier (AccountId, Code)
        WHERE IsDeleted = 0;
GO
