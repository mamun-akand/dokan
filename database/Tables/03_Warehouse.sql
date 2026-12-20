
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Warehouse', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Warehouse
    (
        WarehouseId   INT             IDENTITY(1,1) NOT NULL,
        AccountId     INT             NOT NULL,
        BranchId      INT             NOT NULL,

        WarehouseCode NVARCHAR(50)    NOT NULL,
        Name          NVARCHAR(200)   NOT NULL,

        AddressLine1  NVARCHAR(250)   NULL,
        AddressLine2  NVARCHAR(250)   NULL,
        City          NVARCHAR(100)   NULL,
        State         NVARCHAR(100)   NULL,
        PostalCode    NVARCHAR(20)    NULL,
        CountryCode   CHAR(2)         NULL,

        IsDefault     BIT             NOT NULL CONSTRAINT DF_Warehouse_IsDefault DEFAULT (0),

        IsActive      BIT             NOT NULL CONSTRAINT DF_Warehouse_IsActive  DEFAULT (1),
        IsDeleted     BIT             NOT NULL CONSTRAINT DF_Warehouse_IsDeleted DEFAULT (0),
        CreatedAt     DATETIME2(3)    NOT NULL CONSTRAINT DF_Warehouse_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy     INT             NOT NULL,
        UpdatedAt     DATETIME2(3)    NULL,
        UpdatedBy     INT             NULL,

        CONSTRAINT PK_Warehouse    PRIMARY KEY CLUSTERED (WarehouseId),
        CONSTRAINT CK_Warehouse_BranchId_NotSentinel CHECK (BranchId > 0)
    );

    PRINT 'Created dbo.Warehouse.';
END
ELSE
    PRINT 'dbo.Warehouse already exists - skipped.';
GO
