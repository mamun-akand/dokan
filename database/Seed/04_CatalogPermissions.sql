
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
    (N'category.read',   N'Category', N'View categories',            N'ক্যাটাগরি দেখুন'),
    (N'category.create', N'Category', N'Create a category',          N'ক্যাটাগরি তৈরি করুন'),
    (N'category.update', N'Category', N'Update a category',          N'ক্যাটাগরি হালনাগাদ করুন'),
    (N'category.delete', N'Category', N'Delete a category',          N'ক্যাটাগরি মুছুন'),

    (N'brand.read',      N'Brand',    N'View brands',                N'ব্র্যান্ড দেখুন'),
    (N'brand.create',    N'Brand',    N'Create a brand',             N'ব্র্যান্ড তৈরি করুন'),
    (N'brand.update',    N'Brand',    N'Update a brand',             N'ব্র্যান্ড হালনাগাদ করুন'),
    (N'brand.delete',    N'Brand',    N'Delete a brand',             N'ব্র্যান্ড মুছুন'),

    (N'unit.read',       N'Unit',     N'View units',                 N'একক দেখুন'),
    (N'unit.create',     N'Unit',     N'Create a unit',              N'একক তৈরি করুন'),
    (N'unit.update',     N'Unit',     N'Update a unit',              N'একক হালনাগাদ করুন'),
    (N'unit.delete',     N'Unit',     N'Delete a unit',              N'একক মুছুন'),

    (N'item.read',       N'Item',     N'View items',                 N'পণ্য দেখুন'),
    (N'item.create',     N'Item',     N'Create an item',             N'পণ্য তৈরি করুন'),
    (N'item.update',     N'Item',     N'Update an item',             N'পণ্য হালনাগাদ করুন'),
    (N'item.delete',     N'Item',     N'Delete an item',             N'পণ্য মুছুন'),
    (N'item.price',      N'Item',     N'Set branch price overrides', N'শাখার মূল্য নির্ধারণ করুন');

INSERT INTO dbo.Permission (AccountId, BranchId, PermissionCode, Module, Name, NameBn, CreatedBy)
SELECT 0, 0, c.PermissionCode, c.Module, c.Name, c.NameBn, 0
FROM   @Catalog c
WHERE  NOT EXISTS (SELECT 1 FROM dbo.Permission p WHERE p.PermissionCode = c.PermissionCode);

PRINT CONCAT('Catalog permissions: ', @@ROWCOUNT, ' added.');

UPDATE p SET p.NameBn = c.NameBn
FROM   dbo.Permission p
JOIN   @Catalog c ON c.PermissionCode = p.PermissionCode
WHERE  p.NameBn IS NULL;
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
  AND  p.Module IN (N'Category', N'Brand', N'Unit', N'Item');

INSERT INTO @Grants (RoleCode, PermissionCode)
SELECT r.RoleCode, p.PermissionCode
FROM   dbo.Permission p
CROSS  JOIN (VALUES (N'BranchManager'), (N'Staff')) AS r(RoleCode)
WHERE  p.IsDeleted = 0
  AND  p.PermissionCode IN (N'category.read', N'brand.read', N'unit.read', N'item.read');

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
