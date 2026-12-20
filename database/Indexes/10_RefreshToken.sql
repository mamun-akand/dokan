
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_RefreshToken_TokenHash' AND object_id = OBJECT_ID(N'dbo.RefreshToken'))
    CREATE UNIQUE INDEX UQ_RefreshToken_TokenHash
        ON dbo.RefreshToken (TokenHash)
        INCLUDE (AccountId, BranchId, UserId, ExpiresAt, RevokedAt, ReplacedByTokenHash);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_RefreshToken_Account_User' AND object_id = OBJECT_ID(N'dbo.RefreshToken'))
    CREATE INDEX IX_RefreshToken_Account_User
        ON dbo.RefreshToken (AccountId, UserId)
        INCLUDE (TokenHash, ExpiresAt, RevokedAt);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_RefreshToken_ExpiresAt' AND object_id = OBJECT_ID(N'dbo.RefreshToken'))
    CREATE INDEX IX_RefreshToken_ExpiresAt
        ON dbo.RefreshToken (ExpiresAt);
GO
