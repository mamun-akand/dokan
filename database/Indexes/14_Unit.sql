
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_Unit_Account_ShortName' AND object_id = OBJECT_ID(N'dbo.Unit'))
    CREATE UNIQUE INDEX UQ_Unit_Account_ShortName
        ON dbo.Unit (AccountId, ShortName)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_Unit_Account_Name' AND object_id = OBJECT_ID(N'dbo.Unit'))
    CREATE INDEX IX_Unit_Account_Name
        ON dbo.Unit (AccountId, Name)
        INCLUDE (ShortName, DecimalPlaces, IsActive)
        WHERE IsDeleted = 0;
GO
