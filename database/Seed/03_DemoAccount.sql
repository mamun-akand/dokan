
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

DECLARE @AccountCode  NVARCHAR(50)  = N'NGS';
DECLARE @OwnerEmail   NVARCHAR(256) = N'owner@noakhalistore.com';
DECLARE @OwnerHash    NVARCHAR(500) =
    N'AQAAAAEAAYagAAAAEC9aw2P/UIfrl2WAS7is9is9Uw/+ZpM2UNj5U8Fhp34q9SThrWnQjjujd9YnTsoERg==';


IF NOT EXISTS (SELECT 1 FROM dbo.Account WHERE AccountCode = @AccountCode)
    INSERT INTO dbo.Account
        (AccountCode, Name, NameBn, LegalName, Email, Phone,
         AddressLine1, City, CountryCode, CurrencyCode, TimeZoneId, CreatedBy)
    VALUES
        (@AccountCode, N'Noakhali General Store', N'নোয়াখালী জেনারেল স্টোর', N'Noakhali General Store',
         N'hello@noakhalistore.com', N'+8801711000000',
         N'Joar Shahara Bazar', N'Dhaka', 'BD', 'BDT', N'Asia/Dhaka', 0);

DECLARE @AccountId INT = (SELECT AccountId FROM dbo.Account WHERE AccountCode = @AccountCode);

UPDATE dbo.Account SET NameBn = N'নোয়াখালী জেনারেল স্টোর' WHERE AccountId = @AccountId AND NameBn IS NULL;


IF NOT EXISTS (SELECT 1 FROM dbo.Branch WHERE AccountId = @AccountId AND BranchCode = N'JSB')
    INSERT INTO dbo.Branch (AccountId, BranchCode, Name, NameBn, Phone, AddressLine1, City, CountryCode, IsDefault, CreatedBy)
    VALUES (@AccountId, N'JSB', N'Joar Shahara', N'জোয়ার সাহারা', N'+8801711000001', N'Joar Shahara Bazar', N'Dhaka', 'BD', 1, 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Branch WHERE AccountId = @AccountId AND BranchCode = N'BSD')
    INSERT INTO dbo.Branch (AccountId, BranchCode, Name, NameBn, Phone, AddressLine1, City, CountryCode, IsDefault, CreatedBy)
    VALUES (@AccountId, N'BSD', N'Bashundhara', N'বসুন্ধরা', N'+8801711000002', N'Bashundhara R/A, Block C', N'Dhaka', 'BD', 0, 0);

UPDATE dbo.Branch SET NameBn = N'জোয়ার সাহারা' WHERE AccountId = @AccountId AND BranchCode = N'JSB' AND NameBn IS NULL;
UPDATE dbo.Branch SET NameBn = N'বসুন্ধরা'      WHERE AccountId = @AccountId AND BranchCode = N'BSD' AND NameBn IS NULL;

DECLARE @JoarShaharaId INT = (SELECT BranchId FROM dbo.Branch WHERE AccountId = @AccountId AND BranchCode = N'JSB');
DECLARE @BashundharaId INT = (SELECT BranchId FROM dbo.Branch WHERE AccountId = @AccountId AND BranchCode = N'BSD');


IF NOT EXISTS (SELECT 1 FROM dbo.Warehouse WHERE AccountId = @AccountId AND WarehouseCode = N'JSB-MAIN')
    INSERT INTO dbo.Warehouse (AccountId, BranchId, WarehouseCode, Name, NameBn, AddressLine1, City, CountryCode, IsDefault, CreatedBy)
    VALUES (@AccountId, @JoarShaharaId, N'JSB-MAIN', N'Joar Shahara Store Room', N'জোয়ার সাহারা স্টোর রুম', N'Joar Shahara Bazar', N'Dhaka', 'BD', 1, 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Warehouse WHERE AccountId = @AccountId AND WarehouseCode = N'BSD-MAIN')
    INSERT INTO dbo.Warehouse (AccountId, BranchId, WarehouseCode, Name, NameBn, AddressLine1, City, CountryCode, IsDefault, CreatedBy)
    VALUES (@AccountId, @BashundharaId, N'BSD-MAIN', N'Bashundhara Store Room', N'বসুন্ধরা স্টোর রুম', N'Bashundhara R/A, Block C', N'Dhaka', 'BD', 1, 0);

UPDATE dbo.Warehouse SET NameBn = N'জোয়ার সাহারা স্টোর রুম' WHERE AccountId = @AccountId AND WarehouseCode = N'JSB-MAIN' AND NameBn IS NULL;
UPDATE dbo.Warehouse SET NameBn = N'বসুন্ধরা স্টোর রুম'      WHERE AccountId = @AccountId AND WarehouseCode = N'BSD-MAIN' AND NameBn IS NULL;


INSERT INTO dbo.Role (AccountId, BranchId, RoleCode, Name, Description, IsSystemRole, CreatedBy)
SELECT @AccountId, 0, t.RoleCode, t.Name, t.Description, 1, 0
FROM   dbo.Role t
WHERE  t.AccountId = 0 AND t.IsDeleted = 0
  AND  NOT EXISTS (SELECT 1 FROM dbo.Role x
                   WHERE x.AccountId = @AccountId AND x.RoleCode = t.RoleCode);

INSERT INTO dbo.RolePermission (AccountId, BranchId, RoleId, PermissionId, CreatedBy)
SELECT @AccountId, 0, mine.RoleId, tg.PermissionId, 0
FROM   dbo.Role tmpl
JOIN   dbo.RolePermission tg ON tg.RoleId = tmpl.RoleId AND tg.AccountId = 0 AND tg.IsDeleted = 0
JOIN   dbo.Role mine        ON mine.AccountId = @AccountId AND mine.RoleCode = tmpl.RoleCode AND mine.IsDeleted = 0
WHERE  tmpl.AccountId = 0 AND tmpl.IsDeleted = 0
  AND  NOT EXISTS (SELECT 1 FROM dbo.RolePermission x
                   WHERE x.AccountId    = @AccountId
                     AND x.RoleId       = mine.RoleId
                     AND x.PermissionId = tg.PermissionId);


IF NOT EXISTS (SELECT 1 FROM dbo.[User] WHERE AccountId = @AccountId AND Email = @OwnerEmail)
    INSERT INTO dbo.[User]
        (AccountId, BranchId, UserName, Email, Phone, FullName,
         PasswordHash, UserType, IsEmailConfirmed, CreatedBy)
    VALUES
        (@AccountId, @JoarShaharaId, N'owner', @OwnerEmail, N'+8801711000000', N'Nurul Islam',
         @OwnerHash, 1, 1, 0);

DECLARE @OwnerId INT = (SELECT UserId FROM dbo.[User] WHERE AccountId = @AccountId AND Email = @OwnerEmail);

IF NOT EXISTS (SELECT 1 FROM dbo.UserBranch WHERE AccountId = @AccountId AND UserId = @OwnerId AND BranchId = 0)
    INSERT INTO dbo.UserBranch (UserId, AccountId, BranchId, IsDefault, IsActive, CreatedBy)
    VALUES (@OwnerId, @AccountId, 0, 0, 1, 0);

DECLARE @OwnerRoleId INT =
    (SELECT RoleId FROM dbo.Role WHERE AccountId = @AccountId AND RoleCode = N'AccountOwner' AND IsDeleted = 0);

IF NOT EXISTS (SELECT 1 FROM dbo.UserRole WHERE AccountId = @AccountId AND UserId = @OwnerId AND RoleId = @OwnerRoleId)
    INSERT INTO dbo.UserRole (AccountId, BranchId, UserId, RoleId, IsActive, CreatedBy)
    VALUES (@AccountId, 0, @OwnerId, @OwnerRoleId, 1, 0);


DECLARE @Series TABLE (BranchId INT NOT NULL, SeriesCode NVARCHAR(30) NOT NULL, Prefix NVARCHAR(20) NOT NULL);
INSERT INTO @Series (BranchId, SeriesCode, Prefix) VALUES
    (@JoarShaharaId,    N'ORDER',   N'JSB-ORD-'),
    (@JoarShaharaId,    N'INVOICE', N'JSB-INV-'),
    (@BashundharaId, N'ORDER',   N'BSD-ORD-'),
    (@BashundharaId, N'INVOICE', N'BSD-INV-');

INSERT INTO dbo.NumberSeries (AccountId, BranchId, SeriesCode, Prefix, NextNumber, PaddingLength, ResetPeriod, CreatedBy)
SELECT @AccountId, s.BranchId, s.SeriesCode, s.Prefix, 1, 6, 1, 0
FROM   @Series s
WHERE  NOT EXISTS (SELECT 1 FROM dbo.NumberSeries x
                   WHERE x.AccountId  = @AccountId
                     AND x.BranchId   = s.BranchId
                     AND x.SeriesCode = s.SeriesCode);

PRINT CONCAT('Demo account "Noakhali General Store" ready (AccountId ', @AccountId, ', owner ', @OwnerEmail, ').');
GO
