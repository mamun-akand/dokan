
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.InventoryHeader', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InventoryHeader
    (
        HeaderId           INT             IDENTITY(1,1) NOT NULL,
        AccountId          INT             NOT NULL,
        BranchId           INT             NOT NULL,
        WarehouseId        INT             NOT NULL,

        TransactionType    TINYINT         NOT NULL,
        TransactionDate    DATETIME2(3)    NOT NULL CONSTRAINT DF_InventoryHeader_TransactionDate DEFAULT (SYSUTCDATETIME()),
        ReferenceNo        NVARCHAR(50)    NULL,
        SourceDocumentType NVARCHAR(30)    NULL,
        SourceHeaderId     INT             NULL,
        CounterHeaderId    INT             NULL,

        TotalQuantity      DECIMAL(18,4)   NOT NULL CONSTRAINT DF_InventoryHeader_TotalQuantity DEFAULT (0),
        TotalAmount        DECIMAL(18,4)   NOT NULL CONSTRAINT DF_InventoryHeader_TotalAmount   DEFAULT (0),
        Reason             NVARCHAR(250)   NULL,
        Remarks            NVARCHAR(500)   NULL,

        Status             TINYINT         NOT NULL CONSTRAINT DF_InventoryHeader_Status DEFAULT (1),
        PostedAt           DATETIME2(3)    NULL,
        PostedBy           INT             NULL,

        IsDeleted          BIT             NOT NULL CONSTRAINT DF_InventoryHeader_IsDeleted DEFAULT (0),
        CreatedAt          DATETIME2(3)    NOT NULL CONSTRAINT DF_InventoryHeader_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy          INT             NOT NULL,
        UpdatedAt          DATETIME2(3)    NULL,
        UpdatedBy          INT             NULL,

        CONSTRAINT PK_InventoryHeader PRIMARY KEY CLUSTERED (HeaderId),
        CONSTRAINT CK_InventoryHeader_Type   CHECK (TransactionType BETWEEN 1 AND 10),
        CONSTRAINT CK_InventoryHeader_Status CHECK (Status BETWEEN 1 AND 3)
    );

    PRINT 'Created dbo.InventoryHeader.';
END
ELSE
    PRINT 'dbo.InventoryHeader already exists - skipped.';
GO
