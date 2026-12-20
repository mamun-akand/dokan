
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH(N'dbo.Customer', N'EmailInvoices') IS NULL
BEGIN
    ALTER TABLE dbo.Customer ADD EmailInvoices BIT NOT NULL CONSTRAINT DF_Customer_EmailInvoices DEFAULT (0);
    PRINT 'Customer.EmailInvoices added.';
END
ELSE
    PRINT 'Customer.EmailInvoices already exists - skipped.';
GO
