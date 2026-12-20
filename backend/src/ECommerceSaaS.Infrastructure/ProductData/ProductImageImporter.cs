using System.Net;
using System.Net.Sockets;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.ScanEngine;
using ECommerceSaaS.Shared.Exceptions;

namespace ECommerceSaaS.Infrastructure.ProductData;

/// <summary>
/// "Use this picture": copies a pack's picture from an open product database into the shop's own picture
/// store, so the shop never depends on (or hot-links) someone else's server. Only a picture a source gave
/// us for some barcode is fetched - never any address the app sends - and never from a private address.
/// </summary>
public sealed class ProductImageImporter : IProductImageImporter
{
    private const long MaxBytes = 15 * 1024 * 1024;

    // The Open Food Facts family's picture servers: open licence, always allowed.
    private static readonly HashSet<string> OpenHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "images.openfoodfacts.org", "images.openbeautyfacts.org", "images.openproductsfacts.org", "static.openfoodfacts.org",
    };

    private readonly HttpClient _http;
    private readonly IImageStore _images;
    private readonly IProductSourceCache _cache;

    public ProductImageImporter(HttpClient http, IImageStore images, IProductSourceCache cache)
    {
        _http = http;
        _images = images;
        _cache = cache;
    }

    public async Task<string> ImportAsync(int accountId, string url, string? name, CancellationToken ct)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
            || (!OpenHosts.Contains(uri.Host) && !await _cache.IsKnownImageAsync(url, ct)))
        {
            throw new ValidationException("url", "That picture cannot be copied");
        }

        var addresses = await Dns.GetHostAddressesAsync(uri.Host, ct);
        if (addresses.Length == 0 || addresses.Any(IsPrivate))
        {
            throw new ValidationException("url", "That picture cannot be copied");
        }

        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            // Offline, too slow, or the address turned private at connect time.
            throw new ValidationException("url", "The picture could not be fetched");
        }

        using var owned = response;
        var contentType = response.Content.Headers.ContentType?.MediaType ?? string.Empty;

        if (!response.IsSuccessStatusCode || !contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
            || response.Content.Headers.ContentLength > MaxBytes)
        {
            throw new ValidationException("url", "The picture could not be fetched");
        }

        // Read it whole (capped) - the picture store wants to know the length.
        await using var body = await response.Content.ReadAsStreamAsync(ct);
        using var copy = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await body.ReadAsync(buffer, ct)) > 0)
        {
            if (copy.Length + read > MaxBytes)
            {
                throw new ValidationException("url", "The picture is too large");
            }

            copy.Write(buffer, 0, read);
        }

        copy.Position = 0;
        var safeName = new string((name ?? string.Empty).Trim().ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c is '-' or '_').ToArray());
        var stored = await _images.SaveAsync(accountId, "items", safeName.Length == 0 ? Guid.NewGuid().ToString("N") : safeName, copy, contentType, ct);

        return stored.Url;
    }

    public static bool IsPrivate(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6UniqueLocal;
        }

        var b = address.GetAddressBytes();
        return b[0] == 10 || b[0] == 0 || b[0] == 127
            || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
            || (b[0] == 192 && b[1] == 168)
            || (b[0] == 169 && b[1] == 254)
            || (b[0] == 100 && b[1] >= 64 && b[1] <= 127);
    }
}
