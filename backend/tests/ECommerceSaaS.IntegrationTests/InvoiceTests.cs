using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class InvoiceTests
{
    private readonly ApiFactory _factory;

    public InvoiceTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task The_invoice_is_a_pdf_named_after_the_order_for_the_customer_and_the_shop_but_nobody_else()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var stranger = await NewShopperAsync();
        await PostAsync<object>(shopper, "/api/cart/items", new { itemId = await ItemIdAsync(owner, "LENT-001"), quantity = 2 });
        var order = await PostAsync<OrderRow>(shopper, "/api/orders/checkout", new
        {
            address = new { recipientName = "Test Shopper", phone = "01700000000", addressLine1 = "House 1", city = "Dhaka" },
            paymentMethod = "CashOnDelivery",
        });

        foreach (var client in new[] { shopper, owner })
        {
            var response = await client.GetAsync($"/api/orders/{order.HeaderId}/invoice");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal($"{order.OrderNo}.pdf", response.Content.Headers.ContentDisposition?.FileName?.Trim('"'));

            var bytes = await response.Content.ReadAsByteArrayAsync();
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        }

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/orders/{order.HeaderId}/invoice")).StatusCode);
    }

    [Fact]
    public async Task A_customer_turns_invoice_email_on_and_off_and_it_is_remembered()
    {
        var shopper = await NewShopperAsync();

        var me = (await shopper.GetFromJsonAsync<Envelope<CustomerPrefs>>("/api/customers/me", ApiFactory.Json))!.Data!;
        Assert.False(me.EmailInvoices);

        var on = await PutAsync<CustomerPrefs>(shopper, "/api/customers/me/invoice-email", new { enabled = true });
        Assert.True(on.EmailInvoices);
        Assert.False(string.IsNullOrEmpty(on.Email));

        me = (await shopper.GetFromJsonAsync<Envelope<CustomerPrefs>>("/api/customers/me", ApiFactory.Json))!.Data!;
        Assert.True(me.EmailInvoices);

        var off = await PutAsync<CustomerPrefs>(shopper, "/api/customers/me/invoice-email", new { enabled = false });
        Assert.False(off.EmailInvoices);
    }

    [Fact]
    public async Task An_order_leaving_the_shop_still_completes_when_the_customer_wants_the_email_and_no_mail_is_configured()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        await PutAsync<CustomerPrefs>(shopper, "/api/customers/me/invoice-email", new { enabled = true });
        await PostAsync<object>(shopper, "/api/cart/items", new { itemId = await ItemIdAsync(owner, "SUGR-001"), quantity = 1 });
        var order = await PostAsync<OrderRow>(shopper, "/api/orders/checkout", new
        {
            address = new { recipientName = "Test Shopper", phone = "01700000000", addressLine1 = "House 1", city = "Dhaka" },
            paymentMethod = "CashOnDelivery",
        });

        var moved = await PutAsync<OrderRow>(owner, $"/api/orders/{order.HeaderId}/status", new { status = "OutForDelivery" });
        Assert.Equal("OutForDelivery", moved.StatusName);
    }

    private Task<HttpClient> OwnerAsync() =>
        _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

    private async Task<HttpClient> NewShopperAsync()
    {
        var client = _factory.CreateClient();
        var email = $"inv-{Guid.NewGuid():N}"[..20] + "@example.com";

        var response = await client.PostAsJsonAsync("/api/auth/register", new { accountCode = TestDatabase.FirstAccountCode, fullName = "Invoice Shopper", email, phone = "018" + Random.Shared.NextInt64(10_000_000, 99_999_999), password = "Shopper@123" });
        response.EnsureSuccessStatusCode();

        var session = (await response.Content.ReadFromJsonAsync<Envelope<SessionPayload>>(ApiFactory.Json))!.Data!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

        return client;
    }

    private static async Task<int> ItemIdAsync(HttpClient client, string code)
    {
        var page = await client.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>("/api/items?pageSize=100", ApiFactory.Json);

        return page!.Data!.Items.Single(i => i.Code == code).ItemId;
    }

    private static async Task<T> PostAsync<T>(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{url} -> {(int)response.StatusCode}: {text}");

        return System.Text.Json.JsonSerializer.Deserialize<Envelope<T>>(text, ApiFactory.Json)!.Data!;
    }

    private static async Task<T> PutAsync<T>(HttpClient client, string url, object body)
    {
        var response = await client.PutAsJsonAsync(url, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{url} -> {(int)response.StatusCode}: {text}");

        return System.Text.Json.JsonSerializer.Deserialize<Envelope<T>>(text, ApiFactory.Json)!.Data!;
    }

    private sealed record CustomerPrefs(int CustomerId, string? Email, bool EmailInvoices);

}
