using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Interfaces.Services;

public interface IPricingService
{
    Task<IReadOnlyDictionary<PriceKey, ResolvedPrice>> ResolveManyAsync(
        TenantContext tenant,
        IReadOnlyList<PriceKey> keys,
        CancellationToken ct);

    Task<ResolvedPrice?> ResolveAsync(TenantContext tenant, int itemId, int variantId, CancellationToken ct);
}

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponse>> ListAsync(TenantContext tenant, bool activeOnly, CancellationToken ct);

    Task<IReadOnlyList<CategoryTreeResponse>> TreeAsync(TenantContext tenant, CancellationToken ct);

    Task<CategoryResponse> GetAsync(TenantContext tenant, int categoryId, CancellationToken ct);

    Task<CategoryResponse> CreateAsync(TenantContext tenant, CreateCategoryRequest request, CancellationToken ct);

    Task<CategoryResponse> UpdateAsync(TenantContext tenant, int categoryId, UpdateCategoryRequest request, CancellationToken ct);

    Task<CategoryResponse> SetActiveAsync(TenantContext tenant, int categoryId, bool isActive, CancellationToken ct);

    Task DeleteAsync(TenantContext tenant, int categoryId, CancellationToken ct);
}

public interface IBrandService
{
    Task<IReadOnlyList<BrandResponse>> ListAsync(TenantContext tenant, bool activeOnly, CancellationToken ct);

    Task<BrandResponse> GetAsync(TenantContext tenant, int brandId, CancellationToken ct);

    Task<BrandResponse> CreateAsync(TenantContext tenant, CreateBrandRequest request, CancellationToken ct);

    Task<BrandResponse> UpdateAsync(TenantContext tenant, int brandId, UpdateBrandRequest request, CancellationToken ct);

    Task DeleteAsync(TenantContext tenant, int brandId, CancellationToken ct);
}

public interface IUnitService
{
    Task<IReadOnlyList<UnitResponse>> ListAsync(TenantContext tenant, bool activeOnly, CancellationToken ct);

    Task<UnitResponse> GetAsync(TenantContext tenant, int unitId, CancellationToken ct);

    Task<UnitResponse> CreateAsync(TenantContext tenant, CreateUnitRequest request, CancellationToken ct);

    Task<UnitResponse> UpdateAsync(TenantContext tenant, int unitId, UpdateUnitRequest request, CancellationToken ct);

    Task DeleteAsync(TenantContext tenant, int unitId, CancellationToken ct);
}

public interface IItemService
{
    Task<PagedResult<ItemListResponse>> SearchAsync(TenantContext tenant, ItemFilter filter, PageQuery query, CancellationToken ct);

    Task<ItemDetailResponse> GetAsync(TenantContext tenant, int itemId, CancellationToken ct);

    Task<ItemListResponse> GetByBarcodeAsync(TenantContext tenant, string barcode, CancellationToken ct);

    Task<ItemDetailResponse> CreateAsync(TenantContext tenant, CreateItemRequest request, CancellationToken ct, string source = PriceChangeSource.Manual);

    Task<ItemDetailResponse> UpdateAsync(TenantContext tenant, int itemId, UpdateItemRequest request, CancellationToken ct, string source = PriceChangeSource.Manual);

    Task<IReadOnlyList<PriceHistoryResponse>> PriceHistoryAsync(TenantContext tenant, int itemId, CancellationToken ct);

    Task DeleteAsync(TenantContext tenant, int itemId, CancellationToken ct);

    Task SetActiveAsync(TenantContext tenant, int itemId, bool isActive, CancellationToken ct);

    Task SetBarcodeAsync(TenantContext tenant, int itemId, string? barcode, CancellationToken ct);

    Task<ItemDetailResponse> AddVariantAsync(TenantContext tenant, int itemId, CreateVariantRequest request, CancellationToken ct);

    Task DeleteVariantAsync(TenantContext tenant, int itemId, int variantId, CancellationToken ct);

    Task<ItemDetailResponse> AddImageAsync(TenantContext tenant, int itemId, AddItemImageRequest request, CancellationToken ct);

    Task DeleteImageAsync(TenantContext tenant, int itemId, int itemImageId, CancellationToken ct);


    Task<IReadOnlyList<BranchPriceResponse>> ListBranchPricesAsync(TenantContext tenant, int itemId, CancellationToken ct);

    Task<BranchPriceResponse> SetBranchPriceAsync(TenantContext tenant, int itemId, SetBranchPriceRequest request, CancellationToken ct, string source = PriceChangeSource.Manual);

    Task DeleteBranchPriceAsync(TenantContext tenant, int itemId, int itemBranchPriceId, CancellationToken ct);
}
