
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Promotion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Promotion
    (
        PromotionId   INT             IDENTITY(1,1) NOT NULL,
        AccountId     INT             NOT NULL,
        BranchId      INT             NOT NULL CONSTRAINT DF_Promotion_BranchId DEFAULT (0),

        Name          NVARCHAR(200)   NOT NULL,
        NameBn        NVARCHAR(200)   NULL,
        DiscountType  TINYINT         NOT NULL,
        DiscountValue DECIMAL(18,4)   NOT NULL,
        StartsAt      DATETIME2(3)    NULL,
        EndsAt        DATETIME2(3)    NULL,

        IsActive      BIT             NOT NULL CONSTRAINT DF_Promotion_IsActive  DEFAULT (1),
        IsDeleted     BIT             NOT NULL CONSTRAINT DF_Promotion_IsDeleted DEFAULT (0),
        CreatedAt     DATETIME2(3)    NOT NULL CONSTRAINT DF_Promotion_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy     INT             NOT NULL,
        UpdatedAt     DATETIME2(3)    NULL,
        UpdatedBy     INT             NULL,

        CONSTRAINT PK_Promotion PRIMARY KEY CLUSTERED (PromotionId),
        CONSTRAINT CK_Promotion_DiscountType  CHECK (DiscountType IN (1, 2)),
        CONSTRAINT CK_Promotion_DiscountValue CHECK (DiscountValue > 0)
    );

    PRINT 'Created dbo.Promotion.';
END
ELSE
    PRINT 'dbo.Promotion already exists - skipped.';
GO

IF OBJECT_ID(N'dbo.PromotionItem', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PromotionItem
    (
        PromotionItemId INT             IDENTITY(1,1) NOT NULL,
        PromotionId     INT             NOT NULL,
        AccountId       INT             NOT NULL,
        BranchId        INT             NOT NULL CONSTRAINT DF_PromotionItem_BranchId DEFAULT (0),
        ItemId          INT             NOT NULL,

        CreatedAt       DATETIME2(3)    NOT NULL CONSTRAINT DF_PromotionItem_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy       INT             NOT NULL,

        CONSTRAINT PK_PromotionItem PRIMARY KEY CLUSTERED (PromotionItemId)
    );

    PRINT 'Created dbo.PromotionItem.';
END
ELSE
    PRINT 'dbo.PromotionItem already exists - skipped.';
GO
