
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.PaymentTransaction', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentTransaction
    (
        TransactionId         BIGINT          IDENTITY(1,1) NOT NULL,
        PaymentId             INT             NOT NULL,
        AccountId             INT             NOT NULL,
        BranchId              INT             NOT NULL,

        Type                  TINYINT         NOT NULL,
        Amount                DECIMAL(18,4)   NOT NULL,
        Status                TINYINT         NOT NULL,
        Provider              NVARCHAR(30)    NOT NULL,
        ProviderTransactionId NVARCHAR(100)   NOT NULL,
        Payload               NVARCHAR(MAX)   NULL,

        CreatedAt             DATETIME2(3)    NOT NULL CONSTRAINT DF_PaymentTransaction_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy             INT             NOT NULL,

        CONSTRAINT PK_PaymentTransaction PRIMARY KEY CLUSTERED (TransactionId)
    );

    PRINT 'Created dbo.PaymentTransaction.';
END
ELSE
    PRINT 'dbo.PaymentTransaction already exists - skipped.';
GO
