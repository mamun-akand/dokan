using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Application.Search;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class ItemRepository : IItemRepository
{
    private readonly AppDbContext _db;

    /// <summary>How far back "what sells most" looks when ranking the shop's list.</summary>
    private const int PopularityWindowDays = 90;

    public ItemRepository(AppDbContext db) => _db = db;

    public async Task<PagedResult<ItemListResponse>> SearchAsync(int accountId, ItemFilter filter, PageQuery query, CancellationToken ct)
    {
        var term = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();

        var categoryScope = await CategoryScopeAsync(accountId, filter, ct);
        var brandScope = BrandScope(filter);

        var rows =
            from i in _db.Items.AsNoTracking()
            where i.AccountId == accountId && !i.IsDeleted
            where categoryScope == null || categoryScope.Contains(i.CategoryId)
            where brandScope == null || brandScope.Contains(i.BrandId)
            where filter.IsActive == null || i.IsActive == filter.IsActive
            where filter.SellableOnlineOnly != true || (i.IsSellableOnline && i.IsActive)
            let hasBarcode = (i.Barcode != null && i.Barcode != "")
                || _db.ItemVariants.Any(v => v.ItemId == i.ItemId && !v.IsDeleted && v.Barcode != null && v.Barcode != "")
            where filter.HasBarcode == null || hasBarcode == filter.HasBarcode
            select i;

        // The price a shopper of this branch pays - the same rule as PricingService: the newest active
        // branch price in effect, else the item's own. "On sale" and "biggest saving first" both use it.
        var now = DateTime.UtcNow;
        var branchId = filter.BranchId;
        var priced =
            from i in rows
            let branchPrice = (from p in _db.ItemBranchPrices.AsNoTracking()
                               where p.AccountId == accountId && p.BranchId == branchId && p.ItemId == i.ItemId && p.VariantId == 0
                               where !p.IsDeleted && p.IsActive
                               where p.EffectiveFrom == null || p.EffectiveFrom <= now
                               where p.EffectiveTo == null || p.EffectiveTo > now
                               orderby p.EffectiveFrom descending, p.ItemBranchPriceId descending
                               select (decimal?)p.SellingPrice).FirstOrDefault()
            select new { Item = i, Price = branchPrice ?? i.SellingPrice };

        if (filter.OnSale == true)
        {
            rows = from x in priced where x.Price > 0 && x.Item.Mrp > x.Price select x.Item;
            priced = from x in priced where x.Price > 0 && x.Item.Mrp > x.Price select x;
        }

        // A search is matched here, not in SQL: the shop's names (a thousand or so) are read once and
        // scored in memory, so Bengali, English, Banglish and misspellings all find the item.
        List<SearchHit>? hits = null;
        if (term != null)
        {
            var entries =
                from i in rows
                from b in _db.Brands.AsNoTracking().Where(b => b.BrandId == i.BrandId && !b.IsDeleted).DefaultIfEmpty()
                from c in _db.Categories.AsNoTracking().Where(c => c.CategoryId == i.CategoryId && !c.IsDeleted).DefaultIfEmpty()
                from p in _db.Categories.AsNoTracking().Where(p => p.CategoryId == c.ParentCategoryId && !p.IsDeleted).DefaultIfEmpty()
                select new SearchEntry
                {
                    ItemId = i.ItemId,
                    Name = i.Name,
                    NameBn = i.NameBn,
                    Code = i.Code,
                    Sku = i.Sku,
                    Barcode = i.Barcode,
                    BrandName = b.Name,
                    BrandNameBn = b.NameBn,
                    CategoryName = c.Name,
                    CategoryNameBn = c.NameBn,
                    ParentCategoryName = p.Name,
                    ParentCategoryNameBn = p.NameBn,
                };

            hits = ItemMatcher.Match(term, await entries.ToListAsync(ct));
            var matched = (from h in hits select h.ItemId).ToList();
            rows = from i in rows where matched.Contains(i.ItemId) select i;
        }

        var total = hits?.Count ?? await rows.CountAsync(ct);

        // "popular" (the default): what customers buy most first. Quantities are summed once over the last
        // 90 days of order rows - one grouped pass over IX_OrderRow_Item, no per-item subquery - and cancelled
        // orders don't count. Items with no sales fall back to the shelf order the shop set: the root
        // category's SortOrder (Rice, Dal & Grains ... Household), then the sub-category's, then name.
        // ItemId ends every sort so a page boundary never repeats or skips an item.
        var since = DateTime.UtcNow.AddDays(-PopularityWindowDays);
        var sold =
            from r in _db.OrderRows.AsNoTracking()
            join h in _db.OrderHeaders.AsNoTracking() on r.HeaderId equals h.HeaderId
            where r.AccountId == accountId && r.CreatedAt >= since && !h.IsDeleted && h.Status != OrderStatus.Cancelled
            group r by r.ItemId into g
            select new { ItemId = g.Key, Quantity = g.Sum(r => r.Quantity) };

        var ranked =
            from i in rows
            join s in sold on i.ItemId equals s.ItemId into sales
            from s in sales.DefaultIfEmpty()
            join c in _db.Categories.AsNoTracking() on i.CategoryId equals c.CategoryId into cats
            from c in cats.DefaultIfEmpty()
            join p in _db.Categories.AsNoTracking() on c.ParentCategoryId equals p.CategoryId into parents
            from p in parents.DefaultIfEmpty()
            select new
            {
                Item = i,
                Sold = (decimal?)s.Quantity ?? 0m,
                // A root category is its own shelf; a sub-category sits inside its parent's.
                ShelfOrder = (int?)p.SortOrder ?? (int?)c.SortOrder ?? int.MaxValue,
                CategoryOrder = p == null ? 0 : c.SortOrder,
            };

        var ordered = (query.SortBy, query.IsDescending) switch
        {
            ("code", false) => from i in rows orderby i.Code, i.ItemId select i,
            ("code", true) => from i in rows orderby i.Code descending, i.ItemId select i,
            ("price", false) => from i in rows orderby i.SellingPrice, i.ItemId select i,
            ("price", true) => from i in rows orderby i.SellingPrice descending, i.ItemId select i,
            ("createdAt", false) => from i in rows orderby i.CreatedAt, i.ItemId select i,
            ("createdAt", true) => from i in rows orderby i.CreatedAt descending, i.ItemId select i,
            ("name", false) => from i in rows orderby i.Name, i.ItemId select i,
            ("name", true) => from i in rows orderby i.Name descending, i.ItemId select i,
            // Biggest saving first (by share of the MRP), then the bigger taka saving, then name.
            ("discount", _) => from x in priced
                               orderby (x.Item.Mrp > 0 ? (x.Item.Mrp - x.Price) / x.Item.Mrp : 0) descending, x.Item.Mrp - x.Price descending, x.Item.Name, x.Item.ItemId
                               select x.Item,
            (_, true) => from r in ranked orderby r.Sold, r.ShelfOrder descending, r.CategoryOrder descending, r.Item.Name descending, r.Item.ItemId select r.Item,
            _ => from r in ranked orderby r.Sold descending, r.ShelfOrder, r.CategoryOrder, r.Item.Name, r.Item.ItemId select r.Item,
        };

        // A search in the shop's own order: the best match first, what sells more breaking ties.
        List<int>? pageIds = null;
        if (hits != null && !query.IsDescending && query.SortBy is not ("code" or "price" or "createdAt" or "name"))
        {
            var matched = (from h in hits select h.ItemId).ToList();
            var soldById = await (from s in sold where matched.Contains(s.ItemId) select s).ToDictionaryAsync(s => s.ItemId, s => s.Quantity, ct);

            pageIds =
                (from h in hits
                 orderby h.Score descending, soldById.GetValueOrDefault(h.ItemId) descending
                 select h.ItemId)
                .Skip(query.Skip).Take(query.SafePageSize).ToList();

            ordered = from i in rows where pageIds.Contains(i.ItemId) select i;
        }

        var page =
            from i in (pageIds == null ? ordered.Skip(query.Skip).Take(query.SafePageSize) : ordered)
            from c in _db.Categories.AsNoTracking()
                .Where(c => c.CategoryId == i.CategoryId && (c.AccountId == i.AccountId || c.AccountId == Accounts.Shared))
                .DefaultIfEmpty()
            from b in _db.Brands.AsNoTracking()
                .Where(b => b.BrandId == i.BrandId && (b.AccountId == i.AccountId || b.AccountId == Accounts.Shared))
                .DefaultIfEmpty()
            from u in _db.Units.AsNoTracking()
                .Where(u => u.UnitId == i.UnitId && (u.AccountId == i.AccountId || u.AccountId == Accounts.Shared))
                .DefaultIfEmpty()
            select new ItemListResponse
            {
                ItemId = i.ItemId,
                Name = i.Name,
                NameBn = i.NameBn,
                Code = i.Code,
                Sku = i.Sku,
                CategoryId = i.CategoryId,
                CategoryName = c.Name,
                CategoryNameBn = c.NameBn,
                BrandName = b.Name,
                BrandNameBn = b.NameBn,
                UnitShortName = u.ShortName,
                UnitShortNameBn = u.ShortNameBn,
                ShortDescription = i.ShortDescription,
                ShortDescriptionBn = i.ShortDescriptionBn,
                PrimaryImageUrl = i.PrimaryImageUrl,
                Price = i.SellingPrice,
                Mrp = i.Mrp,
                HasVariant = i.HasVariant,
                IsSellableOnline = i.IsSellableOnline,
                IsActive = i.IsActive,
                HasBarcode = (i.Barcode != null && i.Barcode != "")
                    || _db.ItemVariants.Any(v => v.ItemId == i.ItemId && !v.IsDeleted && v.Barcode != null && v.Barcode != ""),
            };

        var items = await page.ToListAsync(ct);

        if (pageIds != null)
        {
            items = (from id in pageIds join item in items on id equals item.ItemId select item).ToList();
        }

        return PagedResult<ItemListResponse>.Create(items, total, query.SafePageNumber, query.SafePageSize);
    }

    private async Task<HashSet<int>?> CategoryScopeAsync(int accountId, ItemFilter filter, CancellationToken ct)
    {
        var asked = new HashSet<int>();
        if (filter.CategoryId is int single) asked.Add(single);
        if (filter.CategoryIds != null) asked.UnionWith(filter.CategoryIds);
        if (asked.Count == 0) return null;

        var edges =
            from c in _db.Categories.AsNoTracking()
            where (c.AccountId == accountId || c.AccountId == Accounts.Shared) && !c.IsDeleted && c.ParentCategoryId > 0
            select new { c.CategoryId, c.ParentCategoryId };

        var byParent = (await edges.ToListAsync(ct)).ToLookup(e => e.ParentCategoryId, e => e.CategoryId);

        var scope = new HashSet<int>(asked);
        var pending = new Queue<int>(asked);

        while (pending.Count > 0)
        {
            foreach (var child in byParent[pending.Dequeue()])
            {
                if (scope.Add(child))
                {
                    pending.Enqueue(child);
                }
            }
        }

        return scope;
    }

    private static HashSet<int>? BrandScope(ItemFilter filter)
    {
        var asked = new HashSet<int>();
        if (filter.BrandId is int single) asked.Add(single);
        if (filter.BrandIds != null) asked.UnionWith(filter.BrandIds);

        return asked.Count == 0 ? null : asked;
    }

    public async Task<ItemDetailResponse?> GetAsync(int accountId, int itemId, CancellationToken ct)
    {
        var query =
            from i in _db.Items.AsNoTracking()
            from c in _db.Categories.AsNoTracking()
                .Where(c => c.CategoryId == i.CategoryId && (c.AccountId == i.AccountId || c.AccountId == Accounts.Shared))
                .DefaultIfEmpty()
            from b in _db.Brands.AsNoTracking()
                .Where(b => b.BrandId == i.BrandId && (b.AccountId == i.AccountId || b.AccountId == Accounts.Shared))
                .DefaultIfEmpty()
            from u in _db.Units.AsNoTracking()
                .Where(u => u.UnitId == i.UnitId && (u.AccountId == i.AccountId || u.AccountId == Accounts.Shared))
                .DefaultIfEmpty()
            where i.AccountId == accountId && i.ItemId == itemId && !i.IsDeleted
            select new ItemDetailResponse
            {
                Item = new ItemListResponse
                {
                    ItemId = i.ItemId,
                    Name = i.Name,
                    NameBn = i.NameBn,
                    Code = i.Code,
                    Sku = i.Sku,
                    CategoryId = i.CategoryId,
                    CategoryName = c.Name,
                    CategoryNameBn = c.NameBn,
                    BrandName = b.Name,
                    BrandNameBn = b.NameBn,
                    UnitShortName = u.ShortName,
                    UnitShortNameBn = u.ShortNameBn,
                    ShortDescription = i.ShortDescription,
                    ShortDescriptionBn = i.ShortDescriptionBn,
                    PrimaryImageUrl = i.PrimaryImageUrl,
                    Price = i.SellingPrice,
                    Mrp = i.Mrp,
                    HasVariant = i.HasVariant,
                    IsSellableOnline = i.IsSellableOnline,
                    IsActive = i.IsActive,
                },
                Description = i.Description,
                DescriptionBn = i.DescriptionBn,
                TaxPercentage = i.TaxPercentage,
                ReorderLevel = i.ReorderLevel,
                BrandId = i.BrandId,
                UnitId = i.UnitId,
                Barcode = i.Barcode,
                PurchasePrice = i.PurchasePrice,
                CatalogPrice = i.SellingPrice,
                PriceSource = PriceSources.Item,
                Variants = new List<ItemVariantResponse>(),
                Images = new List<ItemImageResponse>(),
            };

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<ItemListResponse?> GetByBarcodeAsync(int accountId, string barcode, CancellationToken ct)
    {
        var query =
            from i in _db.Items.AsNoTracking()
            where i.AccountId == accountId && !i.IsDeleted && i.IsActive
            where i.Barcode == barcode
                  || (from v in _db.ItemVariants.AsNoTracking()
                      where v.AccountId == accountId && v.ItemId == i.ItemId && !v.IsDeleted && v.Barcode == barcode
                      select v.VariantId).Any()
            select new ItemListResponse
            {
                ItemId = i.ItemId,
                Name = i.Name,
                NameBn = i.NameBn,
                Code = i.Code,
                Sku = i.Sku,
                CategoryId = i.CategoryId,
                CategoryName = null,
                BrandName = null,
                UnitShortName = null,
                ShortDescription = i.ShortDescription,
                ShortDescriptionBn = i.ShortDescriptionBn,
                PrimaryImageUrl = i.PrimaryImageUrl,
                Price = i.SellingPrice,
                Mrp = i.Mrp,
                HasVariant = i.HasVariant,
                IsSellableOnline = i.IsSellableOnline,
                IsActive = i.IsActive,
            };

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<bool> SkuExistsAsync(int accountId, string sku, int? excludeItemId, CancellationToken ct)
    {
        var query =
            from i in _db.Items.AsNoTracking()
            where i.AccountId == accountId && i.Sku == sku && !i.IsDeleted
            where excludeItemId == null || i.ItemId != excludeItemId
            select i.ItemId;

        return await query.AnyAsync(ct);
    }

    public async Task<bool> ExistsAsync(int accountId, int itemId, CancellationToken ct)
    {
        var query =
            from i in _db.Items.AsNoTracking()
            where i.AccountId == accountId && i.ItemId == itemId && !i.IsDeleted
            select i.ItemId;

        return await query.AnyAsync(ct);
    }

    public async Task<int> CreateAsync(int accountId, ItemWrite write, int actingUserId, CancellationToken ct)
    {
        var item = new Item
        {
            AccountId = accountId,
            BranchId = 0,
            CategoryId = write.CategoryId,
            BrandId = write.BrandId,
            UnitId = write.UnitId,
            Name = write.Name,
            NameBn = write.NameBn,
            Code = write.Code,
            Sku = write.Sku,
            Barcode = write.Barcode,
            ShortDescription = write.ShortDescription,
            ShortDescriptionBn = write.ShortDescriptionBn,
            Description = write.Description,
            DescriptionBn = write.DescriptionBn,
            PurchasePrice = write.PurchasePrice,
            SellingPrice = write.SellingPrice,
            Mrp = write.Mrp,
            TaxPercentage = write.TaxPercentage,
            HasVariant = false,
            IsSellableOnline = write.IsSellableOnline,
            ReorderLevel = write.ReorderLevel,
            PrimaryImageUrl = write.PrimaryImageUrl,
            IsActive = write.IsActive,
            CreatedBy = actingUserId,
        };

        _db.Items.Add(item);
        await _db.SaveChangesAsync(ct);

        return item.ItemId;
    }

    public async Task<bool> UpdateAsync(int accountId, int itemId, ItemWrite write, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from i in _db.Items
            where i.AccountId == accountId && i.ItemId == itemId && !i.IsDeleted
            select i;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(i => i.Name, write.Name)
                .SetProperty(i => i.NameBn, write.NameBn)
                .SetProperty(i => i.Code, write.Code)
                .SetProperty(i => i.Sku, write.Sku)
                .SetProperty(i => i.Barcode, write.Barcode)
                .SetProperty(i => i.CategoryId, write.CategoryId)
                .SetProperty(i => i.BrandId, write.BrandId)
                .SetProperty(i => i.UnitId, write.UnitId)
                .SetProperty(i => i.ShortDescription, write.ShortDescription)
                .SetProperty(i => i.ShortDescriptionBn, write.ShortDescriptionBn)
                .SetProperty(i => i.Description, write.Description)
                .SetProperty(i => i.DescriptionBn, write.DescriptionBn)
                .SetProperty(i => i.PurchasePrice, write.PurchasePrice)
                .SetProperty(i => i.SellingPrice, write.SellingPrice)
                .SetProperty(i => i.Mrp, write.Mrp)
                .SetProperty(i => i.TaxPercentage, write.TaxPercentage)
                .SetProperty(i => i.IsSellableOnline, write.IsSellableOnline)
                .SetProperty(i => i.ReorderLevel, write.ReorderLevel)
                .SetProperty(i => i.PrimaryImageUrl, write.PrimaryImageUrl)
                .SetProperty(i => i.IsActive, write.IsActive)
                .SetProperty(i => i.UpdatedAt, now)
                .SetProperty(i => i.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task<bool> SoftDeleteAsync(int accountId, int itemId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from i in _db.Items
            where i.AccountId == accountId && i.ItemId == itemId && !i.IsDeleted
            select i;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(i => i.IsDeleted, true)
                .SetProperty(i => i.IsActive, false)
                .SetProperty(i => i.UpdatedAt, now)
                .SetProperty(i => i.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task<bool> SetBarcodeAsync(int accountId, int itemId, string? barcode, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var clean = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim();

        var rows =
            from i in _db.Items
            where i.AccountId == accountId && i.ItemId == itemId && !i.IsDeleted
            select i;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(i => i.Barcode, clean)
                .SetProperty(i => i.UpdatedAt, now)
                .SetProperty(i => i.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task<bool> SetActiveAsync(int accountId, int itemId, bool isActive, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from i in _db.Items
            where i.AccountId == accountId && i.ItemId == itemId && !i.IsDeleted
            select i;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(i => i.IsActive, isActive)
                .SetProperty(i => i.UpdatedAt, now)
                .SetProperty(i => i.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task<IReadOnlyList<ItemVariantResponse>> ListVariantsAsync(int accountId, int itemId, CancellationToken ct)
    {
        var query =
            from v in _db.ItemVariants.AsNoTracking()
            where v.AccountId == accountId && v.ItemId == itemId && !v.IsDeleted
            orderby v.VariantId
            select new ItemVariantResponse
            {
                VariantId = v.VariantId,
                VariantName = v.VariantName,
                VariantNameBn = v.VariantNameBn,
                Sku = v.Sku,
                Barcode = v.Barcode,
                Attribute1Name = v.Attribute1Name,
                Attribute1Value = v.Attribute1Value,
                Attribute2Name = v.Attribute2Name,
                Attribute2Value = v.Attribute2Value,
                Attribute3Name = v.Attribute3Name,
                Attribute3Value = v.Attribute3Value,
                Price = v.SellingPrice ?? 0,
                IsActive = v.IsActive,
            };

        return await query.ToListAsync(ct);
    }

    public async Task<bool> VariantSkuExistsAsync(int accountId, string sku, int? excludeVariantId, CancellationToken ct)
    {
        var query =
            from v in _db.ItemVariants.AsNoTracking()
            where v.AccountId == accountId && v.Sku == sku && !v.IsDeleted
            where excludeVariantId == null || v.VariantId != excludeVariantId
            select v.VariantId;

        return await query.AnyAsync(ct);
    }

    public async Task<bool> VariantBelongsToItemAsync(int accountId, int itemId, int variantId, CancellationToken ct)
    {
        var query =
            from v in _db.ItemVariants.AsNoTracking()
            where v.AccountId == accountId && v.ItemId == itemId && v.VariantId == variantId && !v.IsDeleted
            select v.VariantId;

        return await query.AnyAsync(ct);
    }

    public async Task<int> CreateVariantAsync(int accountId, VariantWrite write, int actingUserId, CancellationToken ct)
    {
        var variant = new ItemVariant
        {
            AccountId = accountId,
            BranchId = 0,
            ItemId = write.ItemId,
            VariantName = write.VariantName,
            VariantNameBn = write.VariantNameBn,
            Sku = write.Sku,
            Barcode = write.Barcode,
            Attribute1Name = write.Attribute1Name,
            Attribute1Value = write.Attribute1Value,
            Attribute2Name = write.Attribute2Name,
            Attribute2Value = write.Attribute2Value,
            Attribute3Name = write.Attribute3Name,
            Attribute3Value = write.Attribute3Value,
            SellingPrice = write.SellingPrice,
            PurchasePrice = write.PurchasePrice,
            IsActive = true,
            CreatedBy = actingUserId,
        };

        _db.ItemVariants.Add(variant);
        await _db.SaveChangesAsync(ct);

        return variant.VariantId;
    }

    public async Task<bool> DeleteVariantAsync(int accountId, int itemId, int variantId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from v in _db.ItemVariants
            where v.AccountId == accountId && v.ItemId == itemId && v.VariantId == variantId && !v.IsDeleted
            select v;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(v => v.IsDeleted, true)
                .SetProperty(v => v.IsActive, false)
                .SetProperty(v => v.UpdatedAt, now)
                .SetProperty(v => v.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }

    public async Task SetHasVariantAsync(int accountId, int itemId, bool hasVariant, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from i in _db.Items
            where i.AccountId == accountId && i.ItemId == itemId && !i.IsDeleted && i.HasVariant != hasVariant
            select i;

        await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(i => i.HasVariant, hasVariant)
                .SetProperty(i => i.UpdatedAt, now)
                .SetProperty(i => i.UpdatedBy, (int?)actingUserId),
            ct);
    }

    public async Task<IReadOnlyList<ItemImageResponse>> ListImagesAsync(int accountId, int itemId, CancellationToken ct)
    {
        var query =
            from img in _db.ItemImages.AsNoTracking()
            where img.AccountId == accountId && img.ItemId == itemId && !img.IsDeleted
            orderby img.SortOrder, img.ItemImageId
            select new ItemImageResponse
            {
                ItemImageId = img.ItemImageId,
                VariantId = img.VariantId,
                ImageUrl = img.ImageUrl,
                AltText = img.AltText,
                SortOrder = img.SortOrder,
                IsPrimary = img.IsPrimary,
            };

        return await query.ToListAsync(ct);
    }

    public async Task<int> AddImageAsync(int accountId, ItemImageWrite write, int actingUserId, CancellationToken ct)
    {
        var image = new ItemImage
        {
            AccountId = accountId,
            BranchId = 0,
            ItemId = write.ItemId,
            VariantId = write.VariantId,
            ImageUrl = write.ImageUrl,
            AltText = write.AltText,
            SortOrder = write.SortOrder,
            IsPrimary = write.IsPrimary,
            IsActive = true,
            CreatedBy = actingUserId,
        };

        _db.ItemImages.Add(image);
        await _db.SaveChangesAsync(ct);

        return image.ItemImageId;
    }

    public async Task<bool> DeleteImageAsync(int accountId, int itemId, int itemImageId, int actingUserId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var rows =
            from img in _db.ItemImages
            where img.AccountId == accountId && img.ItemId == itemId && img.ItemImageId == itemImageId && !img.IsDeleted
            select img;

        var affected = await rows.ExecuteUpdateAsync(
            s => s
                .SetProperty(img => img.IsDeleted, true)
                .SetProperty(img => img.IsActive, false)
                .SetProperty(img => img.UpdatedAt, now)
                .SetProperty(img => img.UpdatedBy, (int?)actingUserId),
            ct);

        return affected > 0;
    }
}
