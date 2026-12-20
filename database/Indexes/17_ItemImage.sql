
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_ItemImage_Account_Item' AND object_id = OBJECT_ID(N'dbo.ItemImage'))
    CREATE INDEX IX_ItemImage_Account_Item
        ON dbo.ItemImage (AccountId, ItemId, VariantId, SortOrder)
        INCLUDE (ImageUrl, AltText, IsPrimary, IsActive)
        WHERE IsDeleted = 0;
GO
