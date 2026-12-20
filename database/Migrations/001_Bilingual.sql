
SET NOCOUNT ON;
GO

IF COL_LENGTH(N'dbo.Account', N'NameBn') IS NULL
    ALTER TABLE dbo.Account ADD NameBn NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'dbo.Branch', N'NameBn') IS NULL
    ALTER TABLE dbo.Branch ADD NameBn NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'dbo.Warehouse', N'NameBn') IS NULL
    ALTER TABLE dbo.Warehouse ADD NameBn NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'dbo.Role', N'NameBn') IS NULL
    ALTER TABLE dbo.Role ADD NameBn NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'dbo.Permission', N'NameBn') IS NULL
    ALTER TABLE dbo.Permission ADD NameBn NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'dbo.Category', N'NameBn') IS NULL
    ALTER TABLE dbo.Category ADD NameBn NVARCHAR(200) NULL, DescriptionBn NVARCHAR(500) NULL;
GO

IF COL_LENGTH(N'dbo.Brand', N'NameBn') IS NULL
    ALTER TABLE dbo.Brand ADD NameBn NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'dbo.Unit', N'NameBn') IS NULL
    ALTER TABLE dbo.Unit ADD NameBn NVARCHAR(100) NULL, ShortNameBn NVARCHAR(20) NULL;
GO

IF COL_LENGTH(N'dbo.Item', N'NameBn') IS NULL
    ALTER TABLE dbo.Item ADD NameBn NVARCHAR(250) NULL, ShortDescriptionBn NVARCHAR(500) NULL, DescriptionBn NVARCHAR(MAX) NULL;
GO

IF COL_LENGTH(N'dbo.ItemVariant', N'VariantNameBn') IS NULL
    ALTER TABLE dbo.ItemVariant ADD VariantNameBn NVARCHAR(250) NULL;
GO

PRINT 'Migration 001_Bilingual applied.';
GO
