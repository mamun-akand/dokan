
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.ItemVariant', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ItemVariant
    (
        VariantId       INT             IDENTITY(1,1) NOT NULL,
        AccountId       INT             NOT NULL,
        BranchId        INT             NOT NULL CONSTRAINT DF_ItemVariant_BranchId DEFAULT (0),
        ItemId          INT             NOT NULL,

        VariantName     NVARCHAR(250)   NOT NULL,
        Sku             NVARCHAR(100)   NULL,
        Barcode         NVARCHAR(100)   NULL,

        Attribute1Name  NVARCHAR(50)    NULL,
        Attribute1Value NVARCHAR(100)   NULL,
        Attribute2Name  NVARCHAR(50)    NULL,
        Attribute2Value NVARCHAR(100)   NULL,
        Attribute3Name  NVARCHAR(50)    NULL,
        Attribute3Value NVARCHAR(100)   NULL,

        SellingPrice    DECIMAL(18,4)   NULL,
        PurchasePrice   DECIMAL(18,4)   NULL,

        IsActive        BIT             NOT NULL CONSTRAINT DF_ItemVariant_IsActive  DEFAULT (1),
        IsDeleted       BIT             NOT NULL CONSTRAINT DF_ItemVariant_IsDeleted DEFAULT (0),
        CreatedAt       DATETIME2(3)    NOT NULL CONSTRAINT DF_ItemVariant_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy       INT             NOT NULL,
        UpdatedAt       DATETIME2(3)    NULL,
        UpdatedBy       INT             NULL,

        CONSTRAINT PK_ItemVariant PRIMARY KEY CLUSTERED (VariantId),
        CONSTRAINT CK_ItemVariant_Prices_NotNegative
            CHECK ((SellingPrice IS NULL OR SellingPrice >= 0) AND (PurchasePrice IS NULL OR PurchasePrice >= 0))
    );

    PRINT 'Created dbo.ItemVariant.';
END
ELSE
    PRINT 'dbo.ItemVariant already exists - skipped.';
GO
