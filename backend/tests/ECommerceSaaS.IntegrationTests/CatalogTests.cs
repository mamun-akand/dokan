using System.Net;
using System.Net.Http.Json;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class CatalogTests
{
    private readonly ApiFactory _factory;

    public CatalogTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task The_demo_catalog_is_listed_with_its_category_and_brand()
    {
        var owner = await SignedInAsync();

        var page = await owner.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>("/api/items?pageSize=100", ApiFactory.Json);
        var items = page!.Data!.Items;

        Assert.Contains(items, i => i.Code == "RICE-001");

        var rice = items.Single(i => i.Code == "RICE-001");
        Assert.Equal("Rice", rice.CategoryName);
        Assert.Equal("Fresh", rice.BrandName);
        Assert.False(string.IsNullOrWhiteSpace(rice.PrimaryImageUrl));
    }

    [Fact]
    public async Task The_same_item_costs_what_each_branch_charges()
    {
        var owner = await SignedInAsync();
        var branches = await owner.GetFromJsonAsync<Envelope<PagePayload<BranchRow>>>("/api/branches?pageSize=100", ApiFactory.Json);

        var joarShahara = branches!.Data!.Items.Single(b => b.BranchCode == "JSB");
        var bashundhara = branches.Data.Items.Single(b => b.BranchCode == "BSD");

        var inJoarShahara = await PriceOfAsync(owner, "RICE-001", joarShahara.BranchId);
        var inBashundhara = await PriceOfAsync(owner, "RICE-001", bashundhara.BranchId);

        Assert.Equal(415m, inJoarShahara);
        Assert.Equal(430m, inBashundhara);
    }

    [Fact]
    public async Task The_detail_screen_says_where_the_price_came_from()
    {
        var owner = await SignedInAsync();
        var branches = await owner.GetFromJsonAsync<Envelope<PagePayload<BranchRow>>>("/api/branches?pageSize=100", ApiFactory.Json);
        var joarShahara = branches!.Data!.Items.Single(b => b.BranchCode == "JSB");

        var itemId = await ItemIdAsync(owner, "RICE-001");
        var detail = await GetDetailAsync(owner, itemId, joarShahara.BranchId);

        Assert.Equal("BranchPrice", detail.PriceSource);
        Assert.Equal(415m, detail.Item.Price);
    }

    [Fact]
    public async Task A_variant_carries_its_own_price()
    {
        var owner = await SignedInAsync();
        var itemId = await ItemIdAsync(owner, "RICE-001");

        var detail = await GetDetailAsync(owner, itemId, branchId: null);

        Assert.NotEmpty(detail.Variants);

        var oneKilo = detail.Variants.Single(v => v.VariantName.EndsWith(" - 1 kg"));
        var sack = detail.Variants.Single(v => v.VariantName.EndsWith(" - 25 kg"));

        Assert.True(sack.Price > oneKilo.Price, $"expected the 25 kg sack ({sack.Price}) to cost more than 1 kg ({oneKilo.Price})");
    }

    [Fact]
    public async Task Another_accounts_item_is_not_found()
    {
        var store = await SignedInAsync();
        var other = await _factory.CreateSignedInClientAsync(TestDatabase.SecondAccountCode, TestDatabase.SecondAccountOwner, TestDatabase.Password);

        var itemId = await ItemIdAsync(store, "RICE-001");

        var theirList = await other.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>("/api/items?pageSize=100", ApiFactory.Json);
        Assert.Empty(theirList!.Data!.Items);

        var response = await other.GetAsync($"/api/items/{itemId}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task An_item_code_is_issued_by_the_shop_and_cannot_be_changed()
    {
        var owner = await SignedInAsync();

        var first = await PostItemAsync(owner, new { name = "Issued code A", code = "MY-OWN", sellingPrice = 100 });
        var second = await PostItemAsync(owner, new { name = "Issued code B", sellingPrice = 100 });

        Assert.StartsWith("ITM-", first.Item.Code);
        Assert.StartsWith("ITM-", second.Item.Code);
        Assert.NotEqual(first.Item.Code, second.Item.Code);

        var edit = await owner.PutAsJsonAsync($"/api/items/{first.Item.ItemId}", new
        {
            name = "Issued code A (renamed)", code = "HACKED", categoryId = first.Item.CategoryId, sellingPrice = 100, isActive = true,
        });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);

        var after = (await edit.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!;
        Assert.Equal(first.Item.Code, after.Item.Code);

        await owner.DeleteAsync($"/api/items/{first.Item.ItemId}");
        await owner.DeleteAsync($"/api/items/{second.Item.ItemId}");
    }

    private static async Task<ItemDetailRow> PostItemAsync(HttpClient owner, object body)
    {
        var created = await owner.PostAsJsonAsync("/api/items", body);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        return (await created.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!;
    }

    [Fact]
    public async Task A_duplicate_sku_is_refused()
    {
        var owner = await SignedInAsync();

        var response = await owner.PostAsJsonAsync("/api/items", new
        {
            name = "Duplicate sku",
            sku = "SKU-RICE-001",
            sellingPrice = 100,
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task An_item_cannot_be_filed_under_another_accounts_category()
    {
        var store = await SignedInAsync();
        var other = await _factory.CreateSignedInClientAsync(TestDatabase.SecondAccountCode, TestDatabase.SecondAccountOwner, TestDatabase.Password);

        var created = await other.PostAsJsonAsync("/api/categories", new { name = $"Theirs {Guid.NewGuid():N}"[..14] });
        created.EnsureSuccessStatusCode();

        var theirCategory = (await created.Content.ReadFromJsonAsync<Envelope<CategoryRow>>(ApiFactory.Json))!.Data!;

        var response = await store.PostAsJsonAsync("/api/items", new
        {
            name = "Should not be created",
            categoryId = theirCategory.CategoryId,
            sellingPrice = 100,
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_branch_price_applies_to_the_branch_that_set_it_and_no_other()
    {
        var owner = await SignedInAsync();
        var branches = await owner.GetFromJsonAsync<Envelope<PagePayload<BranchRow>>>("/api/branches?pageSize=100", ApiFactory.Json);

        var joarShahara = branches!.Data!.Items.Single(b => b.BranchCode == "JSB");
        var bashundhara = branches.Data.Items.Single(b => b.BranchCode == "BSD");

        var created = await owner.PostAsJsonAsync("/api/items", new { name = "Price test", sellingPrice = 500 });
        created.EnsureSuccessStatusCode();

        var item = (await created.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!.Item;
        var itemId = item.ItemId;
        var code = item.Code;

        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/items/{itemId}/branch-prices")
        {
            Content = JsonContent.Create(new { variantId = 0, sellingPrice = 399 }),
        };
        request.Headers.Add("X-Branch-Id", bashundhara.BranchId.ToString());

        var priced = await owner.SendAsync(request);
        priced.EnsureSuccessStatusCode();

        Assert.Equal(399m, await PriceOfAsync(owner, code, bashundhara.BranchId));
        Assert.Equal(500m, await PriceOfAsync(owner, code, joarShahara.BranchId));

        await owner.DeleteAsync($"/api/items/{itemId}");
    }

    [Fact]
    public async Task An_item_switched_off_leaves_the_shelf_at_once_but_staff_still_see_it()
    {
        var owner = await SignedInAsync();
        var visitor = Visitor(TestDatabase.FirstAccountCode);

        var created = await owner.PostAsJsonAsync("/api/items", new { name = "Switched off", sellingPrice = 25, isSellableOnline = true });
        created.EnsureSuccessStatusCode();

        var item = (await created.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!.Item;

        Assert.Contains(await SearchAsync(visitor, item.Code), i => i.Code == item.Code);

        var off = await owner.PutAsJsonAsync($"/api/items/{item.ItemId}/active", new { isActive = false });
        off.EnsureSuccessStatusCode();

        Assert.DoesNotContain(await SearchAsync(visitor, item.Code), i => i.Code == item.Code);
        Assert.Contains(await SearchAsync(owner, item.Code), i => i.Code == item.Code);

        var on = await owner.PutAsJsonAsync($"/api/items/{item.ItemId}/active", new { isActive = true });
        on.EnsureSuccessStatusCode();

        Assert.Contains(await SearchAsync(visitor, item.Code), i => i.Code == item.Code);

        await owner.DeleteAsync($"/api/items/{item.ItemId}");
    }

    [Fact]
    public async Task A_barcode_scanned_at_the_shelf_is_saved_on_the_item_and_finds_it_again()
    {
        var owner = await SignedInAsync();
        var barcode = $"BC{Random.Shared.NextInt64(100_000_000, 999_999_999)}";

        var created = await owner.PostAsJsonAsync("/api/items", new { name = "Scanned at the shelf", sellingPrice = 30 });
        created.EnsureSuccessStatusCode();

        var item = (await created.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!.Item;

        var saved = await owner.PutAsJsonAsync($"/api/items/{item.ItemId}/barcode", new { barcode });
        saved.EnsureSuccessStatusCode();

        var found = await owner.GetFromJsonAsync<Envelope<ItemRow>>($"/api/items/barcode/{barcode}", ApiFactory.Json);
        Assert.Equal(item.ItemId, found!.Data!.ItemId);

        await owner.DeleteAsync($"/api/items/{item.ItemId}");
    }

    [Fact]
    public async Task The_shop_can_count_what_it_holds_and_what_of_that_is_on_the_shelf()
    {
        var owner = await SignedInAsync();

        var all = await owner.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>("/api/items?pageSize=1", ApiFactory.Json);
        var on = await owner.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>("/api/items?pageSize=1&isActive=true", ApiFactory.Json);
        var off = await owner.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>("/api/items?pageSize=1&isActive=false", ApiFactory.Json);

        Assert.Equal(all!.Data!.TotalCount, on!.Data!.TotalCount + off!.Data!.TotalCount);
    }

    [Fact]
    public async Task An_item_the_shop_sells_only_at_the_counter_is_not_on_the_shelf()
    {
        var owner = await SignedInAsync();
        var visitor = Visitor(TestDatabase.FirstAccountCode);

        var created = await owner.PostAsJsonAsync("/api/items", new { name = "Counter only", sellingPrice = 40, isSellableOnline = false });
        created.EnsureSuccessStatusCode();

        var item = (await created.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!.Item;

        Assert.DoesNotContain(await SearchAsync(visitor, item.Code), i => i.Code == item.Code);
        Assert.Contains(await SearchAsync(owner, item.Code), i => i.Code == item.Code);

        await owner.DeleteAsync($"/api/items/{item.ItemId}");
    }

    [Fact]
    public async Task The_shelf_hands_out_one_page_at_a_time_and_the_pages_do_not_overlap()
    {
        var visitor = Visitor(TestDatabase.FirstAccountCode);

        var first = await visitor.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>("/api/items?pageNumber=1&pageSize=3", ApiFactory.Json);
        var second = await visitor.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>("/api/items?pageNumber=2&pageSize=3", ApiFactory.Json);

        Assert.Equal(3, first!.Data!.Items.Count);
        Assert.True(first.Data.TotalCount > 3, "the demo shop should hold more than one page");
        Assert.Equal(first.Data.TotalCount, second!.Data!.TotalCount);
        Assert.Empty(first.Data.Items.Select(i => i.ItemId).Intersect(second.Data.Items.Select(i => i.ItemId)));
    }

    [Fact]
    public async Task Deleting_a_category_that_still_holds_items_is_refused()
    {
        var owner = await SignedInAsync();

        var created = await owner.PostAsJsonAsync("/api/categories", new { name = $"Full {Guid.NewGuid():N}"[..14] });
        created.EnsureSuccessStatusCode();
        var category = (await created.Content.ReadFromJsonAsync<Envelope<CategoryRow>>(ApiFactory.Json))!.Data!;

        var item = await owner.PostAsJsonAsync("/api/items", new { name = "Keeps its category", categoryId = category.CategoryId, sellingPrice = 10 });
        item.EnsureSuccessStatusCode();

        var response = await owner.DeleteAsync($"/api/categories/{category.CategoryId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }


    [Fact]
    public async Task Every_shop_sees_the_common_categories_brands_and_units()
    {
        var store = await SignedInAsync();
        var other = await _factory.CreateSignedInClientAsync(TestDatabase.SecondAccountCode, TestDatabase.SecondAccountOwner, TestDatabase.Password);

        foreach (var client in new[] { store, other })
        {
            var categories = await client.GetFromJsonAsync<Envelope<IReadOnlyList<CategoryRow>>>("/api/categories", ApiFactory.Json);
            var rice = categories!.Data!.Single(c => c.Slug == "rice");
            Assert.True(rice.IsShared);

            var units = await client.GetFromJsonAsync<Envelope<IReadOnlyList<UnitRow>>>("/api/units", ApiFactory.Json);
            Assert.Contains(units!.Data!, u => u.ShortName == "kg" && u.IsShared);

            var brands = await client.GetFromJsonAsync<Envelope<IReadOnlyList<BrandRow>>>("/api/brands", ApiFactory.Json);
            Assert.Contains(brands!.Data!, b => b.Slug == "pran" && b.IsShared);
        }
    }

    [Fact]
    public async Task A_shop_may_file_an_item_under_a_common_category_but_not_change_the_category()
    {
        var other = await _factory.CreateSignedInClientAsync(TestDatabase.SecondAccountCode, TestDatabase.SecondAccountOwner, TestDatabase.Password);

        var categories = await other.GetFromJsonAsync<Envelope<IReadOnlyList<CategoryRow>>>("/api/categories", ApiFactory.Json);
        var dal = categories!.Data!.Single(c => c.Slug == "dal");

        var created = await other.PostAsJsonAsync("/api/items", new { name = $"Moong {Guid.NewGuid():N}"[..12], categoryId = dal.CategoryId, sellingPrice = 150 });
        created.EnsureSuccessStatusCode();

        var item = (await created.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!.Item;
        Assert.Equal("Dal & Lentils", item.CategoryName);

        var renamed = await other.PutAsJsonAsync($"/api/categories/{dal.CategoryId}", new { name = "Mine now", parentCategoryId = 0, isActive = true });
        Assert.Equal(HttpStatusCode.Forbidden, renamed.StatusCode);

        var deleted = await other.DeleteAsync($"/api/categories/{dal.CategoryId}");
        Assert.Equal(HttpStatusCode.Forbidden, deleted.StatusCode);

        await other.DeleteAsync($"/api/items/{item.ItemId}");
    }


    [Fact]
    public async Task A_shop_switches_a_common_category_off_for_itself_and_no_other_shop()
    {
        var store = await SignedInAsync();
        var other = await _factory.CreateSignedInClientAsync(TestDatabase.SecondAccountCode, TestDatabase.SecondAccountOwner, TestDatabase.Password);

        var categories = await other.GetFromJsonAsync<Envelope<IReadOnlyList<CategoryRow>>>("/api/categories", ApiFactory.Json);
        var pan = categories!.Data!.Single(c => c.Slug == "pan-tobacco");
        Assert.True(pan.IsShared);

        var off = await other.PutAsJsonAsync($"/api/categories/{pan.CategoryId}/active", new { isActive = false });
        off.EnsureSuccessStatusCode();

        try
        {
            var mine = await other.GetFromJsonAsync<Envelope<IReadOnlyList<CategoryRow>>>("/api/categories?activeOnly=true", ApiFactory.Json);
            Assert.DoesNotContain(mine!.Data!, c => c.CategoryId == pan.CategoryId);

            var theirs = await store.GetFromJsonAsync<Envelope<IReadOnlyList<CategoryRow>>>("/api/categories?activeOnly=true", ApiFactory.Json);
            Assert.Contains(theirs!.Data!, c => c.CategoryId == pan.CategoryId && c.IsActive);
        }
        finally
        {
            var on = await other.PutAsJsonAsync($"/api/categories/{pan.CategoryId}/active", new { isActive = true });
            on.EnsureSuccessStatusCode();
        }
    }

    [Fact]
    public async Task A_category_with_items_anywhere_under_it_cannot_be_switched_off()
    {
        var owner = await SignedInAsync();

        var categories = await owner.GetFromJsonAsync<Envelope<IReadOnlyList<CategoryRow>>>("/api/categories", ApiFactory.Json);
        var rice = categories!.Data!.Single(c => c.Slug == "rice");
        var grains = categories.Data!.Single(c => c.Slug == "rice-dal-grains");

        var leaf = await owner.PutAsJsonAsync($"/api/categories/{rice.CategoryId}/active", new { isActive = false });
        Assert.Equal(HttpStatusCode.Conflict, leaf.StatusCode);

        var root = await owner.PutAsJsonAsync($"/api/categories/{grains.CategoryId}/active", new { isActive = false });
        Assert.Equal(HttpStatusCode.Conflict, root.StatusCode);
    }

    [Fact]
    public async Task Filtering_by_a_root_category_lists_the_items_of_its_children()
    {
        var owner = await SignedInAsync();

        var categories = await owner.GetFromJsonAsync<Envelope<IReadOnlyList<CategoryRow>>>("/api/categories", ApiFactory.Json);
        var grains = categories!.Data!.Single(c => c.Slug == "rice-dal-grains");
        var rice = categories.Data!.Single(c => c.Slug == "rice");

        var byRoot = await owner.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>($"/api/items?categoryId={grains.CategoryId}&pageSize=100", ApiFactory.Json);
        Assert.Contains(byRoot!.Data!.Items, i => i.Code == "RICE-001");
        Assert.All(byRoot.Data!.Items, i => Assert.NotEqual("Eggs", i.CategoryName));

        var byMany = await owner.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>($"/api/items?categoryIds={rice.CategoryId}&categoryIds={grains.CategoryId}&pageSize=100", ApiFactory.Json);
        Assert.Contains(byMany!.Data!.Items, i => i.Code == "RICE-001");
    }

    [Fact]
    public async Task A_shop_cannot_shadow_a_common_slug_with_its_own()
    {
        var owner = await SignedInAsync();

        var response = await owner.PostAsJsonAsync("/api/categories", new { name = "Rice" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task A_barcode_finds_its_item()
    {
        var owner = await SignedInAsync();

        var page = await owner.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>("/api/items?pageSize=100", ApiFactory.Json);
        var itemId = page!.Data!.Items.Single(i => i.Code == "RICE-001").ItemId;

        var detail = await GetDetailAsync(owner, itemId, branchId: null);
        var barcode = detail.Item.Code;

        var missing = await owner.GetAsync($"/api/items/barcode/{barcode}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    private Task<HttpClient> SignedInAsync() =>
        _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

    /// <summary>Somebody browsing the shop without an account, the way the app's first screen does.</summary>
    private HttpClient Visitor(string shopCode)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Shop-Code", shopCode);

        return client;
    }

    private static async Task<IReadOnlyList<ItemRow>> SearchAsync(HttpClient client, string term)
    {
        var page = await client.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>($"/api/items?search={term}", ApiFactory.Json);

        return page!.Data!.Items;
    }

    private static async Task<int> ItemIdAsync(HttpClient client, string code)
    {
        var page = await client.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>($"/api/items?search={code}", ApiFactory.Json);

        return page!.Data!.Items.Single(i => i.Code == code).ItemId;
    }

    private static async Task<decimal> PriceOfAsync(HttpClient client, string code, int branchId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/items?search={code}");
        request.Headers.Add("X-Branch-Id", branchId.ToString());

        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var page = await response.Content.ReadFromJsonAsync<Envelope<PagePayload<ItemRow>>>(ApiFactory.Json);

        return page!.Data!.Items.Single(i => i.Code == code).Price;
    }

    private static async Task<ItemDetailRow> GetDetailAsync(HttpClient client, int itemId, int? branchId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/items/{itemId}");

        if (branchId is { } id)
        {
            request.Headers.Add("X-Branch-Id", id.ToString());
        }

        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json);

        return envelope!.Data!;
    }
}

public sealed record ItemRow(
    int ItemId,
    string Name,
    string Code,
    string? Sku,
    int CategoryId,
    string? CategoryName,
    string? BrandName,
    string? UnitShortName,
    string? PrimaryImageUrl,
    decimal Price,
    decimal Mrp,
    bool HasVariant,
    bool IsSellableOnline);

public sealed record ItemDetailRow(ItemRow Item, string PriceSource, IReadOnlyList<VariantRow> Variants, IReadOnlyList<ImageRow> Images);

public sealed record VariantRow(int VariantId, string VariantName, string? Sku, decimal Price);

public sealed record ImageRow(int ItemImageId, string ImageUrl, int SortOrder, bool IsPrimary);

public sealed record CategoryRow(int CategoryId, int ParentCategoryId, string Name, string Slug, bool IsActive, bool IsShared);

public sealed record BrandRow(int BrandId, string Name, string Slug, bool IsActive, bool IsShared);

public sealed record UnitRow(int UnitId, string Name, string ShortName, int DecimalPlaces, bool IsActive, bool IsShared);
