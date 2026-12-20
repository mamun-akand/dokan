
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_Warehouse_Account_Code' AND object_id = OBJECT_ID(N'dbo.Warehouse'))
    CREATE UNIQUE INDEX UQ_Warehouse_Account_Code
        ON dbo.Warehouse (AccountId, WarehouseCode)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_Warehouse_Account_Branch' AND object_id = OBJECT_ID(N'dbo.Warehouse'))
    CREATE INDEX IX_Warehouse_Account_Branch
        ON dbo.Warehouse (AccountId, BranchId)
        INCLUDE (WarehouseCode, Name, IsDefault, IsActive)
        WHERE IsDeleted = 0;
GO
