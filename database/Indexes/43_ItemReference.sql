SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ItemReference_Source_Item' AND object_id = OBJECT_ID(N'dbo.ItemReference'))
    CREATE UNIQUE INDEX UX_ItemReference_Source_Item
        ON dbo.ItemReference (Source, SourceItemId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ItemReference_BarcodeKey' AND object_id = OBJECT_ID(N'dbo.ItemReference'))
    CREATE INDEX IX_ItemReference_BarcodeKey
        ON dbo.ItemReference (BarcodeKey)
        INCLUDE (ItemName, PrintedItemCode, CategoryName, SubCategoryName, MinorCategoryName, UomName, Mrp, IsActive, SourceUpdatedAt)
        WHERE BarcodeKey IS NOT NULL;
GO
