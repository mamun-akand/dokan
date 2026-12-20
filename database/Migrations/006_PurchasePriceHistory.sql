
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH(N'dbo.ItemPriceHistory', N'OldPurchasePrice') IS NULL
BEGIN
    ALTER TABLE dbo.ItemPriceHistory ADD OldPurchasePrice DECIMAL(18,4) NULL, NewPurchasePrice DECIMAL(18,4) NULL;
    PRINT 'ItemPriceHistory keeps the purchase price too.';
END
GO
