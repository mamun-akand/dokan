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

[Route("api/categories")]
public sealed class CategoriesController : ApiControllerBase
{
    private readonly ICategoryService _categories;

    public CategoriesController(ICategoryService categories) => _categories = categories;

    [AllowGuest]
    [EnableRateLimiting("guest")]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CategoryResponse>>>> List([FromQuery] bool activeOnly, CancellationToken ct)
    {
        var tenant = Tenant;
        return Ok(Success(await Cache.GetAsync(StaleKeys.For(tenant, "categories", activeOnly.ToString()), StaleKeys.Catalog, (sp, c) => sp.GetRequiredService<ICategoryService>().ListAsync(tenant, activeOnly, c), ct)));
    }

    [AllowGuest]
    [EnableRateLimiting("guest")]
    [HttpGet("tree")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CategoryTreeResponse>>>> Tree(CancellationToken ct)
    {
        return Ok(Success(await _categories.TreeAsync(Tenant, ct)));
    }

    [AllowGuest]
    [EnableRateLimiting("guest")]
    [HttpGet("{categoryId:int}")]
    public async Task<ActionResult<ApiResponse<CategoryResponse>>> Get(int categoryId, CancellationToken ct)
    {
        return Ok(Success(await _categories.GetAsync(Tenant, categoryId, ct)));
    }

    [HttpPost]
    [RequirePermission(PermissionCodes.CategoryCreate)]
    public async Task<ActionResult<ApiResponse<CategoryResponse>>> Create(CreateCategoryRequest request, CancellationToken ct)
    {
        var category = await _categories.CreateAsync(Tenant, request, ct);

        return CreatedAtAction(nameof(Get), new { categoryId = category.CategoryId }, Success(category, "Category created"));
    }

    [HttpPut("{categoryId:int}")]
    [RequirePermission(PermissionCodes.CategoryUpdate)]
    public async Task<ActionResult<ApiResponse<CategoryResponse>>> Update(int categoryId, UpdateCategoryRequest request, CancellationToken ct)
    {
        return Ok(Success(await _categories.UpdateAsync(Tenant, categoryId, request, ct), "Category updated"));
    }

    [HttpPut("{categoryId:int}/active")]
    [RequirePermission(PermissionCodes.CategoryUpdate)]
    public async Task<ActionResult<ApiResponse<CategoryResponse>>> SetActive(int categoryId, SetCategoryActiveRequest request, CancellationToken ct)
    {
        return Ok(Success(await _categories.SetActiveAsync(Tenant, categoryId, request.IsActive, ct), request.IsActive ? "Category shown" : "Category hidden"));
    }

    [HttpDelete("{categoryId:int}")]
    [RequirePermission(PermissionCodes.CategoryDelete)]
    public async Task<ActionResult<ApiResponse<string>>> Delete(int categoryId, CancellationToken ct)
    {
        await _categories.DeleteAsync(Tenant, categoryId, ct);

        return Ok(Success("Category deleted"));
    }
}

[Route("api/brands")]
public sealed class BrandsController : ApiControllerBase
{
    private readonly IBrandService _brands;

    public BrandsController(IBrandService brands) => _brands = brands;

    [AllowGuest]
    [EnableRateLimiting("guest")]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BrandResponse>>>> List([FromQuery] bool activeOnly, CancellationToken ct)
    {
        var tenant = Tenant;
        return Ok(Success(await Cache.GetAsync(StaleKeys.For(tenant, "brands", activeOnly.ToString()), StaleKeys.Catalog, (sp, c) => sp.GetRequiredService<IBrandService>().ListAsync(tenant, activeOnly, c), ct)));
    }

    [HttpGet("{brandId:int}")]
    [RequirePermission(PermissionCodes.BrandRead)]
    public async Task<ActionResult<ApiResponse<BrandResponse>>> Get(int brandId, CancellationToken ct)
    {
        return Ok(Success(await _brands.GetAsync(Tenant, brandId, ct)));
    }

    [HttpPost]
    [RequirePermission(PermissionCodes.BrandCreate)]
    public async Task<ActionResult<ApiResponse<BrandResponse>>> Create(CreateBrandRequest request, CancellationToken ct)
    {
        var brand = await _brands.CreateAsync(Tenant, request, ct);

        return CreatedAtAction(nameof(Get), new { brandId = brand.BrandId }, Success(brand, "Brand created"));
    }

    [HttpPut("{brandId:int}")]
    [RequirePermission(PermissionCodes.BrandUpdate)]
    public async Task<ActionResult<ApiResponse<BrandResponse>>> Update(int brandId, UpdateBrandRequest request, CancellationToken ct)
    {
        return Ok(Success(await _brands.UpdateAsync(Tenant, brandId, request, ct), "Brand updated"));
    }

    [HttpDelete("{brandId:int}")]
    [RequirePermission(PermissionCodes.BrandDelete)]
    public async Task<ActionResult<ApiResponse<string>>> Delete(int brandId, CancellationToken ct)
    {
        await _brands.DeleteAsync(Tenant, brandId, ct);

        return Ok(Success("Brand deleted"));
    }
}

[Route("api/units")]
public sealed class UnitsController : ApiControllerBase
{
    private readonly IUnitService _units;

    public UnitsController(IUnitService units) => _units = units;

    [AllowGuest]
    [EnableRateLimiting("guest")]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UnitResponse>>>> List([FromQuery] bool activeOnly, CancellationToken ct)
    {
        return Ok(Success(await _units.ListAsync(Tenant, activeOnly, ct)));
    }

    [HttpGet("{unitId:int}")]
    [RequirePermission(PermissionCodes.UnitRead)]
    public async Task<ActionResult<ApiResponse<UnitResponse>>> Get(int unitId, CancellationToken ct)
    {
        return Ok(Success(await _units.GetAsync(Tenant, unitId, ct)));
    }

    [HttpPost]
    [RequirePermission(PermissionCodes.UnitCreate)]
    public async Task<ActionResult<ApiResponse<UnitResponse>>> Create(CreateUnitRequest request, CancellationToken ct)
    {
        var unit = await _units.CreateAsync(Tenant, request, ct);

        return CreatedAtAction(nameof(Get), new { unitId = unit.UnitId }, Success(unit, "Unit created"));
    }

    [HttpPut("{unitId:int}")]
    [RequirePermission(PermissionCodes.UnitUpdate)]
    public async Task<ActionResult<ApiResponse<UnitResponse>>> Update(int unitId, UpdateUnitRequest request, CancellationToken ct)
    {
        return Ok(Success(await _units.UpdateAsync(Tenant, unitId, request, ct), "Unit updated"));
    }

    [HttpDelete("{unitId:int}")]
    [RequirePermission(PermissionCodes.UnitDelete)]
    public async Task<ActionResult<ApiResponse<string>>> Delete(int unitId, CancellationToken ct)
    {
        await _units.DeleteAsync(Tenant, unitId, ct);

        return Ok(Success("Unit deleted"));
    }
}
