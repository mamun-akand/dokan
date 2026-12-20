
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_Permission_Code' AND object_id = OBJECT_ID(N'dbo.Permission'))
    CREATE UNIQUE INDEX UQ_Permission_Code
        ON dbo.Permission (PermissionCode)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_Permission_Module' AND object_id = OBJECT_ID(N'dbo.Permission'))
    CREATE INDEX IX_Permission_Module
        ON dbo.Permission (Module)
        INCLUDE (PermissionCode, Name)
        WHERE IsDeleted = 0;
GO
