using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Constants;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class CatalogLookupRepository : ICatalogLookupRepository
{
    private readonly AppDbContext _db;

    public CatalogLookupRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<SellableItem>> GetSellableAsync(int accountId, IReadOnlyList<PriceKey> keys, CancellationToken ct)
    {
        if (keys.Count == 0)
        {
            return [];
        }

        var itemIds = keys.Select(k => k.ItemId).Distinct().ToArray();
        var variantIds = keys.Where(k => k.VariantId > 0).Select(k => k.VariantId).Distinct().ToArray();

        var items = await (
            from i in _db.Items.AsNoTracking()
            from u in _db.Units.AsNoTracking().Where(u => u.UnitId == i.UnitId && (u.AccountId == i.AccountId || u.AccountId == Accounts.Shared)).DefaultIfEmpty()
            where i.AccountId == accountId && itemIds.Contains(i.ItemId) && !i.IsDeleted
            select new { i.ItemId, i.Name, i.NameBn, i.PrimaryImageUrl, UnitShortName = u == null ? null : u.ShortName, UnitShortNameBn = u == null ? null : u.ShortNameBn, i.TaxPercentage, i.IsActive, i.IsSellableOnline }
        ).ToListAsync(ct);

        var variants = variantIds.Length == 0 ? [] : await (
            from v in _db.ItemVariants.AsNoTracking()
            where v.AccountId == accountId && variantIds.Contains(v.VariantId) && !v.IsDeleted
            select new { v.VariantId, v.ItemId, v.VariantName, v.VariantNameBn, v.IsActive }
        ).ToListAsync(ct);

        var itemById = items.ToDictionary(i => i.ItemId);
        var variantById = variants.ToDictionary(v => v.VariantId);
        var result = new List<SellableItem>(keys.Count);

        foreach (var key in keys)
        {
            if (!itemById.TryGetValue(key.ItemId, out var item))
            {
                continue;
            }

            if (key.VariantId == 0)
            {
                result.Add(new SellableItem(item.ItemId, 0, item.Name, item.NameBn, null, null, item.PrimaryImageUrl, item.UnitShortName, item.UnitShortNameBn, item.TaxPercentage, item.IsActive, item.IsSellableOnline));
                continue;
            }

            if (variantById.TryGetValue(key.VariantId, out var variant) && variant.ItemId == item.ItemId)
            {
                result.Add(new SellableItem(item.ItemId, variant.VariantId, item.Name, item.NameBn, variant.VariantName, variant.VariantNameBn, item.PrimaryImageUrl, item.UnitShortName, item.UnitShortNameBn, item.TaxPercentage, item.IsActive && variant.IsActive, item.IsSellableOnline));
            }
        }

        return result;
    }

    public async Task<IReadOnlyList<ActivePromotion>> GetActivePromotionsAsync(int accountId, int branchId, IReadOnlyList<int> itemIds, DateTime nowUtc, CancellationToken ct)
    {
        var ids = itemIds.ToArray();

        var query =
            from pi in _db.PromotionItems.AsNoTracking()
            join p in _db.Promotions.AsNoTracking() on new { pi.AccountId, pi.PromotionId } equals new { p.AccountId, p.PromotionId }
            where pi.AccountId == accountId && ids.Contains(pi.ItemId)
            where !p.IsDeleted && p.IsActive && (p.BranchId == 0 || p.BranchId == branchId)
            where p.StartsAt == null || p.StartsAt <= nowUtc
            where p.EndsAt == null || p.EndsAt > nowUtc
            select new ActivePromotion(p.PromotionId, p.BranchId, p.Name, p.NameBn, p.DiscountType, p.DiscountValue, pi.ItemId);

        return await query.ToListAsync(ct);
    }

    public Task<DeliveryTerms?> GetDeliveryTermsAsync(int accountId, int branchId, CancellationToken ct) =>
        (from b in _db.Branches.AsNoTracking()
         where b.AccountId == accountId && b.BranchId == branchId && !b.IsDeleted
         select new DeliveryTerms(b.DeliveryCharge, b.FreeDeliveryAbove)).FirstOrDefaultAsync(ct);

    public async Task<int?> GetDefaultWarehouseIdAsync(int accountId, int branchId, CancellationToken ct)
    {
        var query =
            from w in _db.Warehouses.AsNoTracking()
            where w.AccountId == accountId && w.BranchId == branchId && !w.IsDeleted && w.IsActive
            orderby w.IsDefault descending, w.WarehouseId
            select (int?)w.WarehouseId;

        return await query.FirstOrDefaultAsync(ct);
    }
}
