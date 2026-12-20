
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.AccountCategory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AccountCategory
    (
        AccountId   INT          NOT NULL,
        CategoryId  INT          NOT NULL,
        IsActive    BIT          NOT NULL CONSTRAINT DF_AccountCategory_IsActive DEFAULT (1),
        UpdatedAt   DATETIME2(3) NOT NULL CONSTRAINT DF_AccountCategory_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   INT          NOT NULL,

        CONSTRAINT PK_AccountCategory PRIMARY KEY CLUSTERED (AccountId, CategoryId)
    );

    PRINT 'Created dbo.AccountCategory.';
END
ELSE
    PRINT 'dbo.AccountCategory already exists - skipped.';
GO
