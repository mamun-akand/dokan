
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.CartItem', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CartItem
    (
        CartItemId INT             IDENTITY(1,1) NOT NULL,
        CartId     INT             NOT NULL,
        AccountId  INT             NOT NULL,
        BranchId   INT             NOT NULL,

        ItemId     INT             NOT NULL,
        VariantId  INT             NOT NULL CONSTRAINT DF_CartItem_VariantId DEFAULT (0),
        Quantity   DECIMAL(18,4)   NOT NULL,
        AddedRate  DECIMAL(18,4)   NOT NULL,

        CreatedAt  DATETIME2(3)    NOT NULL CONSTRAINT DF_CartItem_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy  INT             NOT NULL,
        UpdatedAt  DATETIME2(3)    NULL,
        UpdatedBy  INT             NULL,

        CONSTRAINT PK_CartItem PRIMARY KEY CLUSTERED (CartItemId),
        CONSTRAINT CK_CartItem_Quantity CHECK (Quantity > 0)
    );

    PRINT 'Created dbo.CartItem.';
END
ELSE
    PRINT 'dbo.CartItem already exists - skipped.';
GO
