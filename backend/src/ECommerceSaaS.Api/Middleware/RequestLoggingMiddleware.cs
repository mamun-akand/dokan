using System.Diagnostics;
using ECommerceSaaS.Shared.Constants;
using Serilog.Context;

namespace ECommerceSaaS.Api.Middleware;

public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[RequestHeaders.CorrelationId].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(correlationId))
        {
            correlationId = Guid.NewGuid().ToString("N");
        }

        context.Items[RequestHeaders.CorrelationId] = correlationId;
        context.Response.Headers[RequestHeaders.CorrelationId] = correlationId;

        var timer = Stopwatch.StartNew();

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            try
            {
                await _next(context);
            }
            finally
            {
                timer.Stop();

                _logger.LogInformation(
                    "{Method} {Path} responded {StatusCode} in {Elapsed} ms",
                    context.Request.Method, context.Request.Path, context.Response.StatusCode, timer.ElapsedMilliseconds);
            }
        }
    }
}
