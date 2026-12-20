
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Delivery_Order' AND object_id = OBJECT_ID(N'dbo.Delivery'))
    CREATE INDEX IX_Delivery_Order
        ON dbo.Delivery (AccountId, OrderHeaderId)
        INCLUDE (DeliveryId, Status);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Delivery_Branch_Status' AND object_id = OBJECT_ID(N'dbo.Delivery'))
    CREATE INDEX IX_Delivery_Branch_Status
        ON dbo.Delivery (AccountId, BranchId, Status)
        INCLUDE (OrderHeaderId, RiderName, ExpectedAt);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DeliveryStatusHistory_Delivery' AND object_id = OBJECT_ID(N'dbo.DeliveryStatusHistory'))
    CREATE INDEX IX_DeliveryStatusHistory_Delivery
        ON dbo.DeliveryStatusHistory (AccountId, DeliveryId, CreatedAt)
        INCLUDE (FromStatus, ToStatus, Remarks);
GO
