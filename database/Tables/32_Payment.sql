
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Payment', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Payment
    (
        PaymentId         INT             IDENTITY(1,1) NOT NULL,
        AccountId         INT             NOT NULL,
        BranchId          INT             NOT NULL,
        OrderHeaderId     INT             NOT NULL,
        CustomerId        INT             NOT NULL,

        Method            TINYINT         NOT NULL,
        Provider          NVARCHAR(30)    NOT NULL,
        Amount            DECIMAL(18,4)   NOT NULL,
        PaidAmount        DECIMAL(18,4)   NOT NULL CONSTRAINT DF_Payment_PaidAmount DEFAULT (0),
        RefundedAmount    DECIMAL(18,4)   NOT NULL CONSTRAINT DF_Payment_RefundedAmount DEFAULT (0),
        Status            TINYINT         NOT NULL CONSTRAINT DF_Payment_Status DEFAULT (1),
        ProviderReference NVARCHAR(100)   NULL,
        PaidAt            DATETIME2(3)    NULL,

        CreatedAt         DATETIME2(3)    NOT NULL CONSTRAINT DF_Payment_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy         INT             NOT NULL,
        UpdatedAt         DATETIME2(3)    NULL,
        UpdatedBy         INT             NULL,

        CONSTRAINT PK_Payment PRIMARY KEY CLUSTERED (PaymentId),
        CONSTRAINT CK_Payment_Status CHECK (Status BETWEEN 1 AND 6)
    );

    PRINT 'Created dbo.Payment.';
END
ELSE
    PRINT 'dbo.Payment already exists - skipped.';
GO
