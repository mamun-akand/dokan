
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Brand', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Brand
    (
        BrandId     INT             IDENTITY(1,1) NOT NULL,
        AccountId   INT             NOT NULL,
        BranchId    INT             NOT NULL CONSTRAINT DF_Brand_BranchId DEFAULT (0),

        Name        NVARCHAR(200)   NOT NULL,
        Slug        NVARCHAR(200)   NOT NULL,
        Description NVARCHAR(500)   NULL,
        LogoUrl     NVARCHAR(500)   NULL,

        IsActive    BIT             NOT NULL CONSTRAINT DF_Brand_IsActive  DEFAULT (1),
        IsDeleted   BIT             NOT NULL CONSTRAINT DF_Brand_IsDeleted DEFAULT (0),
        CreatedAt   DATETIME2(3)    NOT NULL CONSTRAINT DF_Brand_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy   INT             NOT NULL,
        UpdatedAt   DATETIME2(3)    NULL,
        UpdatedBy   INT             NULL,

        CONSTRAINT PK_Brand PRIMARY KEY CLUSTERED (BrandId)
    );

    PRINT 'Created dbo.Brand.';
END
ELSE
    PRINT 'dbo.Brand already exists - skipped.';
GO
