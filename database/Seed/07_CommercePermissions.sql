
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO


DECLARE @Catalog TABLE
(
    PermissionCode NVARCHAR(100) NOT NULL PRIMARY KEY,
    Module         NVARCHAR(50)  NOT NULL,
    Name           NVARCHAR(200) NOT NULL,
    NameBn         NVARCHAR(200) NOT NULL
);

INSERT INTO @Catalog (PermissionCode, Module, Name, NameBn) VALUES
    (N'stock.read',        N'Inventory', N'View stock',                   N'মজুদ দেখুন'),
    (N'inventory.read',    N'Inventory', N'View stock movements',         N'মজুদ লেনদেন দেখুন'),
    (N'inventory.post',    N'Inventory', N'Post opening stock, transfers and damage', N'প্রারম্ভিক মজুদ, স্থানান্তর ও ক্ষতি পোস্ট করুন'),
    (N'inventory.adjust',  N'Inventory', N'Adjust stock',                 N'মজুদ সমন্বয় করুন'),

    (N'supplier.read',     N'Purchase',  N'View suppliers',               N'সরবরাহকারী দেখুন'),
    (N'supplier.manage',   N'Purchase',  N'Create and edit suppliers',    N'সরবরাহকারী তৈরি ও সম্পাদনা করুন'),
    (N'purchase.read',     N'Purchase',  N'View purchases',               N'ক্রয় দেখুন'),
    (N'purchase.create',   N'Purchase',  N'Create a purchase',            N'ক্রয় তৈরি করুন'),
    (N'purchase.post',     N'Purchase',  N'Post a purchase to stock',     N'ক্রয় মজুদে পোস্ট করুন'),

    (N'customer.read',     N'Customer',  N'View customers',               N'ক্রেতা দেখুন'),
    (N'customer.manage',   N'Customer',  N'Create and edit customers',    N'ক্রেতা তৈরি ও সম্পাদনা করুন'),

    (N'order.read',        N'Order',     N'View all orders',              N'সব অর্ডার দেখুন'),
    (N'order.update',      N'Order',     N'Move an order through its statuses', N'অর্ডারের অবস্থা পরিবর্তন করুন'),
    (N'order.cancel',      N'Order',     N'Cancel any order',             N'যেকোনো অর্ডার বাতিল করুন'),

    (N'delivery.read',     N'Delivery',  N'View deliveries',              N'ডেলিভারি দেখুন'),
    (N'delivery.update',   N'Delivery',  N'Assign and progress deliveries', N'ডেলিভারি বরাদ্দ ও অগ্রগতি'),

    (N'payment.read',      N'Payment',   N'View payments',                N'পেমেন্ট দেখুন'),
    (N'payment.confirm',   N'Payment',   N'Confirm cash received',        N'নগদ প্রাপ্তি নিশ্চিত করুন'),

    (N'coupon.read',       N'Promotion', N'View coupons and promotions',  N'কুপন ও প্রমোশন দেখুন'),
    (N'coupon.manage',     N'Promotion', N'Create and edit coupons and promotions', N'কুপন ও প্রমোশন তৈরি ও সম্পাদনা'),

    (N'report.read',       N'Report',    N'View reports',                 N'রিপোর্ট দেখুন');

INSERT INTO dbo.Permission (AccountId, BranchId, PermissionCode, Module, Name, NameBn, CreatedBy)
SELECT 0, 0, c.PermissionCode, c.Module, c.Name, c.NameBn, 0
FROM   @Catalog c
WHERE  NOT EXISTS (SELECT 1 FROM dbo.Permission p WHERE p.PermissionCode = c.PermissionCode);

PRINT CONCAT('Commerce permissions: ', @@ROWCOUNT, ' added.');
GO


DECLARE @Grants TABLE
(
    RoleCode       NVARCHAR(50)  NOT NULL,
    PermissionCode NVARCHAR(100) NOT NULL,
    PRIMARY KEY (RoleCode, PermissionCode)
);

INSERT INTO @Grants (RoleCode, PermissionCode)
SELECT r.RoleCode, p.PermissionCode
FROM   dbo.Permission p
CROSS  JOIN (VALUES (N'AccountOwner'), (N'Admin')) AS r(RoleCode)
WHERE  p.IsDeleted = 0
  AND  p.Module IN (N'Inventory', N'Purchase', N'Customer', N'Order', N'Delivery', N'Payment', N'Promotion', N'Report');

INSERT INTO @Grants (RoleCode, PermissionCode)
SELECT N'BranchManager', p.PermissionCode
FROM   dbo.Permission p
WHERE  p.IsDeleted = 0
  AND  p.PermissionCode IN (N'stock.read', N'inventory.read', N'inventory.post', N'inventory.adjust',
                            N'supplier.read', N'purchase.read', N'purchase.create', N'purchase.post',
                            N'customer.read', N'customer.manage',
                            N'order.read', N'order.update', N'order.cancel',
                            N'delivery.read', N'delivery.update',
                            N'payment.read', N'payment.confirm',
                            N'coupon.read', N'report.read');

INSERT INTO @Grants (RoleCode, PermissionCode)
SELECT N'Staff', p.PermissionCode
FROM   dbo.Permission p
WHERE  p.IsDeleted = 0
  AND  p.PermissionCode IN (N'stock.read', N'customer.read', N'order.read',
                            N'delivery.read', N'payment.read');

INSERT INTO @Grants (RoleCode, PermissionCode)
SELECT N'Customer', p.PermissionCode
FROM   dbo.Permission p
WHERE  p.IsDeleted = 0
  AND  p.PermissionCode IN (N'item.read', N'category.read', N'brand.read', N'unit.read');

INSERT INTO dbo.RolePermission (AccountId, BranchId, RoleId, PermissionId, CreatedBy)
SELECT 0, 0, r.RoleId, p.PermissionId, 0
FROM   @Grants g
JOIN   dbo.Role       r ON r.RoleCode       = g.RoleCode       AND r.AccountId = 0 AND r.IsDeleted = 0
JOIN   dbo.Permission p ON p.PermissionCode = g.PermissionCode AND p.IsDeleted = 0
WHERE  NOT EXISTS (SELECT 1 FROM dbo.RolePermission x
                   WHERE x.AccountId    = 0
                     AND x.RoleId       = r.RoleId
                     AND x.PermissionId = p.PermissionId);

PRINT CONCAT('Template grants: ', @@ROWCOUNT, ' added.');
GO


INSERT INTO dbo.RolePermission (AccountId, BranchId, RoleId, PermissionId, CreatedBy)
SELECT mine.AccountId, 0, mine.RoleId, tg.PermissionId, 0
FROM   dbo.Role tmpl
JOIN   dbo.RolePermission tg ON tg.RoleId = tmpl.RoleId AND tg.AccountId = 0 AND tg.IsDeleted = 0
JOIN   dbo.Role mine        ON mine.RoleCode = tmpl.RoleCode AND mine.AccountId <> 0 AND mine.IsDeleted = 0
WHERE  tmpl.AccountId = 0 AND tmpl.IsDeleted = 0
  AND  NOT EXISTS (SELECT 1 FROM dbo.RolePermission x
                   WHERE x.AccountId    = mine.AccountId
                     AND x.RoleId       = mine.RoleId
                     AND x.PermissionId = tg.PermissionId);

PRINT CONCAT('Existing accounts caught up: ', @@ROWCOUNT, ' grants added.');
GO
