
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.OrderHeader', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderHeader
    (
        HeaderId                INT             IDENTITY(1,1) NOT NULL,
        AccountId               INT             NOT NULL,
        BranchId                INT             NOT NULL,
        WarehouseId             INT             NOT NULL,
        CustomerId              INT             NOT NULL,

        OrderNo                 NVARCHAR(50)    NOT NULL,
        OrderDate               DATETIME2(3)    NOT NULL CONSTRAINT DF_OrderHeader_OrderDate DEFAULT (SYSUTCDATETIME()),
        Status                  TINYINT         NOT NULL CONSTRAINT DF_OrderHeader_Status DEFAULT (2),

        SubTotal                DECIMAL(18,4)   NOT NULL CONSTRAINT DF_OrderHeader_SubTotal       DEFAULT (0),
        DiscountAmount          DECIMAL(18,4)   NOT NULL CONSTRAINT DF_OrderHeader_DiscountAmount DEFAULT (0),
        CouponId                INT             NULL,
        CouponCode              NVARCHAR(50)    NULL,
        TaxAmount               DECIMAL(18,4)   NOT NULL CONSTRAINT DF_OrderHeader_TaxAmount      DEFAULT (0),
        DeliveryCharge          DECIMAL(18,4)   NOT NULL CONSTRAINT DF_OrderHeader_DeliveryCharge DEFAULT (0),
        TotalAmount             DECIMAL(18,4)   NOT NULL CONSTRAINT DF_OrderHeader_TotalAmount    DEFAULT (0),

        PaymentMethod           TINYINT         NOT NULL CONSTRAINT DF_OrderHeader_PaymentMethod DEFAULT (1),
        PaymentStatus           TINYINT         NOT NULL CONSTRAINT DF_OrderHeader_PaymentStatus DEFAULT (1),

        ShippingName            NVARCHAR(150)   NOT NULL,
        ShippingPhone           NVARCHAR(30)    NOT NULL,
        ShippingAddressLine1    NVARCHAR(250)   NOT NULL,
        ShippingAddressLine2    NVARCHAR(250)   NULL,
        ShippingArea            NVARCHAR(100)   NULL,
        ShippingCity            NVARCHAR(100)   NOT NULL,
        ShippingPostalCode      NVARCHAR(20)    NULL,
        Notes                   NVARCHAR(500)   NULL,

        InventoryHeaderId       INT             NULL,
        ReturnInventoryHeaderId INT             NULL,
        CancelledAt             DATETIME2(3)    NULL,
        CancelReason            NVARCHAR(250)   NULL,
        DeliveredAt             DATETIME2(3)    NULL,

        IsDeleted               BIT             NOT NULL CONSTRAINT DF_OrderHeader_IsDeleted DEFAULT (0),
        CreatedAt               DATETIME2(3)    NOT NULL CONSTRAINT DF_OrderHeader_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy               INT             NOT NULL,
        UpdatedAt               DATETIME2(3)    NULL,
        UpdatedBy               INT             NULL,

        CONSTRAINT PK_OrderHeader PRIMARY KEY CLUSTERED (HeaderId),
        CONSTRAINT CK_OrderHeader_Status        CHECK (Status BETWEEN 1 AND 10),
        CONSTRAINT CK_OrderHeader_PaymentStatus CHECK (PaymentStatus BETWEEN 1 AND 6)
    );

    PRINT 'Created dbo.OrderHeader.';
END
ELSE
    PRINT 'dbo.OrderHeader already exists - skipped.';
GO
