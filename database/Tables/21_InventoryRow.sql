
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.InventoryRow', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InventoryRow
    (
        RowId        BIGINT          IDENTITY(1,1) NOT NULL,
        HeaderId     INT             NOT NULL,
        AccountId    INT             NOT NULL,
        BranchId     INT             NOT NULL,
        WarehouseId  INT             NOT NULL,

        ItemId       INT             NOT NULL,
        VariantId    INT             NOT NULL CONSTRAINT DF_InventoryRow_VariantId DEFAULT (0),
        Quantity     DECIMAL(18,4)   NOT NULL,
        Rate         DECIMAL(18,4)   NOT NULL CONSTRAINT DF_InventoryRow_Rate DEFAULT (0),
        Amount       DECIMAL(18,4)   NOT NULL CONSTRAINT DF_InventoryRow_Amount DEFAULT (0),
        Direction    SMALLINT        NOT NULL,
        BalanceAfter DECIMAL(18,4)   NULL,
        Remarks      NVARCHAR(250)   NULL,

        CreatedAt    DATETIME2(3)    NOT NULL CONSTRAINT DF_InventoryRow_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy    INT             NOT NULL,

        CONSTRAINT PK_InventoryRow PRIMARY KEY CLUSTERED (RowId),
        CONSTRAINT CK_InventoryRow_Quantity  CHECK (Quantity > 0),
        CONSTRAINT CK_InventoryRow_Direction CHECK (Direction IN (-1, 1))
    );

    PRINT 'Created dbo.InventoryRow.';
END
ELSE
    PRINT 'dbo.InventoryRow already exists - skipped.';
GO
