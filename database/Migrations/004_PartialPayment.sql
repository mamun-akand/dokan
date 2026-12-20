
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Payment_Status' AND definition NOT LIKE '%6%')
BEGIN
    ALTER TABLE dbo.Payment DROP CONSTRAINT CK_Payment_Status;
    ALTER TABLE dbo.Payment ADD CONSTRAINT CK_Payment_Status CHECK (Status BETWEEN 1 AND 6);
    PRINT 'Payment.Status now allows PartiallyPaid.';
END
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_OrderHeader_PaymentStatus' AND definition NOT LIKE '%6%')
BEGIN
    ALTER TABLE dbo.OrderHeader DROP CONSTRAINT CK_OrderHeader_PaymentStatus;
    ALTER TABLE dbo.OrderHeader ADD CONSTRAINT CK_OrderHeader_PaymentStatus CHECK (PaymentStatus BETWEEN 1 AND 6);
    PRINT 'OrderHeader.PaymentStatus now allows PartiallyPaid.';
END
GO
