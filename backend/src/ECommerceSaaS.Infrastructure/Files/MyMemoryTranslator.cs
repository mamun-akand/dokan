using System.Net.Http.Json;
using System.Text.Json.Serialization;
using ECommerceSaaS.Application.Interfaces.Services;

namespace ECommerceSaaS.Infrastructure.Files;

public sealed class MyMemoryTranslator : IPublicTranslator
{
    private readonly HttpClient _http;

    public MyMemoryTranslator(HttpClient http) => _http = http;

    public async Task<string?> TranslateAsync(string text, string from, string to, CancellationToken ct)
    {
        var url = $"https://api.mymemory.translated.net/get?q={Uri.EscapeDataString(text)}&langpair={from}|{to}";
        var answer = await _http.GetFromJsonAsync<Answer>(url, ct);
        var translated = answer?.ResponseData?.TranslatedText;

        return string.IsNullOrWhiteSpace(translated) || string.Equals(translated.Trim(), text.Trim(), StringComparison.OrdinalIgnoreCase) ? null : translated;
    }

    private sealed record Answer([property: JsonPropertyName("responseData")] ResponseData? ResponseData);

    private sealed record ResponseData([property: JsonPropertyName("translatedText")] string? TranslatedText);
}
