using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class ItemService : IItemService
{
    private static readonly HashSet<string> Sortable =
        new(StringComparer.OrdinalIgnoreCase) { "popular", "name", "code", "price", "createdAt", "discount" };

    private readonly IItemRepository _items;
    private readonly ICategoryRepository _categories;
    private readonly IBrandRepository _brands;
    private readonly IUnitRepository _units;
    private readonly IPricingRepository _prices;
    private readonly IPricingService _pricing;
    private readonly IPriceHistoryRepository _history;
    private readonly INumberSeriesRepository _numbers;
    private readonly ILogger<ItemService> _logger;

    public ItemService(IItemRepository items, ICategoryRepository categories, IBrandRepository brands, IUnitRepository units,
        IPricingRepository prices, IPricingService pricing, IPriceHistoryRepository history, INumberSeriesRepository numbers, ILogger<ItemService> logger)
    {
        _history = history;
        _numbers = numbers;
        _items = items;
        _categories = categories;
        _brands = brands;
        _units = units;
        _prices = prices;
        _pricing = pricing;
        _logger = logger;
    }

    public async Task<PagedResult<ItemListResponse>> SearchAsync(TenantContext tenant, ItemFilter filter, PageQuery query, CancellationToken ct)
    {
        // A shopper (signed in or visiting) sees only what the shop sells in the app: an item that is
        // "in store only" or switched off is not on the shelf. Staff see everything. Barcodes are the
        // shop's own business, so a shopper cannot sort the shelf by them either.
        if (tenant.IsCustomer)
        {
            filter = filter with { SellableOnlineOnly = true, HasBarcode = null };
        }

        // What is on sale depends on the price this branch charges.
        filter = filter with { BranchId = tenant.BranchId };

        var page = await _items.SearchAsync(tenant.AccountId, filter, Normalise(query), ct);

        if (page.Items.Count == 0)
        {
            return page;
        }

        var keys = page.Items.Select(i => new PriceKey(i.ItemId, 0)).ToList();
        var prices = await _pricing.ResolveManyAsync(tenant, keys, ct);

        var priced = page.Items
            .Select(item => prices.TryGetValue(new PriceKey(item.ItemId, 0), out var resolved)
                ? item with { Price = resolved.SellingPrice }
                : item)
            .Select(item => tenant.IsCustomer ? item with { HasBarcode = false } : item)
            .ToList();

        return PagedResult<ItemListResponse>.Create(priced, page.TotalCount, page.PageNumber, page.PageSize);
    }

    public async Task<ItemDetailResponse> GetAsync(TenantContext tenant, int itemId, CancellationToken ct)
    {
        var detail = await _items.GetAsync(tenant.AccountId, itemId, ct) ?? throw new NotFoundException("Item");
        var variants = await _items.ListVariantsAsync(tenant.AccountId, itemId, ct);
        var images = await _items.ListImagesAsync(tenant.AccountId, itemId, ct);

        var keys = new List<PriceKey> { new(itemId, 0) };
        keys.AddRange(variants.Select(v => new PriceKey(itemId, v.VariantId)));

        var prices = await _pricing.ResolveManyAsync(tenant, keys, ct);
        var itemPrice = prices.GetValueOrDefault(new PriceKey(itemId, 0));

        var pricedVariants = variants
            .Select(v => prices.TryGetValue(new PriceKey(itemId, v.VariantId), out var resolved)
                ? v with { Price = resolved.SellingPrice }
                : v)
            .ToList();

        var response = detail with
        {
            Item = itemPrice is null ? detail.Item : detail.Item with { Price = itemPrice.SellingPrice },
            PriceSource = itemPrice?.Source ?? PriceSources.Item,
            Variants = pricedVariants,
            Images = images,
        };

        return tenant.IsCustomer ? ForShopper(response) : response;
    }

    // Shoppers (guests and signed-in customers alike) see everything on the shelf, never the shop's cost side.
    // The shape stays the same so every client keeps parsing it.
    private static ItemDetailResponse ForShopper(ItemDetailResponse detail) => detail with
    {
        PurchasePrice = 0,
        ReorderLevel = 0,
        Barcode = null,
        Variants = detail.Variants.Select(v => v with { Barcode = null }).ToList(),
    };

    public async Task<ItemListResponse> GetByBarcodeAsync(TenantContext tenant, string barcode, CancellationToken ct)
    {
        var item = await _items.GetByBarcodeAsync(tenant.AccountId, barcode.Trim(), ct) ?? throw new NotFoundException("Item");
        var price = await _pricing.ResolveAsync(tenant, item.ItemId, 0, ct);

        return price is null ? item : item with { Price = price.SellingPrice };
    }

    public async Task<ItemDetailResponse> CreateAsync(TenantContext tenant, CreateItemRequest request, CancellationToken ct, string source = PriceChangeSource.Manual)
    {
        var sku = Clean(request.Sku);

        await EnsureReferencesAsync(tenant, request.CategoryId, request.BrandId, request.UnitId, ct);
        await EnsureSkuIsFreeAsync(tenant, sku, null, ct);

        var write = new ItemWrite
        {
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            Code = await _numbers.NextAsync(tenant.AccountId, 0, SeriesCodes.Item, ct),
            Sku = sku,
            Barcode = Clean(request.Barcode),
            CategoryId = request.CategoryId,
            BrandId = request.BrandId,
            UnitId = request.UnitId,
            ShortDescription = Clean(request.ShortDescription),
            ShortDescriptionBn = Clean(request.ShortDescriptionBn),
            Description = Clean(request.Description),
            DescriptionBn = Clean(request.DescriptionBn),
            PurchasePrice = request.PurchasePrice,
            SellingPrice = request.SellingPrice,
            Mrp = request.Mrp,
            TaxPercentage = request.TaxPercentage,
            IsSellableOnline = request.IsSellableOnline,
            ReorderLevel = request.ReorderLevel,
            PrimaryImageUrl = Clean(request.PrimaryImageUrl),
        };

        var itemId = await _items.CreateAsync(tenant.AccountId, write, tenant.UserId, ct);

        await _history.AddAsync(tenant.AccountId, new PriceHistoryWrite(0, itemId, 0, null, write.SellingPrice, null, write.Mrp, source, null, write.PurchasePrice), tenant.UserId, ct);
        _logger.LogInformation("Item {ItemId} created in account {AccountId} by user {UserId}", itemId, tenant.AccountId, tenant.UserId);

        return await GetAsync(tenant, itemId, ct);
    }

    public async Task<ItemDetailResponse> UpdateAsync(TenantContext tenant, int itemId, UpdateItemRequest request, CancellationToken ct, string source = PriceChangeSource.Manual)
    {
        var existing = await _items.GetAsync(tenant.AccountId, itemId, ct) ?? throw new NotFoundException("Item");

        var sku = Clean(request.Sku);

        await EnsureReferencesAsync(tenant, request.CategoryId, request.BrandId, request.UnitId, ct);
        await EnsureSkuIsFreeAsync(tenant, sku, itemId, ct);

        var write = new ItemWrite
        {
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            Code = existing.Item.Code,
            Sku = sku,
            Barcode = Clean(request.Barcode),
            CategoryId = request.CategoryId,
            BrandId = request.BrandId,
            UnitId = request.UnitId,
            ShortDescription = Clean(request.ShortDescription),
            ShortDescriptionBn = Clean(request.ShortDescriptionBn),
            Description = Clean(request.Description),
            DescriptionBn = Clean(request.DescriptionBn),
            PurchasePrice = request.PurchasePrice,
            SellingPrice = request.SellingPrice,
            Mrp = request.Mrp,
            TaxPercentage = request.TaxPercentage,
            IsSellableOnline = request.IsSellableOnline,
            ReorderLevel = request.ReorderLevel,
            PrimaryImageUrl = Clean(request.PrimaryImageUrl),
            IsActive = request.IsActive,
        };

        if (!await _items.UpdateAsync(tenant.AccountId, itemId, write, tenant.UserId, ct))
        {
            throw new NotFoundException("Item");
        }

        if (existing.CatalogPrice != write.SellingPrice || existing.Item.Mrp != write.Mrp || existing.PurchasePrice != write.PurchasePrice)
        {
            await _history.AddAsync(tenant.AccountId, new PriceHistoryWrite(0, itemId, 0, existing.CatalogPrice, write.SellingPrice, existing.Item.Mrp, write.Mrp, source, existing.PurchasePrice, write.PurchasePrice), tenant.UserId, ct);
        }

        return await GetAsync(tenant, itemId, ct);
    }

    public async Task DeleteAsync(TenantContext tenant, int itemId, CancellationToken ct)
    {
        if (!await _items.SoftDeleteAsync(tenant.AccountId, itemId, tenant.UserId, ct))
        {
            throw new NotFoundException("Item");
        }

        _logger.LogInformation("Item {ItemId} deleted from account {AccountId} by user {UserId}", itemId, tenant.AccountId, tenant.UserId);
    }

    public async Task SetBarcodeAsync(TenantContext tenant, int itemId, string? barcode, CancellationToken ct)
    {
        if (!await _items.SetBarcodeAsync(tenant.AccountId, itemId, barcode, tenant.UserId, ct))
        {
            throw new NotFoundException("Item");
        }

        _logger.LogInformation("Item {ItemId} barcode set in account {AccountId} by user {UserId}", itemId, tenant.AccountId, tenant.UserId);
    }

    public async Task SetActiveAsync(TenantContext tenant, int itemId, bool isActive, CancellationToken ct)
    {
        if (!await _items.SetActiveAsync(tenant.AccountId, itemId, isActive, tenant.UserId, ct))
        {
            throw new NotFoundException("Item");
        }

        _logger.LogInformation("Item {ItemId} switched {State} in account {AccountId} by user {UserId}", itemId, isActive ? "on" : "off", tenant.AccountId, tenant.UserId);
    }

    public async Task<ItemDetailResponse> AddVariantAsync(TenantContext tenant, int itemId, CreateVariantRequest request, CancellationToken ct)
    {
        await EnsureItemExistsAsync(tenant, itemId, ct);

        var sku = Clean(request.Sku);

        if (sku is not null && await _items.VariantSkuExistsAsync(tenant.AccountId, sku, null, ct))
        {
            throw new ConflictException($"SKU '{sku}' is already used by another variant");
        }

        var write = new VariantWrite
        {
            ItemId = itemId,
            VariantName = request.VariantName.Trim(),
            VariantNameBn = Clean(request.VariantNameBn),
            Sku = sku,
            Barcode = Clean(request.Barcode),
            Attribute1Name = Clean(request.Attribute1Name),
            Attribute1Value = Clean(request.Attribute1Value),
            Attribute2Name = Clean(request.Attribute2Name),
            Attribute2Value = Clean(request.Attribute2Value),
            Attribute3Name = Clean(request.Attribute3Name),
            Attribute3Value = Clean(request.Attribute3Value),
            SellingPrice = request.SellingPrice,
            PurchasePrice = request.PurchasePrice,
        };

        var variantId = await _items.CreateVariantAsync(tenant.AccountId, write, tenant.UserId, ct);
        await _items.SetHasVariantAsync(tenant.AccountId, itemId, true, tenant.UserId, ct);

        _logger.LogInformation("Variant {VariantId} added to item {ItemId}", variantId, itemId);

        return await GetAsync(tenant, itemId, ct);
    }

    public async Task DeleteVariantAsync(TenantContext tenant, int itemId, int variantId, CancellationToken ct)
    {
        await EnsureItemExistsAsync(tenant, itemId, ct);

        if (!await _items.DeleteVariantAsync(tenant.AccountId, itemId, variantId, tenant.UserId, ct))
        {
            throw new NotFoundException("Variant");
        }

        var remaining = await _items.ListVariantsAsync(tenant.AccountId, itemId, ct);
        await _items.SetHasVariantAsync(tenant.AccountId, itemId, remaining.Count > 0, tenant.UserId, ct);
    }

    public async Task<ItemDetailResponse> AddImageAsync(TenantContext tenant, int itemId, AddItemImageRequest request, CancellationToken ct)
    {
        await EnsureItemExistsAsync(tenant, itemId, ct);

        if (request.VariantId > 0 && !await _items.VariantBelongsToItemAsync(tenant.AccountId, itemId, request.VariantId, ct))
        {
            throw new NotFoundException("Variant");
        }

        var write = new ItemImageWrite
        {
            ItemId = itemId,
            VariantId = request.VariantId,
            ImageUrl = request.ImageUrl.Trim(),
            AltText = Clean(request.AltText),
            SortOrder = request.SortOrder,
            IsPrimary = request.IsPrimary,
        };

        await _items.AddImageAsync(tenant.AccountId, write, tenant.UserId, ct);

        return await GetAsync(tenant, itemId, ct);
    }

    public async Task DeleteImageAsync(TenantContext tenant, int itemId, int itemImageId, CancellationToken ct)
    {
        await EnsureItemExistsAsync(tenant, itemId, ct);

        if (!await _items.DeleteImageAsync(tenant.AccountId, itemId, itemImageId, tenant.UserId, ct))
        {
            throw new NotFoundException("Image");
        }
    }

    public async Task<IReadOnlyList<BranchPriceResponse>> ListBranchPricesAsync(TenantContext tenant, int itemId, CancellationToken ct)
    {
        await EnsureItemExistsAsync(tenant, itemId, ct);
        EnsureBranch(tenant);

        return await _prices.ListOverridesAsync(tenant.AccountId, tenant.BranchId, itemId, ct);
    }

    public Task<IReadOnlyList<PriceHistoryResponse>> PriceHistoryAsync(TenantContext tenant, int itemId, CancellationToken ct) =>
        _history.ListAsync(tenant.AccountId, itemId, 100, ct);

    public async Task<BranchPriceResponse> SetBranchPriceAsync(TenantContext tenant, int itemId, SetBranchPriceRequest request, CancellationToken ct, string source = PriceChangeSource.Manual)
    {
        await EnsureItemExistsAsync(tenant, itemId, ct);
        EnsureBranch(tenant);

        if (request.VariantId > 0 && !await _items.VariantBelongsToItemAsync(tenant.AccountId, itemId, request.VariantId, ct))
        {
            throw new NotFoundException("Variant");
        }

        var write = new BranchPriceWrite
        {
            BranchId = tenant.BranchId,
            ItemId = itemId,
            VariantId = request.VariantId,
            SellingPrice = request.SellingPrice,
            PurchasePrice = request.PurchasePrice,
            EffectiveFrom = request.EffectiveFrom,
            EffectiveTo = request.EffectiveTo,
        };

        var previous = (await _prices.ListOverridesAsync(tenant.AccountId, tenant.BranchId, itemId, ct)).FirstOrDefault(p => p.VariantId == request.VariantId && p.IsActive);
        var priceId = await _prices.UpsertOverrideAsync(tenant.AccountId, write, tenant.UserId, ct);

        if (previous is null || previous.SellingPrice != request.SellingPrice)
        {
            await _history.AddAsync(tenant.AccountId, new PriceHistoryWrite(tenant.BranchId, itemId, request.VariantId, previous?.SellingPrice, request.SellingPrice, null, null, source), tenant.UserId, ct);
        }

        _logger.LogInformation(
            "Branch price {PriceId} set for item {ItemId} in branch {BranchId} by user {UserId}",
            priceId, itemId, tenant.BranchId, tenant.UserId);

        var all = await _prices.ListOverridesAsync(tenant.AccountId, tenant.BranchId, itemId, ct);

        return all.First(p => p.ItemBranchPriceId == priceId);
    }

    public async Task DeleteBranchPriceAsync(TenantContext tenant, int itemId, int itemBranchPriceId, CancellationToken ct)
    {
        await EnsureItemExistsAsync(tenant, itemId, ct);
        EnsureBranch(tenant);

        if (!await _prices.DeleteOverrideAsync(tenant.AccountId, tenant.BranchId, itemBranchPriceId, tenant.UserId, ct))
        {
            throw new NotFoundException("Branch price");
        }
    }

    private async Task EnsureItemExistsAsync(TenantContext tenant, int itemId, CancellationToken ct)
    {
        if (!await _items.ExistsAsync(tenant.AccountId, itemId, ct))
        {
            throw new NotFoundException("Item");
        }
    }

    private static void EnsureBranch(TenantContext tenant)
    {
        if (tenant.BranchId <= 0)
        {
            throw new ForbiddenException("Select a branch before setting a price");
        }
    }

    private async Task EnsureReferencesAsync(TenantContext tenant, int categoryId, int brandId, int unitId, CancellationToken ct)
    {
        if (categoryId > 0 && !await _categories.ExistsAsync(tenant.AccountId, categoryId, ct))
        {
            throw new NotFoundException("Category");
        }

        if (brandId > 0 && !await _brands.ExistsAsync(tenant.AccountId, brandId, ct))
        {
            throw new NotFoundException("Brand");
        }

        if (unitId > 0 && !await _units.ExistsAsync(tenant.AccountId, unitId, ct))
        {
            throw new NotFoundException("Unit");
        }
    }

    private async Task EnsureSkuIsFreeAsync(TenantContext tenant, string? sku, int? excludeItemId, CancellationToken ct)
    {
        if (sku is not null && await _items.SkuExistsAsync(tenant.AccountId, sku, excludeItemId, ct))
        {
            throw new ConflictException($"SKU '{sku}' is already used in this account");
        }
    }

    private static PageQuery Normalise(PageQuery query) => new()
    {
        PageNumber = query.SafePageNumber,
        PageSize = query.SafePageSize,
        Search = query.Search?.Trim(),
        SortBy = query.ResolveSort(Sortable, "popular"),
        SortDirection = query.IsDescending ? "desc" : "asc",
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
