using System.Text.Json;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException ex)
        {
            await WriteAsync(context, StatusCodes.Status400BadRequest, ex.Message, ex.Errors);
        }
        catch (UnauthorizedException ex)
        {
            await WriteAsync(context, StatusCodes.Status401Unauthorized, ex.Message);
        }
        catch (ForbiddenException ex)
        {
            await WriteAsync(context, StatusCodes.Status403Forbidden, ex.Message);
        }
        catch (NotFoundException ex)
        {
            await WriteAsync(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (ConflictException ex)
        {
            await WriteAsync(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
        }
        catch (Exception ex)
        {
            var correlationId = context.Items[RequestHeaders.CorrelationId] as string ?? context.TraceIdentifier;
            _logger.LogError(ex, "Unhandled exception on {Method} {Path} ({CorrelationId})", context.Request.Method, context.Request.Path, correlationId);

            await WriteAsync(context, StatusCodes.Status500InternalServerError, "An unexpected error occurred", null, correlationId);
        }
    }

    private static async Task WriteAsync(HttpContext context, int statusCode, string message, IReadOnlyList<ApiError>? errors = null, string? correlationId = null)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var body = ApiResponse<object>.Fail(message, errors, correlationId);

        await context.Response.WriteAsync(JsonSerializer.Serialize(body, Json), context.RequestAborted);
    }
}
