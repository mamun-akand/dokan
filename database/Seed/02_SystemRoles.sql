
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO


DECLARE @Roles TABLE
(
    RoleCode    NVARCHAR(50)  NOT NULL PRIMARY KEY,
    Name        NVARCHAR(200) NOT NULL,
    NameBn      NVARCHAR(200) NOT NULL,
    Description NVARCHAR(500) NOT NULL
);

INSERT INTO @Roles (RoleCode, Name, NameBn, Description) VALUES
    (N'AccountOwner',  N'Account Owner',  N'অ্যাকাউন্ট মালিক', N'Full control of the account, including deleting it.'),
    (N'Admin',         N'Administrator',  N'প্রশাসক',          N'Full control except deleting the account.'),
    (N'BranchManager', N'Branch Manager', N'শাখা ব্যবস্থাপক',  N'Runs the branches assigned to the user.'),
    (N'Staff',         N'Staff',          N'কর্মী',            N'Read-only access to the assigned branches.'),
    (N'Customer',      N'Customer',       N'ক্রেতা',           N'Shops the storefront. Access is by ownership, not permission.');

INSERT INTO dbo.Role (AccountId, BranchId, RoleCode, Name, NameBn, Description, IsSystemRole, CreatedBy)
SELECT 0, 0, r.RoleCode, r.Name, r.NameBn, r.Description, 1, 0
FROM   @Roles r
WHERE  NOT EXISTS (SELECT 1 FROM dbo.Role x
                   WHERE x.AccountId = 0 AND x.RoleCode = r.RoleCode);

PRINT CONCAT('System roles: ', @@ROWCOUNT, ' added.');

UPDATE x SET x.NameBn = r.NameBn
FROM   dbo.Role x
JOIN   @Roles r ON r.RoleCode = x.RoleCode
WHERE  x.NameBn IS NULL AND x.IsSystemRole = 1;
GO


DECLARE @Grants TABLE
(
    RoleCode       NVARCHAR(50)  NOT NULL,
    PermissionCode NVARCHAR(100) NOT NULL,
    PRIMARY KEY (RoleCode, PermissionCode)
);

INSERT INTO @Grants (RoleCode, PermissionCode)
SELECT N'AccountOwner', p.PermissionCode
FROM   dbo.Permission p
WHERE  p.IsDeleted = 0;

INSERT INTO @Grants (RoleCode, PermissionCode)
SELECT N'Admin', p.PermissionCode
FROM   dbo.Permission p
WHERE  p.IsDeleted = 0
  AND  p.PermissionCode <> N'account.delete';

INSERT INTO @Grants (RoleCode, PermissionCode) VALUES
    (N'BranchManager', N'account.read'),
    (N'BranchManager', N'branch.read'),
    (N'BranchManager', N'warehouse.read'),
    (N'BranchManager', N'warehouse.create'),
    (N'BranchManager', N'warehouse.update'),
    (N'BranchManager', N'warehouse.delete');

INSERT INTO @Grants (RoleCode, PermissionCode) VALUES
    (N'Staff', N'account.read'),
    (N'Staff', N'branch.read'),
    (N'Staff', N'warehouse.read');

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
