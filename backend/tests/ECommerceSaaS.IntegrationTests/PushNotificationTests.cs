using System.Net.Http.Headers;
using System.Net.Http.Json;
using ECommerceSaaS.Application.Interfaces.Services;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class PushNotificationTests
{
    private readonly ApiFactory _factory;

    public PushNotificationTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task A_new_order_reaches_every_device_of_the_shop_in_its_own_language()
    {
        var owner = await OwnerAsync();
        var shopper = await NewShopperAsync();
        var lentils = await ItemIdAsync(owner, "LENT-001");

        var phone = Token("owner-phone");
        var laptop = Token("owner-laptop");
        var shopperPhone = Token("shopper-phone");
        await RegisterDeviceAsync(owner, phone, "android", "bn");
        await RegisterDeviceAsync(owner, laptop, "web", "en");
        await RegisterDeviceAsync(shopper, shopperPhone, "android", "en");

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = lentils, quantity = 2 });
        var order = await CheckoutAsync(shopper);

        var sent = _factory.Push.Sent.Where(s => s.Message.Data["orderNo"] == order.OrderNo).ToList();

        var bangla = Assert.Single(sent, s => s.Tokens.Contains(phone));
        Assert.Equal($"নতুন অর্ডার {order.OrderNo}", bangla.Message.Title);
        Assert.Contains("Test Shopper", bangla.Message.Body);
        Assert.Contains("১টি পণ্য", bangla.Message.Body);

        var english = Assert.Single(sent, s => s.Tokens.Contains(laptop));
        Assert.Equal($"New order {order.OrderNo}", english.Message.Title);
        Assert.Contains("Test Shopper", english.Message.Body);
        Assert.Contains("1 item", english.Message.Body);
        Assert.Equal(order.HeaderId.ToString(), english.Message.Data["headerId"]);

        Assert.DoesNotContain(sent, s => s.Tokens.Contains(shopperPhone));

        await ForgetDeviceAsync(owner, laptop);
        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = lentils, quantity = 1 });
        var second = await CheckoutAsync(shopper);

        var again = _factory.Push.Sent.Where(s => s.Message.Data["orderNo"] == second.OrderNo).ToList();
        Assert.Single(again, s => s.Tokens.Contains(phone));
        Assert.DoesNotContain(again, s => s.Tokens.Contains(laptop));
    }

    [Fact]
    public async Task A_device_that_signs_in_as_somebody_else_follows_the_new_person()
    {
        var owner = await OwnerAsync();
        var shopper = await NewShopperAsync();
        var lentils = await ItemIdAsync(owner, "LENT-001");

        var shared = Token("shared-phone");
        await RegisterDeviceAsync(owner, shared, "android", "en");
        await RegisterDeviceAsync(shopper, shared, "android", "en");

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = lentils, quantity = 1 });
        var order = await CheckoutAsync(shopper);

        var sent = _factory.Push.Sent.Where(s => s.Message.Data["orderNo"] == order.OrderNo).ToList();
        Assert.DoesNotContain(sent, s => s.Tokens.Contains(shared));
    }

    [Fact]
    public async Task A_device_registration_needs_a_real_token_and_a_known_language()
    {
        var owner = await OwnerAsync();

        var empty = await owner.PutAsJsonAsync("/api/auth/device", new { token = "", platform = "android", language = "en" });
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, empty.StatusCode);

        var unknown = await owner.PutAsJsonAsync("/api/auth/device", new { token = Token("x"), platform = "android", language = "fr" });
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, unknown.StatusCode);
    }

    [Fact]
    public async Task The_customer_hears_each_step_of_their_order_in_their_language_and_nobody_else_does()
    {
        var owner = await OwnerAsync();
        var shopper = await NewShopperAsync();
        var lentils = await ItemIdAsync(owner, "LENT-001");

        var phone = Token("customer-phone");
        var tablet = Token("customer-tablet");
        var ownerPhone = Token("owner-phone");
        await RegisterDeviceAsync(shopper, phone, "android", "bn");
        await RegisterDeviceAsync(shopper, tablet, "web", "en");
        await RegisterDeviceAsync(owner, ownerPhone, "android", "en");

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = lentils, quantity = 1 });
        var order = await CheckoutAsync(shopper);

        var confirmed = await PutAsync<OrderRow>(owner, $"/api/orders/{order.HeaderId}/status", new { status = "Confirmed" });
        var sent = Status(order.OrderNo, "Confirmed");
        var bangla = Assert.Single(sent, s => s.Tokens.Contains(phone));
        Assert.Equal($"অর্ডার {order.OrderNo} নিশ্চিত হয়েছে", bangla.Message.Title);
        var english = Assert.Single(sent, s => s.Tokens.Contains(tablet));
        Assert.Equal($"Order {order.OrderNo} confirmed", english.Message.Title);
        Assert.Equal(order.HeaderId.ToString(), english.Message.Data["headerId"]);
        Assert.DoesNotContain(sent, s => s.Tokens.Contains(ownerPhone));

        await PutAsync<object>(owner, $"/api/deliveries/{confirmed.Delivery!.DeliveryId}/status", new { status = "Assigned" });
        await PutAsync<object>(owner, $"/api/deliveries/{confirmed.Delivery.DeliveryId}/status", new { status = "PickedUp" });
        await PutAsync<object>(owner, $"/api/deliveries/{confirmed.Delivery.DeliveryId}/status", new { status = "OutForDelivery" });
        Assert.Contains(Status(order.OrderNo, "OutForDelivery"), s => s.Tokens.Contains(tablet) && s.Message.Title == $"Order {order.OrderNo} is on its way");
        Assert.Empty(Status(order.OrderNo, "Shipped"));

        await PutAsync<object>(owner, $"/api/deliveries/{confirmed.Delivery.DeliveryId}/status", new { status = "Delivered" });
        Assert.Contains(Status(order.OrderNo, "Delivered"), s => s.Tokens.Contains(phone) && s.Message.Title == $"অর্ডার {order.OrderNo} ডেলিভারি হয়েছে");
    }

    [Fact]
    public async Task A_customer_cancelling_their_own_order_is_not_told_but_a_shop_cancellation_reaches_them()
    {
        var owner = await OwnerAsync();
        var shopper = await NewShopperAsync();
        var lentils = await ItemIdAsync(owner, "LENT-001");
        var phone = Token("customer-phone");
        await RegisterDeviceAsync(shopper, phone, "android", "en");

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = lentils, quantity = 1 });
        var mine = await CheckoutAsync(shopper);
        await PostAsync<OrderRow>(shopper, $"/api/orders/{mine.HeaderId}/cancel-mine", new { reason = "Changed my mind" });
        Assert.Empty(Status(mine.OrderNo, "Cancelled"));

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = lentils, quantity = 1 });
        var theirs = await CheckoutAsync(shopper);
        await PostAsync<OrderRow>(owner, $"/api/orders/{theirs.HeaderId}/cancel", new { reason = "Out of stock today" });
        var cancelled = Assert.Single(Status(theirs.OrderNo, "Cancelled"), s => s.Tokens.Contains(phone));
        Assert.Equal($"Order {theirs.OrderNo} cancelled", cancelled.Message.Title);
        Assert.Equal("Out of stock today", cancelled.Message.Body);
    }

    private List<(IReadOnlyList<string> Tokens, PushMessage Message)> Status(string orderNo, string status) =>
        _factory.Push.Sent.Where(s => s.Message.Data["orderNo"] == orderNo && s.Message.Data.TryGetValue("status", out var st) && st == status).ToList();

    private static async Task<T> PutAsync<T>(HttpClient client, string url, object body)
    {
        var response = await client.PutAsJsonAsync(url, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{url} -> {(int)response.StatusCode}: {text}");

        return System.Text.Json.JsonSerializer.Deserialize<Envelope<T>>(text, ApiFactory.Json)!.Data!;
    }

    private static string Token(string label) => $"test-{label}-{Guid.NewGuid():N}";

    private static async Task RegisterDeviceAsync(HttpClient client, string token, string platform, string language)
    {
        var response = await client.PutAsJsonAsync("/api/auth/device", new { token, platform, language });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }

    private static async Task ForgetDeviceAsync(HttpClient client, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, "/api/auth/device") { Content = JsonContent.Create(new { token }) };
        var response = await client.SendAsync(request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }

    private Task<HttpClient> OwnerAsync() =>
        _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

    private async Task<HttpClient> NewShopperAsync()
    {
        var client = _factory.CreateClient();
        var email = $"buyer-{Guid.NewGuid():N}"[..22] + "@example.com";

        var response = await client.PostAsJsonAsync("/api/auth/register", new { accountCode = TestDatabase.FirstAccountCode, fullName = "Test Shopper", email, phone = "018" + Random.Shared.NextInt64(10_000_000, 99_999_999), password = "Shopper@123" });
        response.EnsureSuccessStatusCode();

        var session = (await response.Content.ReadFromJsonAsync<Envelope<SessionPayload>>(ApiFactory.Json))!.Data!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

        return client;
    }

    private static Task<OrderRow> CheckoutAsync(HttpClient shopper) =>
        PostAsync<OrderRow>(shopper, "/api/orders/checkout", new
        {
            address = new { recipientName = "Test Shopper", phone = "01800000000", addressLine1 = "House 1", city = "Dhaka" },
            paymentMethod = "CashOnDelivery",
        });

    private static async Task<T> PostAsync<T>(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{url} -> {(int)response.StatusCode}: {text}");

        return System.Text.Json.JsonSerializer.Deserialize<Envelope<T>>(text, ApiFactory.Json)!.Data!;
    }

    private static async Task<int> ItemIdAsync(HttpClient client, string code)
    {
        var page = await client.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>("/api/items?pageSize=100", ApiFactory.Json);

        return page!.Data!.Items.Single(i => i.Code == code).ItemId;
    }
}
