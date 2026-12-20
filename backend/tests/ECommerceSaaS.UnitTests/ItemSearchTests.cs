using ECommerceSaaS.Application.Search;

namespace ECommerceSaaS.UnitTests;

public sealed class ItemSearchTests
{
    private static readonly SearchEntry[] Shelf =
    [
        Item(1, "Sugar (Loose) 1 kg", "চিনি (খোলা) ১ কেজি", "Loose / Unbranded", "খোলা / ব্র্যান্ডবিহীন", "Sugar & Salt", "চিনি ও লবণ", "Cooking Essentials", "রান্নার উপকরণ"),
        Item(2, "Fresh Chinigura Rice 1 kg", "ফ্রেশ চিনিগুড়া চাল ১ কেজি", "Fresh", "ফ্রেশ", "Rice", "চাল", "Rice, Dal & Grains", "চাল, ডাল ও শস্য"),
        Item(3, "Chana Dal (Loose) 1 kg", "ছোলার ডাল (খোলা) ১ কেজি", "Loose / Unbranded", "খোলা / ব্র্যান্ডবিহীন", "Dal & Lentils", "ডাল", "Rice, Dal & Grains", "চাল, ডাল ও শস্য"),
        Item(4, "Deshi Onion 1 kg", "দেশি পেঁয়াজ ১ কেজি", "Loose / Unbranded", "খোলা / ব্র্যান্ডবিহীন", "Onion, Garlic & Ginger", "পেঁয়াজ, রসুন ও আদা", "Fresh Vegetables & Fruits", "তাজা সবজি ও ফল"),
        Item(5, "Igloo Vanilla Ice Cream 1 L", "ইগলু ভ্যানিলা আইসক্রিম ১ লিটার", "Igloo", "ইগলু", "Ice Cream", "আইসক্রিম", "Dairy", "দুগ্ধজাত পণ্য"),
        Item(6, "Fresh Refined Salt 1 kg", "ফ্রেশ রিফাইন্ড লবণ ১ কেজি", "Fresh", "ফ্রেশ", "Sugar & Salt", "চিনি ও লবণ", "Cooking Essentials", "রান্নার উপকরণ"),
        Item(7, "Coca-Cola 1 L", "কোকা-কোলা ১ লিটার", "Coca-Cola", "কোকা-কোলা", "Soft Drinks", "কোমল পানীয়", "Beverages", "পানীয়"),
        Item(8, "Potato (Loose) 1 kg", "আলু (খোলা) ১ কেজি", "Loose / Unbranded", "খোলা / ব্র্যান্ডবিহীন", "Potato", "আলু", "Fresh Vegetables & Fruits", "তাজা সবজি ও ফল"),
        Item(9, "Lau (Bottle Gourd) 1 pc", "লাউ ১ পিস", "Loose / Unbranded", "খোলা / ব্র্যান্ডবিহীন", "Vegetables", "সবজি", "Fresh Vegetables & Fruits", "তাজা সবজি ও ফল"),
        Item(10, "ACI Pure Nazirshail Rice 5 kg", "এ সি আই পিওর নাজিরশাইল চাল ৫ কেজি", "ACI", "এসিআই", "Rice", "চাল", "Rice, Dal & Grains", "চাল, ডাল ও শস্য"),
    ];

    [Theory]
    [InlineData("Sugar")]
    [InlineData("Suger")]
    [InlineData("চিনি")]
    [InlineData("Chini")]
    [InlineData("cini")]
    [InlineData("chini")]
    [InlineData("cheeni")]
    [InlineData("SUGAR")]
    [InlineData("চিনী")]
    [InlineData("shugar")]
    public void Every_way_of_writing_sugar_finds_sugar_first(string typed) =>
        Assert.Equal(1, First(typed));

    [Theory]
    [InlineData("onion")]
    [InlineData("পেঁয়াজ")]
    [InlineData("peyaj")]
    [InlineData("piyaj")]
    [InlineData("pyaj")]
    [InlineData("onoin")]
    public void Every_way_of_writing_onion_finds_onion(string typed) =>
        Assert.Equal(4, First(typed));

    [Theory]
    [InlineData("alu", 8)]
    [InlineData("aloo", 8)]
    [InlineData("potato", 8)]
    [InlineData("lau", 9)]
    [InlineData("lobon", 6)]
    [InlineData("salt", 6)]
    [InlineData("cocacola", 7)]
    [InlineData("coca cola", 7)]
    [InlineData("nazirshail", 10)]
    [InlineData("najirshail", 10)]
    [InlineData("এসিআই", 10)]
    public void The_meant_item_comes_first(string typed, int itemId) =>
        Assert.Equal(itemId, First(typed));

    [Fact]
    public void Chini_puts_sugar_above_chinigura_rice_and_keeps_the_rice()
    {
        var ids = Ids("chini");
        Assert.Equal(1, ids[0]);
        Assert.Contains(2, ids);
    }

    [Fact]
    public void Rice_is_not_ice_cream() =>
        Assert.DoesNotContain(5, Ids("rice"));

    [Fact]
    public void Chal_is_rice_not_chana()
    {
        var ids = Ids("chal");
        Assert.Equal([2, 10], ids.Take(2).Order());
        Assert.DoesNotContain(3, ids);
    }

    [Fact]
    public void Every_word_counts_when_items_have_them_all() =>
        Assert.Equal([1, 2, 6], Ids("chini 1kg"));

    [Fact]
    public void While_typing_the_start_of_a_word_is_enough() =>
        Assert.Equal(4, First("oni"));

    [Fact]
    public void A_word_nothing_has_still_shows_what_the_rest_found() =>
        Assert.Equal(1, First("chini xyzq"));

    [Fact]
    public void Nothing_like_it_finds_nothing() =>
        Assert.Empty(Ids("laptop"));

    [Theory]
    [InlineData("চিনি", "chini")]
    [InlineData("চিনি", "cini")]
    [InlineData("পেঁয়াজ", "peyaj")]
    [InlineData("খেজুর", "khejur")]
    [InlineData("সরিষা", "shorisha")]
    public void Bengali_and_banglish_sound_alike(string bengali, string banglish) =>
        Assert.Equal(SearchText.SoundOf(SearchText.Normalise(bengali)).Skeleton, SearchText.SoundOf(banglish).Skeleton);

    private static int First(string typed) => Ids(typed).First();

    private static List<int> Ids(string typed) => (from h in ItemMatcher.Match(typed, Shelf) select h.ItemId).ToList();

    private static SearchEntry Item(int id, string name, string nameBn, string brand, string brandBn, string category, string categoryBn, string parent, string parentBn) => new()
    {
        ItemId = id,
        Name = name,
        NameBn = nameBn,
        Code = $"NGS-{id:00000}",
        BrandName = brand,
        BrandNameBn = brandBn,
        CategoryName = category,
        CategoryNameBn = categoryBn,
        ParentCategoryName = parent,
        ParentCategoryNameBn = parentBn,
    };
}
