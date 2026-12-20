using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Security;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class ApiProtectionTests
{
    private readonly ApiFactory _factory;

    public ApiProtectionTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Shoppers_see_the_whole_shelf_but_never_the_cost_side()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

        var created = await owner.PostAsJsonAsync("/api/items", new
        {
            name = "Costed item", sellingPrice = 120, purchasePrice = 80, reorderLevel = 5, barcode = "8901234567890", isSellableOnline = false,
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var item = (await created.Content.ReadFromJsonAsync<Envelope<CostedItemRow>>(ApiFactory.Json))!.Data!;

        try
        {
            // The owner still gets the full record.
            var staffView = (await owner.GetFromJsonAsync<Envelope<CostedItemRow>>($"/api/items/{item.Item.ItemId}", ApiFactory.Json))!.Data!;
            Assert.Equal(80, staffView.PurchasePrice);
            Assert.Equal(5, staffView.ReorderLevel);
            Assert.Equal("8901234567890", staffView.Barcode);

            // A visitor sees the item, even one not marked for online sale, but the cost fields are blank.
            var visitor = _factory.CreateClient();
            visitor.DefaultRequestHeaders.Add(RequestHeaders.ShopCode, TestDatabase.FirstAccountCode);

            var guestView = (await visitor.GetFromJsonAsync<Envelope<CostedItemRow>>($"/api/items/{item.Item.ItemId}", ApiFactory.Json))!.Data!;
            Assert.Equal("Costed item", guestView.Item.Name);
            Assert.Equal(120, guestView.Item.Price);
            Assert.Equal(0, guestView.PurchasePrice);
            Assert.Equal(0, guestView.ReorderLevel);
            Assert.Null(guestView.Barcode);

            // So does a signed-in customer.
            var phone = "019" + Random.Shared.NextInt64(10_000_000, 99_999_999);
            var registered = await visitor.PostAsJsonAsync("/api/auth/register", new
            {
                accountCode = TestDatabase.FirstAccountCode, fullName = "Cost Curious", phone, password = "Shopper@123",
            });
            Assert.True(registered.IsSuccessStatusCode);
            var session = (await registered.Content.ReadFromJsonAsync<Envelope<SessionPayload>>(ApiFactory.Json))!.Data!;

            var shopper = _factory.CreateClient();
            shopper.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

            var customerView = (await shopper.GetFromJsonAsync<Envelope<CostedItemRow>>($"/api/items/{item.Item.ItemId}", ApiFactory.Json))!.Data!;
            Assert.Equal(0, customerView.PurchasePrice);
            Assert.Null(customerView.Barcode);
        }
        finally
        {
            await owner.DeleteAsync($"/api/items/{item.Item.ItemId}");
        }
    }

    [Fact]
    public async Task A_sealed_client_gets_sealed_replies_and_a_plain_client_is_untouched()
    {
        var cipher = new PayloadCipher(ApiFactory.PayloadKey);
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(RequestHeaders.PayloadEncryption, "v1");

        // Sealed login.
        var login = JsonSerializer.Serialize(new { accountCode = TestDatabase.FirstAccountCode, userNameOrEmail = TestDatabase.FirstAccountOwner, password = TestDatabase.Password });
        var sealedBody = JsonSerializer.Serialize(new { payload = cipher.Encrypt(login) });

        var response = await client.PostAsync("/api/auth/login", new StringContent(sealedBody, Encoding.UTF8, "application/json"));
        var raw = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("v1", response.Headers.GetValues(RequestHeaders.PayloadEncryption).Single());
        Assert.DoesNotContain("accessToken", raw);

        var opened = cipher.Decrypt(JsonDocument.Parse(raw).RootElement.GetProperty("payload").GetString()!);
        var session = JsonSerializer.Deserialize<Envelope<SessionPayload>>(opened, ApiFactory.Json)!;
        Assert.True(session.Success);
        Assert.False(string.IsNullOrEmpty(session.Data!.AccessToken));

        // A sealed GET with no body works, and the reply is sealed too.
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Data.AccessToken);
        var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var meOpened = cipher.Decrypt(JsonDocument.Parse(await me.Content.ReadAsStringAsync()).RootElement.GetProperty("payload").GetString()!);
        Assert.Contains(TestDatabase.FirstAccountOwner, meOpened);

        // Errors leave sealed as well.
        client.DefaultRequestHeaders.Authorization = null;
        var denied = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        Assert.Equal("v1", denied.Headers.GetValues(RequestHeaders.PayloadEncryption).Single());

        // Garbage under the header is refused, not passed to a controller.
        var tampered = await client.PostAsync("/api/auth/login", new StringContent("{\"payload\":\"bm90LXNlYWxlZA==\"}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, tampered.StatusCode);

        // A client without the header still talks plain JSON.
        var plain = _factory.CreateClient();
        var plainLogin = await plain.PostAsJsonAsync("/api/auth/login", new { accountCode = TestDatabase.FirstAccountCode, userNameOrEmail = TestDatabase.FirstAccountOwner, password = TestDatabase.Password });
        Assert.Equal(HttpStatusCode.OK, plainLogin.StatusCode);
        Assert.False(plainLogin.Headers.Contains(RequestHeaders.PayloadEncryption));
        Assert.Contains("accessToken", await plainLogin.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Every_reply_carries_the_browser_locks_and_no_server_banner()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(RequestHeaders.ShopCode, TestDatabase.FirstAccountCode);

        var response = await client.GetAsync("/api/shop");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("SAMEORIGIN", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("frame-ancestors", response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.False(response.Headers.Contains("Server"));
    }

    private sealed record CostedItemRow(ItemRow Item, decimal PurchasePrice, decimal ReorderLevel, string? Barcode);
}
