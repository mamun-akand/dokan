
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.PurchaseHeader', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PurchaseHeader
    (
        HeaderId          INT             IDENTITY(1,1) NOT NULL,
        AccountId         INT             NOT NULL,
        BranchId          INT             NOT NULL,
        WarehouseId       INT             NOT NULL,
        SupplierId        INT             NOT NULL,

        PurchaseNo        NVARCHAR(50)    NOT NULL,
        PurchaseDate      DATETIME2(3)    NOT NULL CONSTRAINT DF_PurchaseHeader_PurchaseDate DEFAULT (SYSUTCDATETIME()),
        SupplierInvoiceNo NVARCHAR(50)    NULL,

        SubTotal          DECIMAL(18,4)   NOT NULL CONSTRAINT DF_PurchaseHeader_SubTotal       DEFAULT (0),
        DiscountAmount    DECIMAL(18,4)   NOT NULL CONSTRAINT DF_PurchaseHeader_DiscountAmount DEFAULT (0),
        TaxAmount         DECIMAL(18,4)   NOT NULL CONSTRAINT DF_PurchaseHeader_TaxAmount      DEFAULT (0),
        TotalAmount       DECIMAL(18,4)   NOT NULL CONSTRAINT DF_PurchaseHeader_TotalAmount    DEFAULT (0),
        PaidAmount        DECIMAL(18,4)   NOT NULL CONSTRAINT DF_PurchaseHeader_PaidAmount     DEFAULT (0),
        PaymentStatus     TINYINT         NOT NULL CONSTRAINT DF_PurchaseHeader_PaymentStatus  DEFAULT (1),

        Status            TINYINT         NOT NULL CONSTRAINT DF_PurchaseHeader_Status DEFAULT (1),
        InventoryHeaderId INT             NULL,
        PostedAt          DATETIME2(3)    NULL,
        PostedBy          INT             NULL,
        Remarks           NVARCHAR(500)   NULL,

        IsDeleted         BIT             NOT NULL CONSTRAINT DF_PurchaseHeader_IsDeleted DEFAULT (0),
        CreatedAt         DATETIME2(3)    NOT NULL CONSTRAINT DF_PurchaseHeader_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy         INT             NOT NULL,
        UpdatedAt         DATETIME2(3)    NULL,
        UpdatedBy         INT             NULL,

        CONSTRAINT PK_PurchaseHeader PRIMARY KEY CLUSTERED (HeaderId),
        CONSTRAINT CK_PurchaseHeader_Status CHECK (Status BETWEEN 1 AND 3)
    );

    PRINT 'Created dbo.PurchaseHeader.';
END
ELSE
    PRINT 'dbo.PurchaseHeader already exists - skipped.';
GO
