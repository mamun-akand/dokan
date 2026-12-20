namespace ECommerceSaaS.Api.Middleware;

/// <summary>
/// The browser-side locks: no MIME sniffing, no framing by other sites, no referrer leaks, HTTPS pinned for a year.
/// Deliberately no script-src policy: the Flutter web build, Firebase and Google sign-in all need inline scripts.
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly bool _pinHttps;

    public SecurityHeadersMiddleware(RequestDelegate next, IWebHostEnvironment environment)
    {
        _next = next;
        _pinHttps = !environment.IsDevelopment();
    }

    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;

        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "SAMEORIGIN";
        headers["Content-Security-Policy"] = "frame-ancestors 'self'";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";

        if (_pinHttps)
        {
            headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
        }

        return _next(context);
    }
}
