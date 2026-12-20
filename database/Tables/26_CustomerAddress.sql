
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.CustomerAddress', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerAddress
    (
        AddressId         INT             IDENTITY(1,1) NOT NULL,
        AccountId         INT             NOT NULL,
        BranchId          INT             NOT NULL CONSTRAINT DF_CustomerAddress_BranchId DEFAULT (0),
        CustomerId        INT             NOT NULL,

        Label             NVARCHAR(50)    NOT NULL,
        RecipientName     NVARCHAR(150)   NOT NULL,
        Phone             NVARCHAR(30)    NOT NULL,
        AddressLine1      NVARCHAR(250)   NOT NULL,
        AddressLine2      NVARCHAR(250)   NULL,
        Area              NVARCHAR(100)   NULL,
        City              NVARCHAR(100)   NOT NULL,
        PostalCode        NVARCHAR(20)    NULL,
        CountryCode       CHAR(2)         NOT NULL CONSTRAINT DF_CustomerAddress_CountryCode DEFAULT ('BD'),
        Latitude          DECIMAL(9,6)    NULL,
        Longitude         DECIMAL(9,6)    NULL,
        IsDefaultShipping BIT             NOT NULL CONSTRAINT DF_CustomerAddress_IsDefaultShipping DEFAULT (0),
        IsDefaultBilling  BIT             NOT NULL CONSTRAINT DF_CustomerAddress_IsDefaultBilling  DEFAULT (0),

        IsActive          BIT             NOT NULL CONSTRAINT DF_CustomerAddress_IsActive  DEFAULT (1),
        IsDeleted         BIT             NOT NULL CONSTRAINT DF_CustomerAddress_IsDeleted DEFAULT (0),
        CreatedAt         DATETIME2(3)    NOT NULL CONSTRAINT DF_CustomerAddress_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy         INT             NOT NULL,
        UpdatedAt         DATETIME2(3)    NULL,
        UpdatedBy         INT             NULL,

        CONSTRAINT PK_CustomerAddress PRIMARY KEY CLUSTERED (AddressId)
    );

    PRINT 'Created dbo.CustomerAddress.';
END
ELSE
    PRINT 'dbo.CustomerAddress already exists - skipped.';
GO
