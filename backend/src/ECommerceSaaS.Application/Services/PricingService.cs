using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Services;

public sealed class PricingService : IPricingService
{
    private readonly IPricingRepository _prices;
    private readonly TimeProvider _clock;

    public PricingService(IPricingRepository prices, TimeProvider clock)
    {
        _prices = prices;
        _clock = clock;
    }

    public async Task<ResolvedPrice?> ResolveAsync(TenantContext tenant, int itemId, int variantId, CancellationToken ct)
    {
        var key = new PriceKey(itemId, variantId);
        var resolved = await ResolveManyAsync(tenant, [key], ct);

        return resolved.TryGetValue(key, out var price) ? price : null;
    }

    public async Task<IReadOnlyDictionary<PriceKey, ResolvedPrice>> ResolveManyAsync(
        TenantContext tenant,
        IReadOnlyList<PriceKey> keys,
        CancellationToken ct)
    {
        if (keys.Count == 0)
        {
            return new Dictionary<PriceKey, ResolvedPrice>();
        }

        var now = _clock.GetUtcNow().UtcDateTime;
        var itemIds = keys.Select(k => k.ItemId).Distinct().ToList();
        var variantIds = keys.Where(k => k.VariantId > 0).Select(k => k.VariantId).Distinct().ToList();

        var itemPrices = await _prices.GetItemPricesAsync(tenant.AccountId, itemIds, ct);
        var variantPrices = variantIds.Count == 0
            ? []
            : await _prices.GetVariantPricesAsync(tenant.AccountId, variantIds, ct);

        var overrides = tenant.BranchId > 0
            ? await _prices.GetActiveOverridesAsync(tenant.AccountId, tenant.BranchId, itemIds, now, ct)
            : [];

        var itemById = itemPrices.ToDictionary(p => p.ItemId);
        var variantById = variantPrices.ToDictionary(v => v.VariantId);
        var overrideByKey = BuildOverrideLookup(overrides);

        var resolved = new Dictionary<PriceKey, ResolvedPrice>();

        foreach (var key in keys)
        {
            if (!itemById.TryGetValue(key.ItemId, out var item))
            {
                continue;
            }

            if (overrideByKey.TryGetValue(key, out var branchPrice))
            {
                resolved[key] = new ResolvedPrice(branchPrice.SellingPrice, item.Mrp, item.TaxPercentage, PriceSources.BranchOverride);
                continue;
            }

            if (key.VariantId > 0
                && variantById.TryGetValue(key.VariantId, out var variant)
                && variant.SellingPrice is { } variantPrice)
            {
                resolved[key] = new ResolvedPrice(variantPrice, item.Mrp, item.TaxPercentage, PriceSources.Variant);
                continue;
            }

            resolved[key] = new ResolvedPrice(item.SellingPrice, item.Mrp, item.TaxPercentage, PriceSources.Item);
        }

        return resolved;
    }

    private static Dictionary<PriceKey, BranchPriceRow> BuildOverrideLookup(IReadOnlyList<BranchPriceRow> rows)
    {
        var chosen = new Dictionary<PriceKey, BranchPriceRow>();

        foreach (var row in rows)
        {
            var key = new PriceKey(row.ItemId, row.VariantId);

            if (!chosen.TryGetValue(key, out var current) || IsMoreRecent(row, current))
            {
                chosen[key] = row;
            }
        }

        return chosen;
    }

    private static bool IsMoreRecent(BranchPriceRow candidate, BranchPriceRow current)
    {
        var candidateFrom = candidate.EffectiveFrom ?? DateTime.MinValue;
        var currentFrom = current.EffectiveFrom ?? DateTime.MinValue;

        if (candidateFrom != currentFrom)
        {
            return candidateFrom > currentFrom;
        }

        return candidate.ItemBranchPriceId > current.ItemBranchPriceId;
    }
}
