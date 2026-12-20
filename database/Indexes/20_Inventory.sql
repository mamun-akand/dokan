
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InventoryHeader_Date' AND object_id = OBJECT_ID(N'dbo.InventoryHeader'))
    CREATE INDEX IX_InventoryHeader_Date
        ON dbo.InventoryHeader (AccountId, BranchId, TransactionDate)
        INCLUDE (TransactionType, Status, WarehouseId)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InventoryRow_Header' AND object_id = OBJECT_ID(N'dbo.InventoryRow'))
    CREATE INDEX IX_InventoryRow_Header
        ON dbo.InventoryRow (AccountId, HeaderId)
        INCLUDE (ItemId, VariantId, Quantity, Direction);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InventoryRow_Item' AND object_id = OBJECT_ID(N'dbo.InventoryRow'))
    CREATE INDEX IX_InventoryRow_Item
        ON dbo.InventoryRow (AccountId, BranchId, WarehouseId, ItemId, CreatedAt)
        INCLUDE (VariantId, Quantity, Direction, BalanceAfter, HeaderId);
GO
