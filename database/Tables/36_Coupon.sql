
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Coupon', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Coupon
    (
        CouponId          INT             IDENTITY(1,1) NOT NULL,
        AccountId         INT             NOT NULL,
        BranchId          INT             NOT NULL CONSTRAINT DF_Coupon_BranchId DEFAULT (0),

        Code              NVARCHAR(50)    NOT NULL,
        Name              NVARCHAR(200)   NOT NULL,
        NameBn            NVARCHAR(200)   NULL,
        DiscountType      TINYINT         NOT NULL,
        DiscountValue     DECIMAL(18,4)   NOT NULL,
        MaxDiscountAmount DECIMAL(18,4)   NULL,
        MinOrderAmount    DECIMAL(18,4)   NOT NULL CONSTRAINT DF_Coupon_MinOrderAmount DEFAULT (0),
        UsageLimit        INT             NULL,
        PerCustomerLimit  INT             NULL,
        UsedCount         INT             NOT NULL CONSTRAINT DF_Coupon_UsedCount DEFAULT (0),
        StartsAt          DATETIME2(3)    NULL,
        EndsAt            DATETIME2(3)    NULL,

        IsActive          BIT             NOT NULL CONSTRAINT DF_Coupon_IsActive  DEFAULT (1),
        IsDeleted         BIT             NOT NULL CONSTRAINT DF_Coupon_IsDeleted DEFAULT (0),
        CreatedAt         DATETIME2(3)    NOT NULL CONSTRAINT DF_Coupon_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy         INT             NOT NULL,
        UpdatedAt         DATETIME2(3)    NULL,
        UpdatedBy         INT             NULL,

        CONSTRAINT PK_Coupon PRIMARY KEY CLUSTERED (CouponId),
        CONSTRAINT CK_Coupon_DiscountType  CHECK (DiscountType IN (1, 2)),
        CONSTRAINT CK_Coupon_DiscountValue CHECK (DiscountValue > 0)
    );

    PRINT 'Created dbo.Coupon.';
END
ELSE
    PRINT 'dbo.Coupon already exists - skipped.';
GO
