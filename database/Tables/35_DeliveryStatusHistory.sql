
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.DeliveryStatusHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DeliveryStatusHistory
    (
        HistoryId  BIGINT          IDENTITY(1,1) NOT NULL,
        DeliveryId INT             NOT NULL,
        AccountId  INT             NOT NULL,
        BranchId   INT             NOT NULL,

        FromStatus TINYINT         NOT NULL,
        ToStatus   TINYINT         NOT NULL,
        Remarks    NVARCHAR(250)   NULL,

        CreatedAt  DATETIME2(3)    NOT NULL CONSTRAINT DF_DeliveryStatusHistory_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy  INT             NOT NULL,

        CONSTRAINT PK_DeliveryStatusHistory PRIMARY KEY CLUSTERED (HistoryId)
    );

    PRINT 'Created dbo.DeliveryStatusHistory.';
END
ELSE
    PRINT 'dbo.DeliveryStatusHistory already exists - skipped.';
GO
