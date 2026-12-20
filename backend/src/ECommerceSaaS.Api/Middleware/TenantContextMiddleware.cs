using System.Security.Claims;
using ECommerceSaaS.Api.Caching;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Api.Middleware;

public sealed class TenantContextMiddleware
{
    public const string ItemKey = "TenantContext";

    private readonly RequestDelegate _next;

    public TenantContextMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, ITenantContextService tenantContextService, StaleCache cache)
    {
        var requestedBranchId = ReadRequestedBranch(context);
        var correlationId = context.Items[RequestHeaders.CorrelationId] as string;

        if (context.User.Identity?.IsAuthenticated != true)
        {
            var shopCode = context.Request.Headers[RequestHeaders.ShopCode].FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(shopCode))
            {
                // Resolved once per shop and branch, then kept: the database is not on the path of a guest read.
                var guest = await cache.GetAsync(
                    $"tenant:guest:{shopCode.Trim().ToUpperInvariant()}:{requestedBranchId ?? 0}",
                    StaleKeys.Tenant,
                    (sp, ct) => sp.GetRequiredService<ITenantContextService>().ResolveGuestAsync(shopCode, requestedBranchId, null, ct),
                    context.RequestAborted);
                context.Items[ItemKey] = guest with { CorrelationId = correlationId };
            }

            await _next(context);
            return;
        }

        var claims = ReadClaims(context.User);

        var resolved = await cache.GetAsync(
            $"tenant:user:{claims.AccountId}:{claims.UserId}:{claims.SecurityStamp:N}:{requestedBranchId ?? 0}",
            StaleKeys.Tenant,
            (sp, ct) => sp.GetRequiredService<ITenantContextService>().ResolveAsync(claims, requestedBranchId, null, ct),
            context.RequestAborted);
        context.Items[ItemKey] = resolved with { CorrelationId = correlationId };

        await _next(context);
    }

    private static TokenClaims ReadClaims(ClaimsPrincipal user)
    {
        var accountId = ReadInt(user, AppClaimTypes.AccountId);
        var userId = ReadInt(user, AppClaimTypes.UserId);

        if (accountId is null || userId is null || !Guid.TryParse(user.FindFirstValue(AppClaimTypes.SecurityStamp), out var stamp))
        {
            throw new UnauthorizedException("Session is no longer valid");
        }

        return new TokenClaims
        {
            AccountId = accountId.Value,
            UserId = userId.Value,
            BranchId = ReadInt(user, AppClaimTypes.BranchId) ?? 0,
            UserType = (byte)(ReadInt(user, AppClaimTypes.UserType) ?? UserTypes.Staff),
            SecurityStamp = stamp,
            HasAllBranches = user.FindFirstValue(AppClaimTypes.AllBranches) == "1",
            AllowedBranchIds = user.FindAll(AppClaimTypes.AllowedBranch).Select(c => int.TryParse(c.Value, out var id) ? id : 0).ToList(),
            Permissions = user.FindAll(AppClaimTypes.Permission).Select(c => c.Value).ToList(),
        };
    }

    private static int? ReadRequestedBranch(HttpContext context)
    {
        var header = context.Request.Headers[RequestHeaders.BranchId].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(header))
        {
            return null;
        }

        if (!int.TryParse(header, out var branchId))
        {
            throw new ForbiddenException("You do not have access to this branch");
        }

        return branchId;
    }

    private static int? ReadInt(ClaimsPrincipal user, string claimType) =>
        int.TryParse(user.FindFirstValue(claimType), out var value) ? value : null;
}
