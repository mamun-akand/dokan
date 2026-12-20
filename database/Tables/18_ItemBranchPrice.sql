
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.ItemBranchPrice', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ItemBranchPrice
    (
        ItemBranchPriceId INT             IDENTITY(1,1) NOT NULL,
        AccountId         INT             NOT NULL,
        BranchId          INT             NOT NULL,
        ItemId            INT             NOT NULL,
        VariantId         INT             NOT NULL CONSTRAINT DF_ItemBranchPrice_VariantId DEFAULT (0),

        SellingPrice      DECIMAL(18,4)   NOT NULL,
        PurchasePrice     DECIMAL(18,4)   NULL,

        EffectiveFrom     DATETIME2(3)    NULL,
        EffectiveTo       DATETIME2(3)    NULL,

        IsActive          BIT             NOT NULL CONSTRAINT DF_ItemBranchPrice_IsActive  DEFAULT (1),
        IsDeleted         BIT             NOT NULL CONSTRAINT DF_ItemBranchPrice_IsDeleted DEFAULT (0),
        CreatedAt         DATETIME2(3)    NOT NULL CONSTRAINT DF_ItemBranchPrice_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy         INT             NOT NULL,
        UpdatedAt         DATETIME2(3)    NULL,
        UpdatedBy         INT             NULL,

        CONSTRAINT PK_ItemBranchPrice PRIMARY KEY CLUSTERED (ItemBranchPriceId),
        CONSTRAINT CK_ItemBranchPrice_BranchId_NotSentinel CHECK (BranchId > 0),
        CONSTRAINT CK_ItemBranchPrice_SellingPrice         CHECK (SellingPrice >= 0),
        CONSTRAINT CK_ItemBranchPrice_Window               CHECK (EffectiveTo IS NULL OR EffectiveFrom IS NULL OR EffectiveTo > EffectiveFrom)
    );

    PRINT 'Created dbo.ItemBranchPrice.';
END
ELSE
    PRINT 'dbo.ItemBranchPrice already exists - skipped.';
GO
