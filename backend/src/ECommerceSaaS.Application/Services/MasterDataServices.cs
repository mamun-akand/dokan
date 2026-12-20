using ECommerceSaaS.Application.DTOs.Catalog;
using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Shared.Exceptions;
using ECommerceSaaS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

internal static class Slug
{
    public static string From(string? preferred, string name)
    {
        var source = string.IsNullOrWhiteSpace(preferred) ? name : preferred;
        var slug = new string(source.Trim().ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray());

        while (slug.Contains("--"))
        {
            slug = slug.Replace("--", "-");
        }

        slug = slug.Trim('-');

        return slug.Length == 0 ? "item" : (slug.Length > 190 ? slug[..190] : slug);
    }
}

internal static class CommonRows
{
    public static void RefuseChange(bool isShared, string kind)
    {
        if (isShared)
        {
            throw new ForbiddenException($"This {kind} is common to every shop and cannot be changed");
        }
    }
}

public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categories;
    private readonly ILogger<CategoryService> _logger;

    public CategoryService(ICategoryRepository categories, ILogger<CategoryService> logger)
    {
        _categories = categories;
        _logger = logger;
    }

    public Task<IReadOnlyList<CategoryResponse>> ListAsync(TenantContext tenant, bool activeOnly, CancellationToken ct)
    {
        return _categories.ListAsync(tenant.AccountId, activeOnly, ct);
    }

    public async Task<IReadOnlyList<CategoryTreeResponse>> TreeAsync(TenantContext tenant, CancellationToken ct)
    {
        var all = await _categories.ListAsync(tenant.AccountId, activeOnly: true, ct);
        var byParent = all.Where(c => c.ParentCategoryId > 0).ToLookup(c => c.ParentCategoryId);

        return all
            .Where(c => c.ParentCategoryId == 0)
            .Select(root => new CategoryTreeResponse { Category = root, Children = byParent[root.CategoryId].ToList() })
            .ToList();
    }

    public async Task<CategoryResponse> GetAsync(TenantContext tenant, int categoryId, CancellationToken ct)
    {
        return await _categories.GetAsync(tenant.AccountId, categoryId, ct) ?? throw new NotFoundException("Category");
    }

    public async Task<CategoryResponse> CreateAsync(TenantContext tenant, CreateCategoryRequest request, CancellationToken ct)
    {
        var slug = Slug.From(request.Slug, request.Name);

        await EnsureParentUsableAsync(tenant, request.ParentCategoryId, movingCategoryId: null, ct);

        if (await _categories.SlugExistsAsync(tenant.AccountId, slug, null, ct))
        {
            throw new ConflictException($"Category '{slug}' already exists");
        }

        var write = new CategoryWrite
        {
            ParentCategoryId = request.ParentCategoryId,
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            Slug = slug,
            Description = Clean(request.Description),
            DescriptionBn = Clean(request.DescriptionBn),
            ImageUrl = Clean(request.ImageUrl),
            SortOrder = request.SortOrder,
        };

        var categoryId = await _categories.CreateAsync(tenant.AccountId, write, tenant.UserId, ct);
        _logger.LogInformation("Category {CategoryId} created in account {AccountId}", categoryId, tenant.AccountId);

        return await GetAsync(tenant, categoryId, ct);
    }

    public async Task<CategoryResponse> UpdateAsync(TenantContext tenant, int categoryId, UpdateCategoryRequest request, CancellationToken ct)
    {
        EnsureOwn(await GetAsync(tenant, categoryId, ct));

        var slug = Slug.From(request.Slug, request.Name);

        await EnsureParentUsableAsync(tenant, request.ParentCategoryId, categoryId, ct);

        if (await _categories.SlugExistsAsync(tenant.AccountId, slug, categoryId, ct))
        {
            throw new ConflictException($"Category '{slug}' already exists");
        }

        var write = new CategoryWrite
        {
            ParentCategoryId = request.ParentCategoryId,
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            Slug = slug,
            Description = Clean(request.Description),
            DescriptionBn = Clean(request.DescriptionBn),
            ImageUrl = Clean(request.ImageUrl),
            SortOrder = request.SortOrder,
            IsActive = request.IsActive,
        };

        if (!await _categories.UpdateAsync(tenant.AccountId, categoryId, write, tenant.UserId, ct))
        {
            throw new NotFoundException("Category");
        }

        return await GetAsync(tenant, categoryId, ct);
    }

    public async Task<CategoryResponse> SetActiveAsync(TenantContext tenant, int categoryId, bool isActive, CancellationToken ct)
    {
        var category = await GetAsync(tenant, categoryId, ct);

        if (!isActive)
        {
            var all = await _categories.ListAsync(tenant.AccountId, activeOnly: false, ct);
            var branch = Descendants(all, categoryId);

            var items = await _categories.CountItemsInAsync(tenant.AccountId, branch, ct);

            if (items > 0)
            {
                throw new ConflictException($"This category still has {items} item(s). Move them first.");
            }
        }

        await _categories.SetActiveAsync(tenant.AccountId, categoryId, category.IsShared, isActive, tenant.UserId, ct);
        _logger.LogInformation("Category {CategoryId} switched {State} in account {AccountId}", categoryId, isActive ? "on" : "off", tenant.AccountId);

        return await GetAsync(tenant, categoryId, ct);
    }

    private static IReadOnlyCollection<int> Descendants(IReadOnlyList<CategoryResponse> all, int categoryId)
    {
        var byParent = all.ToLookup(c => c.ParentCategoryId, c => c.CategoryId);
        var result = new HashSet<int> { categoryId };
        var pending = new Queue<int>();
        pending.Enqueue(categoryId);

        while (pending.Count > 0)
        {
            foreach (var child in byParent[pending.Dequeue()])
            {
                if (result.Add(child))
                {
                    pending.Enqueue(child);
                }
            }
        }

        return result;
    }

    public async Task DeleteAsync(TenantContext tenant, int categoryId, CancellationToken ct)
    {
        EnsureOwn(await GetAsync(tenant, categoryId, ct));

        var children = await _categories.CountChildrenAsync(tenant.AccountId, categoryId, ct);

        if (children > 0)
        {
            throw new ConflictException($"This category still has {children} sub-categor{(children == 1 ? "y" : "ies")}");
        }

        var items = await _categories.CountItemsAsync(tenant.AccountId, categoryId, ct);

        if (items > 0)
        {
            throw new ConflictException($"This category still has {items} item(s). Move them first.");
        }

        if (!await _categories.SoftDeleteAsync(tenant.AccountId, categoryId, tenant.UserId, ct))
        {
            throw new NotFoundException("Category");
        }

        _logger.LogInformation("Category {CategoryId} deleted from account {AccountId}", categoryId, tenant.AccountId);
    }

    private async Task EnsureParentUsableAsync(TenantContext tenant, int parentCategoryId, int? movingCategoryId, CancellationToken ct)
    {
        if (parentCategoryId == 0)
        {
            return;
        }

        if (movingCategoryId is { } id && parentCategoryId == id)
        {
            throw new ValidationException("parentCategoryId", "A category cannot be inside itself");
        }

        if (!await _categories.ExistsAsync(tenant.AccountId, parentCategoryId, ct))
        {
            throw new NotFoundException("Parent category");
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void EnsureOwn(CategoryResponse row) => CommonRows.RefuseChange(row.IsShared, "category");
}

public sealed class BrandService : IBrandService
{
    private readonly IBrandRepository _brands;
    private readonly ILogger<BrandService> _logger;

    public BrandService(IBrandRepository brands, ILogger<BrandService> logger)
    {
        _brands = brands;
        _logger = logger;
    }

    public Task<IReadOnlyList<BrandResponse>> ListAsync(TenantContext tenant, bool activeOnly, CancellationToken ct)
    {
        return _brands.ListAsync(tenant.AccountId, activeOnly, ct);
    }

    public async Task<BrandResponse> GetAsync(TenantContext tenant, int brandId, CancellationToken ct)
    {
        return await _brands.GetAsync(tenant.AccountId, brandId, ct) ?? throw new NotFoundException("Brand");
    }

    public async Task<BrandResponse> CreateAsync(TenantContext tenant, CreateBrandRequest request, CancellationToken ct)
    {
        var slug = Slug.From(request.Slug, request.Name);

        if (await _brands.SlugExistsAsync(tenant.AccountId, slug, null, ct))
        {
            throw new ConflictException($"Brand '{slug}' already exists");
        }

        var write = new BrandWrite
        {
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            Slug = slug,
            Description = Clean(request.Description),
            LogoUrl = Clean(request.LogoUrl),
        };

        var brandId = await _brands.CreateAsync(tenant.AccountId, write, tenant.UserId, ct);
        _logger.LogInformation("Brand {BrandId} created in account {AccountId}", brandId, tenant.AccountId);

        return await GetAsync(tenant, brandId, ct);
    }

    public async Task<BrandResponse> UpdateAsync(TenantContext tenant, int brandId, UpdateBrandRequest request, CancellationToken ct)
    {
        EnsureOwn(await GetAsync(tenant, brandId, ct));

        var slug = Slug.From(request.Slug, request.Name);

        if (await _brands.SlugExistsAsync(tenant.AccountId, slug, brandId, ct))
        {
            throw new ConflictException($"Brand '{slug}' already exists");
        }

        var write = new BrandWrite
        {
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            Slug = slug,
            Description = Clean(request.Description),
            LogoUrl = Clean(request.LogoUrl),
            IsActive = request.IsActive,
        };

        if (!await _brands.UpdateAsync(tenant.AccountId, brandId, write, tenant.UserId, ct))
        {
            throw new NotFoundException("Brand");
        }

        return await GetAsync(tenant, brandId, ct);
    }

    public async Task DeleteAsync(TenantContext tenant, int brandId, CancellationToken ct)
    {
        EnsureOwn(await GetAsync(tenant, brandId, ct));

        var items = await _brands.CountItemsAsync(tenant.AccountId, brandId, ct);

        if (items > 0)
        {
            throw new ConflictException($"This brand is still used by {items} item(s)");
        }

        if (!await _brands.SoftDeleteAsync(tenant.AccountId, brandId, tenant.UserId, ct))
        {
            throw new NotFoundException("Brand");
        }

        _logger.LogInformation("Brand {BrandId} deleted from account {AccountId}", brandId, tenant.AccountId);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void EnsureOwn(BrandResponse row) => CommonRows.RefuseChange(row.IsShared, "brand");
}

public sealed class UnitService : IUnitService
{
    private readonly IUnitRepository _units;
    private readonly ILogger<UnitService> _logger;

    public UnitService(IUnitRepository units, ILogger<UnitService> logger)
    {
        _units = units;
        _logger = logger;
    }

    public Task<IReadOnlyList<UnitResponse>> ListAsync(TenantContext tenant, bool activeOnly, CancellationToken ct)
    {
        return _units.ListAsync(tenant.AccountId, activeOnly, ct);
    }

    public async Task<UnitResponse> GetAsync(TenantContext tenant, int unitId, CancellationToken ct)
    {
        return await _units.GetAsync(tenant.AccountId, unitId, ct) ?? throw new NotFoundException("Unit");
    }

    public async Task<UnitResponse> CreateAsync(TenantContext tenant, CreateUnitRequest request, CancellationToken ct)
    {
        var shortName = request.ShortName.Trim();

        if (await _units.ShortNameExistsAsync(tenant.AccountId, shortName, null, ct))
        {
            throw new ConflictException($"Unit '{shortName}' already exists");
        }

        var write = new UnitWrite
        {
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            ShortName = shortName,
            ShortNameBn = Clean(request.ShortNameBn),
            DecimalPlaces = request.DecimalPlaces,
        };

        var unitId = await _units.CreateAsync(tenant.AccountId, write, tenant.UserId, ct);
        _logger.LogInformation("Unit {UnitId} created in account {AccountId}", unitId, tenant.AccountId);

        return await GetAsync(tenant, unitId, ct);
    }

    public async Task<UnitResponse> UpdateAsync(TenantContext tenant, int unitId, UpdateUnitRequest request, CancellationToken ct)
    {
        EnsureOwn(await GetAsync(tenant, unitId, ct));

        var shortName = request.ShortName.Trim();

        if (await _units.ShortNameExistsAsync(tenant.AccountId, shortName, unitId, ct))
        {
            throw new ConflictException($"Unit '{shortName}' already exists");
        }

        var write = new UnitWrite
        {
            Name = request.Name.Trim(),
            NameBn = Clean(request.NameBn),
            ShortName = shortName,
            ShortNameBn = Clean(request.ShortNameBn),
            DecimalPlaces = request.DecimalPlaces,
            IsActive = request.IsActive,
        };

        if (!await _units.UpdateAsync(tenant.AccountId, unitId, write, tenant.UserId, ct))
        {
            throw new NotFoundException("Unit");
        }

        return await GetAsync(tenant, unitId, ct);
    }

    public async Task DeleteAsync(TenantContext tenant, int unitId, CancellationToken ct)
    {
        EnsureOwn(await GetAsync(tenant, unitId, ct));

        var items = await _units.CountItemsAsync(tenant.AccountId, unitId, ct);

        if (items > 0)
        {
            throw new ConflictException($"This unit is still used by {items} item(s)");
        }

        if (!await _units.SoftDeleteAsync(tenant.AccountId, unitId, tenant.UserId, ct))
        {
            throw new NotFoundException("Unit");
        }

        _logger.LogInformation("Unit {UnitId} deleted from account {AccountId}", unitId, tenant.AccountId);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void EnsureOwn(UnitResponse row) => CommonRows.RefuseChange(row.IsShared, "unit");
}
