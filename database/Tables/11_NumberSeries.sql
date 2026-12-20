
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.NumberSeries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NumberSeries
    (
        NumberSeriesId INT             IDENTITY(1,1) NOT NULL,
        AccountId      INT             NOT NULL,
        BranchId       INT             NOT NULL,

        SeriesCode     NVARCHAR(30)    NOT NULL,
        Prefix         NVARCHAR(20)    NULL,
        Suffix         NVARCHAR(20)    NULL,
        NextNumber     BIGINT          NOT NULL CONSTRAINT DF_NumberSeries_NextNumber    DEFAULT (1),
        PaddingLength  TINYINT         NOT NULL CONSTRAINT DF_NumberSeries_PaddingLength DEFAULT (6),

        ResetPeriod    TINYINT         NOT NULL CONSTRAINT DF_NumberSeries_ResetPeriod   DEFAULT (0),
        LastResetAt    DATETIME2(3)    NULL,

        IsActive       BIT             NOT NULL CONSTRAINT DF_NumberSeries_IsActive  DEFAULT (1),
        IsDeleted      BIT             NOT NULL CONSTRAINT DF_NumberSeries_IsDeleted DEFAULT (0),
        CreatedAt      DATETIME2(3)    NOT NULL CONSTRAINT DF_NumberSeries_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy      INT             NOT NULL,
        UpdatedAt      DATETIME2(3)    NULL,
        UpdatedBy      INT             NULL,

        CONSTRAINT PK_NumberSeries PRIMARY KEY CLUSTERED (NumberSeriesId),
        CONSTRAINT CK_NumberSeries_ResetPeriod CHECK (ResetPeriod IN (0, 1, 2))
    );

    PRINT 'Created dbo.NumberSeries.';
END
ELSE
    PRINT 'dbo.NumberSeries already exists - skipped.';
GO
