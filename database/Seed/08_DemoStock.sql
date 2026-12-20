
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

DECLARE @AccountId INT = (SELECT AccountId FROM dbo.Account WHERE AccountCode = N'NGS');

IF @AccountId IS NULL
BEGIN
    PRINT 'Demo account not found - skipping demo stock.';
    RETURN;
END


UPDATE dbo.Branch SET DeliveryCharge = 30, FreeDeliveryAbove = 500
WHERE  AccountId = @AccountId AND BranchCode = N'JSB' AND DeliveryCharge = 0;

UPDATE dbo.Branch SET DeliveryCharge = 40, FreeDeliveryAbove = 800
WHERE  AccountId = @AccountId AND BranchCode = N'BSD' AND DeliveryCharge = 0;


DECLARE @Warehouses TABLE (WarehouseId INT, BranchId INT, WarehouseCode NVARCHAR(50));

INSERT INTO @Warehouses
SELECT WarehouseId, BranchId, WarehouseCode
FROM   dbo.Warehouse
WHERE  AccountId = @AccountId AND IsDeleted = 0 AND WarehouseCode IN (N'JSB-MAIN', N'BSD-MAIN');

DECLARE @Lines TABLE (ItemCode NVARCHAR(50), SkuSuffix NVARCHAR(20) NULL, Quantity DECIMAL(18,4));

INSERT INTO @Lines VALUES
    (N'RICE-001', NULL,    60), (N'RICE-001', N'1KG', 80), (N'RICE-001', N'5KG', 40), (N'RICE-001', N'25KG', 6),
    (N'RICE-002', NULL,    50),
    (N'LENT-001', NULL,    70),
    (N'OIL-001',  NULL,    45), (N'OIL-001',  N'1L',  60), (N'OIL-001',  N'2L',  30), (N'OIL-001',  N'5L',   12),
    (N'OIL-002',  NULL,    25),
    (N'SPIC-001', NULL,    90),
    (N'SPIC-002', NULL,    90),
    (N'SUGR-001', NULL,   120),
    (N'SALT-001', NULL,   100),
    (N'TEA-001',  NULL,    40),
    (N'BISC-001', NULL,   150),
    (N'EGG-001',  NULL,    30),
    (N'CLN-001',  NULL,    35),
    (N'CLN-002',  NULL,    28);

DECLARE @WarehouseId INT, @BranchId INT, @HeaderId INT;

DECLARE wh CURSOR LOCAL FAST_FORWARD FOR SELECT WarehouseId, BranchId FROM @Warehouses;
OPEN wh;
FETCH NEXT FROM wh INTO @WarehouseId, @BranchId;

WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.InventoryHeader
                   WHERE AccountId = @AccountId AND WarehouseId = @WarehouseId AND TransactionType = 1 AND IsDeleted = 0)
    BEGIN
        INSERT INTO dbo.InventoryHeader
            (AccountId, BranchId, WarehouseId, TransactionType, ReferenceNo, Status, PostedAt, PostedBy, Remarks, CreatedBy)
        VALUES
            (@AccountId, @BranchId, @WarehouseId, 1, N'OPENING', 2, SYSUTCDATETIME(), 0, N'Demo opening stock', 0);

        SET @HeaderId = SCOPE_IDENTITY();

        INSERT INTO dbo.InventoryRow
            (HeaderId, AccountId, BranchId, WarehouseId, ItemId, VariantId, Quantity, Rate, Amount, Direction, BalanceAfter, CreatedBy)
        SELECT @HeaderId, @AccountId, @BranchId, @WarehouseId, i.ItemId, ISNULL(v.VariantId, 0),
               l.Quantity, ISNULL(v.PurchasePrice, i.PurchasePrice), l.Quantity * ISNULL(v.PurchasePrice, i.PurchasePrice),
               1, l.Quantity, 0
        FROM   @Lines l
        JOIN   dbo.Item i ON i.AccountId = @AccountId AND i.Code = l.ItemCode AND i.IsDeleted = 0
        LEFT   JOIN dbo.ItemVariant v ON v.AccountId = @AccountId AND v.ItemId = i.ItemId AND v.IsDeleted = 0
                                     AND v.Sku = CONCAT(N'SKU-', l.ItemCode, N'-', l.SkuSuffix)
        WHERE  l.SkuSuffix IS NULL OR v.VariantId IS NOT NULL;

        UPDATE h SET TotalQuantity = x.Q, TotalAmount = x.A
        FROM   dbo.InventoryHeader h
        CROSS  APPLY (SELECT SUM(Quantity) Q, SUM(Amount) A FROM dbo.InventoryRow r WHERE r.HeaderId = h.HeaderId AND r.AccountId = @AccountId) x
        WHERE  h.HeaderId = @HeaderId;

        INSERT INTO dbo.ItemBranchWarehouseStock
            (AccountId, BranchId, WarehouseId, ItemId, VariantId, Quantity, AverageCost, LastMovementAt, CreatedBy)
        SELECT r.AccountId, r.BranchId, r.WarehouseId, r.ItemId, r.VariantId, r.Quantity, r.Rate, SYSUTCDATETIME(), 0
        FROM   dbo.InventoryRow r
        WHERE  r.HeaderId = @HeaderId AND r.AccountId = @AccountId
          AND  NOT EXISTS (SELECT 1 FROM dbo.ItemBranchWarehouseStock s
                           WHERE s.AccountId = r.AccountId AND s.BranchId = r.BranchId AND s.WarehouseId = r.WarehouseId
                             AND s.ItemId = r.ItemId AND s.VariantId = r.VariantId);

        PRINT CONCAT('Opening stock posted for warehouse ', @WarehouseId, '.');
    END

    FETCH NEXT FROM wh INTO @WarehouseId, @BranchId;
END

CLOSE wh;
DEALLOCATE wh;


IF NOT EXISTS (SELECT 1 FROM dbo.Coupon WHERE AccountId = @AccountId AND Code = N'WELCOME10' AND IsDeleted = 0)
    INSERT INTO dbo.Coupon (AccountId, BranchId, Code, Name, NameBn, DiscountType, DiscountValue, MaxDiscountAmount, MinOrderAmount, PerCustomerLimit, CreatedBy)
    VALUES (@AccountId, 0, N'WELCOME10', N'10% off your first orders', N'প্রথম অর্ডারে ১০% ছাড়', 1, 10, 100, 300, 3, 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Promotion WHERE AccountId = @AccountId AND Name = N'Tea time' AND IsDeleted = 0)
BEGIN
    INSERT INTO dbo.Promotion (AccountId, BranchId, Name, NameBn, DiscountType, DiscountValue, CreatedBy)
    VALUES (@AccountId, 0, N'Tea time', N'চায়ের সময়', 1, 5, 0);

    DECLARE @PromotionId INT = SCOPE_IDENTITY();

    INSERT INTO dbo.PromotionItem (PromotionId, AccountId, BranchId, ItemId, CreatedBy)
    SELECT @PromotionId, @AccountId, 0, ItemId, 0
    FROM   dbo.Item
    WHERE  AccountId = @AccountId AND Code IN (N'TEA-001', N'BISC-001') AND IsDeleted = 0;
END
GO
