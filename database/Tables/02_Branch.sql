
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Branch', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Branch
    (
        BranchId      INT             IDENTITY(1,1) NOT NULL,
        AccountId     INT             NOT NULL,

        BranchCode    NVARCHAR(50)    NOT NULL,
        Name          NVARCHAR(200)   NOT NULL,
        Phone         NVARCHAR(30)    NULL,
        Email         NVARCHAR(150)   NULL,

        AddressLine1  NVARCHAR(250)   NULL,
        AddressLine2  NVARCHAR(250)   NULL,
        City          NVARCHAR(100)   NULL,
        State         NVARCHAR(100)   NULL,
        PostalCode    NVARCHAR(20)    NULL,
        CountryCode   CHAR(2)         NULL,

        IsDefault     BIT             NOT NULL CONSTRAINT DF_Branch_IsDefault DEFAULT (0),

        IsActive      BIT             NOT NULL CONSTRAINT DF_Branch_IsActive  DEFAULT (1),
        IsDeleted     BIT             NOT NULL CONSTRAINT DF_Branch_IsDeleted DEFAULT (0),
        CreatedAt     DATETIME2(3)    NOT NULL CONSTRAINT DF_Branch_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy     INT             NOT NULL,
        UpdatedAt     DATETIME2(3)    NULL,
        UpdatedBy     INT             NULL,

        CONSTRAINT PK_Branch PRIMARY KEY CLUSTERED (BranchId)
    );

    PRINT 'Created dbo.Branch.';
END
ELSE
    PRINT 'dbo.Branch already exists - skipped.';
GO
