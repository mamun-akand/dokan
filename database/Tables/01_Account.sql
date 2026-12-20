
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Account', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Account
    (
        AccountId     INT             IDENTITY(1001,1) NOT NULL,

        AccountCode   NVARCHAR(50)    NOT NULL,
        Name          NVARCHAR(200)   NOT NULL,
        LegalName     NVARCHAR(200)   NULL,
        Email         NVARCHAR(150)   NULL,
        Phone         NVARCHAR(30)    NULL,

        AddressLine1  NVARCHAR(250)   NULL,
        AddressLine2  NVARCHAR(250)   NULL,
        City          NVARCHAR(100)   NULL,
        State         NVARCHAR(100)   NULL,
        PostalCode    NVARCHAR(20)    NULL,
        CountryCode   CHAR(2)         NULL,

        CurrencyCode  CHAR(3)         NOT NULL CONSTRAINT DF_Account_CurrencyCode DEFAULT ('BDT'),
        TimeZoneId    NVARCHAR(100)   NOT NULL CONSTRAINT DF_Account_TimeZoneId   DEFAULT (N'Asia/Dhaka'),
        LogoUrl       NVARCHAR(500)   NULL,

        IsActive      BIT             NOT NULL CONSTRAINT DF_Account_IsActive  DEFAULT (1),
        IsDeleted     BIT             NOT NULL CONSTRAINT DF_Account_IsDeleted DEFAULT (0),
        CreatedAt     DATETIME2(3)    NOT NULL CONSTRAINT DF_Account_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy     INT             NOT NULL,
        UpdatedAt     DATETIME2(3)    NULL,
        UpdatedBy     INT             NULL,

        CONSTRAINT PK_Account PRIMARY KEY CLUSTERED (AccountId)
    );

    PRINT 'Created dbo.Account.';
END
ELSE
    PRINT 'dbo.Account already exists - skipped.';
GO
