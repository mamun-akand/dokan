
SET NOCOUNT ON;
GO

IF COL_LENGTH(N'dbo.Branch', N'DeliveryCharge') IS NULL
BEGIN
    ALTER TABLE dbo.Branch ADD DeliveryCharge DECIMAL(18,4) NOT NULL CONSTRAINT DF_Branch_DeliveryCharge DEFAULT (0);
    PRINT 'Added Branch.DeliveryCharge.';
END
GO

IF COL_LENGTH(N'dbo.Branch', N'FreeDeliveryAbove') IS NULL
BEGIN
    ALTER TABLE dbo.Branch ADD FreeDeliveryAbove DECIMAL(18,4) NULL;
    PRINT 'Added Branch.FreeDeliveryAbove.';
END
GO
