using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class GuestAndSignUpTests
{
    private readonly ApiFactory _factory;

    public GuestAndSignUpTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task A_visitor_who_names_the_shop_sees_the_shelf_and_the_offers()
    {
        var visitor = Visitor(TestDatabase.FirstAccountCode);

        var shop = (await visitor.GetFromJsonAsync<Envelope<ShopRow>>("/api/shop", ApiFactory.Json))!.Data!;
        var items = (await visitor.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>("/api/items?pageSize=5", ApiFactory.Json))!.Data!;
        var categories = await visitor.GetAsync("/api/categories");
        var offers = await visitor.GetAsync("/api/offers");

        Assert.Equal(TestDatabase.FirstAccountCode, shop.Code);
        Assert.NotEmpty(shop.Branches);
        Assert.True(shop.ActiveBranchId > 0);
        Assert.NotEmpty(items.Items);
        Assert.Equal(HttpStatusCode.OK, categories.StatusCode);
        Assert.Equal(HttpStatusCode.OK, offers.StatusCode);
    }

    [Fact]
    public async Task A_visitor_gets_nothing_personal_and_nothing_from_another_shop()
    {
        var visitor = Visitor(TestDatabase.FirstAccountCode);

        var cart = await visitor.GetAsync("/api/cart");
        var orders = await visitor.GetAsync("/api/orders/mine");
        var me = await visitor.GetAsync("/api/auth/me");
        var users = await visitor.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Unauthorized, cart.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, orders.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, users.StatusCode);

        var nowhere = Visitor("NOSUCHSHOP");
        Assert.Equal(HttpStatusCode.NotFound, (await nowhere.GetAsync("/api/items")).StatusCode);

        var second = Visitor(TestDatabase.SecondAccountCode);
        var secondShop = (await second.GetFromJsonAsync<Envelope<ShopRow>>("/api/shop", ApiFactory.Json))!.Data!;
        visitor.DefaultRequestHeaders.Remove("X-Branch-Id");
        visitor.DefaultRequestHeaders.Add("X-Branch-Id", secondShop.ActiveBranchId.ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await visitor.GetAsync("/api/items")).StatusCode);
    }

    [Fact]
    public async Task A_visitor_can_price_a_basket_but_not_check_out_and_the_basket_follows_them_in()
    {
        var visitor = Visitor(TestDatabase.FirstAccountCode);
        var items = (await visitor.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>("/api/items?pageSize=100", ApiFactory.Json))!.Data!.Items;
        var eggs = items.Single(i => i.Code == "LENT-001").ItemId;
        var rice = items.Single(i => i.Code == "RICE-001").ItemId;

        var quote = await PostAsync<CartRow>(visitor, "/api/cart/quote", new
        {
            lines = new[] { new { itemId = eggs, quantity = 2 }, new { itemId = rice, quantity = 1 } },
        });

        Assert.Equal(2, quote.Items.Count);
        Assert.True(quote.Summary.Total > 0);
        Assert.False(quote.CanCheckout);
        Assert.DoesNotContain(quote.Issues, i => i.Code == "PriceChanged");

        var phone = UniquePhone();
        var session = await RegisterAsync(visitor, new { accountCode = TestDatabase.FirstAccountCode, fullName = "Phone Shopper", phone, password = "Shopper@123" });
        Assert.Null(session.Verification);

        var shopper = _factory.CreateClient();
        shopper.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        var merged = await PostAsync<CartRow>(shopper, "/api/cart/merge", new
        {
            lines = new[] { new { itemId = eggs, quantity = 2 }, new { itemId = rice, quantity = 1 } },
        });

        Assert.Equal(2, merged.Items.Count);
        Assert.Equal(quote.Summary.Total, merged.Summary.Total);
        Assert.True(merged.CanCheckout);

        var again = await PostAsync<CartRow>(shopper, "/api/cart/merge", new { lines = new[] { new { itemId = eggs, quantity = 1 } } });
        Assert.Equal(2, again.Items.Count);
        Assert.Equal(3m, again.Items.Single(i => i.ItemId == eggs).Quantity);
    }

    [Fact]
    public async Task A_phone_number_signs_in_and_cannot_be_used_twice()
    {
        var client = _factory.CreateClient();
        var phone = UniquePhone();

        await RegisterAsync(client, new { accountCode = TestDatabase.FirstAccountCode, fullName = "Once", phone, password = "Shopper@123" });

        var session = await ApiFactory.SignInAsync(client, TestDatabase.FirstAccountCode, phone, "Shopper@123");
        Assert.Equal("Customer", session.User.UserType);

        var spaced = phone.Insert(5, "-");
        var second = await client.PostAsJsonAsync("/api/auth/register", new { accountCode = TestDatabase.FirstAccountCode, fullName = "Twice", phone = spaced, password = "Shopper@123" });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);

        var elsewhere = await client.PostAsJsonAsync("/api/auth/register", new { accountCode = TestDatabase.SecondAccountCode, fullName = "Elsewhere", phone, password = "Shopper@123" });
        Assert.Equal(HttpStatusCode.OK, elsewhere.StatusCode);
    }

    [Fact]
    public async Task Signing_up_with_an_email_sends_a_code_and_the_right_code_confirms_it()
    {
        var client = _factory.CreateClient();
        var email = $"code-{Guid.NewGuid():N}"[..20] + "@example.com";

        var session = await RegisterAsync(client, new { accountCode = TestDatabase.FirstAccountCode, fullName = "Email Shopper", email, password = "Shopper@123" });

        Assert.NotNull(session.Verification);
        Assert.Equal("email", session.Verification!.Channel);
        Assert.Equal(email, session.Verification.Target);
        Assert.Matches("^[0-9]{6}$", session.Verification.DevCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

        var wrong = await client.PostAsJsonAsync("/api/auth/verify-code", new { code = "000000" });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        var right = await client.PostAsJsonAsync("/api/auth/verify-code", new { code = session.Verification.DevCode });
        Assert.Equal(HttpStatusCode.OK, right.StatusCode);

        var replay = await client.PostAsJsonAsync("/api/auth/verify-code", new { code = session.Verification.DevCode });
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);

        var resent = await client.PostAsync("/api/auth/send-code", null);
        Assert.Equal(HttpStatusCode.OK, resent.StatusCode);
        await ApiFactory.SignInAsync(_factory.CreateClient(), TestDatabase.FirstAccountCode, email, "Shopper@123");
    }

    [Fact]
    public async Task An_account_without_a_phone_adds_one_before_its_first_order()
    {
        var client = _factory.CreateClient();
        var email = $"nophone-{Guid.NewGuid():N}"[..22] + "@example.com";
        var session = await RegisterAsync(client, new { accountCode = TestDatabase.FirstAccountCode, fullName = "No Phone", email, password = "Shopper@123" });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        Assert.Null(session.User.Phone);

        var items = (await client.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>("/api/items?pageSize=100", ApiFactory.Json))!.Data!.Items;
        await PostAsync<CartRow>(client, "/api/cart/items", new { itemId = items.Single(i => i.Code == "LENT-001").ItemId, quantity = 1 });

        var checkout = new { address = new { recipientName = "No Phone", phone = "01700000000", addressLine1 = "House 1", city = "Dhaka" }, paymentMethod = "CashOnDelivery" };
        var refused = await client.PostAsJsonAsync("/api/orders/checkout", checkout);
        var body = await refused.Content.ReadFromJsonAsync<Envelope<object>>(ApiFactory.Json);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains(body!.Errors!, e => e.Field == "phone");

        var taken = UniquePhone();
        await RegisterAsync(_factory.CreateClient(), new { accountCode = TestDatabase.FirstAccountCode, fullName = "Taken", phone = taken, password = "Shopper@123" });
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync("/api/auth/phone", new { phone = taken })).StatusCode);

        var phone = UniquePhone();
        var saved = await client.PutAsJsonAsync("/api/auth/phone", new { phone });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var placed = await client.PostAsJsonAsync("/api/orders/checkout", checkout);
        Assert.Equal(HttpStatusCode.Created, placed.StatusCode);

        await ApiFactory.SignInAsync(_factory.CreateClient(), TestDatabase.FirstAccountCode, phone, "Shopper@123");
    }

    [Fact]
    public async Task Signing_up_needs_an_email_or_a_phone()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new { accountCode = TestDatabase.FirstAccountCode, fullName = "Nobody", password = "Shopper@123" });
        var body = await response.Content.ReadFromJsonAsync<Envelope<object>>(ApiFactory.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(body!.Errors!, e => e.Field == "email");
    }

    [Fact]
    public async Task Google_sign_in_is_refused_until_a_client_id_is_configured()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/google", new { accountCode = TestDatabase.FirstAccountCode, idToken = "not-a-token" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task The_owner_can_add_a_team_member_by_phone_alone()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var phone = UniquePhone();
        var userName = $"staff{phone[^6..]}";

        var created = await owner.PostAsJsonAsync("/api/users", new { userName, phone, fullName = "Counter Staff", password = "Staff@12345", homeBranchId = 0 });
        var text = await created.Content.ReadAsStringAsync();
        Assert.True(created.IsSuccessStatusCode, text);

        var session = await ApiFactory.SignInAsync(_factory.CreateClient(), TestDatabase.FirstAccountCode, phone, "Staff@12345");
        Assert.Equal("Staff", session.User.UserType);
    }

    private HttpClient Visitor(string shopCode)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Shop-Code", shopCode);

        return client;
    }

    private static string UniquePhone() => "019" + Random.Shared.NextInt64(10_000_000, 99_999_999);

    private static async Task<SessionPayload> RegisterAsync(HttpClient client, object body)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"register -> {(int)response.StatusCode}: {text}");

        return System.Text.Json.JsonSerializer.Deserialize<Envelope<SessionPayload>>(text, ApiFactory.Json)!.Data!;
    }

    private static async Task<T> PostAsync<T>(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{url} -> {(int)response.StatusCode}: {text}");

        return System.Text.Json.JsonSerializer.Deserialize<Envelope<T>>(text, ApiFactory.Json)!.Data!;
    }
}

public sealed record ShopRow(int AccountId, string Code, string Name, string? NameBn, IReadOnlyList<BranchPayload> Branches, int ActiveBranchId, decimal DeliveryCharge, decimal? FreeDeliveryAbove);
