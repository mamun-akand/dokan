using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using ECommerceSaaS.Shared.Security;

namespace ECommerceSaaS.Api.Middleware;

/// <summary>
/// Seals API traffic end to end on top of TLS. A client that sends <c>X-Payload-Encryption: v1</c> posts
/// <c>{"payload":"…"}</c> instead of plain JSON and gets its JSON reply back in the same envelope, with the
/// same header. Clients that do not send the header are untouched, so old apps keep working until
/// <c>PayloadEncryption:Required</c> is switched on.
/// </summary>
public sealed class PayloadEncryptionMiddleware
{
    public const string Version = "v1";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly PayloadEncryptionOptions _options;
    private readonly PayloadCipher? _cipher;
    private readonly ILogger<PayloadEncryptionMiddleware> _logger;

    public PayloadEncryptionMiddleware(RequestDelegate next, PayloadEncryptionOptions options, ILogger<PayloadEncryptionMiddleware> logger)
    {
        _next = next;
        _options = options;
        _cipher = options.IsEnabled ? new PayloadCipher(options.Key) : null;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sealedByClient = string.Equals(context.Request.Headers[RequestHeaders.PayloadEncryption].FirstOrDefault(), Version, StringComparison.OrdinalIgnoreCase);

        if (!sealedByClient)
        {
            if (_options.Required && context.Request.Path.StartsWithSegments("/api"))
            {
                await WriteEnvelopeAsync(context, StatusCodes.Status400BadRequest, "Please update the app to continue");
                return;
            }

            await _next(context);
            return;
        }

        if (_cipher is null)
        {
            await WriteEnvelopeAsync(context, StatusCodes.Status400BadRequest, "Sealed requests are not enabled on this server");
            return;
        }

        if (context.Request.HasJsonContentType() && !await UnsealRequestAsync(context))
        {
            await WriteEnvelopeAsync(context, StatusCodes.Status400BadRequest, "The request could not be read");
            return;
        }

        await SealResponseAsync(context);
    }

    // Swap the sealed body for the plain JSON the controllers expect. Multipart uploads pass through untouched.
    private async Task<bool> UnsealRequestAsync(HttpContext context)
    {
        string sealedBody;

        using (var reader = new StreamReader(context.Request.Body, Encoding.UTF8))
        {
            sealedBody = await reader.ReadToEndAsync(context.RequestAborted);
        }

        if (string.IsNullOrWhiteSpace(sealedBody))
        {
            ReplaceRequestBody(context, []);
            return true;
        }

        try
        {
            using var document = JsonDocument.Parse(sealedBody);

            if (!document.RootElement.TryGetProperty("payload", out var payload) || payload.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            ReplaceRequestBody(context, Encoding.UTF8.GetBytes(_cipher!.Decrypt(payload.GetString()!)));
            return true;
        }
        catch (Exception ex) when (ex is JsonException or CryptographicException)
        {
            _logger.LogWarning("Sealed request on {Path} could not be opened: {Reason}", context.Request.Path, ex.Message);
            return false;
        }
    }

    private static void ReplaceRequestBody(HttpContext context, byte[] plain)
    {
        context.Request.Body = new MemoryStream(plain);
        context.Request.ContentLength = plain.Length;
        context.Request.ContentType = "application/json; charset=utf-8";
    }

    // Everything downstream writes into memory; JSON goes out sealed, anything else (a PDF, a file) goes out as is.
    private async Task SealResponseAsync(HttpContext context)
    {
        var original = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);
        }
        finally
        {
            context.Response.Body = original;
        }

        buffer.Position = 0;

        if (buffer.Length == 0 || !IsJson(context.Response.ContentType))
        {
            await buffer.CopyToAsync(original, context.RequestAborted);
            return;
        }

        var plain = Encoding.UTF8.GetString(buffer.ToArray());
        var envelope = JsonSerializer.SerializeToUtf8Bytes(new SealedEnvelope(_cipher!.Encrypt(plain)), Json);

        context.Response.Headers[RequestHeaders.PayloadEncryption] = Version;
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.ContentLength = envelope.Length;

        await original.WriteAsync(envelope, context.RequestAborted);
    }

    private static bool IsJson(string? contentType) =>
        contentType is not null && contentType.Contains("json", StringComparison.OrdinalIgnoreCase);

    private static async Task WriteEnvelopeAsync(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(ApiResponse<object>.Fail(message), Json), context.RequestAborted);
    }

    private sealed record SealedEnvelope(string Payload);
}
