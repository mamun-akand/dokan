
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Item', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Item
    (
        ItemId           INT             IDENTITY(1,1) NOT NULL,
        AccountId        INT             NOT NULL,
        BranchId         INT             NOT NULL CONSTRAINT DF_Item_BranchId DEFAULT (0),

        CategoryId       INT             NOT NULL CONSTRAINT DF_Item_CategoryId DEFAULT (0),
        BrandId          INT             NOT NULL CONSTRAINT DF_Item_BrandId    DEFAULT (0),
        UnitId           INT             NOT NULL CONSTRAINT DF_Item_UnitId     DEFAULT (0),

        Name             NVARCHAR(250)   NOT NULL,
        Code             NVARCHAR(50)    NOT NULL,
        Sku              NVARCHAR(100)   NULL,
        Barcode          NVARCHAR(100)   NULL,
        ShortDescription NVARCHAR(500)   NULL,
        Description      NVARCHAR(MAX)   NULL,

        PurchasePrice    DECIMAL(18,4)   NOT NULL CONSTRAINT DF_Item_PurchasePrice DEFAULT (0),
        SellingPrice     DECIMAL(18,4)   NOT NULL CONSTRAINT DF_Item_SellingPrice  DEFAULT (0),
        Mrp              DECIMAL(18,4)   NOT NULL CONSTRAINT DF_Item_Mrp           DEFAULT (0),
        TaxPercentage    DECIMAL(9,4)    NOT NULL CONSTRAINT DF_Item_TaxPercentage DEFAULT (0),

        HasVariant       BIT             NOT NULL CONSTRAINT DF_Item_HasVariant       DEFAULT (0),
        IsSellableOnline BIT             NOT NULL CONSTRAINT DF_Item_IsSellableOnline DEFAULT (1),

        ReorderLevel     DECIMAL(18,4)   NOT NULL CONSTRAINT DF_Item_ReorderLevel DEFAULT (0),
        PrimaryImageUrl  NVARCHAR(500)   NULL,

        IsActive         BIT             NOT NULL CONSTRAINT DF_Item_IsActive  DEFAULT (1),
        IsDeleted        BIT             NOT NULL CONSTRAINT DF_Item_IsDeleted DEFAULT (0),
        CreatedAt        DATETIME2(3)    NOT NULL CONSTRAINT DF_Item_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy        INT             NOT NULL,
        UpdatedAt        DATETIME2(3)    NULL,
        UpdatedBy        INT             NULL,

        CONSTRAINT PK_Item PRIMARY KEY CLUSTERED (ItemId),
        CONSTRAINT CK_Item_Prices_NotNegative CHECK (PurchasePrice >= 0 AND SellingPrice >= 0 AND Mrp >= 0),
        CONSTRAINT CK_Item_Tax_Range          CHECK (TaxPercentage >= 0 AND TaxPercentage <= 100)
    );

    PRINT 'Created dbo.Item.';
END
ELSE
    PRINT 'dbo.Item already exists - skipped.';
GO
