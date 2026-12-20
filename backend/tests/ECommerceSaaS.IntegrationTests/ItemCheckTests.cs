using System.Net;
using System.Net.Http.Json;
using Microsoft.Data.SqlClient;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class ItemCheckTests
{
    private readonly ApiFactory _factory;

    public ItemCheckTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task A_pack_only_a_product_database_knows_is_filled_in_from_it_and_asked_about_once()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var tag = Tag();
        var barcode = Ean13("894" + Random.Shared.NextInt64(100_000_000, 999_999_999));
        _factory.Products.Know(barcode, "Glacier Water", $"Zeta{tag}", "500 ml", "https://images.openfoodfacts.org/images/glacier.jpg");

        try
        {
            var scan = await ScanAsync(owner, barcode);
            Assert.Equal("reference", scan.Status);
            Assert.Equal("openfoodfacts", scan.Reference!.Source);
            Assert.Equal($"Zeta{tag} Glacier Water 500ml", scan.Draft!.Name);
            Assert.Equal("medium", scan.Check!.Confidence);

            // The answer is kept: the next scan does not ask again.
            await ScanAsync(owner, barcode);
            Assert.Equal(1, _factory.Products.TimesAsked(barcode));

            // A check before saving offers the database's picture and says the size is wrong.
            var check = await CheckAsync(owner, new { barcode, name = $"Zeta{tag} Glacier Water 250ml" });
            Assert.Contains(check.Findings, f => f.Code == "size-mismatch" && f.Suggestion == $"Zeta{tag} Glacier Water 500ml");
            Assert.Contains(check.Findings, f => f.Code == "picture-missing" && f.Suggestion == "https://images.openfoodfacts.org/images/glacier.jpg");
            Assert.Equal("Bangladesh", check.OriginName);
        }
        finally
        {
            await DeleteCacheAsync(barcode);
        }
    }

    [Fact]
    public async Task Another_shops_saved_item_is_evidence_and_our_own_is_a_duplicate()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var other = await _factory.CreateSignedInClientAsync(TestDatabase.SecondAccountCode, TestDatabase.SecondAccountOwner, TestDatabase.Password);
        var tag = Tag();
        var barcode = Ean13("894" + Random.Shared.NextInt64(100_000_000, 999_999_999));

        var theirs = await other.PostAsJsonAsync("/api/items", new { name = $"Qwerty{tag} Kasundi 265ml", barcode, sellingPrice = 60 });
        Assert.Equal(HttpStatusCode.Created, theirs.StatusCode);
        var theirId = (await theirs.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!.Item.ItemId;
        int? ourId = null;

        try
        {
            // Typed as something else entirely: the other shop's name is offered instead - never its shop or price.
            var wrong = await CheckAsync(owner, new { barcode, name = "Mustard Oil 1L" });
            var source = Assert.Single(wrong.Sources);
            Assert.Equal("shops", source.Source);
            Assert.Contains(wrong.Findings, f => f.Code == "name-mismatch" && f.Suggestion == $"Qwerty{tag} Kasundi 265ml");

            var right = await CheckAsync(owner, new { barcode, name = $"Qwerty{tag} Kasundi 265 ml" });
            Assert.Contains(right.Findings, f => f.Code == "verified");

            // Saved with the barcode, a second new item with it is a duplicate - the item itself is not.
            var ours = await owner.PostAsJsonAsync("/api/items", new { name = $"Qwerty{tag} Kasundi 265ml", barcode, sellingPrice = 60 });
            ourId = (await ours.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!.Item.ItemId;

            var again = await CheckAsync(owner, new { barcode, name = $"Qwerty{tag} Kasundi 265ml" });
            Assert.Contains(again.Findings, f => f.Code == "barcode-duplicate" && f.Severity == "error");

            var itself = await CheckAsync(owner, new { itemId = ourId, barcode, name = $"Qwerty{tag} Kasundi 265ml" });
            Assert.DoesNotContain(itself.Findings, f => f.Code == "barcode-duplicate");
        }
        finally
        {
            await other.DeleteAsync($"/api/items/{theirId}");
            if (ourId is not null)
            {
                await owner.DeleteAsync($"/api/items/{ourId}");
            }

            await DeleteCacheAsync(barcode);
        }
    }

    // The editor opens with the best the sources agree on, not the reference list's word alone.
    [Fact]
    public async Task A_scan_drafts_what_the_sources_agree_on_even_against_the_reference_list()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var other = await _factory.CreateSignedInClientAsync(TestDatabase.SecondAccountCode, TestDatabase.SecondAccountOwner, TestDatabase.Password);
        var tag = Tag();
        var source = "test-" + tag;
        var wrong = Ean13("894" + Random.Shared.NextInt64(100_000_000, 999_999_999));
        var sizeless = Ean13("894" + Random.Shared.NextInt64(100_000_000, 999_999_999));
        const string picture = "https://images.openfoodfacts.org/images/chilli.jpg";

        // The list files the chilli pack as turmeric; another shop and Open Food Facts say chilli.
        await AddReferenceAsync(source, 1, $"Radhuni{tag} Turmeric Powder 200g", wrong);
        var theirs = await other.PostAsJsonAsync("/api/items", new { name = $"Radhuni{tag} Chilli Powder 200g", barcode = wrong, sellingPrice = 90 });
        var theirId = (await theirs.Content.ReadFromJsonAsync<Envelope<ItemDetailRow>>(ApiFactory.Json))!.Data!.Item.ItemId;
        _factory.Products.Know(wrong, "Chilli Powder", $"Radhuni{tag}", "200 g", picture);

        // The list has the pack without its size; the database knows it.
        await AddReferenceAsync(source, 2, $"Zeta{tag} Kasundi", sizeless);
        _factory.Products.Know(sizeless, "Kasundi", $"Zeta{tag}", "265 ml");

        try
        {
            var outvoted = await ScanAsync(owner, wrong);
            Assert.Equal($"Radhuni{tag} Chilli Powder 200g", outvoted.Draft!.Name);
            Assert.Null(outvoted.Draft.NameBn);
            Assert.Equal(picture, outvoted.Draft.ImageUrl);
            Assert.Equal(0m, outvoted.Draft.Mrp);   // the list row's MRP is turmeric's, not this pack's
            Assert.Equal("shops", outvoted.Reference!.Source);  // the most shop-like agreeing source
            Assert.Contains(outvoted.Check!.Findings, f => f.Code == "reference-doubtful");

            var sized = await ScanAsync(owner, sizeless);
            Assert.Equal($"Zeta{tag} Kasundi 265ml", sized.Draft!.Name);
            Assert.Equal("high", sized.Check!.Confidence);
            Assert.Equal(100m, sized.Draft.Mrp);     // the list stands: its MRP too
            Assert.Equal("reference", sized.Reference!.Source);
        }
        finally
        {
            await other.DeleteAsync($"/api/items/{theirId}");
            await using var connection = new SqlConnection(TestDatabase.ConnectionString);
            await connection.OpenAsync();
            await using var delete = new SqlCommand("DELETE FROM dbo.ItemReference WHERE Source = @source", connection);
            delete.Parameters.AddWithValue("@source", source);
            await delete.ExecuteNonQueryAsync();
            await DeleteCacheAsync(wrong);
            await DeleteCacheAsync(sizeless);
        }
    }

    // Seen on real data: Open Products Facts knows Diamond foil only by a French name ("Papier Allumiun").
    [Fact]
    public async Task A_name_in_another_language_confirms_nothing_and_contests_nothing()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var tag = Tag();
        var source = "test-" + tag;
        var barcode = Ean13("894" + Random.Shared.NextInt64(100_000_000, 999_999_999));
        await AddReferenceAsync(source, 1, $"Diamond{tag} Aluminium Foil 37.5 Sq.ft.", barcode);
        _factory.Products.Know(barcode, "Papier alu", $"Diamond{tag}", language: "fr");

        try
        {
            var scan = await ScanAsync(owner, barcode);
            Assert.Equal($"Diamond{tag} Aluminium Foil 37.5 Sq.ft.", scan.Draft!.Name);
            Assert.Equal("medium", scan.Check!.Confidence);
            Assert.DoesNotContain(scan.Check.Findings, f => f.Severity is "warn" or "error");
        }
        finally
        {
            await using var connection = new SqlConnection(TestDatabase.ConnectionString);
            await connection.OpenAsync();
            await using var delete = new SqlCommand("DELETE FROM dbo.ItemReference WHERE Source = @source", connection);
            delete.Parameters.AddWithValue("@source", source);
            await delete.ExecuteNonQueryAsync();
            await DeleteCacheAsync(barcode);
        }
    }

    [Fact]
    public async Task A_mistyped_barcode_is_an_error_and_a_shopper_cannot_check()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

        var typo = await CheckAsync(owner, new { barcode = "8941100512716", name = "Anything" });
        Assert.False(typo.BarcodeValid);
        Assert.Contains(typo.Findings, f => f.Code == "barcode-invalid");

        var guest = await _factory.CreateClient().PostAsJsonAsync("/api/items/check", new { barcode = "8941100512715" });
        Assert.True(guest.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden, guest.StatusCode.ToString());

        // Only a picture some source gave us is ever fetched.
        var picture = await owner.PostAsJsonAsync("/api/items/check/picture", new { url = "https://example.com/anything.jpg" });
        Assert.Equal(HttpStatusCode.BadRequest, picture.StatusCode);
    }

    private static async Task<ScanCheckRow> ScanAsync(HttpClient client, string code)
    {
        var response = await client.GetAsync($"/api/items/scan/{Uri.EscapeDataString(code)}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<Envelope<ScanCheckRow>>(ApiFactory.Json))!.Data!;
    }

    private static async Task<CheckRow> CheckAsync(HttpClient client, object body)
    {
        var response = await client.PostAsJsonAsync("/api/items/check", body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<Envelope<CheckRow>>(ApiFactory.Json))!.Data!;
    }

    private static async Task DeleteCacheAsync(string barcode)
    {
        await using var connection = new SqlConnection(TestDatabase.ConnectionString);
        await connection.OpenAsync();
        await using var delete = new SqlCommand("DELETE FROM dbo.ProductSourceCache WHERE BarcodeKey = @key", connection);
        delete.Parameters.AddWithValue("@key", barcode);
        await delete.ExecuteNonQueryAsync();
    }

    private static async Task AddReferenceAsync(string source, int sourceItemId, string name, string barcode)
    {
        await using var connection = new SqlConnection(TestDatabase.ConnectionString);
        await connection.OpenAsync();
        await using var insert = new SqlCommand(
            "INSERT dbo.ItemReference (Source, SourceItemId, ItemName, Barcode, BarcodeKey, Mrp) VALUES (@source, @id, @name, @barcode, @barcode, 100)",
            connection);
        insert.Parameters.AddWithValue("@source", source);
        insert.Parameters.AddWithValue("@id", sourceItemId);
        insert.Parameters.AddWithValue("@name", name);
        insert.Parameters.AddWithValue("@barcode", barcode);
        await insert.ExecuteNonQueryAsync();
    }

    private static string Tag() =>
        new string(Guid.NewGuid().ToString("N").Where(char.IsLetter).Take(5).ToArray()).PadRight(5, 'q');

    private static string Ean13(string twelve)
    {
        var sum = twelve.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum();

        return twelve + (10 - sum % 10) % 10;
    }
}

public sealed record ScanCheckRow(string Status, ScanReferenceRow? Reference, CheckDraftRow? Draft, CheckRow? Check);

public sealed record CheckDraftRow(string Name, string? NameBn, string? ImageUrl, decimal Mrp);

public sealed record ScanReferenceRow(string Name, string Source);

public sealed record CheckRow(bool BarcodeValid, string? OriginName, string Confidence, IReadOnlyList<CheckSourceRow> Sources, IReadOnlyList<CheckFindingRow> Findings);

public sealed record CheckSourceRow(string Source, string Name, bool Agrees);

public sealed record CheckFindingRow(string Code, string Severity, string? Value, string? Suggestion, int? BrandId);
