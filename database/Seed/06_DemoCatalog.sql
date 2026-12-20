
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

DECLARE @AccountId INT = (SELECT AccountId FROM dbo.Account WHERE AccountCode = N'NGS');

IF @AccountId IS NULL
BEGIN
    PRINT 'Demo account not found - skipping demo catalog.';
    RETURN;
END

DECLARE @JoarShaharaId INT = (SELECT BranchId FROM dbo.Branch WHERE AccountId = @AccountId AND BranchCode = N'JSB');


DECLARE @KgId    INT = (SELECT UnitId FROM dbo.Unit WHERE AccountId = 0 AND ShortName = N'kg'  AND IsDeleted = 0);
DECLARE @LitreId INT = (SELECT UnitId FROM dbo.Unit WHERE AccountId = 0 AND ShortName = N'L'   AND IsDeleted = 0);
DECLARE @PktId   INT = (SELECT UnitId FROM dbo.Unit WHERE AccountId = 0 AND ShortName = N'pkt' AND IsDeleted = 0);
DECLARE @PcId    INT = (SELECT UnitId FROM dbo.Unit WHERE AccountId = 0 AND ShortName = N'pc'  AND IsDeleted = 0);
DECLARE @DzId    INT = (SELECT UnitId FROM dbo.Unit WHERE AccountId = 0 AND ShortName = N'dz'  AND IsDeleted = 0);

DECLARE @FreshId     INT = (SELECT BrandId FROM dbo.Brand WHERE AccountId = 0 AND Slug = N'fresh'     AND IsDeleted = 0);
DECLARE @TeerId      INT = (SELECT BrandId FROM dbo.Brand WHERE AccountId = 0 AND Slug = N'teer'      AND IsDeleted = 0);
DECLARE @RupchandaId INT = (SELECT BrandId FROM dbo.Brand WHERE AccountId = 0 AND Slug = N'rupchanda' AND IsDeleted = 0);
DECLARE @RadhuniId   INT = (SELECT BrandId FROM dbo.Brand WHERE AccountId = 0 AND Slug = N'radhuni'   AND IsDeleted = 0);
DECLARE @IspahaniId  INT = (SELECT BrandId FROM dbo.Brand WHERE AccountId = 0 AND Slug = N'ispahani'  AND IsDeleted = 0);
DECLARE @PranId      INT = (SELECT BrandId FROM dbo.Brand WHERE AccountId = 0 AND Slug = N'pran'      AND IsDeleted = 0);

IF @KgId IS NULL OR @PranId IS NULL
BEGIN
    PRINT 'Common grocery templates not found - run Seed/05_GroceryShopTemplates.sql first. Skipping demo catalog.';
    RETURN;
END


DECLARE @Items TABLE
(
    Code               NVARCHAR(50)  NOT NULL PRIMARY KEY,
    CategorySlug       NVARCHAR(200) NOT NULL,
    BrandId            INT           NOT NULL,
    UnitId             INT           NOT NULL,
    Name               NVARCHAR(250) NOT NULL,
    NameBn             NVARCHAR(250) NOT NULL,
    Sku                NVARCHAR(100) NOT NULL,
    ShortDescription   NVARCHAR(500) NOT NULL,
    ShortDescriptionBn NVARCHAR(500) NOT NULL,
    PurchasePrice      DECIMAL(18,4) NOT NULL,
    SellingPrice       DECIMAL(18,4) NOT NULL,
    Mrp                DECIMAL(18,4) NOT NULL,
    TaxPercentage      DECIMAL(9,4)  NOT NULL,
    HasVariant         BIT           NOT NULL,
    IsSellableOnline   BIT           NOT NULL,
    ReorderLevel       DECIMAL(18,4) NOT NULL
);

INSERT INTO @Items VALUES
    (N'RICE-001', N'rice'       , @FreshId,     @PktId,   N'Miniket Rice 5kg',       N'মিনিকেট চাল ৫ কেজি',           N'SKU-RICE-001', N'Fine miniket, cleaned and packed.',           N'মিহি মিনিকেট, পরিষ্কার ও প্যাকেটজাত।',        380, 430,  460, 0, 1, 1, 20),
    (N'RICE-002', N'rice'       , @FreshId,     @KgId,    N'Chinigura Rice',         N'চিনিগুঁড়া চাল',               N'SKU-RICE-002', N'Aromatic small grain, sold loose by weight.', N'সুগন্ধি ছোট দানার চাল, খোলা ওজনে বিক্রি।',     118, 145,  155, 0, 0, 1, 30),
    (N'LENT-001', N'dal'        , @TeerId,      @KgId,    N'Masoor Dal',             N'মসুর ডাল',                     N'SKU-LENT-001', N'Red lentils, sorted and washed.',             N'বাছাই ও ধোয়া লাল মসুর।',                      125, 150,  160, 0, 0, 1, 25),
    (N'OIL-001',  N'cooking-oil', @RupchandaId, @LitreId, N'Soybean Oil',            N'সয়াবিন তেল',                  N'SKU-OIL-001',  N'Fortified soybean oil.',                      N'ভিটামিন সমৃদ্ধ সয়াবিন তেল।',                  158, 175,  185, 0, 1, 1, 40),
    (N'OIL-002',  N'cooking-oil', @TeerId,      @LitreId, N'Mustard Oil 1L',         N'সরিষার তেল ১ লিটার',           N'SKU-OIL-002',  N'Cold-pressed, strong aroma.',                 N'ঘানি ভাঙা, তীব্র ঘ্রাণ।',                      240, 285,  300, 0, 0, 1, 15),
    (N'SPIC-001', N'spices',      @RadhuniId,   @PktId,   N'Turmeric Powder 200g',   N'হলুদ গুঁড়া ২০০ গ্রাম',         N'SKU-SPIC-001', N'Ground turmeric, no added colour.',           N'খাঁটি হলুদ গুঁড়া, রং মেশানো নেই।',            45,  62,   68, 0, 0, 1, 20),
    (N'SPIC-002', N'spices',      @RadhuniId,   @PktId,   N'Chilli Powder 200g',     N'মরিচ গুঁড়া ২০০ গ্রাম',         N'SKU-SPIC-002', N'Medium heat, freshly ground.',                N'মাঝারি ঝাল, তাজা গুঁড়া।',                      70,  95,  100, 0, 0, 1, 20),
    (N'SUGR-001', N'sugar-salt',  @FreshId,     @KgId,    N'Refined Sugar',          N'চিনি',                          N'SKU-SUGR-001', N'White refined sugar, sold by weight.',        N'সাদা পরিশোধিত চিনি, ওজনে বিক্রি।',             105, 125,  132, 0, 0, 1, 30),
    (N'SALT-001', N'sugar-salt',  @TeerId,      @PktId,   N'Iodised Salt 1kg',       N'আয়োডিনযুক্ত লবণ ১ কেজি',       N'SKU-SALT-001', N'Vacuum-dried iodised salt.',                  N'ভ্যাকুয়াম শুকানো আয়োডিনযুক্ত লবণ।',           28,  40,   42, 0, 0, 1, 40),
    (N'TEA-001',  N'tea-coffee',  @IspahaniId,  @PktId,   N'Mirzapore Tea 400g',     N'মির্জাপুর চা ৪০০ গ্রাম',        N'SKU-TEA-001',  N'Strong blend for milk tea.',                  N'দুধ চায়ের জন্য কড়া ব্লেন্ড।',                 190, 230,  250, 5, 0, 1, 15),
    (N'BISC-001', N'biscuits'  ,  @PranId,      @PktId,   N'Energy Biscuits',        N'এনার্জি বিস্কুট',              N'SKU-BISC-001', N'Family pack, glucose biscuits.',              N'ফ্যামিলি প্যাক, গ্লুকোজ বিস্কুট।',              25,  35,   38, 5, 0, 1, 50),
    (N'EGG-001',  N'eggs'      ,  @FreshId,     @DzId,    N'Farm Eggs (Dozen)',      N'ফার্মের ডিম (ডজন)',            N'SKU-EGG-001',  N'Fresh daily. Counter sale only.',             N'প্রতিদিন তাজা। শুধু দোকানে বিক্রি।',            130, 155,  160, 0, 0, 0, 10),
    (N'CLN-001',  N'dishwashing', @PranId,      @PcId,    N'Dish Wash Liquid 500ml', N'ডিশ ওয়াশ লিকুইড ৫০০ মিলি',     N'SKU-CLN-001',  N'Lemon, cuts grease.',                         N'লেবু, তেল-চর্বি কাটে।',                         90, 120,  135, 5, 0, 1, 25),
    (N'CLN-002',  N'detergent-laundry', @PranId,      @PcId,    N'Laundry Detergent 1kg',  N'কাপড় ধোয়ার ডিটারজেন্ট ১ কেজি', N'SKU-CLN-002',  N'Powder detergent for hand wash.',             N'হাতে ধোয়ার পাউডার ডিটারজেন্ট।',               145, 190,  210, 5, 0, 1, 20);

INSERT INTO dbo.Item
    (AccountId, CategoryId, BrandId, UnitId, Name, NameBn, Code, Sku, Barcode, ShortDescription, ShortDescriptionBn,
     PurchasePrice, SellingPrice, Mrp, TaxPercentage, HasVariant, IsSellableOnline, ReorderLevel, PrimaryImageUrl, CreatedBy)
SELECT
    @AccountId,
    (SELECT CategoryId FROM dbo.Category WHERE AccountId = 0 AND Slug = i.CategorySlug AND IsDeleted = 0),
    i.BrandId, i.UnitId, i.Name, i.NameBn, i.Code, i.Sku,
    CONCAT(N'880', RIGHT(N'0000000' + CAST(ABS(CHECKSUM(i.Code)) % 10000000 AS NVARCHAR(10)), 7)),
    i.ShortDescription, i.ShortDescriptionBn, i.PurchasePrice, i.SellingPrice, i.Mrp, i.TaxPercentage,
    i.HasVariant, i.IsSellableOnline, i.ReorderLevel,
    CONCAT(N'https://picsum.photos/seed/', LOWER(i.Code), N'/800/800'),
    0
FROM   @Items i
WHERE  NOT EXISTS (SELECT 1 FROM dbo.Item x
                   WHERE x.AccountId = @AccountId AND x.Code = i.Code AND x.IsDeleted = 0);

PRINT CONCAT('Demo items: ', @@ROWCOUNT, ' added.');


UPDATE x SET x.CategoryId = (SELECT CategoryId FROM dbo.Category WHERE AccountId = 0 AND Slug = i.CategorySlug AND IsDeleted = 0),
             x.BrandId    = i.BrandId,
             x.UnitId     = i.UnitId
FROM   dbo.Item x JOIN @Items i ON i.Code = x.Code
WHERE  x.AccountId = @AccountId AND x.IsDeleted = 0
  AND  (   x.CategoryId IN (SELECT CategoryId FROM dbo.Category WHERE AccountId = @AccountId)
        OR x.BrandId    IN (SELECT BrandId    FROM dbo.Brand    WHERE AccountId = @AccountId)
        OR x.UnitId     IN (SELECT UnitId     FROM dbo.Unit     WHERE AccountId = @AccountId));

IF @@ROWCOUNT > 0
    PRINT 'Demo items moved onto the common categories, brands and units.';

UPDATE dbo.Category SET IsDeleted = 1, IsActive = 0, UpdatedAt = SYSUTCDATETIME(), UpdatedBy = 0
WHERE  AccountId = @AccountId AND IsDeleted = 0
  AND  Slug IN (N'kitchen', N'household', N'rice-grains', N'cooking-oil', N'spices', N'sugar-salt', N'tea-snacks', N'cleaning')
  AND  NOT EXISTS (SELECT 1 FROM dbo.Item i WHERE i.AccountId = @AccountId AND i.CategoryId = Category.CategoryId AND i.IsDeleted = 0)
  AND  NOT EXISTS (SELECT 1 FROM dbo.Category c WHERE c.AccountId = @AccountId AND c.ParentCategoryId = Category.CategoryId AND c.IsDeleted = 0
                                                  AND c.Slug NOT IN (N'rice-grains', N'cooking-oil', N'spices', N'sugar-salt', N'tea-snacks', N'cleaning'));

UPDATE dbo.Brand SET IsDeleted = 1, IsActive = 0, UpdatedAt = SYSUTCDATETIME(), UpdatedBy = 0
WHERE  AccountId = @AccountId AND IsDeleted = 0
  AND  Slug IN (N'fresh', N'teer', N'rupchanda', N'radhuni', N'ispahani', N'pran')
  AND  NOT EXISTS (SELECT 1 FROM dbo.Item i WHERE i.AccountId = @AccountId AND i.BrandId = Brand.BrandId AND i.IsDeleted = 0);

UPDATE dbo.Unit SET IsDeleted = 1, IsActive = 0, UpdatedAt = SYSUTCDATETIME(), UpdatedBy = 0
WHERE  AccountId = @AccountId AND IsDeleted = 0
  AND  ShortName IN (N'kg', N'L', N'pkt', N'pc', N'dz')
  AND  NOT EXISTS (SELECT 1 FROM dbo.Item i WHERE i.AccountId = @AccountId AND i.UnitId = Unit.UnitId AND i.IsDeleted = 0);

UPDATE x SET x.NameBn = i.NameBn, x.ShortDescriptionBn = i.ShortDescriptionBn
FROM   dbo.Item x JOIN @Items i ON i.Code = x.Code
WHERE  x.AccountId = @AccountId AND x.NameBn IS NULL;


DECLARE @Variants TABLE
(
    ItemCode      NVARCHAR(50)  NOT NULL,
    VariantName   NVARCHAR(100) NOT NULL,
    VariantNameBn NVARCHAR(100) NOT NULL,
    SkuSuffix     NVARCHAR(20)  NOT NULL,
    SellingPrice  DECIMAL(18,4) NOT NULL,
    PRIMARY KEY (ItemCode, SkuSuffix)
);

INSERT INTO @Variants VALUES
    (N'RICE-001', N'1 kg',  N'১ কেজি',  N'1KG',  95),
    (N'RICE-001', N'5 kg',  N'৫ কেজি',  N'5KG',  430),
    (N'RICE-001', N'25 kg', N'২৫ কেজি', N'25KG', 2050),
    (N'OIL-001',  N'1 L',   N'১ লিটার', N'1L',   175),
    (N'OIL-001',  N'2 L',   N'২ লিটার', N'2L',   340),
    (N'OIL-001',  N'5 L',   N'৫ লিটার', N'5L',   830);

INSERT INTO dbo.ItemVariant
    (AccountId, ItemId, VariantName, VariantNameBn, Sku, Attribute1Name, Attribute1Value, SellingPrice, IsActive, CreatedBy)
SELECT
    @AccountId, it.ItemId,
    CONCAT(it.Name, N' - ', v.VariantName),
    CONCAT(it.NameBn, N' - ', v.VariantNameBn),
    CONCAT(it.Sku, N'-', v.SkuSuffix),
    N'Pack size', v.VariantName,
    v.SellingPrice,
    1, 0
FROM   @Variants v
JOIN   dbo.Item it ON it.AccountId = @AccountId AND it.Code = v.ItemCode AND it.IsDeleted = 0
WHERE  NOT EXISTS (SELECT 1 FROM dbo.ItemVariant x
                   WHERE x.AccountId = @AccountId AND x.Sku = CONCAT(it.Sku, N'-', v.SkuSuffix) AND x.IsDeleted = 0);

PRINT CONCAT('Demo variants: ', @@ROWCOUNT, ' added.');

UPDATE x SET x.VariantNameBn = CONCAT(it.NameBn, N' - ', v.VariantNameBn)
FROM   dbo.ItemVariant x
JOIN   dbo.Item it ON it.ItemId = x.ItemId AND it.AccountId = @AccountId
JOIN   @Variants v ON v.ItemCode = it.Code AND x.Sku = CONCAT(it.Sku, N'-', v.SkuSuffix)
WHERE  x.AccountId = @AccountId AND x.VariantNameBn IS NULL;


INSERT INTO dbo.ItemImage (AccountId, ItemId, VariantId, ImageUrl, AltText, SortOrder, IsPrimary, IsActive, CreatedBy)
SELECT @AccountId, it.ItemId, 0,
       CONCAT(N'https://picsum.photos/seed/', LOWER(it.Code), N'-', n.N, N'/800/800'),
       it.Name, n.N, CASE WHEN n.N = 1 THEN 1 ELSE 0 END, 1, 0
FROM   dbo.Item it
CROSS  JOIN (VALUES (1), (2), (3)) AS n(N)
WHERE  it.AccountId = @AccountId AND it.IsDeleted = 0
  AND  NOT EXISTS (SELECT 1 FROM dbo.ItemImage x
                   WHERE x.AccountId = @AccountId AND x.ItemId = it.ItemId AND x.SortOrder = n.N AND x.IsDeleted = 0);

PRINT CONCAT('Demo images: ', @@ROWCOUNT, ' added.');


DECLARE @RiceId INT = (SELECT ItemId FROM dbo.Item WHERE AccountId = @AccountId AND Code = N'RICE-001' AND IsDeleted = 0);

IF @JoarShaharaId IS NOT NULL AND @RiceId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.ItemBranchPrice
                   WHERE AccountId = @AccountId AND BranchId = @JoarShaharaId AND ItemId = @RiceId AND VariantId = 0 AND IsDeleted = 0)
BEGIN
    INSERT INTO dbo.ItemBranchPrice (AccountId, BranchId, ItemId, VariantId, SellingPrice, EffectiveFrom, IsActive, CreatedBy)
    VALUES (@AccountId, @JoarShaharaId, @RiceId, 0, 415, DATEADD(DAY, -1, SYSUTCDATETIME()), 1, 0);

    PRINT 'Demo branch price: Joar Shahara override on RICE-001.';
END

PRINT 'Demo catalog ready.';
GO
