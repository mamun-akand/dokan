using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Application.ScanEngine;

namespace ECommerceSaaS.UnitTests;

public sealed class ProductVerifierTests
{
    private const string Bangladeshi = "8941100512715";
    private const string Nutella = "3017624010701";

    private static Evidence Reference(string name, string? aiName = null) =>
        new() { Source = ProductSources.Reference, Name = name, DisplayName = aiName, Weight = 2 };

    private static Evidence Shop(string name, string? brand = null) =>
        new() { Source = ProductSources.Shops, Name = name, DisplayName = name, Brand = brand, Weight = 2 };

    private static Evidence OpenFood(string name, string? brand = null, string? quantity = null, string? image = null) =>
        new() { Source = ProductSources.OpenFoodFacts, Name = name, Brand = brand, Quantity = quantity, ImageUrl = image, Weight = 2 };

    private static Evidence Upc(string name, string? brand = null) =>
        new() { Source = ProductSources.UpcItemDb, Name = name, Brand = brand, Weight = 1 };

    private static BrandResponse Brand(int id, string name) =>
        new() { BrandId = id, Name = name, Slug = name.ToLowerInvariant(), IsActive = true, IsShared = false };

    private static ProductCheckResponse Verify(string barcode, IReadOnlyList<Evidence> evidence, EnteredItem? entered = null, IReadOnlyList<BrandResponse>? brands = null) =>
        ProductVerifier.Verify(new VerifyInput { Typed = barcode, Evidence = evidence, Entered = entered, Brands = brands ?? [] });

    private static IEnumerable<string> Codes(ProductCheckResponse check) => check.Findings.Select(f => f.Code);

    [Fact]
    public void The_reference_list_alone_is_a_suggestion_not_a_certainty()
    {
        var check = Verify(Bangladeshi, [Reference("RADHUNI Chilli Powder 200Gm")]);

        Assert.Equal(CheckConfidence.Medium, check.Confidence);
        Assert.Equal("Radhuni Chilli Powder 200g", check.Suggested!.Name);
        Assert.Equal("Bangladesh", check.OriginName);
        Assert.Equal("বাংলাদেশ", check.OriginNameBn);
    }

    // Open Food Facts keeps brand and size apart ("Nutella", Ferrero, "400 g"); they still meet the list's name.
    [Fact]
    public void Two_independent_sources_agreeing_make_it_certain_and_the_item_verified()
    {
        var check = Verify(Nutella,
            [Reference("Ferrero Nutella Hazelnut Spread 400g"), OpenFood("Nutella", "Ferrero", "400 g", "https://images.openfoodfacts.org/n.jpg")],
            new EnteredItem { Name = "Nutella Hazelnut Spread 400g", ImageUrl = "https://res.cloudinary.com/x.jpg" });

        Assert.Equal(CheckConfidence.High, check.Confidence);
        Assert.All(check.Sources, s => Assert.True(s.Agrees));
        var verified = Assert.Single(check.Findings, f => f.Code == CheckCodes.Verified);
        Assert.Equal(2, verified.Count);

        // No brand on the item: the maker the database names is offered as a hint (not one of the shop's brands).
        var brand = Assert.Single(check.Findings, f => f.Code == CheckCodes.BrandMissing);
        Assert.Equal("Ferrero", brand.Suggestion);
        Assert.Null(brand.BrandId);
        Assert.Equal(2, check.Findings.Count);
    }

    // The list has mistakes now and then: outvoted by other shops and a database, it is flagged, not followed.
    [Fact]
    public void A_wrong_reference_row_is_outvoted_and_flagged()
    {
        var check = Verify(Bangladeshi,
            [Reference("Radhuni Turmeric Powder 200g"), Shop("Radhuni Chilli Powder 200g"), OpenFood("Chilli Powder", "Radhuni", "200 g")]);

        var doubtful = Assert.Single(check.Findings, f => f.Code == CheckCodes.ReferenceDoubtful);
        Assert.Equal("Radhuni Turmeric Powder 200g", doubtful.Value);
        Assert.Equal("Radhuni Chilli Powder 200g", check.Suggested!.Name);
        Assert.Equal(CheckConfidence.High, check.Confidence);
        Assert.False(check.Sources.Single(s => s.Source == ProductSources.Reference).Agrees);
    }

    // The list now holds several shops' lists: one shop's wrong row among right ones is a disagreement, not the
    // whole list being outvoted.
    [Fact]
    public void One_wrong_row_among_several_shops_lists_does_not_outvote_the_list()
    {
        var check = Verify(Bangladeshi,
            [Reference("Radhuni Chilli Powder 200g") with { Weight = 3 }, Reference("Radhuni Turmeric Powder 200g"), OpenFood("Chilli Powder", "Radhuni", "200 g")]);

        Assert.Equal("Radhuni Chilli Powder 200g", check.Suggested!.Name);
        Assert.DoesNotContain(CheckCodes.ReferenceDoubtful, Codes(check));
        Assert.Contains(check.Findings, f => f.Code == CheckCodes.SourcesDisagree && f.Severity == CheckSeverity.Info);
        Assert.True(ProductVerifier.SameProduct("RADHUNI Chilli Powder 200Gm", check.Suggested.Name));
        Assert.False(ProductVerifier.SameProduct("Radhuni Turmeric Powder 200g", check.Suggested.Name));
    }

    [Fact]
    public async Task Each_more_shop_with_the_same_name_counts_for_more_up_to_a_point()
    {
        ReferenceRow Row(string source, string name) => new() { Source = source, ItemName = name, IsActive = true };
        var evidence = new ProductEvidence(new ReferenceOnly(
        [
            Row("shwapno", "Radhuni Chilli Powder 200g"), Row("ipos-22", "RADHUNI CHILLI POWDER 200G"), Row("ipos-23", "Radhuni Chilli Powder 200g"),
            Row("ipos-23", "Radhuni Chilli Powder 200g"), Row("ipos-46", "Radhuni Turmeric Powder 200g"),
        ]), new NoOutside());

        var claims = await evidence.GatherAsync(1, Bangladeshi, null, askOutside: false, CancellationToken.None);

        Assert.Equal(4, claims.Single(c => c.Name.Contains("Chilli", StringComparison.OrdinalIgnoreCase)).Weight);
        Assert.Equal(2, claims.Single(c => c.Name.Contains("Turmeric")).Weight);
    }

    private sealed class ReferenceOnly(IReadOnlyList<ReferenceRow> rows) : IItemScanRepository
    {
        public Task<IReadOnlyList<ReferenceRow>> FindReferenceAsync(string barcodeKey, CancellationToken ct) => Task.FromResult(rows);
        public Task<IReadOnlyList<ShopItemName>> ListOtherShopsItemsAsync(int accountId, IReadOnlyList<string> spellings, CancellationToken ct) => Task.FromResult<IReadOnlyList<ShopItemName>>([]);
        public Task<ScanItem?> FindItemAsync(int accountId, IReadOnlyList<string> spellings, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<ScanItem>> ListItemsWithoutBarcodeAsync(int accountId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<ScanItem>> ListItemsWithBarcodeAsync(int accountId, IReadOnlyList<string> spellings, int? exceptItemId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class NoOutside : IProductSourceLookup
    {
        public Task<IReadOnlyList<SourceProduct>> LookupAsync(string barcodeKey, bool askOutside, CancellationToken ct) => Task.FromResult<IReadOnlyList<SourceProduct>>([]);
    }

    // One shop's item may carry a misread barcode; one database may be wrong. Against the list alone, neither
    // wins: the list's word stands and the answer says they disagree.
    [Fact]
    public void One_shop_or_one_database_against_the_list_keeps_the_list_and_warns()
    {
        var shop = Verify(Bangladeshi, [Reference("Radhuni Chilli Powder 200g"), Shop("Radhuni Turmeric Powder 200g")]);
        Assert.Equal("Radhuni Chilli Powder 200g", shop.Suggested!.Name);
        Assert.Equal(CheckConfidence.Low, shop.Confidence);
        Assert.Contains(shop.Findings, f => f.Code == CheckCodes.SourcesDisagree && f.Severity == CheckSeverity.Warn);
        Assert.DoesNotContain(CheckCodes.ReferenceDoubtful, Codes(shop));

        var database = Verify(Nutella, [Reference("Ferrero Nutella 400g"), OpenFood("Kinder Bueno", "Ferrero", "43 g")]);
        Assert.Equal("Ferrero Nutella 400g", database.Suggested!.Name);
        Assert.Equal(CheckConfidence.Low, database.Confidence);
    }

    // Seen on real data: 5 fl oz Tabasco is 148 ml in the list and 150 ml in Open Food Facts.
    [Fact]
    public void Sizes_a_rounding_apart_are_one_size()
    {
        var check = Verify(Bangladeshi, [Reference("Tabasco Pepper Sauce 148ml"), OpenFood("Pepper sauce", "Tabasco", "150 ml")],
            new EnteredItem { Name = "Tabasco Pepper Sauce 150ml" });

        Assert.DoesNotContain(CheckCodes.SizeConflict, Codes(check));
        Assert.DoesNotContain(CheckCodes.SizeMismatch, Codes(check));
        Assert.Contains(CheckCodes.Verified, Codes(check));
    }

    // Seen on real data: UPCitemdb answered a Del Monte tomato paste code with an LED bulb, a Dove hair gel with a shirt.
    [Fact]
    public void An_unrelated_upcitemdb_answer_cannot_contest_the_list_on_its_own()
    {
        var check = Verify(Bangladeshi, [Reference("Dove D.Therapy shape&lift Hair Gel 195ml"), Upc("Port Authority TLS508 Mens Short Sleeve Easy Care Shirt")]);

        Assert.Equal(CheckConfidence.Medium, check.Confidence);
        Assert.Equal("Dove D.Therapy shape&lift Hair Gel 195ml", check.Suggested!.Name);
        Assert.Single(check.Findings, f => f.Code == CheckCodes.SourcesDisagree && f.Severity == CheckSeverity.Info);
    }

    [Fact]
    public void The_same_brand_in_another_kind_of_product_is_another_product_not_another_size()
    {
        var check = Verify(Bangladeshi, [Reference("Dove Soap 100g")], new EnteredItem { Name = "Dove Shampoo 100ml" });

        Assert.Contains(CheckCodes.NameMismatch, Codes(check));
        Assert.DoesNotContain(CheckCodes.SizeMismatch, Codes(check));
    }

    [Fact]
    public void Sources_that_give_no_usable_name_are_nobody_knowing_it()
    {
        var check = Verify(Bangladeshi, [OpenFood("  ")]);

        Assert.Null(check.Suggested);
        Assert.Equal(CheckConfidence.None, check.Confidence);
    }

    [Fact]
    public void One_against_one_is_contested_and_says_so()
    {
        var check = Verify(Bangladeshi, [Reference("Radhuni Chilli Powder 200g"), Reference("Radhuni Turmeric Powder 200g")]);

        Assert.Equal(CheckConfidence.Low, check.Confidence);
        var disagree = Assert.Single(check.Findings, f => f.Code == CheckCodes.SourcesDisagree);
        Assert.Equal(CheckSeverity.Warn, disagree.Severity);
    }

    [Fact]
    public void A_different_pack_size_is_caught_and_the_right_one_offered()
    {
        var check = Verify(Bangladeshi, [Reference("Pran Mango Juice 1Ltr"), Shop("Pran Mango Juice 1L")],
            new EnteredItem { Name = "Pran Mango Juice 250ml" });

        var size = Assert.Single(check.Findings, f => f.Code == CheckCodes.SizeMismatch);
        Assert.Equal("250ml", size.Value);
        Assert.Equal("Pran Mango Juice 1L", size.Suggestion);
        Assert.DoesNotContain(CheckCodes.Verified, Codes(check));
    }

    [Fact]
    public void A_name_without_its_size_gets_it_suggested()
    {
        var check = Verify(Bangladeshi, [Reference("Pran Mango Juice 1Ltr")], new EnteredItem { Name = "Pran Mango Juice" });

        var missing = Assert.Single(check.Findings, f => f.Code == CheckCodes.SizeMissing);
        Assert.Equal("Pran Mango Juice 1L", missing.Suggestion);
    }

    [Fact]
    public void Another_product_under_the_barcode_is_a_name_mismatch()
    {
        var check = Verify(Bangladeshi, [Reference("Pran Mango Juice 1Ltr"), Shop("Pran Mango Juice 1L")],
            new EnteredItem { Name = "ACI Pure Salt 1kg" });

        var mismatch = Assert.Single(check.Findings, f => f.Code == CheckCodes.NameMismatch);
        Assert.Equal("Pran Mango Juice 1L", mismatch.Suggestion);
    }

    [Fact]
    public void Chilli_is_not_turmeric_even_from_the_same_brand_in_the_same_size()
    {
        var check = Verify(Bangladeshi, [Reference("Radhuni Chilli Powder 200g")], new EnteredItem { Name = "Radhuni Turmeric Powder 200g" });

        Assert.Contains(CheckCodes.NameMismatch, Codes(check));
    }

    [Fact]
    public void The_shops_own_brand_is_offered_in_one_tap()
    {
        var brands = new[] { Brand(7, "Radhuni"), Brand(8, "ACI") };
        var check = Verify(Bangladeshi, [Reference("Radhuni Chilli Powder 200g")], new EnteredItem { Name = "Radhuni Chilli Powder 200g" }, brands);

        var brand = Assert.Single(check.Findings, f => f.Code == CheckCodes.BrandMissing);
        Assert.Equal(7, brand.BrandId);
        Assert.Equal("Radhuni", brand.Suggestion);
    }

    [Fact]
    public void A_wrong_brand_is_flagged_but_a_maker_named_by_a_source_is_not()
    {
        var brands = new[] { Brand(7, "Radhuni"), Brand(8, "ACI") };
        var wrong = Verify(Bangladeshi, [Reference("Radhuni Chilli Powder 200g")],
            new EnteredItem { Name = "Radhuni Chilli Powder 200g", BrandId = 8, BrandName = "ACI" }, brands);
        Assert.Contains(CheckCodes.BrandMismatch, Codes(wrong));

        var dove = new[] { Brand(1, "Dove"), Brand(2, "Unilever") };
        var maker = Verify("0011111261327", [Upc("Dove Men+Care Hydrate Face Wash", "Unilever")],
            new EnteredItem { Name = "Dove Men+Care Hydrate Face Wash", BrandId = 1, BrandName = "Dove" }, dove);
        Assert.DoesNotContain(CheckCodes.BrandMismatch, Codes(maker));
    }

    // Seen on real data: Open Food Facts gave Smucker's brand in Thai script.
    [Fact]
    public void A_brand_in_another_script_is_not_suggested()
    {
        var check = Verify(Nutella, [Reference("Smuckers Cherry Preserves 340g"), OpenFood("Cherry preserves", "สมัคเกอร์ส", "340 g")],
            new EnteredItem { Name = "Smuckers Cherry Preserves 340g" });

        Assert.DoesNotContain(CheckCodes.BrandMissing, Codes(check));
        Assert.Contains(CheckCodes.Verified, Codes(check));
    }

    [Fact]
    public void A_missing_picture_is_offered_from_the_open_database()
    {
        var check = Verify(Nutella, [OpenFood("Nutella", "Ferrero", "400 g", "https://images.openfoodfacts.org/n.jpg")],
            new EnteredItem { Name = "Ferrero Nutella 400g" });

        var picture = Assert.Single(check.Findings, f => f.Code == CheckCodes.PictureMissing);
        Assert.Equal("https://images.openfoodfacts.org/n.jpg", picture.Suggestion);
    }

    [Fact]
    public void Barcode_mistakes_are_errors()
    {
        var typo = Verify("8941100512716", []);
        Assert.Contains(CheckCodes.BarcodeInvalid, Codes(typo));
        Assert.False(typo.BarcodeValid);

        var duplicate = ProductVerifier.Verify(new VerifyInput
        {
            Typed = Bangladeshi,
            Duplicates = [new ScanItem { ItemId = 5, Name = "Pran Mango Juice 1L", Code = "ITM-000005", IsActive = true }],
        });
        var finding = Assert.Single(duplicate.Findings, f => f.Code == CheckCodes.BarcodeDuplicate);
        Assert.Equal(CheckSeverity.Error, finding.Severity);
        Assert.Equal("Pran Mango Juice 1L (ITM-000005)", finding.Value);
    }

    [Fact]
    public void Nobody_knowing_the_barcode_is_said_plainly()
    {
        var check = Verify(Bangladeshi, []);

        Assert.Equal(CheckConfidence.None, check.Confidence);
        Assert.Null(check.Suggested);
        Assert.Equal([CheckCodes.Unknown], Codes(check));
    }

    // Real list names: the stopped-product marks go, glued sizes come apart, real X- brands stay.
    [Theory]
    [InlineData("X-Rexona deo tube 50g Power (Block)", "Rexona deo tube 50g Power")]
    [InlineData("X-Basils Duplex SdwihCrm Cookies141gm(B)", "Basils Duplex SdwihCrm Cookies 141g")]
    [InlineData("X-Rejoice Anti-Hair Fall* Shampoo 360m(B", "Rejoice Anti-Hair Fall* Shampoo 360m")]
    [InlineData("X-Axe Twist Deodorant Body Spray 150ml (", "Axe Twist Deodorant Body Spray 150ml")]
    [InlineData("Sunsilk stunning BlackShine Shampoo100ml", "Sunsilk stunning BlackShine Shampoo 100ml")]
    [InlineData("Folgers Classic Decaf Inst.Coffee 226gUS", "Folgers Classic Decaf Inst.Coffee 226g US")]
    [InlineData("X-Malee100%Carrot Mixed Fruit Juic1Lt(B)", "Malee100%Carrot Mixed Fruit Juic 1L")]
    [InlineData("X-Men Active Deodorant Spice 200 ml", "X-Men Active Deodorant Spice 200ml")]
    [InlineData("X-Tra Power F.C Buy 1Ltr. Get 500ml Free", "X-Tra Power F.C Buy 1L Get 500ml Free")]
    public void List_marks_and_glued_sizes_are_cleaned(string listName, string tidy) =>
        Assert.Equal(tidy, ProductName.Tidy(listName));

    [Fact]
    public void A_glued_size_is_still_read()
    {
        Assert.Equal("100ml", ProductName.Parse("Sunsilk stunning BlackShine Shampoo100ml").Size);
        Assert.Equal("1000ml", ProductName.Parse("X-Malee Mixed Fruit Juic1Lt(B)").Size);
    }

    [Theory]
    [InlineData("8901491990097", "India")]
    [InlineData("8859703134077", "Thailand")]
    [InlineData("0011111261327", "USA / Canada")]
    [InlineData("2012345678903", null)]   // weighed in the shop
    public void The_barcode_says_where_it_was_registered(string key, string? country) =>
        Assert.Equal(country, BarcodeOrigin.Of(key)?.En);
}
