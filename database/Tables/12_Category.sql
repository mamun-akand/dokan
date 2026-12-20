
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Category', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Category
    (
        CategoryId       INT             IDENTITY(1,1) NOT NULL,
        AccountId        INT             NOT NULL,
        BranchId         INT             NOT NULL CONSTRAINT DF_Category_BranchId DEFAULT (0),

        ParentCategoryId INT             NOT NULL CONSTRAINT DF_Category_Parent   DEFAULT (0),

        Name             NVARCHAR(200)   NOT NULL,
        Slug             NVARCHAR(200)   NOT NULL,
        Description      NVARCHAR(500)   NULL,
        ImageUrl         NVARCHAR(500)   NULL,
        SortOrder        INT             NOT NULL CONSTRAINT DF_Category_SortOrder DEFAULT (0),

        IsActive         BIT             NOT NULL CONSTRAINT DF_Category_IsActive  DEFAULT (1),
        IsDeleted        BIT             NOT NULL CONSTRAINT DF_Category_IsDeleted DEFAULT (0),
        CreatedAt        DATETIME2(3)    NOT NULL CONSTRAINT DF_Category_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy        INT             NOT NULL,
        UpdatedAt        DATETIME2(3)    NULL,
        UpdatedBy        INT             NULL,

        CONSTRAINT PK_Category PRIMARY KEY CLUSTERED (CategoryId),
        CONSTRAINT CK_Category_Parent_NotSelf CHECK (ParentCategoryId <> CategoryId)
    );

    PRINT 'Created dbo.Category.';
END
ELSE
    PRINT 'dbo.Category already exists - skipped.';
GO
