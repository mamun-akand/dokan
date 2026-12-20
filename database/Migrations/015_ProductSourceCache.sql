SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

-- What each open product database (Open Food Facts, UPCitemdb, ...) said about a barcode, found or not,
-- so a pack is asked about once and every later scan or check is instant. Shared by every shop, read by
-- staff only. Rows go stale (the lookup asks again) but are never needed: deleting them all is safe.
IF OBJECT_ID(N'dbo.ProductSourceCache', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProductSourceCache
    (
        ProductSourceCacheId    INT             IDENTITY(1,1) NOT NULL,
        -- The barcode in its one standard form (see BarcodeKey), 8 or 13 digits.
        BarcodeKey              VARCHAR(14)     NOT NULL,
        Source                  VARCHAR(30)     NOT NULL,
        Found                   BIT             NOT NULL,
        Name                    NVARCHAR(300)   NULL,
        -- The language the name is in (en, fr, ...): a name in another language may confirm, never contest.
        NameLanguage            VARCHAR(10)     NULL,
        Brand                   NVARCHAR(150)   NULL,
        Quantity                NVARCHAR(60)    NULL,
        Category                NVARCHAR(200)   NULL,
        ImageUrl                NVARCHAR(600)   NULL,
        FetchedAt               DATETIME2(3)    NOT NULL CONSTRAINT DF_ProductSourceCache_FetchedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_ProductSourceCache PRIMARY KEY CLUSTERED (ProductSourceCacheId)
    );

    PRINT 'Created dbo.ProductSourceCache.';
END
ELSE
    PRINT 'dbo.ProductSourceCache already exists - skipped.';
GO

-- Added after the first local copies of the table: a name in another language may confirm, never contest.
IF COL_LENGTH(N'dbo.ProductSourceCache', N'NameLanguage') IS NULL
    ALTER TABLE dbo.ProductSourceCache ADD NameLanguage VARCHAR(10) NULL;
GO


IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ProductSourceCache_Barcode_Source' AND object_id = OBJECT_ID(N'dbo.ProductSourceCache'))
    CREATE UNIQUE INDEX UX_ProductSourceCache_Barcode_Source
        ON dbo.ProductSourceCache (BarcodeKey, Source);
GO
