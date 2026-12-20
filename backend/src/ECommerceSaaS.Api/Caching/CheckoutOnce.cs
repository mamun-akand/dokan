using System.Collections.Concurrent;
using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Api.Caching;

/// <summary>
/// One order per ClientOrderId. The app generates the id before it presses "Place order" and sends
/// the same id on every retry, so a checkout that was cut off by a timeout on the way back can be
/// asked for again without a second order appearing. Kept in memory for a quarter of an hour, which
/// covers the whole wake-up-and-retry window.
/// </summary>
public sealed class CheckoutOnce
{
    private static readonly TimeSpan Remember = TimeSpan.FromMinutes(15);

    private readonly ConcurrentDictionary<string, (Lazy<Task<OrderResponse>> Order, DateTime At)> _seen = new(StringComparer.Ordinal);

    public async Task<OrderResponse> RunAsync(TenantContext tenant, string? clientOrderId, Func<Task<OrderResponse>> checkout)
    {
        if (string.IsNullOrWhiteSpace(clientOrderId))
        {
            return await checkout();
        }

        Sweep();

        var key = $"{tenant.AccountId}:{tenant.UserId}:{clientOrderId.Trim()}";
        var entry = _seen.GetOrAdd(key, _ => (new Lazy<Task<OrderResponse>>(checkout, LazyThreadSafetyMode.ExecutionAndPublication), DateTime.UtcNow));

        try
        {
            return await entry.Order.Value;
        }
        catch
        {
            // A failed attempt is not an order: let the next retry try for real.
            _seen.TryRemove(key, out _);
            throw;
        }
    }

    private void Sweep()
    {
        var cutoff = DateTime.UtcNow - Remember;

        foreach (var pair in _seen)
        {
            if (pair.Value.At < cutoff)
            {
                _seen.TryRemove(pair.Key, out _);
            }
        }
    }
}
