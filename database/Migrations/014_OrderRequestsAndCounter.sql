SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Things a customer asked for that the shop does not list ("Olive oil 1 L x 2"). Staff either add them to the
-- order (an item, a quantity, a price) or mark them not available; the customer sees which.
IF OBJECT_ID(N'dbo.OrderRequest', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderRequest
    (
        RequestId   INT             IDENTITY(1,1) NOT NULL,
        HeaderId    INT             NOT NULL,
        AccountId   INT             NOT NULL,
        BranchId    INT             NOT NULL,
        Name        NVARCHAR(200)   NOT NULL,
        Quantity    DECIMAL(18,3)   NOT NULL,
        -- 1 asked, 2 added to the order, 3 not available
        Status      TINYINT         NOT NULL CONSTRAINT DF_OrderRequest_Status DEFAULT (1),
        ItemId      INT             NULL,
        AddedQuantity DECIMAL(18,3) NULL,
        Rate        DECIMAL(18,4)   NULL,
        ResolvedAt  DATETIME2(3)    NULL,
        ResolvedBy  INT             NULL,
        CreatedAt   DATETIME2(3)    NOT NULL CONSTRAINT DF_OrderRequest_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy   INT             NOT NULL,

        CONSTRAINT PK_OrderRequest PRIMARY KEY CLUSTERED (RequestId),
        CONSTRAINT FK_OrderRequest_Header FOREIGN KEY (HeaderId) REFERENCES dbo.OrderHeader (HeaderId),
        CONSTRAINT CK_OrderRequest_Quantity CHECK (Quantity > 0),
        CONSTRAINT CK_OrderRequest_Status CHECK (Status BETWEEN 1 AND 3)
    );

    CREATE INDEX IX_OrderRequest_Header ON dbo.OrderRequest (HeaderId);
    PRINT 'Created dbo.OrderRequest.';
END
ELSE
    PRINT 'dbo.OrderRequest already exists - skipped.';
GO

-- Where an order came from: 1 the app (a customer ordered), 2 the counter (staff rang up a sale).
IF COL_LENGTH(N'dbo.OrderHeader', N'Channel') IS NULL
BEGIN
    ALTER TABLE dbo.OrderHeader ADD Channel TINYINT NOT NULL CONSTRAINT DF_OrderHeader_Channel DEFAULT (1);
    PRINT 'Added OrderHeader.Channel.';
END
GO
