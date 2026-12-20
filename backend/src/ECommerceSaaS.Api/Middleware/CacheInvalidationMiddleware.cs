using ECommerceSaaS.Api.Caching;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Api.Middleware;

/// <summary>
/// After any successful write for an account, every cached read of that account is dropped, so the
/// next read comes from the database (awake, since the write just used it) and never shows the
/// state from before the write. Over-invalidating (a cart change also drops the catalog) is
/// deliberate: simpler and always right.
/// </summary>
public sealed class CacheInvalidationMiddleware
{
    private readonly RequestDelegate _next;

    public CacheInvalidationMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, StaleCache cache, DatabaseWaker waker)
    {
        await _next(context);

        if (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method) || HttpMethods.IsOptions(context.Request.Method))
        {
            return;
        }

        if (context.Response.StatusCode is >= 200 and < 300 && context.Items[TenantContextMiddleware.ItemKey] is TenantContext tenant)
        {
            cache.Remove(StaleKeys.Account(tenant.AccountId));
            waker.Touch();
        }
    }
}

/// <summary>Key conventions for <see cref="StaleCache"/>: everything of an account starts with the account.</summary>
public static class StaleKeys
{
    public static readonly TimeSpan Catalog = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan Listing = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan Orders = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan Tenant = TimeSpan.FromMinutes(3);

    public static string Account(int accountId) => $"a{accountId}:";

    /// <summary>Who is looking: shoppers and staff see different fields (costs, inactive items).</summary>
    public static string Viewer(TenantContext tenant) =>
        tenant.UserType == Shared.Constants.UserTypes.Customer ? "c" : $"s{string.Join(',', tenant.Permissions.Order(StringComparer.Ordinal)).GetHashCode():x}";

    public static string For(TenantContext tenant, string what, string? rest = null) =>
        $"{Account(tenant.AccountId)}b{tenant.BranchId}:{Viewer(tenant)}:{what}{(rest is null ? string.Empty : ":" + rest)}";

    public static string ForUser(TenantContext tenant, string what, string? rest = null) =>
        $"{Account(tenant.AccountId)}u{tenant.UserId}:b{tenant.BranchId}:{what}{(rest is null ? string.Empty : ":" + rest)}";
}
