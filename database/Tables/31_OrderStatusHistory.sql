
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.OrderStatusHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderStatusHistory
    (
        HistoryId  BIGINT          IDENTITY(1,1) NOT NULL,
        HeaderId   INT             NOT NULL,
        AccountId  INT             NOT NULL,
        BranchId   INT             NOT NULL,

        FromStatus TINYINT         NOT NULL,
        ToStatus   TINYINT         NOT NULL,
        Remarks    NVARCHAR(250)   NULL,

        CreatedAt  DATETIME2(3)    NOT NULL CONSTRAINT DF_OrderStatusHistory_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy  INT             NOT NULL,

        CONSTRAINT PK_OrderStatusHistory PRIMARY KEY CLUSTERED (HistoryId)
    );

    PRINT 'Created dbo.OrderStatusHistory.';
END
ELSE
    PRINT 'dbo.OrderStatusHistory already exists - skipped.';
GO
