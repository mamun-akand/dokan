using System.Text.Json;
using ECommerceSaaS.Application.ScanEngine;

namespace ECommerceSaaS.Infrastructure.ProductData;

public sealed class ProductSourceOptions
{
    public const string SectionName = "ProductSources";

    /// <summary>Off: checks use only the reference list and other shops (tests, or no internet).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The open databases ask every app to name itself so they can reach it if it misbehaves.</summary>
    public string UserAgent { get; set; } = "Dokan/1.0 (+https://dokan-service.azurewebsites.net)";
}

/// <summary>
/// The Open Food Facts family - one free, open database per kind of product (food, beauty, everything
/// else), same API. No key; the data is open (ODbL) and the pictures CC-BY-SA, so they may be reused with
/// credit. Their fair-use limit is 15 reads a minute; we stay under it.
/// </summary>
public sealed class OpenFactsSource : IProductSource
{
    private readonly HttpClient _http;
    private readonly string _host;
    private readonly RateGate _gate;

    public OpenFactsSource(HttpClient http, string key, string host)
    {
        _http = http;
        _host = host;
        Key = key;
        _gate = RateGate.For(key, perMinute: 12, perDay: 5000);
    }

    public string Key { get; }

    public async Task<SourceProduct?> LookupAsync(string barcodeKey, CancellationToken ct)
    {
        if (!_gate.TryPass())
        {
            return null;
        }

        var url = $"https://{_host}/api/v2/product/{barcodeKey}.json?fields=product_name,product_name_en,lang,brands,quantity,categories_tags,image_front_url";
        using var response = await _http.GetAsync(url, ct);

        // 404 is their "no such product"; anything else unexpected is "ask again later".
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return new SourceProduct { BarcodeKey = barcodeKey, Source = Key, Found = false };
        }

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var root = json.RootElement;

        if (!root.TryGetProperty("status", out var status) || status.ValueKind != JsonValueKind.Number || status.GetInt32() != 1
            || !root.TryGetProperty("product", out var product))
        {
            return new SourceProduct { BarcodeKey = barcodeKey, Source = Key, Found = false };
        }

        // The English name when there is one; otherwise the name in the pack's own language, marked as such.
        var english = Text(product, "product_name_en");
        var name = english ?? Text(product, "product_name");
        var language = english is not null ? "en" : Text(product, "lang") ?? "unknown";

        return new SourceProduct
        {
            BarcodeKey = barcodeKey,
            Source = Key,
            Found = name is not null,
            Name = name,
            NameLanguage = language,
            Brand = Text(product, "brands")?.Split(',')[0].Trim(),
            Quantity = Text(product, "quantity"),
            Category = Category(product),
            ImageUrl = Text(product, "image_front_url"),
        };
    }

    private static string? Text(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()!.Trim()
            : null;

    /// <summary>The most specific English category: "en:hazelnut-spreads" is "hazelnut spreads".</summary>
    private static string? Category(JsonElement product)
    {
        if (!product.TryGetProperty("categories_tags", out var tags) || tags.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var english = (from t in tags.EnumerateArray()
                       let tag = t.GetString()
                       where tag is not null && tag.StartsWith("en:", StringComparison.Ordinal)
                       select tag[3..].Replace('-', ' ')).ToList();

        return english.LastOrDefault();
    }
}
