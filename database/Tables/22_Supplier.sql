
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Supplier', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Supplier
    (
        SupplierId   INT             IDENTITY(1,1) NOT NULL,
        AccountId    INT             NOT NULL,
        BranchId     INT             NOT NULL CONSTRAINT DF_Supplier_BranchId DEFAULT (0),

        Code         NVARCHAR(50)    NOT NULL,
        Name         NVARCHAR(200)   NOT NULL,
        NameBn       NVARCHAR(200)   NULL,
        ContactName  NVARCHAR(150)   NULL,
        Phone        NVARCHAR(30)    NULL,
        Email        NVARCHAR(256)   NULL,
        Address      NVARCHAR(500)   NULL,
        Balance      DECIMAL(18,4)   NOT NULL CONSTRAINT DF_Supplier_Balance DEFAULT (0),

        IsActive     BIT             NOT NULL CONSTRAINT DF_Supplier_IsActive  DEFAULT (1),
        IsDeleted    BIT             NOT NULL CONSTRAINT DF_Supplier_IsDeleted DEFAULT (0),
        CreatedAt    DATETIME2(3)    NOT NULL CONSTRAINT DF_Supplier_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy    INT             NOT NULL,
        UpdatedAt    DATETIME2(3)    NULL,
        UpdatedBy    INT             NULL,

        CONSTRAINT PK_Supplier PRIMARY KEY CLUSTERED (SupplierId)
    );

    PRINT 'Created dbo.Supplier.';
END
ELSE
    PRINT 'dbo.Supplier already exists - skipped.';
GO
