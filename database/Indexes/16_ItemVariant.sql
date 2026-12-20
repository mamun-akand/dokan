
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_ItemVariant_Account_Sku' AND object_id = OBJECT_ID(N'dbo.ItemVariant'))
    CREATE UNIQUE INDEX UQ_ItemVariant_Account_Sku
        ON dbo.ItemVariant (AccountId, Sku)
        WHERE IsDeleted = 0 AND Sku IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_ItemVariant_Account_Item' AND object_id = OBJECT_ID(N'dbo.ItemVariant'))
    CREATE INDEX IX_ItemVariant_Account_Item
        ON dbo.ItemVariant (AccountId, ItemId)
        INCLUDE (VariantName, Sku, Barcode, SellingPrice, PurchasePrice, IsActive)
        WHERE IsDeleted = 0;
GO
