using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure.Generated;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class PricingRepository : IPricingRepository
{
    private readonly AppDbContext _db;

    public PricingRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<ItemPriceRow>> GetItemPricesAsync(int accountId, IReadOnlyList<int> itemIds, CancellationToken ct)
    {
        var ids = itemIds.ToArray();

        var query =
            from i in _db.Items.AsNoTracking()
            where i.AccountId == accountId && ids.Contains(i.ItemId) && !i.IsDeleted
            select new ItemPriceRow(i.ItemId, i.SellingPrice, i.Mrp, i.TaxPercentage);

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<VariantPriceRow>> GetVariantPricesAsync(int accountId, IReadOnlyList<int> variantIds, CancellationToken ct)
    {
        var ids = variantIds.ToArray();

        var query =
            from v in _db.ItemVariants.AsNoTracking()
            where v.AccountId == accountId && ids.Contains(v.VariantId) && !v.IsDeleted
            select new VariantPriceRow(v.VariantId, v.ItemId, v.SellingPrice);

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<BranchPriceRow>> GetActiveOverridesAsync(int accountId, int branchId, IReadOnlyList<int> itemIds, DateTime nowUtc, CancellationToken ct)
    {
        var ids = itemIds.ToArray();

        var query =
            from p in _db.ItemBranchPrices.AsNoTracking()
            where p.AccountId == accountId && p.BranchId == branchId && ids.Contains(p.ItemId)
            where !p.IsDeleted && p.IsActive
            where p.EffectiveFrom == null || p.EffectiveFrom <= nowUtc
            where p.EffectiveTo == null || p.EffectiveTo > nowUtc
            select new BranchPriceRow(p.ItemBranchPriceId, p.ItemId, p.VariantId, p.SellingPrice, p.EffectiveFrom, p.EffectiveTo);

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<BranchPriceResponse>> ListOverridesAsync(int accountId, int branchId, int itemId, CancellationToken ct)
    {
        var query =
            from p in _db.ItemBranchPrices.AsNoTracking()
            where p.AccountId == accountId && p.BranchId == branchId && p.ItemId == itemId && !p.IsDeleted
            orderby p.VariantId, p.EffectiveFrom
            select new BranchPriceResponse
            {
                ItemBranchPriceId = p.ItemBranchPriceId,
                BranchId = p.BranchId,
                ItemId = p.ItemId,
                VariantId = p.VariantId,
                SellingPrice = p.SellingPrice,
                PurchasePrice = p.PurchasePrice,
                EffectiveFrom = p.EffectiveFrom,
                EffectiveTo = p.EffectiveTo,
                IsActive = p.IsActive,
            };

        return await query.ToListAsync(ct);
    }

    public async Task<int> UpsertOverrideAsync(int accountId, BranchPriceWrite write, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var existing =
            from p in _db.ItemBranchPrices
            where p.AccountId == accountId && p.BranchId == write.BranchId
                  && p.ItemId == write.ItemId && p.VariantId == write.VariantId
                  && !p.IsDeleted && p.EffectiveTo == null
            orderby p.ItemBranchPriceId descending
            select p;

        var current = await existing.FirstOrDefaultAsync(ct);

        if (current is not null && write.EffectiveTo is null)
        {
            current.SellingPrice = write.SellingPrice;
            current.PurchasePrice = write.PurchasePrice;
            current.EffectiveFrom = write.EffectiveFrom;
            current.IsActive = true;
            current.UpdatedAt = now;
            current.UpdatedBy = actingUserId;

            await _db.SaveChangesAsync(ct);

            return current.ItemBranchPriceId;
        }

        var price = new ItemBranchPrice
        {
            AccountId = accountId,
            BranchId = write.BranchId,
            ItemId = write.ItemId,
            VariantId = write.VariantId,
            SellingPrice = write.SellingPrice,
            PurchasePrice = write.PurchasePrice,
            EffectiveFrom = write.EffectiveFrom,
            EffectiveTo = write.EffectiveTo,
            IsActive = true,
            CreatedBy = actingUserId,
        };

        _db.ItemBranchPrices.Add(price);
        await _db.SaveChangesAsync(ct);

        return price.ItemBranchPriceId;
    }

    public async Task<bool> DeleteOverrideAsync(int accountId, int branchId, int itemBranchPriceId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from p in _db.ItemBranchPrices
            where p.AccountId == accountId && p.BranchId == branchId && p.ItemBranchPriceId == itemBranchPriceId && !p.IsDeleted
            select p;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(p => p.IsDeleted, true)
                .SetProperty(p => p.IsActive, false)
                .SetProperty(p => p.UpdatedAt, now)
                .SetProperty(p => p.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }
}
