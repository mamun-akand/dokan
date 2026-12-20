
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Payment_Order' AND object_id = OBJECT_ID(N'dbo.Payment'))
    CREATE INDEX IX_Payment_Order
        ON dbo.Payment (AccountId, OrderHeaderId)
        INCLUDE (PaymentId, Status, Amount, PaidAmount);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Payment_ProviderReference' AND object_id = OBJECT_ID(N'dbo.Payment'))
    CREATE INDEX IX_Payment_ProviderReference
        ON dbo.Payment (Provider, ProviderReference)
        INCLUDE (PaymentId, AccountId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_PaymentTransaction_Provider' AND object_id = OBJECT_ID(N'dbo.PaymentTransaction'))
    CREATE UNIQUE INDEX UQ_PaymentTransaction_Provider
        ON dbo.PaymentTransaction (Provider, ProviderTransactionId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentTransaction_Payment' AND object_id = OBJECT_ID(N'dbo.PaymentTransaction'))
    CREATE INDEX IX_PaymentTransaction_Payment
        ON dbo.PaymentTransaction (AccountId, PaymentId)
        INCLUDE (Type, Amount, Status, CreatedAt);
GO
