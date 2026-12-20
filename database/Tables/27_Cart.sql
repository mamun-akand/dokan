
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Cart', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Cart
    (
        CartId      INT             IDENTITY(1,1) NOT NULL,
        AccountId   INT             NOT NULL,
        BranchId    INT             NOT NULL,
        CustomerId  INT             NOT NULL,
        WarehouseId INT             NOT NULL CONSTRAINT DF_Cart_WarehouseId DEFAULT (0),

        Status      TINYINT         NOT NULL CONSTRAINT DF_Cart_Status DEFAULT (1),
        CouponCode  NVARCHAR(50)    NULL,
        ExpiresAt   DATETIME2(3)    NULL,

        CreatedAt   DATETIME2(3)    NOT NULL CONSTRAINT DF_Cart_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy   INT             NOT NULL,
        UpdatedAt   DATETIME2(3)    NULL,
        UpdatedBy   INT             NULL,

        CONSTRAINT PK_Cart PRIMARY KEY CLUSTERED (CartId),
        CONSTRAINT CK_Cart_Status CHECK (Status BETWEEN 1 AND 3)
    );

    PRINT 'Created dbo.Cart.';
END
ELSE
    PRINT 'dbo.Cart already exists - skipped.';
GO
