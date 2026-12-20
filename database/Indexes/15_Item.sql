
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_Item_Account_Code' AND object_id = OBJECT_ID(N'dbo.Item'))
    CREATE UNIQUE INDEX UQ_Item_Account_Code
        ON dbo.Item (AccountId, Code)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_Item_Account_Sku' AND object_id = OBJECT_ID(N'dbo.Item'))
    CREATE UNIQUE INDEX UQ_Item_Account_Sku
        ON dbo.Item (AccountId, Sku)
        WHERE IsDeleted = 0 AND Sku IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_Item_Account_Barcode' AND object_id = OBJECT_ID(N'dbo.Item'))
    CREATE INDEX IX_Item_Account_Barcode
        ON dbo.Item (AccountId, Barcode)
        WHERE IsDeleted = 0 AND Barcode IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_Item_Account_Category' AND object_id = OBJECT_ID(N'dbo.Item'))
    CREATE INDEX IX_Item_Account_Category
        ON dbo.Item (AccountId, CategoryId, Name)
        INCLUDE (Code, Sku, BrandId, UnitId, SellingPrice, Mrp, PrimaryImageUrl, HasVariant, IsSellableOnline, IsActive)
        WHERE IsDeleted = 0;
GO
