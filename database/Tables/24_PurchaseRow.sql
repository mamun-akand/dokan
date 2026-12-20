
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.PurchaseRow', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PurchaseRow
    (
        RowId          BIGINT          IDENTITY(1,1) NOT NULL,
        HeaderId       INT             NOT NULL,
        AccountId      INT             NOT NULL,
        BranchId       INT             NOT NULL,
        WarehouseId    INT             NOT NULL,

        ItemId         INT             NOT NULL,
        VariantId      INT             NOT NULL CONSTRAINT DF_PurchaseRow_VariantId DEFAULT (0),
        Quantity       DECIMAL(18,4)   NOT NULL,
        Rate           DECIMAL(18,4)   NOT NULL,
        DiscountAmount DECIMAL(18,4)   NOT NULL CONSTRAINT DF_PurchaseRow_DiscountAmount DEFAULT (0),
        TaxPercentage  DECIMAL(9,4)    NOT NULL CONSTRAINT DF_PurchaseRow_TaxPercentage  DEFAULT (0),
        TaxAmount      DECIMAL(18,4)   NOT NULL CONSTRAINT DF_PurchaseRow_TaxAmount      DEFAULT (0),
        LineTotal      DECIMAL(18,4)   NOT NULL CONSTRAINT DF_PurchaseRow_LineTotal      DEFAULT (0),

        CreatedAt      DATETIME2(3)    NOT NULL CONSTRAINT DF_PurchaseRow_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy      INT             NOT NULL,

        CONSTRAINT PK_PurchaseRow PRIMARY KEY CLUSTERED (RowId),
        CONSTRAINT CK_PurchaseRow_Quantity CHECK (Quantity > 0),
        CONSTRAINT CK_PurchaseRow_Rate     CHECK (Rate >= 0)
    );

    PRINT 'Created dbo.PurchaseRow.';
END
ELSE
    PRINT 'dbo.PurchaseRow already exists - skipped.';
GO
