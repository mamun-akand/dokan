
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

UPDATE rp
SET    rp.IsDeleted = 1, rp.IsActive = 0, rp.UpdatedAt = SYSUTCDATETIME(), rp.UpdatedBy = 0
FROM   dbo.RolePermission rp
JOIN   dbo.Role r       ON r.RoleId = rp.RoleId AND r.RoleCode = N'Staff' AND r.IsSystemRole = 1 AND r.IsDeleted = 0
JOIN   dbo.Permission p ON p.PermissionId = rp.PermissionId
WHERE  rp.IsDeleted = 0
  AND  p.PermissionCode IN (N'order.update', N'delivery.update', N'payment.confirm');
PRINT CONCAT('Staff write grants removed: ', @@ROWCOUNT);
GO

INSERT INTO dbo.RolePermission (AccountId, BranchId, RoleId, PermissionId, CreatedBy)
SELECT r.AccountId, 0, r.RoleId, p.PermissionId, 0
FROM   dbo.Role r
JOIN   dbo.Permission p ON p.PermissionCode = N'payment.read' AND p.IsDeleted = 0
WHERE  r.RoleCode = N'Staff' AND r.IsSystemRole = 1 AND r.IsDeleted = 0
  AND  NOT EXISTS (SELECT 1 FROM dbo.RolePermission x WHERE x.RoleId = r.RoleId AND x.PermissionId = p.PermissionId AND x.IsDeleted = 0);
PRINT CONCAT('Staff payment.read added: ', @@ROWCOUNT);
GO
