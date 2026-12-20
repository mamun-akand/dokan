using System.Net.Http.Json;
using System.Text.Json.Serialization;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Infrastructure.Security;

public sealed class GoogleTokenVerifier : IGoogleTokenVerifier
{
    private const string TokenInfoUrl = "https://oauth2.googleapis.com/tokeninfo?id_token=";

    private readonly HttpClient _http;
    private readonly AuthOptions _options;
    private readonly ILogger<GoogleTokenVerifier> _logger;

    public GoogleTokenVerifier(HttpClient http, AuthOptions options, ILogger<GoogleTokenVerifier> logger)
    {
        _http = http;
        _options = options;
        _logger = logger;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.GoogleClientId);

    public async Task<GoogleIdentity?> VerifyAsync(string idToken, CancellationToken ct)
    {
        using var response = await _http.GetAsync(TokenInfoUrl + Uri.EscapeDataString(idToken), ct);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Google rejected an ID token: {Status}", (int)response.StatusCode);
            return null;
        }

        var info = await response.Content.ReadFromJsonAsync<TokenInfo>(ct);

        if (info is null || string.IsNullOrEmpty(info.Email) || !string.Equals(info.Audience, _options.GoogleClientId, StringComparison.Ordinal))
        {
            _logger.LogWarning("Google ID token was for another app or carried no email");
            return null;
        }

        return new GoogleIdentity(info.Email, info.EmailVerified == "true", info.Name);
    }

    private sealed record TokenInfo(
        [property: JsonPropertyName("aud")] string? Audience,
        [property: JsonPropertyName("email")] string? Email,
        [property: JsonPropertyName("email_verified")] string? EmailVerified,
        [property: JsonPropertyName("name")] string? Name);
}
