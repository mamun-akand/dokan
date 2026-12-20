SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ProductSourceCache_Barcode_Source' AND object_id = OBJECT_ID(N'dbo.ProductSourceCache'))
    CREATE UNIQUE INDEX UX_ProductSourceCache_Barcode_Source
        ON dbo.ProductSourceCache (BarcodeKey, Source);
GO
