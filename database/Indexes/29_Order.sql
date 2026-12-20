
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_OrderHeader_No' AND object_id = OBJECT_ID(N'dbo.OrderHeader'))
    CREATE UNIQUE INDEX UQ_OrderHeader_No
        ON dbo.OrderHeader (AccountId, OrderNo);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrderHeader_Customer' AND object_id = OBJECT_ID(N'dbo.OrderHeader'))
    CREATE INDEX IX_OrderHeader_Customer
        ON dbo.OrderHeader (AccountId, CustomerId, OrderDate)
        INCLUDE (HeaderId, Status, TotalAmount, OrderNo);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrderHeader_Branch_Status' AND object_id = OBJECT_ID(N'dbo.OrderHeader'))
    CREATE INDEX IX_OrderHeader_Branch_Status
        ON dbo.OrderHeader (AccountId, BranchId, Status, OrderDate)
        INCLUDE (HeaderId, CustomerId, TotalAmount, OrderNo)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrderRow_Header' AND object_id = OBJECT_ID(N'dbo.OrderRow'))
    CREATE INDEX IX_OrderRow_Header
        ON dbo.OrderRow (AccountId, HeaderId)
        INCLUDE (ItemId, VariantId, Quantity, Rate, LineTotal);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrderRow_Item' AND object_id = OBJECT_ID(N'dbo.OrderRow'))
    CREATE INDEX IX_OrderRow_Item
        ON dbo.OrderRow (AccountId, BranchId, ItemId, CreatedAt)
        INCLUDE (Quantity, LineTotal);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrderStatusHistory_Header' AND object_id = OBJECT_ID(N'dbo.OrderStatusHistory'))
    CREATE INDEX IX_OrderStatusHistory_Header
        ON dbo.OrderStatusHistory (AccountId, HeaderId, CreatedAt)
        INCLUDE (FromStatus, ToStatus, Remarks, CreatedBy);
GO
