
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.OrderRow', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderRow
    (
        RowId          BIGINT          IDENTITY(1,1) NOT NULL,
        HeaderId       INT             NOT NULL,
        AccountId      INT             NOT NULL,
        BranchId       INT             NOT NULL,
        WarehouseId    INT             NOT NULL,

        ItemId         INT             NOT NULL,
        VariantId      INT             NOT NULL CONSTRAINT DF_OrderRow_VariantId DEFAULT (0),
        ItemName       NVARCHAR(250)   NOT NULL,
        ItemNameBn     NVARCHAR(250)   NULL,
        VariantName    NVARCHAR(250)   NULL,
        VariantNameBn  NVARCHAR(250)   NULL,
        ImageUrl       NVARCHAR(500)   NULL,

        Quantity       DECIMAL(18,4)   NOT NULL,
        Rate           DECIMAL(18,4)   NOT NULL,
        Mrp            DECIMAL(18,4)   NOT NULL CONSTRAINT DF_OrderRow_Mrp DEFAULT (0),
        LineAmount     DECIMAL(18,4)   NOT NULL,
        DiscountAmount DECIMAL(18,4)   NOT NULL CONSTRAINT DF_OrderRow_DiscountAmount DEFAULT (0),
        PromotionId    INT             NULL,
        TaxPercentage  DECIMAL(9,4)    NOT NULL CONSTRAINT DF_OrderRow_TaxPercentage  DEFAULT (0),
        TaxAmount      DECIMAL(18,4)   NOT NULL CONSTRAINT DF_OrderRow_TaxAmount      DEFAULT (0),
        LineTotal      DECIMAL(18,4)   NOT NULL,

        CreatedAt      DATETIME2(3)    NOT NULL CONSTRAINT DF_OrderRow_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy      INT             NOT NULL,

        CONSTRAINT PK_OrderRow PRIMARY KEY CLUSTERED (RowId),
        CONSTRAINT CK_OrderRow_Quantity CHECK (Quantity > 0)
    );

    PRINT 'Created dbo.OrderRow.';
END
ELSE
    PRINT 'dbo.OrderRow already exists - skipped.';
GO
