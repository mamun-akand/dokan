using ECommerceSaaS.Application.ScanEngine;

namespace ECommerceSaaS.UnitTests;

public sealed class ScanEngineTests
{
    [Theory]
    [InlineData("8941100512715", "8941100512715")]      // EAN-13 as is
    [InlineData(" 816903000944", "0816903000944")]      // UPC-A, stray space
    [InlineData("0816903000746", "0816903000746")]      // same UPC already padded
    [InlineData("52000324860", "0052000324860")]        // UPC that lost its leading 0 (Gatorade)
    [InlineData("ex8941196243135", "8941196243135")]    // real code hidden behind "ex"
    [InlineData("08941100512715", "8941100512715")]     // EAN-13 with an extra 0
    [InlineData("96385074", "96385074")]                // EAN-8
    [InlineData("2401522", null)]                       // Shwapno's 7-digit item code
    [InlineData("exGRO000001", null)]
    [InlineData("89411193073131", null)]                // 14 digits not starting with 0: a typo
    [InlineData("", null)]
    public void Normalise_gives_one_standard_form(string raw, string? expected) =>
        Assert.Equal(expected, BarcodeKey.Normalise(raw));

    [Theory]
    [InlineData("8941100512715", true)]
    [InlineData("0052000324860", true)]
    [InlineData("8941100510180", false)]  // typo of ...186 in the source
    [InlineData("0010102030537", false)]
    public void Check_digit_catches_typos(string key, bool valid) =>
        Assert.Equal(valid, BarcodeKey.HasValidCheckDigit(key));

    [Theory]
    [InlineData("2012345678903", true)]   // weighed goods
    [InlineData("9947200511619", true)]   // coupon range
    [InlineData("02612412", true)]        // restricted EAN-8
    [InlineData("0409392000740", true)]   // UPC in-store range
    [InlineData("8941100512715", false)]
    [InlineData("0816903000746", false)]
    public void Store_only_codes_are_recognised(string key, bool storeOnly) =>
        Assert.Equal(storeOnly, BarcodeKey.IsStoreOnly(key));

    [Fact]
    public void Spellings_cover_the_forms_staff_may_have_saved() =>
        Assert.Equal(["816903000746", "0816903000746"], BarcodeKey.Spellings("816903000746"));

    // The app now saves and sends a UPC-A as printed (12 digits); items saved earlier may hold the
    // 13-digit form. Either scan must find either saved form.
    [Fact]
    public void A_upc_scanned_either_way_finds_it_saved_either_way() =>
        Assert.Equal(["0816903000746", "816903000746"], BarcodeKey.Spellings("0816903000746"));

    [Theory]
    [InlineData("Radhuni Chilli 50g", "50g")]
    [InlineData("Radhuni Sunflower Oil 5Ltr.", "5000ml")]
    [InlineData("ACI Aroma Chinigura Rice 1Kg", "1000g")]
    [InlineData("Radhuni Mustard Oil 1ltr", "1000ml")]
    [InlineData("Good Day Mocacino 3in1 Inst.Coffee 5X20g", "20g")]
    [InlineData("ACI Smart Laundry Soap 130g(B3 G1 Free)", "130g")]
    [InlineData("Aci Pure Salt 1000 gm", "1000g")]
    [InlineData("Farm Eggs (Dozen)", null)]
    public void Size_is_read_in_one_unit(string name, string? size) =>
        Assert.Equal(size, ProductName.Parse(name).Size);

    [Theory]
    [InlineData("RADHUNI Beef Masala 25Gm", "Radhuni Beef Masala 25g")]
    [InlineData("Radhuni Sunflower Oil 5Ltr.", "Radhuni Sunflower Oil 5L")]
    [InlineData("ACI  Pure   Salt 1Kg", "ACI Pure Salt 1kg")]
    public void Tidy_writes_names_our_way(string name, string tidy) =>
        Assert.Equal(tidy, ProductName.Tidy(name));

    private static ScanItem Ours(int id, string name, string? brand) =>
        new() { ItemId = id, Name = name, Code = "ITM-" + id, BrandName = brand, IsActive = true };

    [Fact]
    public void Matcher_finds_our_item_written_differently()
    {
        var items = new[]
        {
            Ours(1, "Chilli Powder 50g", "Radhuni"),
            Ours(2, "Chilli Powder 100g", "Radhuni"),
            Ours(3, "Turmeric Powder 50g", "Radhuni"),
            Ours(4, "Chilli Powder 50g", "Pran"),
        };

        var ranked = NameMatcher.Rank(ProductName.Parse("Radhuni Chilli Powder 50 gm"), items);

        Assert.Equal(1, ranked[0].Item.ItemId);
        Assert.DoesNotContain(ranked, c => c.Item.ItemId == 2);   // other size, never offered
        Assert.DoesNotContain(ranked, c => c.Item.ItemId == 3);   // same brand and size, other spice
        Assert.DoesNotContain(ranked, c => c.Item.ItemId == 4);   // same product, other brand
    }

    // Real pairs from the shop (2026-09-26): the reference list's spelling of a pack, and how the shop
    // had already entered it. Each must be offered - abbreviations, joined words, ± sizes, two-word brands.
    [Theory]
    [InlineData("MARKS Instant Full Cream Milk Powder 500gm", "Marks Inst.Full Cream Milk Powder 500g", "Marks")]
    [InlineData("Ispahani Mirzapore Bestleaf 400g(P.Bag)", "Ispahani Mirzapore Best Leaf Tea 400 gm", "Ispahani")]
    [InlineData("Vim Dishwashing Liquid 475±25ml", "Vim Dishwashing Liquid 475 ml", "Vim")]
    [InlineData("Dove Hair Fall Rescue Shampoo 180±10ml", "Dove Shampoo Hairfall Rescue 170 ml", "Dove")]
    [InlineData("Dove Hair Fall Rescue Shampoo 180(±)10ml", "Dove Hair Fall Rescue Shampoo 180 ml", "Dove")]
    [InlineData("Diploma I.f.c.m.p 500g (Foil Pack)", "Diploma Instant Full Cream Milk Powder 500 gm (Foil Pack)", "Diploma")]
    [InlineData("Fresh Ifcmp Milk Powder 500g", "Fresh Instant Full Cream Milk Powder 500 gm", "Fresh")]
    [InlineData("Harpic Bathroom Cleaner Rose 500ml", "Harpic Bathroom Cleaning Liquid Rose 500 ml", "Harpic")]
    [InlineData("Brooke Bond Taaza Danedar Tea 400g", "Brooke Bond Taaza Tea 400 gm", "Brooke Bond")]
    public void Matcher_finds_the_shops_item_however_the_reference_spells_it(string reference, string ours, string brand)
    {
        var ranked = NameMatcher.Rank(ProductName.Parse(reference), [Ours(1, ours, brand)]);

        Assert.Single(ranked);
    }

    [Theory]
    [InlineData("Vim Dishwashing Liquid 475±25ml", "Vim Dishwashing Liquid 950 ml", "Vim")]              // other size
    [InlineData("Dove Hair Fall Rescue Shampoo 180±10ml", "Dove Shampoo Hairfall Rescue 340 ml", "Dove")]  // beyond the ±
    [InlineData("Diploma I.f.c.m.p 500g (Foil Pack)", "Marks Instant Full Cream Milk Powder 500 gm", "Marks")] // other brand
    [InlineData("Kazi & Kazi Green Tea 60gm (Tea Bag)", "Kazi & Kazi Tulsi Tea 60 gm (Tea Bag)", "Kazi & Kazi")] // other flavour
    public void Matcher_still_refuses_another_product(string reference, string ours, string brand)
    {
        var ranked = NameMatcher.Rank(ProductName.Parse(reference), [Ours(1, ours, brand)]);

        Assert.Empty(ranked);
    }

    [Theory]
    [InlineData("Vim Dishwashing Liquid 475±25ml", "475ml")]
    [InlineData("Dove Shampoo 180(±)10ml", "180ml")]
    [InlineData("Dettol Soap 125g ± 25g", "125g")]
    public void A_plus_minus_size_reads_as_the_stated_amount(string name, string size) =>
        Assert.Equal(size, ProductName.Parse(name).Size);

    [Fact]
    public void Matcher_offers_nothing_when_no_word_is_shared()
    {
        var ranked = NameMatcher.Rank(ProductName.Parse("Gatorade Glacier Freeze 591ml"), [Ours(1, "Soybean Oil 1L", "Teer")]);

        Assert.Empty(ranked);
    }
}
