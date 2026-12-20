
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PurchaseHeader_Date' AND object_id = OBJECT_ID(N'dbo.PurchaseHeader'))
    CREATE INDEX IX_PurchaseHeader_Date
        ON dbo.PurchaseHeader (AccountId, BranchId, PurchaseDate)
        INCLUDE (SupplierId, Status, TotalAmount)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_PurchaseHeader_No' AND object_id = OBJECT_ID(N'dbo.PurchaseHeader'))
    CREATE UNIQUE INDEX UQ_PurchaseHeader_No
        ON dbo.PurchaseHeader (AccountId, PurchaseNo);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PurchaseRow_Header' AND object_id = OBJECT_ID(N'dbo.PurchaseRow'))
    CREATE INDEX IX_PurchaseRow_Header
        ON dbo.PurchaseRow (AccountId, HeaderId)
        INCLUDE (ItemId, VariantId, Quantity, Rate, LineTotal);
GO
