using System.Text.Json;
using ECommerceSaaS.Application.ScanEngine;

namespace ECommerceSaaS.Infrastructure.ProductData;

/// <summary>
/// UPCitemdb's free trial: no key, 100 reads a day and 6 a minute for our server. Best on imported packs
/// (toiletries, snacks sold in the US and Europe); it knows next to nothing made in Bangladesh. Names come
/// in American shop style ("Dove Men+Care Face Wash 5 fl oz") - a second opinion, weighed less.
/// </summary>
public sealed class UpcItemDbSource : IProductSource
{
    private readonly HttpClient _http;
    private readonly RateGate _gate = RateGate.For(ProductSources.UpcItemDb, perMinute: 5, perDay: 90);

    public UpcItemDbSource(HttpClient http) => _http = http;

    public string Key => ProductSources.UpcItemDb;

    public async Task<SourceProduct?> LookupAsync(string barcodeKey, CancellationToken ct)
    {
        if (!_gate.TryPass())
        {
            return null;
        }

        // A UPC-A is asked in its printed 12 digits.
        var code = barcodeKey.Length == 13 && barcodeKey[0] == '0' ? barcodeKey[1..] : barcodeKey;
        using var response = await _http.GetAsync($"https://api.upcitemdb.com/prod/trial/lookup?upc={code}", ct);

        // Rate limits (429) and outages: ask again another time. Anything else it answers in the body.
        if ((int)response.StatusCode == 429 || (int)response.StatusCode >= 500)
        {
            return null;
        }

        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var root = json.RootElement;
        var status = Text(root, "code");

        if (status is "TOO_FAST" or "EXCEED_LIMIT" or "SERVER_ERR")
        {
            return null;
        }

        if (status != "OK" || !root.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array || items.GetArrayLength() == 0)
        {
            return new SourceProduct { BarcodeKey = barcodeKey, Source = Key, Found = false };
        }

        var item = items[0];
        var name = Text(item, "title");
        var category = Text(item, "category");

        return new SourceProduct
        {
            BarcodeKey = barcodeKey,
            Source = Key,
            Found = name is not null,
            Name = name,
            Brand = Text(item, "brand"),
            Quantity = Text(item, "size"),
            Category = category?.Split('>').Last().Trim(),
            // Only pictures we can fetch safely later (https); many are old shop links.
            ImageUrl = item.TryGetProperty("images", out var images) && images.ValueKind == JsonValueKind.Array
                ? images.EnumerateArray().Select(i => i.GetString()).FirstOrDefault(u => u is not null && u.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                : null,
        };
    }

    private static string? Text(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()!.Trim()
            : null;
}
