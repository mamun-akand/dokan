using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Exceptions;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Infrastructure.Images;

public sealed class CloudinaryOptions
{
    public const string SectionName = "Cloudinary";

    public string CloudName { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string ApiSecret { get; set; } = string.Empty;

    /// <summary>Top folder in the Cloudinary media library; each shop gets a sub-folder under it.</summary>
    public string Folder { get; set; } = "dokan";

    /// <summary>Longest side kept in storage. Phone photos are 3-5 MB; this is what makes them small.</summary>
    public int MaxStoredSide { get; set; } = 1200;

    /// <summary>Longest side the app is shown - a product card never needs more.</summary>
    public int DeliverySide { get; set; } = 600;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(CloudName) && !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(ApiSecret);
}

/// <summary>
/// Free Cloudinary as the picture store. The upload is signed here so the secret never reaches the phone;
/// the picture is capped on the way in (MaxStoredSide, q_auto) and delivered with f_auto/q_auto so each
/// phone gets the smallest format it understands.
/// </summary>
public sealed class CloudinaryImageStore : IImageStore
{
    private readonly HttpClient _http;
    private readonly CloudinaryOptions _options;
    private readonly ILogger<CloudinaryImageStore> _logger;

    public CloudinaryImageStore(HttpClient http, CloudinaryOptions options, ILogger<CloudinaryImageStore> logger)
    {
        _http = http;
        _options = options;
        _logger = logger;
    }

    public bool IsConfigured => _options.IsConfigured;

    public async Task<StoredImage> SaveAsync(int accountId, string folder, string name, Stream content, string contentType, CancellationToken ct)
    {
        if (!IsConfigured)
        {
            throw new ValidationException("file", "Picture upload is not set up on this server yet");
        }

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var parameters = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["folder"] = $"{_options.Folder}/{accountId}/{folder}",
            ["overwrite"] = "true",
            ["public_id"] = name,
            ["timestamp"] = timestamp,
            ["transformation"] = $"c_limit,w_{_options.MaxStoredSide},h_{_options.MaxStoredSide},q_auto:good",
            ["unique_filename"] = "false",
            ["use_filename"] = "false",
            // The old picture with the same name is dropped from every cache at once.
            ["invalidate"] = "true",
        };

        using var form = new MultipartFormDataContent();
        foreach (var (key, value) in parameters)
        {
            form.Add(Field(value), Quoted(key));
        }

        form.Add(Field(_options.ApiKey), Quoted("api_key"));
        form.Add(Field(Sign(parameters, _options.ApiSecret)), Quoted("signature"));

        var file = new StreamContent(content);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        form.Add(file, Quoted("file"), Quoted(name));

        using var response = await _http.PostAsync($"https://api.cloudinary.com/v1_1/{_options.CloudName}/image/upload", form, ct);
        var answer = await response.Content.ReadFromJsonAsync<UploadAnswer>(ct);

        if (!response.IsSuccessStatusCode || answer?.PublicId is null)
        {
            _logger.LogWarning("Cloudinary upload failed: {Status} {Message}", response.StatusCode, answer?.Error?.Message);
            throw new ValidationException("file", "The picture could not be stored - try again");
        }

        var url = $"https://res.cloudinary.com/{_options.CloudName}/image/upload/f_auto,q_auto:good,w_{_options.DeliverySide},c_limit/{answer.PublicId}";

        return new StoredImage(url, answer.Bytes, answer.Width, answer.Height);
    }

    // .NET writes name=api_key without quotes when it can; Cloudinary only reads name="api_key".
    private static string Quoted(string value) => $"\"{value}\"";

    // A plain form field: .NET gives StringContent a text/plain content type, which Cloudinary then ignores as a field.
    private static StringContent Field(string value)
    {
        var content = new StringContent(value);
        content.Headers.ContentType = null;
        return content;
    }

    // Cloudinary signs the sorted "key=value&…" string followed by the secret with SHA-1.
    private static string Sign(SortedDictionary<string, string> parameters, string secret)
    {
        var toSign = string.Join("&", parameters.Select(p => $"{p.Key}={p.Value}")) + secret;

        return Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes(toSign)));
    }

    private sealed record UploadAnswer(
        [property: JsonPropertyName("public_id")] string? PublicId,
        [property: JsonPropertyName("bytes")] long Bytes,
        [property: JsonPropertyName("width")] int Width,
        [property: JsonPropertyName("height")] int Height,
        [property: JsonPropertyName("error")] UploadError? Error);

    private sealed record UploadError([property: JsonPropertyName("message")] string? Message);
}

/// <summary>Stands in until Cloudinary is configured: the app is told plainly that pictures cannot be uploaded yet.</summary>
public sealed class NoImageStore : IImageStore
{
    public bool IsConfigured => false;

    public Task<StoredImage> SaveAsync(int accountId, string folder, string name, Stream content, string contentType, CancellationToken ct) =>
        throw new ValidationException("file", "Picture upload is not set up on this server yet");
}
