
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Unit', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Unit
    (
        UnitId        INT             IDENTITY(1,1) NOT NULL,
        AccountId     INT             NOT NULL,
        BranchId      INT             NOT NULL CONSTRAINT DF_Unit_BranchId DEFAULT (0),

        Name          NVARCHAR(100)   NOT NULL,
        ShortName     NVARCHAR(20)    NOT NULL,
        DecimalPlaces TINYINT         NOT NULL CONSTRAINT DF_Unit_DecimalPlaces DEFAULT (0),

        IsActive      BIT             NOT NULL CONSTRAINT DF_Unit_IsActive  DEFAULT (1),
        IsDeleted     BIT             NOT NULL CONSTRAINT DF_Unit_IsDeleted DEFAULT (0),
        CreatedAt     DATETIME2(3)    NOT NULL CONSTRAINT DF_Unit_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy     INT             NOT NULL,
        UpdatedAt     DATETIME2(3)    NULL,
        UpdatedBy     INT             NULL,

        CONSTRAINT PK_Unit PRIMARY KEY CLUSTERED (UnitId),
        CONSTRAINT CK_Unit_DecimalPlaces CHECK (DecimalPlaces BETWEEN 0 AND 4)
    );

    PRINT 'Created dbo.Unit.';
END
ELSE
    PRINT 'dbo.Unit already exists - skipped.';
GO
