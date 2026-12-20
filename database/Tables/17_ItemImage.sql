
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.ItemImage', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ItemImage
    (
        ItemImageId INT             IDENTITY(1,1) NOT NULL,
        AccountId   INT             NOT NULL,
        BranchId    INT             NOT NULL CONSTRAINT DF_ItemImage_BranchId  DEFAULT (0),
        ItemId      INT             NOT NULL,
        VariantId   INT             NOT NULL CONSTRAINT DF_ItemImage_VariantId DEFAULT (0),

        ImageUrl    NVARCHAR(500)   NOT NULL,
        AltText     NVARCHAR(200)   NULL,
        SortOrder   INT             NOT NULL CONSTRAINT DF_ItemImage_SortOrder DEFAULT (0),
        IsPrimary   BIT             NOT NULL CONSTRAINT DF_ItemImage_IsPrimary DEFAULT (0),

        IsActive    BIT             NOT NULL CONSTRAINT DF_ItemImage_IsActive  DEFAULT (1),
        IsDeleted   BIT             NOT NULL CONSTRAINT DF_ItemImage_IsDeleted DEFAULT (0),
        CreatedAt   DATETIME2(3)    NOT NULL CONSTRAINT DF_ItemImage_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy   INT             NOT NULL,
        UpdatedAt   DATETIME2(3)    NULL,
        UpdatedBy   INT             NULL,

        CONSTRAINT PK_ItemImage PRIMARY KEY CLUSTERED (ItemImageId)
    );

    PRINT 'Created dbo.ItemImage.';
END
ELSE
    PRINT 'dbo.ItemImage already exists - skipped.';
GO
