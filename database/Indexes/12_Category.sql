
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_Category_Account_Slug' AND object_id = OBJECT_ID(N'dbo.Category'))
    CREATE UNIQUE INDEX UQ_Category_Account_Slug
        ON dbo.Category (AccountId, Slug)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_Category_Account_Parent' AND object_id = OBJECT_ID(N'dbo.Category'))
    CREATE INDEX IX_Category_Account_Parent
        ON dbo.Category (AccountId, ParentCategoryId)
        INCLUDE (Name, Slug, ImageUrl, SortOrder, IsActive)
        WHERE IsDeleted = 0;
GO
