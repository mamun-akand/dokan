using System.Net;
using System.Net.Http.Json;
using Microsoft.Data.SqlClient;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class ItemScanTests
{
    private readonly ApiFactory _factory;

    public ItemScanTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task A_scan_says_ours_like_ours_or_new_and_fills_in_the_new_item()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var tag = new string(Guid.NewGuid().ToString("N").Where(char.IsLetter).Take(5).ToArray()).PadRight(5, 'q');
        var source = "test-" + tag;
        var kasundiBarcode = Ean13("894" + Random.Shared.NextInt64(100_000_000, 999_999_999));
        var drinkBarcode = Ean13("894" + Random.Shared.NextInt64(100_000_000, 999_999_999));

        await AddReferenceAsync(source, 1, $"ZETA{tag} Kasundi 265 ml", kasundiBarcode, 65m);
        await AddReferenceAsync(source, 2, $"QWERTY{tag} Glacier Drink 591ml", drinkBarcode, 210m);

        var created = await owner.PostAsJsonAsync("/api/items", new { name = $"Zeta{tag} Kasundi 265ml", sellingPrice = 60 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var itemId = (await created.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!.Item.ItemId;

        try
        {
            // Known to the reference list and one of ours has no barcode yet: offered, with a draft beside it.
            var match = await ScanAsync(owner, kasundiBarcode);
            Assert.Equal("match", match.Status);
            Assert.Equal(itemId, match.Candidates[0].Item.ItemId);
            Assert.NotNull(match.Draft);

            // Known to the reference list, nothing of ours like it: a filled-in new item.
            var drink = await ScanAsync(owner, drinkBarcode);
            Assert.Equal("reference", drink.Status);
            Assert.Empty(drink.Candidates);
            Assert.Equal($"QWERTY{tag} Glacier Drink 591ml", drink.Draft!.Name);
            Assert.Equal(210m, drink.Draft.Mrp);
            Assert.Equal(drinkBarcode, drink.Draft.Barcode);

            // Staff confirm the match the normal way; the next scan finds it ours - even typed as UPC with a space.
            Assert.Equal(HttpStatusCode.OK, (await owner.PutAsJsonAsync($"/api/items/{itemId}/barcode", new { barcode = match.Barcode })).StatusCode);
            var mine = await ScanAsync(owner, " " + kasundiBarcode);
            Assert.Equal("exists", mine.Status);
            Assert.Equal(itemId, mine.Item!.ItemId);

            // Nobody knows it, or it is not a barcode at all: a blank new item.
            Assert.Equal("unknown", (await ScanAsync(owner, Ean13("894" + Random.Shared.NextInt64(100_000_000, 999_999_999)))).Status);
            Assert.Equal("unknown", (await ScanAsync(owner, "12345")).Status);
        }
        finally
        {
            await owner.DeleteAsync($"/api/items/{itemId}");
            await using var connection = new SqlConnection(TestDatabase.ConnectionString);
            await connection.OpenAsync();
            await using var delete = new SqlCommand("DELETE FROM dbo.ItemReference WHERE Source = @source", connection);
            delete.Parameters.AddWithValue("@source", source);
            await delete.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    public async Task Staff_can_list_items_with_a_barcode_or_still_without_one()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var barcode = Ean13("894" + Random.Shared.NextInt64(100_000_000, 999_999_999));

        var withCode = await owner.PostAsJsonAsync("/api/items", new { name = $"Coded {tag}", barcode, sellingPrice = 10 });
        var without = await owner.PostAsJsonAsync("/api/items", new { name = $"Uncoded {tag}", sellingPrice = 10 });
        var withId = (await withCode.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!.Item.ItemId;
        var withoutId = (await without.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!.Item.ItemId;

        try
        {
            var coded = await owner.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>($"/api/items?pageSize=100&search={tag}&hasBarcode=true", ApiFactory.Json);
            var uncoded = await owner.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>($"/api/items?pageSize=100&search={tag}&hasBarcode=false", ApiFactory.Json);

            Assert.Equal([withId], coded!.Data!.Items.Select(i => i.ItemId));
            Assert.Equal([withoutId], uncoded!.Data!.Items.Select(i => i.ItemId));

            // Each row says whether it carries one, so the list can mark it.
            var both = await owner.GetFromJsonAsync<Envelope<PagePayload<BarcodeRow>>>($"/api/items?pageSize=100&search={tag}", ApiFactory.Json);
            Assert.True(both!.Data!.Items.Single(i => i.ItemId == withId).HasBarcode);
            Assert.False(both.Data.Items.Single(i => i.ItemId == withoutId).HasBarcode);
        }
        finally
        {
            await owner.DeleteAsync($"/api/items/{withId}");
            await owner.DeleteAsync($"/api/items/{withoutId}");
        }
    }

    [Fact]
    public async Task A_shopper_cannot_scan_the_reference_list()
    {
        var guest = _factory.CreateClient();

        var response = await guest.GetAsync("/api/items/scan/8941100512715");

        Assert.True(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden, response.StatusCode.ToString());
    }

    private static async Task<ScanRow> ScanAsync(HttpClient client, string code)
    {
        var response = await client.GetAsync($"/api/items/scan/{Uri.EscapeDataString(code)}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<Envelope<ScanRow>>(ApiFactory.Json))!.Data!;
    }

    private static async Task AddReferenceAsync(string source, int sourceItemId, string name, string barcode, decimal mrp)
    {
        await using var connection = new SqlConnection(TestDatabase.ConnectionString);
        await connection.OpenAsync();
        await using var insert = new SqlCommand(
            "INSERT dbo.ItemReference (Source, SourceItemId, ItemName, Barcode, BarcodeKey, Mrp) VALUES (@source, @id, @name, @barcode, @barcode, @mrp)",
            connection);
        insert.Parameters.AddWithValue("@source", source);
        insert.Parameters.AddWithValue("@id", sourceItemId);
        insert.Parameters.AddWithValue("@name", name);
        insert.Parameters.AddWithValue("@barcode", barcode);
        insert.Parameters.AddWithValue("@mrp", mrp);
        await insert.ExecuteNonQueryAsync();
    }

    private static string Ean13(string twelve)
    {
        var sum = twelve.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum();

        return twelve + (10 - sum % 10) % 10;
    }
}

public sealed record ScanRow(string Status, string Barcode, ScanItemRow? Item, IReadOnlyList<ScanCandidateRow> Candidates, ScanDraftRow? Draft);

public sealed record ScanItemRow(int ItemId, string Name, string Code, bool IsActive);

public sealed record ScanCandidateRow(ScanItemRow Item, double Score);

public sealed record ScanDraftRow(string Name, int? CategoryId, int? BrandId, int? UnitId, decimal Mrp, decimal SellingPrice, string Barcode);

public sealed record BarcodeRow(int ItemId, bool HasBarcode);
