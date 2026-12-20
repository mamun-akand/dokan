
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_Brand_Account_Slug' AND object_id = OBJECT_ID(N'dbo.Brand'))
    CREATE UNIQUE INDEX UQ_Brand_Account_Slug
        ON dbo.Brand (AccountId, Slug)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_Brand_Account_Name' AND object_id = OBJECT_ID(N'dbo.Brand'))
    CREATE INDEX IX_Brand_Account_Name
        ON dbo.Brand (AccountId, Name)
        INCLUDE (Slug, LogoUrl, IsActive)
        WHERE IsDeleted = 0;
GO
