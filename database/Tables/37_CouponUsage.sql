
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.CouponUsage', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CouponUsage
    (
        UsageId        BIGINT          IDENTITY(1,1) NOT NULL,
        CouponId       INT             NOT NULL,
        AccountId      INT             NOT NULL,
        BranchId       INT             NOT NULL,
        CustomerId     INT             NOT NULL,
        OrderHeaderId  INT             NOT NULL,
        DiscountAmount DECIMAL(18,4)   NOT NULL,

        CreatedAt      DATETIME2(3)    NOT NULL CONSTRAINT DF_CouponUsage_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy      INT             NOT NULL,

        CONSTRAINT PK_CouponUsage PRIMARY KEY CLUSTERED (UsageId)
    );

    PRINT 'Created dbo.CouponUsage.';
END
ELSE
    PRINT 'dbo.CouponUsage already exists - skipped.';
GO
