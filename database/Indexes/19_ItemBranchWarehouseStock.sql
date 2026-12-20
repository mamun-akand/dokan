
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_ItemBranchWarehouseStock_Business' AND object_id = OBJECT_ID(N'dbo.ItemBranchWarehouseStock'))
    CREATE UNIQUE INDEX UQ_ItemBranchWarehouseStock_Business
        ON dbo.ItemBranchWarehouseStock (AccountId, BranchId, WarehouseId, ItemId, VariantId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ItemBranchWarehouseStock_Item' AND object_id = OBJECT_ID(N'dbo.ItemBranchWarehouseStock'))
    CREATE INDEX IX_ItemBranchWarehouseStock_Item
        ON dbo.ItemBranchWarehouseStock (AccountId, ItemId)
        INCLUDE (BranchId, WarehouseId, Quantity, ReservedQuantity, AvailableQuantity);
GO
