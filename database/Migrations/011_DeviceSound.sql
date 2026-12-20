SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH(N'dbo.DeviceToken', N'Sound') IS NULL
BEGIN
    ALTER TABLE dbo.DeviceToken ADD Sound NVARCHAR(30) NOT NULL CONSTRAINT DF_DeviceToken_Sound DEFAULT (N'chime');
    PRINT 'DeviceToken.Sound added.';
END
GO
