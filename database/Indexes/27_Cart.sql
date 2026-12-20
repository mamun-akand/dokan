
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Cart_Customer' AND object_id = OBJECT_ID(N'dbo.Cart'))
    CREATE INDEX IX_Cart_Customer
        ON dbo.Cart (AccountId, CustomerId, Status)
        INCLUDE (CartId, BranchId, WarehouseId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CartItem_Cart' AND object_id = OBJECT_ID(N'dbo.CartItem'))
    CREATE INDEX IX_CartItem_Cart
        ON dbo.CartItem (AccountId, CartId)
        INCLUDE (ItemId, VariantId, Quantity, AddedRate);
GO
