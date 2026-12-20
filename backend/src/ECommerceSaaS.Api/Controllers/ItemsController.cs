using ECommerceSaaS.Api.Caching;
using ECommerceSaaS.Api.Middleware;
using ECommerceSaaS.Api.Authorization;
using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerceSaaS.Api.Controllers;

[Route("api/items")]
public sealed class ItemsController : ApiControllerBase
{
    private readonly IItemService _items;

    public ItemsController(IItemService items) => _items = items;

    [AllowGuest]
    [EnableRateLimiting("guest")]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ItemListResponse>>>> Search(
        [FromQuery] int? categoryId,
        [FromQuery] int? brandId,
        [FromQuery] int[]? categoryIds,
        [FromQuery] int[]? brandIds,
        [FromQuery] bool? isActive,
        [FromQuery] bool? sellableOnlineOnly,
        [FromQuery] bool? hasBarcode,
        [FromQuery] bool? onSale,
        [FromQuery] PageQuery query,
        CancellationToken ct)
    {
        var filter = new ItemFilter
        {
            CategoryId = categoryId,
            BrandId = brandId,
            CategoryIds = categoryIds is { Length: > 0 } ? categoryIds : null,
            BrandIds = brandIds is { Length: > 0 } ? brandIds : null,
            SellableOnlineOnly = sellableOnlineOnly,
            IsActive = isActive,
            HasBarcode = hasBarcode,
            OnSale = onSale,
        };

        var tenant = Tenant;
        return Ok(Success(await Cache.GetAsync(StaleKeys.For(tenant, "items", Request.QueryString.Value), StaleKeys.Listing, (sp, c) => sp.GetRequiredService<IItemService>().SearchAsync(tenant, filter, query, c), ct)));
    }

    [AllowGuest]
    [EnableRateLimiting("guest")]
    [HttpGet("{itemId:int}")]
    public async Task<ActionResult<ApiResponse<ItemDetailResponse>>> Get(int itemId, CancellationToken ct)
    {
        var tenant = Tenant;
        return Ok(Success(await Cache.GetAsync(StaleKeys.For(tenant, "item", itemId.ToString()), StaleKeys.Listing, (sp, c) => sp.GetRequiredService<IItemService>().GetAsync(tenant, itemId, c), ct)));
    }

    [HttpGet("barcode/{barcode}")]
    [RequirePermission(PermissionCodes.ItemRead)]
    public async Task<ActionResult<ApiResponse<ItemListResponse>>> GetByBarcode(string barcode, CancellationToken ct)
    {
        return Ok(Success(await _items.GetByBarcodeAsync(Tenant, barcode, ct)));
    }

    [HttpPost]
    [RequirePermission(PermissionCodes.ItemCreate)]
    public async Task<ActionResult<ApiResponse<ItemDetailResponse>>> Create(CreateItemRequest request, CancellationToken ct)
    {
        var item = await _items.CreateAsync(Tenant, request, ct);

        return CreatedAtAction(nameof(Get), new { itemId = item.Item.ItemId }, Success(item, "Item created"));
    }

    [HttpPut("{itemId:int}")]
    [RequirePermission(PermissionCodes.ItemUpdate)]
    public async Task<ActionResult<ApiResponse<ItemDetailResponse>>> Update(int itemId, UpdateItemRequest request, CancellationToken ct)
    {
        return Ok(Success(await _items.UpdateAsync(Tenant, itemId, request, ct), "Item updated"));
    }

    [HttpDelete("{itemId:int}")]
    [RequirePermission(PermissionCodes.ItemDelete)]
    public async Task<ActionResult<ApiResponse<string>>> Delete(int itemId, CancellationToken ct)
    {
        await _items.DeleteAsync(Tenant, itemId, ct);

        return Ok(Success("Item deleted"));
    }

    [HttpPut("{itemId:int}/active")]
    [RequirePermission(PermissionCodes.ItemUpdate)]
    public async Task<ActionResult<ApiResponse<string>>> SetActive(int itemId, SetItemActiveRequest request, CancellationToken ct)
    {
        await _items.SetActiveAsync(Tenant, itemId, request.IsActive, ct);

        return Ok(Success(request.IsActive ? "Item shown" : "Item hidden"));
    }

    [HttpPut("{itemId:int}/barcode")]
    [RequirePermission(PermissionCodes.ItemUpdate)]
    public async Task<ActionResult<ApiResponse<string>>> SetBarcode(int itemId, SetItemBarcodeRequest request, CancellationToken ct)
    {
        await _items.SetBarcodeAsync(Tenant, itemId, request.Barcode, ct);

        return Ok(Success(string.IsNullOrWhiteSpace(request.Barcode) ? "Barcode cleared" : "Barcode saved"));
    }

    [HttpPost("{itemId:int}/variants")]
    [RequirePermission(PermissionCodes.ItemUpdate)]
    public async Task<ActionResult<ApiResponse<ItemDetailResponse>>> AddVariant(int itemId, CreateVariantRequest request, CancellationToken ct)
    {
        return Ok(Success(await _items.AddVariantAsync(Tenant, itemId, request, ct), "Variant added"));
    }

    [HttpDelete("{itemId:int}/variants/{variantId:int}")]
    [RequirePermission(PermissionCodes.ItemUpdate)]
    public async Task<ActionResult<ApiResponse<string>>> DeleteVariant(int itemId, int variantId, CancellationToken ct)
    {
        await _items.DeleteVariantAsync(Tenant, itemId, variantId, ct);

        return Ok(Success("Variant deleted"));
    }

    [HttpPost("{itemId:int}/images")]
    [RequirePermission(PermissionCodes.ItemUpdate)]
    public async Task<ActionResult<ApiResponse<ItemDetailResponse>>> AddImage(int itemId, AddItemImageRequest request, CancellationToken ct)
    {
        return Ok(Success(await _items.AddImageAsync(Tenant, itemId, request, ct), "Image added"));
    }

    [HttpDelete("{itemId:int}/images/{itemImageId:int}")]
    [RequirePermission(PermissionCodes.ItemUpdate)]
    public async Task<ActionResult<ApiResponse<string>>> DeleteImage(int itemId, int itemImageId, CancellationToken ct)
    {
        await _items.DeleteImageAsync(Tenant, itemId, itemImageId, ct);

        return Ok(Success("Image deleted"));
    }


    [HttpGet("{itemId:int}/price-history")]
    [RequirePermission(PermissionCodes.ItemRead)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PriceHistoryResponse>>>> PriceHistory(int itemId, CancellationToken ct) =>
        Ok(Success(await _items.PriceHistoryAsync(Tenant, itemId, ct)));

    [HttpGet("{itemId:int}/branch-prices")]
    [RequirePermission(PermissionCodes.ItemRead)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BranchPriceResponse>>>> ListBranchPrices(int itemId, CancellationToken ct)
    {
        return Ok(Success(await _items.ListBranchPricesAsync(Tenant, itemId, ct)));
    }

    [HttpPut("{itemId:int}/branch-prices")]
    [RequirePermission(PermissionCodes.ItemPrice)]
    public async Task<ActionResult<ApiResponse<BranchPriceResponse>>> SetBranchPrice(int itemId, SetBranchPriceRequest request, CancellationToken ct)
    {
        return Ok(Success(await _items.SetBranchPriceAsync(Tenant, itemId, request, ct), "Branch price saved"));
    }

    [HttpDelete("{itemId:int}/branch-prices/{itemBranchPriceId:int}")]
    [RequirePermission(PermissionCodes.ItemPrice)]
    public async Task<ActionResult<ApiResponse<string>>> DeleteBranchPrice(int itemId, int itemBranchPriceId, CancellationToken ct)
    {
        await _items.DeleteBranchPriceAsync(Tenant, itemId, itemBranchPriceId, ct);

        return Ok(Success("Branch price removed"));
    }
}
