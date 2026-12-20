using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Application.Interfaces.Repositories;


public interface ICategoryRepository
{
    Task<IReadOnlyList<CategoryResponse>> ListAsync(int accountId, bool activeOnly, CancellationToken ct);

    Task<CategoryResponse?> GetAsync(int accountId, int categoryId, CancellationToken ct);

    Task<bool> SlugExistsAsync(int accountId, string slug, int? excludeCategoryId, CancellationToken ct);

    Task<bool> ExistsAsync(int accountId, int categoryId, CancellationToken ct);

    Task<int> CountChildrenAsync(int accountId, int categoryId, CancellationToken ct);

    Task<int> CountItemsAsync(int accountId, int categoryId, CancellationToken ct);

    Task<int> CountItemsInAsync(int accountId, IReadOnlyCollection<int> categoryIds, CancellationToken ct);

    Task<int> CreateAsync(int accountId, CategoryWrite write, int actingUserId, CancellationToken ct);

    Task<bool> UpdateAsync(int accountId, int categoryId, CategoryWrite write, int actingUserId, CancellationToken ct);

    Task SetActiveAsync(int accountId, int categoryId, bool isShared, bool isActive, int actingUserId, CancellationToken ct);

    Task<bool> SoftDeleteAsync(int accountId, int categoryId, int actingUserId, CancellationToken ct);
}

public interface IBrandRepository
{
    Task<IReadOnlyList<BrandResponse>> ListAsync(int accountId, bool activeOnly, CancellationToken ct);

    Task<BrandResponse?> GetAsync(int accountId, int brandId, CancellationToken ct);

    Task<bool> SlugExistsAsync(int accountId, string slug, int? excludeBrandId, CancellationToken ct);

    Task<bool> ExistsAsync(int accountId, int brandId, CancellationToken ct);

    Task<int> CountItemsAsync(int accountId, int brandId, CancellationToken ct);

    Task<int> CreateAsync(int accountId, BrandWrite write, int actingUserId, CancellationToken ct);

    Task<bool> UpdateAsync(int accountId, int brandId, BrandWrite write, int actingUserId, CancellationToken ct);

    Task<bool> SoftDeleteAsync(int accountId, int brandId, int actingUserId, CancellationToken ct);
}

public interface IUnitRepository
{
    Task<IReadOnlyList<UnitResponse>> ListAsync(int accountId, bool activeOnly, CancellationToken ct);

    Task<UnitResponse?> GetAsync(int accountId, int unitId, CancellationToken ct);

    Task<bool> ShortNameExistsAsync(int accountId, string shortName, int? excludeUnitId, CancellationToken ct);

    Task<bool> ExistsAsync(int accountId, int unitId, CancellationToken ct);

    Task<int> CountItemsAsync(int accountId, int unitId, CancellationToken ct);

    Task<int> CreateAsync(int accountId, UnitWrite write, int actingUserId, CancellationToken ct);

    Task<bool> UpdateAsync(int accountId, int unitId, UnitWrite write, int actingUserId, CancellationToken ct);

    Task<bool> SoftDeleteAsync(int accountId, int unitId, int actingUserId, CancellationToken ct);
}

public interface IItemRepository
{
    Task<PagedResult<ItemListResponse>> SearchAsync(int accountId, ItemFilter filter, PageQuery query, CancellationToken ct);

    Task<ItemDetailResponse?> GetAsync(int accountId, int itemId, CancellationToken ct);

    Task<ItemListResponse?> GetByBarcodeAsync(int accountId, string barcode, CancellationToken ct);

    Task<bool> SkuExistsAsync(int accountId, string sku, int? excludeItemId, CancellationToken ct);

    Task<bool> ExistsAsync(int accountId, int itemId, CancellationToken ct);

    Task<int> CreateAsync(int accountId, ItemWrite write, int actingUserId, CancellationToken ct);

    Task<bool> UpdateAsync(int accountId, int itemId, ItemWrite write, int actingUserId, CancellationToken ct);

    Task<bool> SoftDeleteAsync(int accountId, int itemId, int actingUserId, CancellationToken ct);

    Task<bool> SetActiveAsync(int accountId, int itemId, bool isActive, int actingUserId, CancellationToken ct);

    Task<bool> SetBarcodeAsync(int accountId, int itemId, string? barcode, int actingUserId, CancellationToken ct);


    Task<IReadOnlyList<ItemVariantResponse>> ListVariantsAsync(int accountId, int itemId, CancellationToken ct);

    Task<bool> VariantSkuExistsAsync(int accountId, string sku, int? excludeVariantId, CancellationToken ct);

    Task<bool> VariantBelongsToItemAsync(int accountId, int itemId, int variantId, CancellationToken ct);

    Task<int> CreateVariantAsync(int accountId, VariantWrite write, int actingUserId, CancellationToken ct);

    Task<bool> DeleteVariantAsync(int accountId, int itemId, int variantId, int actingUserId, CancellationToken ct);

    Task SetHasVariantAsync(int accountId, int itemId, bool hasVariant, int actingUserId, CancellationToken ct);

    Task<IReadOnlyList<ItemImageResponse>> ListImagesAsync(int accountId, int itemId, CancellationToken ct);

    Task<int> AddImageAsync(int accountId, ItemImageWrite write, int actingUserId, CancellationToken ct);

    Task<bool> DeleteImageAsync(int accountId, int itemId, int itemImageId, int actingUserId, CancellationToken ct);
}

public interface IPriceHistoryRepository
{
    Task AddAsync(int accountId, PriceHistoryWrite write, int actingUserId, CancellationToken ct);

    Task<IReadOnlyList<PriceHistoryResponse>> ListAsync(int accountId, int itemId, int take, CancellationToken ct);
}

public interface IPricingRepository
{
    Task<IReadOnlyList<ItemPriceRow>> GetItemPricesAsync(int accountId, IReadOnlyList<int> itemIds, CancellationToken ct);

    Task<IReadOnlyList<VariantPriceRow>> GetVariantPricesAsync(int accountId, IReadOnlyList<int> variantIds, CancellationToken ct);

    Task<IReadOnlyList<BranchPriceRow>> GetActiveOverridesAsync(
        int accountId,
        int branchId,
        IReadOnlyList<int> itemIds,
        DateTime nowUtc,
        CancellationToken ct);

    Task<IReadOnlyList<BranchPriceResponse>> ListOverridesAsync(int accountId, int branchId, int itemId, CancellationToken ct);

    Task<int> UpsertOverrideAsync(int accountId, BranchPriceWrite write, int actingUserId, CancellationToken ct);

    Task<bool> DeleteOverrideAsync(int accountId, int branchId, int itemBranchPriceId, int actingUserId, CancellationToken ct);
}
