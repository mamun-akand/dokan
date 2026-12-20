
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Delivery', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Delivery
    (
        DeliveryId     INT             IDENTITY(1,1) NOT NULL,
        AccountId      INT             NOT NULL,
        BranchId       INT             NOT NULL,
        OrderHeaderId  INT             NOT NULL,
        CustomerId     INT             NOT NULL,

        Status         TINYINT         NOT NULL CONSTRAINT DF_Delivery_Status DEFAULT (1),
        CourierName    NVARCHAR(100)   NULL,
        RiderName      NVARCHAR(100)   NULL,
        RiderPhone     NVARCHAR(30)    NULL,
        TrackingNo     NVARCHAR(100)   NULL,
        ExpectedAt     DATETIME2(3)    NULL,
        DeliveredAt    DATETIME2(3)    NULL,
        Remarks        NVARCHAR(250)   NULL,

        CreatedAt      DATETIME2(3)    NOT NULL CONSTRAINT DF_Delivery_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy      INT             NOT NULL,
        UpdatedAt      DATETIME2(3)    NULL,
        UpdatedBy      INT             NULL,

        CONSTRAINT PK_Delivery PRIMARY KEY CLUSTERED (DeliveryId),
        CONSTRAINT CK_Delivery_Status CHECK (Status BETWEEN 1 AND 7)
    );

    PRINT 'Created dbo.Delivery.';
END
ELSE
    PRINT 'dbo.Delivery already exists - skipped.';
GO
