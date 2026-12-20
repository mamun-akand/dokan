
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
    (N'account.read',       N'Account',   N'View account profile',       N'অ্যাকাউন্ট দেখুন'),
    (N'account.update',     N'Account',   N'Update account profile',     N'অ্যাকাউন্ট হালনাগাদ করুন'),
    (N'account.delete',     N'Account',   N'Delete the account',         N'অ্যাকাউন্ট মুছুন'),

    (N'branch.read',        N'Branch',    N'View branches',              N'শাখা দেখুন'),
    (N'branch.create',      N'Branch',    N'Create a branch',            N'শাখা তৈরি করুন'),
    (N'branch.update',      N'Branch',    N'Update a branch',            N'শাখা হালনাগাদ করুন'),
    (N'branch.delete',      N'Branch',    N'Delete a branch',            N'শাখা মুছুন'),

    (N'warehouse.read',     N'Warehouse', N'View warehouses',            N'গুদাম দেখুন'),
    (N'warehouse.create',   N'Warehouse', N'Create a warehouse',         N'গুদাম তৈরি করুন'),
    (N'warehouse.update',   N'Warehouse', N'Update a warehouse',         N'গুদাম হালনাগাদ করুন'),
    (N'warehouse.delete',   N'Warehouse', N'Delete a warehouse',         N'গুদাম মুছুন'),

    (N'user.read',          N'User',      N'View users',                 N'ব্যবহারকারী দেখুন'),
    (N'user.create',        N'User',      N'Create a user',              N'ব্যবহারকারী তৈরি করুন'),
    (N'user.update',        N'User',      N'Update a user',              N'ব্যবহারকারী হালনাগাদ করুন'),
    (N'user.delete',        N'User',      N'Delete a user',              N'ব্যবহারকারী মুছুন'),
    (N'user.assign-branch', N'User',      N'Assign branches to a user',  N'ব্যবহারকারীকে শাখা বরাদ্দ করুন'),
    (N'user.assign-role',   N'User',      N'Assign roles to a user',     N'ব্যবহারকারীকে ভূমিকা বরাদ্দ করুন'),

    (N'role.read',          N'Role',      N'View roles and permissions', N'ভূমিকা ও অনুমতি দেখুন'),
    (N'role.create',        N'Role',      N'Create a role',              N'ভূমিকা তৈরি করুন'),
    (N'role.update',        N'Role',      N'Update a role',              N'ভূমিকা হালনাগাদ করুন'),
    (N'role.delete',        N'Role',      N'Delete a role',              N'ভূমিকা মুছুন');

INSERT INTO dbo.Permission (AccountId, BranchId, PermissionCode, Module, Name, NameBn, CreatedBy)
SELECT 0, 0, c.PermissionCode, c.Module, c.Name, c.NameBn, 0
FROM   @Catalog c
WHERE  NOT EXISTS (SELECT 1 FROM dbo.Permission p
                   WHERE p.PermissionCode = c.PermissionCode);

DECLARE @Added INT = @@ROWCOUNT;

UPDATE p SET p.NameBn = c.NameBn
FROM   dbo.Permission p
JOIN   @Catalog c ON c.PermissionCode = p.PermissionCode
WHERE  p.NameBn IS NULL;

DECLARE @Total INT = (SELECT COUNT(*) FROM dbo.Permission WHERE IsDeleted = 0);
PRINT CONCAT('Permissions: ', @Added, ' added, ', @Total, ' total.');
GO
