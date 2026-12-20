
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

DECLARE @AccountId INT = 0;


DECLARE @Units TABLE (Name NVARCHAR(100), NameBn NVARCHAR(100), ShortName NVARCHAR(20), ShortNameBn NVARCHAR(20), DecimalPlaces TINYINT);
INSERT INTO @Units VALUES
    (N'Piece',                N'পিস',          N'pc',   N'পিস',     0),
    (N'Kilogram',             N'কিলোগ্রাম',    N'kg',   N'কেজি',    3),
    (N'Gram',                 N'গ্রাম',        N'g',    N'গ্রাম',   0),
    (N'Litre',                N'লিটার',        N'L',    N'লিটার',   2),
    (N'Millilitre',           N'মিলিলিটার',    N'ml',   N'মিলি',    0),
    (N'Packet',               N'প্যাকেট',      N'pkt',  N'প্যাকেট', 0),
    (N'Sachet',               N'মিনি প্যাক',   N'sct',  N'মিনি',    0),
    (N'Bottle',               N'বোতল',         N'btl',  N'বোতল',    0),
    (N'Can',                  N'ক্যান',        N'can',  N'ক্যান',   0),
    (N'Jar',                  N'জার',          N'jar',  N'জার',     0),
    (N'Box',                  N'বক্স',         N'box',  N'বক্স',    0),
    (N'Carton',               N'কার্টন',       N'ctn',  N'কার্টন',  0),
    (N'Sack',                 N'বস্তা',        N'sack', N'বস্তা',   0),
    (N'Roll',                 N'রোল',          N'roll', N'রোল',     0),
    (N'Bundle',               N'আঁটি',         N'bdl',  N'আঁটি',    0),
    (N'Pair',                 N'জোড়া',        N'pr',   N'জোড়া',   0),
    (N'Hali (4 pieces)',      N'হালি',         N'hali', N'হালি',    0),
    (N'Dozen',                N'ডজন',          N'dz',   N'ডজন',     0),
    (N'Tray (30 eggs)',       N'ট্রে',         N'tray', N'ট্রে',    0),
    (N'Pon (80 pieces)',      N'পোন',          N'pon',  N'পোন',     0),
    (N'Maund (40 kg)',        N'মণ',           N'mon',  N'মণ',      2);

INSERT INTO dbo.Unit (AccountId, BranchId, Name, NameBn, ShortName, ShortNameBn, DecimalPlaces, CreatedBy)
SELECT @AccountId, 0, u.Name, u.NameBn, u.ShortName, u.ShortNameBn, u.DecimalPlaces, 0
FROM   @Units u
WHERE  NOT EXISTS (SELECT 1 FROM dbo.Unit x
                   WHERE x.AccountId = @AccountId AND x.ShortName = u.ShortName AND x.IsDeleted = 0);

UPDATE x SET x.NameBn = u.NameBn, x.ShortNameBn = u.ShortNameBn
FROM   dbo.Unit x JOIN @Units u ON u.ShortName = x.ShortName
WHERE  x.AccountId = @AccountId AND x.IsDeleted = 0 AND x.NameBn IS NULL;


DECLARE @Brands TABLE (Name NVARCHAR(200), NameBn NVARCHAR(200), Slug NVARCHAR(200));
INSERT INTO @Brands VALUES
    (N'Loose / Unbranded', N'খোলা / ব্র্যান্ডবিহীন', N'unbranded'),
    (N'Pran',              N'প্রাণ',            N'pran'),
    (N'ACI',               N'এসিআই',            N'aci'),
    (N'Fresh',             N'ফ্রেশ',            N'fresh'),
    (N'Teer',              N'তীর',              N'teer'),
    (N'Rupchanda',         N'রূপচাঁদা',         N'rupchanda'),
    (N'Radhuni',           N'রাঁধুনী',          N'radhuni'),
    (N'Bashundhara',       N'বসুন্ধরা',         N'bashundhara'),
    (N'Pusti',             N'পুষ্টি',           N'pusti'),
    (N'Chashi',            N'চাষী',             N'chashi'),
    (N'Molla Salt',        N'মোল্লা সল্ট',      N'molla-salt'),
    (N'Ahmed',             N'আহমেদ',            N'ahmed'),
    (N'Parachute',         N'প্যারাসুট',        N'parachute'),
    (N'Milk Vita',         N'মিল্ক ভিটা',       N'milk-vita'),
    (N'Aarong',            N'আড়ং',             N'aarong'),
    (N'Nido',              N'নিডো',             N'nido'),
    (N'Dano',              N'ডানো',             N'dano'),
    (N'Marks',             N'মার্কস',           N'marks'),
    (N'Star Ship',         N'স্টার শিপ',        N'star-ship'),
    (N'Cerelac',           N'সেরেলাক',          N'cerelac'),
    (N'Horlicks',          N'হরলিক্স',          N'horlicks'),
    (N'Pampers',           N'প্যাম্পার্স',      N'pampers'),
    (N'Huggies',           N'হাগিস',            N'huggies'),
    (N'Nestlé',            N'নেসলে',            N'nestle'),
    (N'Maggi',             N'ম্যাগি',           N'maggi'),
    (N'Olympic',           N'অলিম্পিক',         N'olympic'),
    (N'Danish',            N'ড্যানিশ',          N'danish'),
    (N'Ruchi',             N'রুচি',             N'ruchi'),
    (N'Bombay Sweets',     N'বোম্বে সুইটস',     N'bombay-sweets'),
    (N'Kolson',            N'কলসন',             N'kolson'),
    (N'Cocola',            N'কোকোলা',           N'cocola'),
    (N'Kazi Farms',        N'কাজী ফার্মস',      N'kazi-farms'),
    (N'Bengal Meat',       N'বেঙ্গল মিট',       N'bengal-meat'),
    (N'Golden Harvest',    N'গোল্ডেন হারভেস্ট', N'golden-harvest'),
    (N'Igloo',             N'ইগলু',             N'igloo'),
    (N'Ispahani',          N'ইস্পাহানি',        N'ispahani'),
    (N'Akij',              N'আকিজ',             N'akij'),
    (N'Coca-Cola',         N'কোকা-কোলা',        N'coca-cola'),
    (N'Pepsi',             N'পেপসি',            N'pepsi'),
    (N'Mum',               N'মাম',              N'mum'),
    (N'Lux',               N'লাক্স',            N'lux'),
    (N'Lifebuoy',          N'লাইফবয়',          N'lifebuoy'),
    (N'Dettol',            N'ডেটল',             N'dettol'),
    (N'Savlon',            N'স্যাভলন',          N'savlon'),
    (N'Meril',             N'মেরিল',            N'meril'),
    (N'Keya',              N'কেয়া',            N'keya'),
    (N'Tibet',             N'তিব্বত',           N'tibet'),
    (N'Pepsodent',         N'পেপসোডেন্ট',       N'pepsodent'),
    (N'Close Up',          N'ক্লোজ আপ',         N'close-up'),
    (N'Sunsilk',           N'সানসিল্ক',         N'sunsilk'),
    (N'Senora',            N'সেনোরা',           N'senora'),
    (N'Surf Excel',        N'সার্ফ এক্সেল',     N'surf-excel'),
    (N'Rin',               N'রিন',              N'rin'),
    (N'Wheel',             N'হুইল',             N'wheel'),
    (N'Vim',               N'ভিম',              N'vim'),
    (N'Harpic',            N'হারপিক',           N'harpic'),
    (N'Mortein',           N'মর্টিন',           N'mortein');

INSERT INTO dbo.Brand (AccountId, BranchId, Name, NameBn, Slug, CreatedBy)
SELECT @AccountId, 0, b.Name, b.NameBn, b.Slug, 0
FROM   @Brands b
WHERE  NOT EXISTS (SELECT 1 FROM dbo.Brand x
                   WHERE x.AccountId = @AccountId AND x.Slug = b.Slug AND x.IsDeleted = 0);

UPDATE x SET x.NameBn = b.NameBn
FROM   dbo.Brand x JOIN @Brands b ON b.Slug = x.Slug
WHERE  x.AccountId = @AccountId AND x.IsDeleted = 0 AND x.NameBn IS NULL;


DECLARE @Categories TABLE (ParentSlug NVARCHAR(200) NULL, Name NVARCHAR(200), NameBn NVARCHAR(200), Slug NVARCHAR(200), SortOrder INT);
INSERT INTO @Categories VALUES
    (NULL,                  N'Rice, Dal & Grains',        N'চাল, ডাল ও শস্য',            N'rice-dal-grains',       1),
    (N'rice-dal-grains',    N'Rice',                      N'চাল',                        N'rice',                  1),
    (N'rice-dal-grains',    N'Dal & Lentils',             N'ডাল',                        N'dal',                   2),
    (N'rice-dal-grains',    N'Flour, Atta & Suji',        N'আটা, ময়দা ও সুজি',          N'flour-suji',            3),
    (N'rice-dal-grains',    N'Muri & Chira',              N'মুড়ি ও চিড়া',              N'muri-chira',            4),
    (NULL,                  N'Cooking Essentials',        N'রান্নার উপকরণ',              N'cooking-essentials',    2),
    (N'cooking-essentials', N'Cooking Oil',               N'রান্নার তেল',                N'cooking-oil',           1),
    (N'cooking-essentials', N'Ghee & Butter',             N'ঘি ও মাখন',                  N'ghee-butter',           2),
    (N'cooking-essentials', N'Spices & Masala',           N'মসলা',                       N'spices',                3),
    (N'cooking-essentials', N'Sugar & Salt',              N'চিনি ও লবণ',                 N'sugar-salt',            4),
    (N'cooking-essentials', N'Sauce, Pickle & Chutney',   N'সস, আচার ও চাটনি',           N'sauce-pickle',          5),
    (N'cooking-essentials', N'Noodles & Pasta',           N'নুডলস ও পাস্তা',             N'noodles-pasta',         6),
    (N'cooking-essentials', N'Semai & Dessert Mix',       N'সেমাই ও মিষ্টান্ন মিক্স',    N'semai-dessert-mix',     7),
    (NULL,                  N'Fresh Vegetables & Fruits', N'তাজা সবজি ও ফল',             N'fresh-produce',         3),
    (N'fresh-produce',      N'Vegetables',                N'সবজি',                       N'vegetables',            1),
    (N'fresh-produce',      N'Leafy Greens',              N'শাক',                        N'leafy-greens',          2),
    (N'fresh-produce',      N'Onion, Garlic & Ginger',    N'পেঁয়াজ, রসুন ও আদা',        N'onion-garlic-ginger',   3),
    (N'fresh-produce',      N'Potato',                    N'আলু',                        N'potato',                4),
    (N'fresh-produce',      N'Fruits',                    N'ফল',                         N'fruits',                5),
    (NULL,                  N'Fish, Meat & Eggs',         N'মাছ, মাংস ও ডিম',            N'fish-meat-eggs',        4),
    (N'fish-meat-eggs',     N'Fish',                      N'মাছ',                        N'fish',                  1),
    (N'fish-meat-eggs',     N'Dried Fish (Shutki)',       N'শুঁটকি',                     N'dried-fish',            2),
    (N'fish-meat-eggs',     N'Chicken',                   N'মুরগি',                      N'chicken',               3),
    (N'fish-meat-eggs',     N'Beef & Mutton',             N'গরু ও খাসির মাংস',           N'beef-mutton',           4),
    (N'fish-meat-eggs',     N'Eggs',                      N'ডিম',                        N'eggs',                  5),
    (NULL,                  N'Dairy',                     N'দুগ্ধজাত পণ্য',              N'dairy',                 5),
    (N'dairy',              N'Liquid Milk',               N'তরল দুধ',                    N'milk',                  1),
    (N'dairy',              N'Milk Powder',               N'গুঁড়া দুধ',                 N'milk-powder',           2),
    (N'dairy',              N'Condensed Milk',            N'কনডেন্সড মিল্ক',             N'condensed-milk',        3),
    (N'dairy',              N'Yogurt, Cheese & Paneer',   N'দই, চিজ ও পনির',             N'yogurt-cheese',         4),
    (N'dairy',              N'Ice Cream',                 N'আইসক্রিম',                   N'ice-cream',             5),
    (NULL,                  N'Bakery & Snacks',           N'বেকারি ও নাস্তা',            N'bakery-snacks',         6),
    (N'bakery-snacks',      N'Biscuits & Cookies',        N'বিস্কুট',                    N'biscuits',              1),
    (N'bakery-snacks',      N'Bread, Bun & Cake',         N'পাউরুটি, বান ও কেক',         N'bread-cake',            2),
    (N'bakery-snacks',      N'Chips & Chanachur',         N'চিপস ও চানাচুর',             N'chips-chanachur',       3),
    (N'bakery-snacks',      N'Chocolate & Candy',         N'চকলেট ও ক্যান্ডি',           N'chocolate-candy',       4),
    (N'bakery-snacks',      N'Nuts & Dry Fruits',         N'বাদাম ও শুকনো ফল',           N'nuts-dry-fruits',       5),
    (NULL,                  N'Beverages',                 N'পানীয়',                     N'beverages',             7),
    (N'beverages',          N'Tea & Coffee',              N'চা ও কফি',                   N'tea-coffee',            1),
    (N'beverages',          N'Soft Drinks',               N'কোমল পানীয়',                N'soft-drinks',           2),
    (N'beverages',          N'Juice & Energy Drinks',     N'জুস ও এনার্জি ড্রিংকস',      N'juice-drinks',          3),
    (N'beverages',          N'Drinking Water',            N'খাবার পানি',                 N'drinking-water',        4),
    (N'beverages',          N'Health Drinks',             N'হেলথ ড্রিংকস',               N'health-drinks',         5),
    (NULL,                  N'Frozen & Ready Food',       N'ফ্রোজেন ও রেডি ফুড',         N'frozen-ready-food',     8),
    (N'frozen-ready-food',  N'Frozen Snacks',             N'ফ্রোজেন স্ন্যাকস',           N'frozen-snacks',         1),
    (N'frozen-ready-food',  N'Frozen Fish & Meat',        N'ফ্রোজেন মাছ ও মাংস',         N'frozen-fish-meat',      2),
    (N'frozen-ready-food',  N'Ready Mix',                 N'রেডি মিক্স',                 N'ready-mix',             3),
    (NULL,                  N'Honey, Dates & Health',     N'মধু, খেজুর ও স্বাস্থ্য',     N'health-wellness',       9),
    (N'health-wellness',    N'Honey',                     N'মধু',                        N'honey',                 1),
    (N'health-wellness',    N'Dates',                     N'খেজুর',                      N'dates',                 2),
    (N'health-wellness',    N'Saline & First Aid',        N'স্যালাইন ও প্রাথমিক চিকিৎসা', N'saline-first-aid',      3),
    (NULL,                  N'Baby Care',                 N'শিশুর যত্ন',                 N'baby-care',            10),
    (N'baby-care',          N'Baby Food',                 N'শিশু খাদ্য',                 N'baby-food',             1),
    (N'baby-care',          N'Diapers & Wipes',           N'ডায়াপার ও ওয়াইপস',         N'diapers-wipes',         2),
    (N'baby-care',          N'Baby Soap & Lotion',        N'শিশুর সাবান ও লোশন',         N'baby-toiletries',       3),
    (NULL,                  N'Personal Care',             N'ব্যক্তিগত পরিচর্যা',         N'personal-care',        11),
    (N'personal-care',      N'Soap & Body Wash',          N'সাবান ও বডি ওয়াশ',          N'soap-body-wash',        1),
    (N'personal-care',      N'Shampoo & Hair Oil',        N'শ্যাম্পু ও চুলের তেল',       N'shampoo-hair-care',     2),
    (N'personal-care',      N'Toothpaste & Oral Care',    N'টুথপেস্ট ও দাঁতের যত্ন',     N'oral-care',             3),
    (N'personal-care',      N'Skin Care & Cosmetics',     N'ত্বকের যত্ন ও প্রসাধনী',     N'skin-care-cosmetics',   4),
    (N'personal-care',      N'Shaving & Grooming',        N'শেভিং',                      N'shaving-grooming',      5),
    (N'personal-care',      N'Sanitary Napkins',          N'স্যানিটারি ন্যাপকিন',        N'feminine-hygiene',      6),
    (NULL,                  N'Household & Cleaning',      N'গৃহস্থালি ও পরিচ্ছন্নতা',    N'household-cleaning',   12),
    (N'household-cleaning', N'Detergent & Laundry',       N'ডিটারজেন্ট ও কাপড় ধোয়া',   N'detergent-laundry',     1),
    (N'household-cleaning', N'Dishwashing',               N'থালাবাসন ধোয়া',             N'dishwashing',           2),
    (N'household-cleaning', N'Floor & Toilet Cleaner',    N'ফ্লোর ও টয়লেট ক্লিনার',     N'floor-toilet-cleaner',  3),
    (N'household-cleaning', N'Mosquito & Pest Control',   N'মশা ও পোকামাকড় নিয়ন্ত্রণ', N'pest-control',          4),
    (N'household-cleaning', N'Tissue & Paper',            N'টিস্যু ও কাগজ',              N'tissue-paper',          5),
    (N'household-cleaning', N'Kitchen Supplies',          N'রান্নাঘরের সামগ্রী',         N'kitchen-supplies',      6),
    (N'household-cleaning', N'Batteries & Stationery',    N'ব্যাটারি ও স্টেশনারি',       N'batteries-stationery',  7),
    (NULL,                  N'Pan & Tobacco',             N'পান ও তামাক',                N'pan-tobacco',          13),
    (N'pan-tobacco',        N'Cigarettes',                N'সিগারেট',                    N'cigarettes',            1),
    (N'pan-tobacco',        N'Pan, Supari & Zarda',       N'পান, সুপারি ও জর্দা',        N'pan-supari',            2);

INSERT INTO dbo.Category (AccountId, BranchId, ParentCategoryId, Name, NameBn, Slug, SortOrder, CreatedBy)
SELECT @AccountId, 0, 0, c.Name, c.NameBn, c.Slug, c.SortOrder, 0
FROM   @Categories c
WHERE  c.ParentSlug IS NULL
  AND  NOT EXISTS (SELECT 1 FROM dbo.Category x WHERE x.AccountId = @AccountId AND x.Slug = c.Slug AND x.IsDeleted = 0);

INSERT INTO dbo.Category (AccountId, BranchId, ParentCategoryId, Name, NameBn, Slug, SortOrder, CreatedBy)
SELECT @AccountId, 0,
       (SELECT CategoryId FROM dbo.Category p WHERE p.AccountId = @AccountId AND p.Slug = c.ParentSlug AND p.IsDeleted = 0),
       c.Name, c.NameBn, c.Slug, c.SortOrder, 0
FROM   @Categories c
WHERE  c.ParentSlug IS NOT NULL
  AND  NOT EXISTS (SELECT 1 FROM dbo.Category x WHERE x.AccountId = @AccountId AND x.Slug = c.Slug AND x.IsDeleted = 0);

UPDATE x SET x.NameBn = c.NameBn
FROM   dbo.Category x JOIN @Categories c ON c.Slug = x.Slug
WHERE  x.AccountId = @AccountId AND x.IsDeleted = 0 AND x.NameBn IS NULL;

DECLARE @CategoryCount INT = (SELECT COUNT(*) FROM dbo.Category WHERE AccountId = @AccountId AND IsDeleted = 0);
DECLARE @BrandCount    INT = (SELECT COUNT(*) FROM dbo.Brand    WHERE AccountId = @AccountId AND IsDeleted = 0);
DECLARE @UnitCount     INT = (SELECT COUNT(*) FROM dbo.Unit     WHERE AccountId = @AccountId AND IsDeleted = 0);

PRINT CONCAT('Grocery shop templates: ', @CategoryCount, ' categories, ', @BrandCount, ' brands, ', @UnitCount, ' units.');
GO
