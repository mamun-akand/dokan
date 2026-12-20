SET NOCOUNT ON;
GO

-- Where each shop stands, for the shop map and "nearest shop". NULL until the owner places the pin.
IF COL_LENGTH(N'dbo.Branch', N'Latitude') IS NULL
BEGIN
    ALTER TABLE dbo.Branch ADD Latitude DECIMAL(9,6) NULL;
    PRINT 'Added Branch.Latitude.';
END
GO

IF COL_LENGTH(N'dbo.Branch', N'Longitude') IS NULL
BEGIN
    ALTER TABLE dbo.Branch ADD Longitude DECIMAL(9,6) NULL;
    PRINT 'Added Branch.Longitude.';
END
GO
