using System.Net;
using System.Net.Http.Json;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class BilingualTests
{
    private readonly ApiFactory _factory;

    public BilingualTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Searching_in_Bangla_finds_the_same_item_as_searching_in_English()
    {
        var owner = await SignedInAsync();

        var inEnglish = await SearchAsync(owner, "Miniket");
        var inBangla = await SearchAsync(owner, "মিনিকেট");

        Assert.Single(inEnglish, i => i.Code == "RICE-001");
        Assert.Single(inBangla, i => i.Code == "RICE-001");
    }

    [Fact]
    public async Task A_Bangla_search_that_matches_several_items_returns_all_of_them()
    {
        var owner = await SignedInAsync();

        var rice = await SearchAsync(owner, "চাল");

        Assert.Contains(rice, i => i.Code == "RICE-001");
        Assert.Contains(rice, i => i.Code == "RICE-002");
    }

    [Fact]
    public async Task Searching_by_brand_finds_its_items_in_either_script()
    {
        var owner = await SignedInAsync();

        var inEnglish = await SearchAsync(owner, "Radhuni");
        var inBangla = await SearchAsync(owner, "রাঁধুনী");

        Assert.Contains(inEnglish, i => i.Code == "SPIC-002");
        Assert.Contains(inBangla, i => i.Code == "SPIC-002");
    }

    [Fact]
    public async Task Searching_by_category_or_its_shelf_finds_the_items_under_it()
    {
        var owner = await SignedInAsync();

        var byCategory = await SearchAsync(owner, "Masala");
        var byShelf = await SearchAsync(owner, "Cooking Essentials");
        var byShelfBangla = await SearchAsync(owner, "রান্নার উপকরণ");

        Assert.Contains(byCategory, i => i.Code == "SPIC-002");
        Assert.Contains(byShelf, i => i.Code == "SPIC-002");
        Assert.Contains(byShelfBangla, i => i.Code == "SPIC-002");
    }

    [Fact]
    public async Task Every_word_of_a_search_must_land_somewhere_and_the_best_name_match_comes_first()
    {
        var owner = await SignedInAsync();

        var mixed = await SearchAsync(owner, "radhuni মরিচ");
        Assert.Contains(mixed, i => i.Code == "SPIC-002");
        Assert.DoesNotContain(mixed, i => i.Code == "SPIC-001");

        // A word nothing has never empties the shelf: what the other words found is still shown.
        var halfJunk = await SearchAsync(owner, "chilli zzqx");
        Assert.Contains(halfJunk, i => i.Code == "SPIC-002");

        var nowhere = await SearchAsync(owner, "zzqx");
        Assert.Empty(nowhere);

        var misspelt = await SearchAsync(owner, "chili pouder");
        Assert.Equal("SPIC-002", misspelt[0].Code);

        var rice = await SearchAsync(owner, "rice");
        Assert.True(rice.Count >= 2);
        Assert.Contains("Rice", rice[0].Name, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Every_name_in_the_catalog_comes_back_in_both_languages()
    {
        var owner = await SignedInAsync();

        var page = await owner.GetFromJsonAsync<Envelope<PagePayload<BilingualItemRow>>>("/api/items?pageSize=100", ApiFactory.Json);
        var rice = page!.Data!.Items.Single(i => i.Code == "RICE-001");

        Assert.Equal("Miniket Rice 5kg", rice.Name);
        Assert.Equal("মিনিকেট চাল ৫ কেজি", rice.NameBn);
        Assert.Equal("Rice", rice.CategoryName);
        Assert.Equal("চাল", rice.CategoryNameBn);
        Assert.Equal("Fresh", rice.BrandName);
        Assert.Equal("ফ্রেশ", rice.BrandNameBn);
        Assert.Equal("pkt", rice.UnitShortName);
        Assert.Equal("প্যাকেট", rice.UnitShortNameBn);
    }

    [Fact]
    public async Task Variants_and_the_shop_itself_carry_Bengali_names()
    {
        var owner = await SignedInAsync();

        var page = await owner.GetFromJsonAsync<Envelope<PagePayload<BilingualItemRow>>>("/api/items?pageSize=100", ApiFactory.Json);
        var riceId = page!.Data!.Items.Single(i => i.Code == "RICE-001").ItemId;

        var detail = await owner.GetFromJsonAsync<Envelope<BilingualDetailRow>>($"/api/items/{riceId}", ApiFactory.Json);
        Assert.Contains(detail!.Data!.Variants, v => v.VariantNameBn == "মিনিকেট চাল ৫ কেজি - ২৫ কেজি");

        var me = await owner.GetFromJsonAsync<Envelope<BilingualSession>>("/api/auth/me", ApiFactory.Json);
        Assert.Equal("নোয়াখালী জেনারেল স্টোর", me!.Data!.Account.NameBn);
        Assert.Contains(me.Data.Branches, b => b.NameBn == "জোয়ার সাহারা");
    }

    [Fact]
    public async Task A_Bengali_name_written_through_the_API_is_read_back_intact()
    {
        var owner = await SignedInAsync();
        var created = await owner.PostAsJsonAsync("/api/items", new
        {
            name = "Green Chilli",
            nameBn = "কাঁচা মরিচ",
            sellingPrice = 80,
        });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var code = (await created.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!.Item.Code;

        var found = await SearchAsync(owner, "কাঁচা");
        var item = Assert.Single(found, i => i.Code == code);
        Assert.Equal("কাঁচা মরিচ", item.NameBn);

        await owner.DeleteAsync($"/api/items/{item.ItemId}");
    }

    private Task<HttpClient> SignedInAsync() =>
        _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

    private static async Task<IReadOnlyList<BilingualItemRow>> SearchAsync(HttpClient client, string term)
    {
        var page = await client.GetFromJsonAsync<Envelope<PagePayload<BilingualItemRow>>>(
            $"/api/items?pageSize=100&search={Uri.EscapeDataString(term)}", ApiFactory.Json);

        return page!.Data!.Items;
    }
}

public sealed record BilingualItemRow(
    int ItemId,
    string Name,
    string? NameBn,
    string Code,
    string? CategoryName,
    string? CategoryNameBn,
    string? BrandName,
    string? BrandNameBn,
    string? UnitShortName,
    string? UnitShortNameBn);

public sealed record BilingualDetailRow(IReadOnlyList<BilingualVariantRow> Variants);

public sealed record BilingualVariantRow(int VariantId, string VariantName, string? VariantNameBn);

public sealed record BilingualSession(BilingualAccount Account, IReadOnlyList<BilingualBranch> Branches);

public sealed record BilingualAccount(int AccountId, string Name, string? NameBn);

public sealed record BilingualBranch(int BranchId, string Name, string? NameBn);
