SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.ItemReference', N'U') IS NULL
BEGIN
    -- Products copied from another shop's system (Shwapno first) so a scanned pack can be recognised
    -- before it is one of ours. Shared by every shop, read by staff only, never shown to shoppers.
    CREATE TABLE dbo.ItemReference
    (
        ItemReferenceId     INT             IDENTITY(1,1) NOT NULL,
        Source              NVARCHAR(20)    NOT NULL CONSTRAINT DF_ItemReference_Source DEFAULT (N'shwapno'),
        SourceItemId        INT             NOT NULL,
        ItemName            NVARCHAR(300)   NOT NULL,
        ItemCode            NVARCHAR(100)   NULL,
        Barcode             NVARCHAR(100)   NULL,
        -- Barcode in its one standard form (8 or 13 digits); NULL when it is not a barcode shape at all.
        BarcodeKey          VARCHAR(14)     NULL,
        PrintedItemCode     NVARCHAR(100)   NULL,
        CategoryName        NVARCHAR(150)   NULL,
        SubCategoryName     NVARCHAR(150)   NULL,
        MinorCategoryName   NVARCHAR(150)   NULL,
        UomName             NVARCHAR(50)    NULL,
        Mrp                 DECIMAL(18,2)   NULL,
        IsActive            BIT             NOT NULL CONSTRAINT DF_ItemReference_IsActive DEFAULT (1),
        SourceUpdatedAt     DATETIME2(3)    NULL,
        -- Filled later by the optional AI helper; the scan process never waits on them.
        AiNameEn            NVARCHAR(300)   NULL,
        AiNameBn            NVARCHAR(300)   NULL,
        AiCheckedAt         DATETIME2(3)    NULL,
        ImportedAt          DATETIME2(3)    NOT NULL CONSTRAINT DF_ItemReference_ImportedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_ItemReference PRIMARY KEY CLUSTERED (ItemReferenceId)
    );

    PRINT 'Created dbo.ItemReference.';
END
ELSE
    PRINT 'dbo.ItemReference already exists - skipped.';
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
