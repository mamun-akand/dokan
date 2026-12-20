
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Promotion_Account_Active' AND object_id = OBJECT_ID(N'dbo.Promotion'))
    CREATE INDEX IX_Promotion_Account_Active
        ON dbo.Promotion (AccountId, BranchId)
        INCLUDE (PromotionId, DiscountType, DiscountValue, StartsAt, EndsAt, IsActive)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PromotionItem_Item' AND object_id = OBJECT_ID(N'dbo.PromotionItem'))
    CREATE INDEX IX_PromotionItem_Item
        ON dbo.PromotionItem (AccountId, ItemId)
        INCLUDE (PromotionId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PromotionItem_Promotion' AND object_id = OBJECT_ID(N'dbo.PromotionItem'))
    CREATE INDEX IX_PromotionItem_Promotion
        ON dbo.PromotionItem (AccountId, PromotionId)
        INCLUDE (ItemId);
GO
