
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_ItemBranchPrice_Lookup' AND object_id = OBJECT_ID(N'dbo.ItemBranchPrice'))
    CREATE INDEX IX_ItemBranchPrice_Lookup
        ON dbo.ItemBranchPrice (AccountId, BranchId, ItemId, VariantId)
        INCLUDE (SellingPrice, PurchasePrice, EffectiveFrom, EffectiveTo, IsActive)
        WHERE IsDeleted = 0;
GO
