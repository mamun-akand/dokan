
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.UserBranch', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserBranch
    (
        UserBranchId  INT             IDENTITY(1,1) NOT NULL,
        UserId        INT             NOT NULL,
        AccountId     INT             NOT NULL,
        BranchId      INT             NOT NULL,

        IsDefault     BIT             NOT NULL CONSTRAINT DF_UserBranch_IsDefault DEFAULT (0),

        IsActive      BIT             NOT NULL CONSTRAINT DF_UserBranch_IsActive  DEFAULT (1),
        IsDeleted     BIT             NOT NULL CONSTRAINT DF_UserBranch_IsDeleted DEFAULT (0),
        CreatedAt     DATETIME2(3)    NOT NULL CONSTRAINT DF_UserBranch_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy     INT             NOT NULL,
        UpdatedAt     DATETIME2(3)    NULL,
        UpdatedBy     INT             NULL,

        CONSTRAINT PK_UserBranch PRIMARY KEY CLUSTERED (UserBranchId)
    );

    PRINT 'Created dbo.UserBranch.';
END
ELSE
    PRINT 'dbo.UserBranch already exists - skipped.';
GO
