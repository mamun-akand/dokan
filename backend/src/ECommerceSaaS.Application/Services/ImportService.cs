using System.Globalization;
using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Application.DTOs.Inventory;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class ImportService : IImportService
{
    private static readonly string[] ItemHeaders =
        ["Code", "Name", "NameBn", "Category", "Brand", "Unit", "Barcode", "PurchasePrice", "SellingPrice", "Mrp", "TaxPercent", "SellableOnline", "ReorderLevel", "ImageUrl", "OpeningQty", "OpeningRate"];

    private static readonly string[] PriceHeaders = ["Code", "Name", "Barcode", "Unit", "SellingPrice", "Mrp", "PurchasePrice", "Branch"];

    private readonly ISpreadsheet _sheets;
    private readonly IItemService _items;
    private readonly IItemRepository _itemRepository;
    private readonly ICategoryService _categories;
    private readonly IBrandService _brands;
    private readonly IUnitService _units;
    private readonly IBranchRepository _branches;
    private readonly ICatalogLookupRepository _catalog;
    private readonly IInventoryService _inventory;
    private readonly ILogger<ImportService> _logger;

    public ImportService(ISpreadsheet sheets, IItemService items, IItemRepository itemRepository, ICategoryService categories, IBrandService brands, IUnitService units,
        IBranchRepository branches, ICatalogLookupRepository catalog, IInventoryService inventory, ILogger<ImportService> logger)
    {
        _sheets = sheets;
        _items = items;
        _itemRepository = itemRepository;
        _categories = categories;
        _brands = brands;
        _units = units;
        _branches = branches;
        _catalog = catalog;
        _inventory = inventory;
        _logger = logger;
    }


    public async Task<byte[]> ItemTemplateAsync(TenantContext tenant, CancellationToken ct)
    {
        var categories = await _categories.ListAsync(tenant, true, ct);
        var brands = await _brands.ListAsync(tenant, true, ct);
        var units = await _units.ListAsync(tenant, true, ct);

        var examples = new List<IReadOnlyList<object?>>
        {
            R("", "Miniket Rice 5kg", "মিনিকেট চাল ৫ কেজি", "Rice & Grains", "Fresh", "pkt", "8941100000015", 380, 415, 460, 0, "yes", 10, "https://…/rice.jpg", 40, 380),
            R("", "Onion (local)", "দেশি পেঁয়াজ", "Vegetables", "", "kg", "", 55, 70, 0, 0, "yes", 20, "", 100, 55),
        };

        var help = new List<IReadOnlyList<object?>>
        {
            R("Code", "Leave blank for a new item - the shop issues one (ITM-000001) when it is saved. A code from the price sheet, or a barcode already on the shelf, updates that item instead of making a second one."),
            R("Name / NameBn", "Name in English (required) and Bangla (optional)."),
            R("Category", "Required. By name. A name the shop does not have yet is created."),
            R("Brand", "Optional. By name; created if new. Leave blank for loose goods."),
            R("Unit", "Required. Short name such as kg, pc, pkt, ltr; created if new (kg, gm, ltr get 3 decimals)."),
            R("Barcode", "Optional. The number under the bars; lets the phone camera find the item."),
            R("PurchasePrice / SellingPrice / Mrp", "SellingPrice is required. Mrp blank = same as selling price. Amounts in taka."),
            R("TaxPercent", "0 unless the item carries VAT."),
            R("SellableOnline", "yes or no. 'no' keeps it in the shop but off the app."),
            R("ReorderLevel", "Stock level that puts the item on the low-stock list."),
            R("ImageUrl", "A picture address, if you have one."),
            R("OpeningQty / OpeningRate", "Fill these once, on opening day: the stock on the shelf and what it cost. Posted to the branch's default warehouse."),
            R("", ""),
            R("Your categories", string.Join(", ", categories.Select(c => c.Name))),
            R("Your brands", string.Join(", ", brands.Select(b => b.Name))),
            R("Your units", string.Join(", ", units.Select(u => u.ShortName))),
        };

        return _sheets.Write([new SheetData("Items", ItemHeaders, examples), new SheetData("Help", ["Column", "Meaning"], help)]);
    }

    public async Task<ImportResult> ImportItemsAsync(TenantContext tenant, Stream file, CancellationToken ct)
    {
        var rows = _sheets.Read(file);
        var errors = new List<ImportError>();
        int created = 0, updated = 0, unchanged = 0;

        var categories = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in (await _categories.ListAsync(tenant, false, ct)).OrderByDescending(c => c.IsShared))
        {
            categories[c.Name.Trim()] = c.CategoryId;
        }

        var brands = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var b in (await _brands.ListAsync(tenant, false, ct)).OrderByDescending(b => b.IsShared))
        {
            brands[b.Name.Trim()] = b.BrandId;
        }

        var units = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var u in (await _units.ListAsync(tenant, false, ct)).OrderByDescending(u => u.IsShared))
        {
            units[u.ShortName.Trim()] = u.UnitId;
            units[u.Name.Trim()] = u.UnitId;
        }

        var opening = new List<InventoryLineRequest>();

        foreach (var row in rows)
        {
            try
            {
                var name = row.Get("Name", "ItemName") ?? throw new ValidationException("Name is required");
                var code = row.Get("Code", "ItemCode");
                var barcode = row.Get("Barcode");
                var categoryName = row.Get("Category") ?? throw new ValidationException("Category is required");
                var unitName = row.Get("Unit") ?? throw new ValidationException("Unit is required");
                var brandName = row.Get("Brand");
                var sellingPrice = Money("SellingPrice", row.Get("SellingPrice", "Price"));

                var categoryId = await EnsureCategoryAsync(tenant, categories, categoryName, ct);
                var unitId = await EnsureUnitAsync(tenant, units, unitName, ct);
                var brandId = brandName is null ? 0 : await EnsureBrandAsync(tenant, brands, brandName, ct);

                var existing = await FindAsync(tenant, code, barcode, ct);

                if (existing is null)
                {
                    if (code is not null)
                    {
                        throw new NotFoundException($"Item {code}");
                    }

                    if (sellingPrice is null)
                    {
                        throw new ValidationException("SellingPrice is required for a new item");
                    }

                    var detail = await _items.CreateAsync(tenant, new CreateItemRequest
                    {
                        Name = name,
                        NameBn = row.Get("NameBn"),
                        CategoryId = categoryId,
                        BrandId = brandId,
                        UnitId = unitId,
                        Barcode = barcode,
                        PurchasePrice = Money("PurchasePrice", row.Get("PurchasePrice", "Cost")) ?? 0m,
                        SellingPrice = sellingPrice.Value,
                        Mrp = Money("Mrp", row.Get("Mrp")) ?? sellingPrice.Value,
                        TaxPercentage = Money("TaxPercent", row.Get("TaxPercent", "Tax", "Vat")) ?? 0m,
                        IsSellableOnline = YesNo(row.Get("SellableOnline", "Online")) ?? true,
                        ReorderLevel = Money("ReorderLevel", row.Get("ReorderLevel")) ?? 0m,
                        PrimaryImageUrl = row.Get("ImageUrl", "Image"),
                    }, ct, PriceChangeSource.Import);
                    created++;
                    AddOpening(opening, detail.Item.ItemId, row, detail.Item.Price);
                }
                else
                {
                    var request = new UpdateItemRequest
                    {
                        Name = name,
                        NameBn = row.Get("NameBn") ?? existing.Item.NameBn,
                        CategoryId = categoryId,
                        BrandId = brandName is null ? existing.BrandId : brandId,
                        UnitId = unitId,
                        Barcode = barcode ?? existing.Barcode,
                        Sku = existing.Item.Sku,
                        ShortDescription = existing.Item.ShortDescription,
                        ShortDescriptionBn = existing.Item.ShortDescriptionBn,
                        Description = existing.Description,
                        DescriptionBn = existing.DescriptionBn,
                        PurchasePrice = Money("PurchasePrice", row.Get("PurchasePrice", "Cost")) ?? existing.PurchasePrice,
                        SellingPrice = sellingPrice ?? existing.CatalogPrice,
                        Mrp = Money("Mrp", row.Get("Mrp")) ?? existing.Item.Mrp,
                        TaxPercentage = Money("TaxPercent", row.Get("TaxPercent", "Tax", "Vat")) ?? existing.TaxPercentage,
                        IsSellableOnline = YesNo(row.Get("SellableOnline", "Online")) ?? existing.Item.IsSellableOnline,
                        ReorderLevel = Money("ReorderLevel", row.Get("ReorderLevel")) ?? existing.ReorderLevel,
                        PrimaryImageUrl = row.Get("ImageUrl", "Image") ?? existing.Item.PrimaryImageUrl,
                        IsActive = true,
                    };

                    await _items.UpdateAsync(tenant, existing.Item.ItemId, request, ct, PriceChangeSource.Import);
                    updated++;
                    AddOpening(opening, existing.Item.ItemId, row, request.SellingPrice);
                }
            }
            catch (AppException error)
            {
                errors.Add(new ImportError(row.Number, error.Message));
            }
        }

        var stockLines = 0;

        if (opening.Count > 0)
        {
            var warehouseId = await _catalog.GetDefaultWarehouseIdAsync(tenant.AccountId, tenant.BranchId, ct);

            if (warehouseId is null)
            {
                errors.Add(new ImportError(0, "Opening quantities were given but this branch has no warehouse yet - add one, then upload the quantities again"));
            }
            else
            {
                await _inventory.OpeningStockAsync(tenant, new OpeningStockRequest { WarehouseId = warehouseId.Value, ReferenceNo = "SHEET", Remarks = "Opening stock from item sheet", Lines = opening }, ct);
                stockLines = opening.Count;
            }
        }

        _logger.LogInformation("Item sheet for account {AccountId}: {Created} created, {Updated} updated, {Failed} failed", tenant.AccountId, created, updated, errors.Count);

        return new ImportResult { Created = created, Updated = updated, Unchanged = unchanged, Failed = errors.Count(e => e.Row > 0), StockLines = stockLines, Errors = errors };
    }


    public async Task<byte[]> PriceTemplateAsync(TenantContext tenant, CancellationToken ct)
    {
        var rows = new List<IReadOnlyList<object?>>();

        await foreach (var item in AllItemsAsync(tenant, ct))
        {
            var detail = await _items.GetAsync(tenant, item.ItemId, ct);
            rows.Add(R(item.Code, item.Name, detail.Barcode ?? string.Empty, item.UnitShortName ?? string.Empty, detail.CatalogPrice, item.Mrp, detail.PurchasePrice, string.Empty));
        }

        var help = new List<IReadOnlyList<object?>>
        {
            R("How to use", "Change SellingPrice (and Mrp or PurchasePrice if they moved) and upload. Rows you do not touch are skipped. Every change is kept in the item's price history."),
            R("Code / Barcode", "Either one finds the item. Do not change them."),
            R("Branch", "Leave blank to set the shop-wide price. Put a branch code or name to give only that branch this price."),
        };

        return _sheets.Write([new SheetData("Prices", PriceHeaders, rows), new SheetData("Help", ["Column", "Meaning"], help)]);
    }

    public async Task<ImportResult> ImportPricesAsync(TenantContext tenant, Stream file, CancellationToken ct)
    {
        var rows = _sheets.Read(file);
        var errors = new List<ImportError>();
        int updated = 0, unchanged = 0;
        var branches = (await _branches.ListForUserAsync(tenant.AccountId, null, null, ct)).ToList();

        foreach (var row in rows)
        {
            try
            {
                var code = row.Get("Code", "ItemCode");
                var barcode = row.Get("Barcode");
                var sellingPrice = Money("SellingPrice", row.Get("SellingPrice", "Price", "NewPrice")) ?? throw new ValidationException("SellingPrice is required");
                var mrp = Money("Mrp", row.Get("Mrp"));
                var purchasePrice = Money("PurchasePrice", row.Get("PurchasePrice", "Cost"));

                var existing = await FindAsync(tenant, code, barcode, ct) ?? throw new NotFoundException($"Item {code ?? barcode ?? "(no code)"}");

                var branchName = row.Get("Branch");

                if (branchName is not null)
                {
                    var branch = branches.FirstOrDefault(b => string.Equals(b.Name, branchName, StringComparison.OrdinalIgnoreCase))
                        ?? throw new NotFoundException($"Branch {branchName}");
                    var branchTenant = tenant with { BranchId = branch.BranchId };
                    await _items.SetBranchPriceAsync(branchTenant, existing.Item.ItemId, new SetBranchPriceRequest { VariantId = 0, SellingPrice = sellingPrice, PurchasePrice = purchasePrice }, ct, PriceChangeSource.Import);
                    updated++;
                    continue;
                }

                if (existing.CatalogPrice == sellingPrice && (mrp is null || mrp == existing.Item.Mrp) && (purchasePrice is null || purchasePrice == existing.PurchasePrice))
                {
                    unchanged++;
                    continue;
                }

                await _items.UpdateAsync(tenant, existing.Item.ItemId, new UpdateItemRequest
                {
                    Name = existing.Item.Name,
                    NameBn = existing.Item.NameBn,
                    Sku = existing.Item.Sku,
                    Barcode = existing.Barcode,
                    CategoryId = existing.Item.CategoryId,
                    BrandId = existing.BrandId,
                    UnitId = existing.UnitId,
                    ShortDescription = existing.Item.ShortDescription,
                    ShortDescriptionBn = existing.Item.ShortDescriptionBn,
                    Description = existing.Description,
                    DescriptionBn = existing.DescriptionBn,
                    PurchasePrice = purchasePrice ?? existing.PurchasePrice,
                    SellingPrice = sellingPrice,
                    Mrp = mrp ?? Math.Max(existing.Item.Mrp, sellingPrice),
                    TaxPercentage = existing.TaxPercentage,
                    IsSellableOnline = existing.Item.IsSellableOnline,
                    ReorderLevel = existing.ReorderLevel,
                    PrimaryImageUrl = existing.Item.PrimaryImageUrl,
                    IsActive = existing.Item.IsActive,
                }, ct, PriceChangeSource.Import);
                updated++;
            }
            catch (AppException error)
            {
                errors.Add(new ImportError(row.Number, error.Message));
            }
        }

        _logger.LogInformation("Price sheet for account {AccountId}: {Updated} changed, {Unchanged} unchanged, {Failed} failed", tenant.AccountId, updated, unchanged, errors.Count);

        return new ImportResult { Updated = updated, Unchanged = unchanged, Failed = errors.Count, Errors = errors };
    }


    private static IReadOnlyList<object?> R(params object?[] cells) => cells;

    private async IAsyncEnumerable<ItemListResponse> AllItemsAsync(TenantContext tenant, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        for (var page = 1; ; page++)
        {
            var result = await _items.SearchAsync(tenant, new ItemFilter(), new PageQuery { PageNumber = page, PageSize = 100, SortBy = "code" }, ct);

            foreach (var item in result.Items.Where(i => i.IsActive))
            {
                yield return item;
            }

            if (page >= result.TotalPages)
            {
                yield break;
            }
        }
    }

    private async Task<ItemDetailResponse?> FindAsync(TenantContext tenant, string? code, string? barcode, CancellationToken ct)
    {
        ItemListResponse? hit = null;

        if (code is not null)
        {
            var page = await _items.SearchAsync(tenant, new ItemFilter(), new PageQuery { PageNumber = 1, PageSize = 20, Search = code }, ct);
            hit = page.Items.FirstOrDefault(i => string.Equals(i.Code, code, StringComparison.OrdinalIgnoreCase));
        }

        if (hit is null && barcode is not null)
        {
            hit = await _itemRepository.GetByBarcodeAsync(tenant.AccountId, barcode, ct);
        }

        return hit is null ? null : await _items.GetAsync(tenant, hit.ItemId, ct);
    }

    private async Task<int> EnsureCategoryAsync(TenantContext tenant, Dictionary<string, int> known, string name, CancellationToken ct)
    {
        if (known.TryGetValue(name, out var id))
        {
            return id;
        }

        var created = await _categories.CreateAsync(tenant, new CreateCategoryRequest { ParentCategoryId = 0, Name = name }, ct);
        known[name] = created.CategoryId;

        return created.CategoryId;
    }

    private async Task<int> EnsureBrandAsync(TenantContext tenant, Dictionary<string, int> known, string name, CancellationToken ct)
    {
        if (known.TryGetValue(name, out var id))
        {
            return id;
        }

        var created = await _brands.CreateAsync(tenant, new CreateBrandRequest { Name = name }, ct);
        known[name] = created.BrandId;

        return created.BrandId;
    }

    private async Task<int> EnsureUnitAsync(TenantContext tenant, Dictionary<string, int> known, string shortName, CancellationToken ct)
    {
        if (known.TryGetValue(shortName, out var id))
        {
            return id;
        }

        var byWeight = shortName.ToLowerInvariant() is "kg" or "gm" or "g" or "ltr" or "l" or "ml";
        var created = await _units.CreateAsync(tenant, new CreateUnitRequest { Name = shortName, ShortName = shortName, DecimalPlaces = (byte)(byWeight ? 3 : 0) }, ct);
        known[shortName] = created.UnitId;

        return created.UnitId;
    }

    private static void AddOpening(List<InventoryLineRequest> opening, int itemId, SheetRow row, decimal fallbackRate)
    {
        var qty = Money("OpeningQty", row.Get("OpeningQty", "Opening", "Stock", "Qty"));

        if (qty is > 0)
        {
            opening.Add(new InventoryLineRequest { ItemId = itemId, VariantId = 0, Quantity = qty.Value, Rate = Money("OpeningRate", row.Get("OpeningRate", "PurchasePrice", "Cost")) ?? fallbackRate });
        }
    }

    private static decimal? Money(string column, string? text)
    {
        if (text is null)
        {
            return null;
        }

        var cleaned = text.Replace("৳", string.Empty).Replace(",", string.Empty).Trim();

        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new ValidationException($"{column}: '{text}' is not a number");
    }

    private static bool? YesNo(string? text) => text?.Trim().ToLowerInvariant() switch
    {
        null or "" => null,
        "yes" or "y" or "true" or "1" or "হ্যাঁ" => true,
        "no" or "n" or "false" or "0" or "না" => false,
        _ => throw new ValidationException($"SellableOnline: '{text}' should be yes or no"),
    };
}
