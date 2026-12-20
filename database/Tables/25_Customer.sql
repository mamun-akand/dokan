
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Customer', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Customer
    (
        CustomerId   INT             IDENTITY(1,1) NOT NULL,
        AccountId    INT             NOT NULL,
        BranchId     INT             NOT NULL CONSTRAINT DF_Customer_BranchId DEFAULT (0),
        UserId       INT             NOT NULL CONSTRAINT DF_Customer_UserId   DEFAULT (0),

        Code         NVARCHAR(50)    NOT NULL,
        Name         NVARCHAR(200)   NOT NULL,
        NameBn       NVARCHAR(200)   NULL,
        Email        NVARCHAR(256)   NULL,
        Phone        NVARCHAR(30)    NULL,
        CustomerType TINYINT         NOT NULL CONSTRAINT DF_Customer_CustomerType DEFAULT (1),
        CreditLimit  DECIMAL(18,4)   NOT NULL CONSTRAINT DF_Customer_CreditLimit  DEFAULT (0),
        Balance      DECIMAL(18,4)   NOT NULL CONSTRAINT DF_Customer_Balance      DEFAULT (0),
        EmailInvoices BIT            NOT NULL CONSTRAINT DF_Customer_EmailInvoices DEFAULT (0),

        IsActive     BIT             NOT NULL CONSTRAINT DF_Customer_IsActive  DEFAULT (1),
        IsDeleted    BIT             NOT NULL CONSTRAINT DF_Customer_IsDeleted DEFAULT (0),
        CreatedAt    DATETIME2(3)    NOT NULL CONSTRAINT DF_Customer_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy    INT             NOT NULL,
        UpdatedAt    DATETIME2(3)    NULL,
        UpdatedBy    INT             NULL,

        CONSTRAINT PK_Customer PRIMARY KEY CLUSTERED (CustomerId)
    );

    PRINT 'Created dbo.Customer.';
END
ELSE
    PRINT 'dbo.Customer already exists - skipped.';
GO
