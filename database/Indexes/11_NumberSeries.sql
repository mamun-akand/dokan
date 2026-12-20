
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_NumberSeries_Account_Branch_Code' AND object_id = OBJECT_ID(N'dbo.NumberSeries'))
    CREATE UNIQUE INDEX UQ_NumberSeries_Account_Branch_Code
        ON dbo.NumberSeries (AccountId, BranchId, SeriesCode)
        WHERE IsDeleted = 0;
GO
