
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.ItemPriceHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ItemPriceHistory
    (
        PriceHistoryId   BIGINT          IDENTITY(1,1) NOT NULL,
        AccountId        INT             NOT NULL,
        BranchId         INT             NOT NULL CONSTRAINT DF_ItemPriceHistory_BranchId DEFAULT (0),
        ItemId           INT             NOT NULL,
        VariantId        INT             NOT NULL CONSTRAINT DF_ItemPriceHistory_VariantId DEFAULT (0),

        OldSellingPrice  DECIMAL(18,4)   NULL,
        NewSellingPrice  DECIMAL(18,4)   NOT NULL,
        OldMrp           DECIMAL(18,4)   NULL,
        NewMrp           DECIMAL(18,4)   NULL,
        OldPurchasePrice DECIMAL(18,4)   NULL,
        NewPurchasePrice DECIMAL(18,4)   NULL,
        Source           NVARCHAR(30)    NOT NULL CONSTRAINT DF_ItemPriceHistory_Source DEFAULT (N'manual'),

        ChangedAt        DATETIME2(3)    NOT NULL CONSTRAINT DF_ItemPriceHistory_ChangedAt DEFAULT (SYSUTCDATETIME()),
        ChangedBy        INT             NOT NULL,

        CONSTRAINT PK_ItemPriceHistory PRIMARY KEY CLUSTERED (PriceHistoryId)
    );

    CREATE INDEX IX_ItemPriceHistory_Item ON dbo.ItemPriceHistory (AccountId, ItemId, VariantId, ChangedAt DESC);
END
GO
