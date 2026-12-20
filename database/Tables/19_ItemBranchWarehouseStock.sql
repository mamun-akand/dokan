
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.ItemBranchWarehouseStock', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ItemBranchWarehouseStock
    (
        ItemBranchWarehouseStockId BIGINT        IDENTITY(1,1) NOT NULL,
        AccountId         INT             NOT NULL,
        BranchId          INT             NOT NULL,
        WarehouseId       INT             NOT NULL,
        ItemId            INT             NOT NULL,
        VariantId         INT             NOT NULL CONSTRAINT DF_Stock_VariantId DEFAULT (0),

        Quantity          DECIMAL(18,4)   NOT NULL CONSTRAINT DF_Stock_Quantity         DEFAULT (0),
        ReservedQuantity  DECIMAL(18,4)   NOT NULL CONSTRAINT DF_Stock_ReservedQuantity DEFAULT (0),
        AvailableQuantity AS (Quantity - ReservedQuantity) PERSISTED,
        AverageCost       DECIMAL(18,4)   NOT NULL CONSTRAINT DF_Stock_AverageCost      DEFAULT (0),
        LastMovementAt    DATETIME2(3)    NULL,
        RowVersion        ROWVERSION      NOT NULL,

        CreatedAt         DATETIME2(3)    NOT NULL CONSTRAINT DF_Stock_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy         INT             NOT NULL,
        UpdatedAt         DATETIME2(3)    NULL,
        UpdatedBy         INT             NULL,

        CONSTRAINT PK_ItemBranchWarehouseStock PRIMARY KEY CLUSTERED (ItemBranchWarehouseStockId),
        CONSTRAINT CK_Stock_BranchId_NotSentinel CHECK (BranchId > 0),
        CONSTRAINT CK_Stock_NotNegative          CHECK (Quantity >= 0 AND ReservedQuantity >= 0)
    );

    PRINT 'Created dbo.ItemBranchWarehouseStock.';
END
ELSE
    PRINT 'dbo.ItemBranchWarehouseStock already exists - skipped.';
GO
