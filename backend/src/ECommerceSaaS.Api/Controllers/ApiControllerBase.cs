using ECommerceSaaS.Api.Caching;
using ECommerceSaaS.Api.Middleware;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSaaS.Api.Controllers;

[ApiController]
[Authorize]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected TenantContext Tenant =>
        HttpContext.Items[TenantContextMiddleware.ItemKey] as TenantContext
        ?? throw new UnauthorizedException("Session is no longer valid");

    protected string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>Reads that may answer from memory while the database sleeps (see <see cref="StaleCache"/>).</summary>
    protected StaleCache Cache => HttpContext.RequestServices.GetRequiredService<StaleCache>();

    protected static ApiResponse<T> Success<T>(T data, string message = "Operation successful") => ApiResponse<T>.Ok(data, message);
}
