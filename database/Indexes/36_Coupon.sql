
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_Coupon_Account_Code' AND object_id = OBJECT_ID(N'dbo.Coupon'))
    CREATE UNIQUE INDEX UQ_Coupon_Account_Code
        ON dbo.Coupon (AccountId, Code)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CouponUsage_Coupon_Customer' AND object_id = OBJECT_ID(N'dbo.CouponUsage'))
    CREATE INDEX IX_CouponUsage_Coupon_Customer
        ON dbo.CouponUsage (AccountId, CouponId, CustomerId)
        INCLUDE (OrderHeaderId, DiscountAmount);
GO
